using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HotshotLogistics.Application.Hubs;
using HotshotLogistics.Contracts.Hubs;
using HotshotLogistics.Contracts.Services;
using HotshotLogistics.Core.Enums;
using HotshotLogistics.Domain.DTOs;
using HotshotLogistics.Domain.Entities;
using HotshotLogistics.Domain.ValueObjects;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HotshotLogistics.IntegrationTests
{
    /// <summary>
    ///     Every API call that changes a job's status sends <c>JobStatusUpdated</c> to the admin dashboard group
    ///     once, through the real controller, service and database. Outbound SignalR and notifications are faked.
    /// </summary>
    [Collection(DatabaseCollection.Name)]
    public class JobStatusBroadcastIntegrationTests : IntegrationTestBase
    {
        private const string s_jobStatusUpdated = "JobStatusUpdated";
        private const string s_summaryUpdated = "JobStatusSummaryUpdated";
        private const string s_summaryPath = "/api/Job/summary/status-counts";

        private readonly HttpClient _client;
        private readonly RecordingSignalRClient _signalR = new();

        public JobStatusBroadcastIntegrationTests(CustomWebApplicationFactory<Program> factory) : base(factory)
        {
            _client = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddScoped<ISignalRClientWrapper>(_ => _signalR);
                services.RemoveAll<ICommunicationService>();
                foreach (string channel in new[] { "Sms", "Email", "Push" })
                {
                    services.AddSingleton<ICommunicationService>(new TestCommunicationChannel(channel));
                }
            })).CreateClient();
            _client.DefaultRequestHeaders.Authorization = new("Test");
        }

        [Fact]
        public async Task CreateJob_SendsThePendingStatusToTheAdminsGroupOnce()
        {
            Job job = await CreateJobAsync("bc-create");

            VerifyAdminSendOnce(job.Id, JobStatus.Pending);
        }

        [Fact]
        public async Task UpdateJob_ThatChangesTheStatus_SendsTheNewStatusToTheAdminsGroupOnce()
        {
            Job job = await CreateJobAsync("bc-update");
            _signalR.Clear();
            Job changes = NewJob(job.Id, JobStatus.EnRoute);

            using HttpResponseMessage response = await _client.PutAsJsonAsync($"/api/Job/{job.Id}", changes);

            response.EnsureSuccessStatusCode();
            VerifyAdminSendOnce(job.Id, JobStatus.EnRoute);
        }

        [Fact]
        public async Task AssignDriver_SendsAssignedToTheAdminsGroupOnce()
        {
            Job job = await CreateJobAsync("bc-assign");
            int driverId = await CreateDriverAsync();
            _signalR.Clear();

            using HttpResponseMessage response = await _client.PostAsJsonAsync(
                $"/api/Job/{job.Id}/assign-driver", new { driverId });

            response.EnsureSuccessStatusCode();
            VerifyAdminSendOnce(job.Id, JobStatus.Assigned);
        }

        [Theory]
        [InlineData(JobStatus.EnRoute)]
        [InlineData(JobStatus.Received)]
        public async Task UpdateJobStatus_SendsTheNewStatusToTheAdminsGroupOnce(JobStatus status)
        {
            Job job = await CreateJobAsync("bc-status");
            _signalR.Clear();

            using HttpResponseMessage response = await PutStatusAsync(job.Id, status);

            response.EnsureSuccessStatusCode();
            VerifyAdminSendOnce(job.Id, status);
        }

        [Fact]
        public async Task UpdateJobStatus_ForAJobThatDoesNotExist_SendsNothing()
        {
            using HttpResponseMessage response =
                await PutStatusAsync($"test-missing-{Guid.NewGuid():N}", JobStatus.EnRoute);

            Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
            Assert.Empty(_signalR.GroupSends);
        }

        [Fact]
        public async Task Summary_CountsStoredStatusesAndPublishesTheSnapshotAfterAnUpdate()
        {
            Job job = await CreateJobAsync("summary");
            Assert.Equal(await CountStoredStatusesAsync(), await GetSummaryAsync());
            Dictionary<string, long> before = await GetSummaryAsync("Driver");
            _signalR.Clear();

            using HttpResponseMessage response = await PutStatusAsync(job.Id, JobStatus.Received);
            response.EnsureSuccessStatusCode();

            Dictionary<string, long> after = await GetSummaryAsync();
            Assert.Equal(await CountStoredStatusesAsync(), after);
            Assert.Equal(before["pending"] - 1, after["pending"]);
            Assert.Equal(before["received"] + 1, after["received"]);
            Assert.Equal(before.Values.Sum(), after.Values.Sum());
            GroupSend send = Assert.Single(_signalR.GroupSends, g => g.Method == s_summaryUpdated);
            Assert.Equal(RealtimeGroups.Admins, send.Group);
            JsonSerializerOptions options = new(JsonSerializerDefaults.Web);
            Dictionary<string, long>? payload = JsonSerializer.SerializeToElement(Assert.Single(send.Args), options)
                .Deserialize<Dictionary<string, long>>(options);
            Assert.Equal(after, payload);
        }

        [Fact]
        public async Task DeleteJob_PublishesTheSnapshotWithoutTheDeletedJob()
        {
            Job job = await CreateJobAsync("sum-delete");
            long pending = (await GetSummaryAsync())["pending"];
            _signalR.Clear();

            using HttpResponseMessage response = await _client.DeleteAsync($"/api/Job/{job.Id}");
            response.EnsureSuccessStatusCode();

            Assert.Equal(pending - 1, (await GetSummaryAsync())["pending"]);
            Assert.Single(_signalR.GroupSends, g => g.Group == RealtimeGroups.Admins && g.Method == s_summaryUpdated);
        }

        [Fact]
        public async Task Summary_RejectsCustomers()
        {
            using HttpRequestMessage request = new(HttpMethod.Get, s_summaryPath);
            request.Headers.Add("X-Test-Role", "Customer");
            using HttpResponseMessage response = await _client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        [Fact]
        public async Task UpdateJob_RejectsAnUnknownStatusWithoutChangingTheSummary()
        {
            Job job = await CreateJobAsync("sum-invalid");
            Dictionary<string, long> before = await GetSummaryAsync();
            _signalR.Clear();
            JobStatus unknown = (JobStatus)42;

            using HttpResponseMessage fullUpdate = await _client.PutAsJsonAsync($"/api/Job/{job.Id}", NewJob(job.Id, unknown));
            using HttpResponseMessage statusUpdate = await PutStatusAsync(job.Id, unknown);

            Assert.Equal(HttpStatusCode.BadRequest, fullUpdate.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, statusUpdate.StatusCode);
            Assert.Equal(before, await GetSummaryAsync());
            Assert.Empty(_signalR.GroupSends);
        }

        private async Task<Dictionary<string, long>> GetSummaryAsync(string role = "Admin")
        {
            using HttpRequestMessage request = new(HttpMethod.Get, s_summaryPath);
            request.Headers.Add("X-Test-Role", role);
            using HttpResponseMessage response = await _client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            return Assert.IsType<Dictionary<string, long>>(
                await response.Content.ReadFromJsonAsync<Dictionary<string, long>>());
        }

        private static async Task<Dictionary<string, long>> CountStoredStatusesAsync()
        {
            Dictionary<string, long> expected = new()
            {
                ["pending"] = 0,
                ["assigned"] = 0,
                ["enRoute"] = 0,
                ["received"] = 0
            };
            await using SqlConnection connection = new(GetConnectionString());
            await connection.OpenAsync();
            await using SqlCommand command = new("SELECT Status, COUNT_BIG(*) FROM Jobs GROUP BY Status", connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                string key = JsonNamingPolicy.CamelCase.ConvertName(((JobStatus)reader.GetInt32(0)).ToString());
                Assert.Contains(key, expected.Keys);
                expected[key] = reader.GetInt64(1);
            }

            return expected;
        }

        private async Task<HttpResponseMessage> PutStatusAsync(string jobId, JobStatus status)
        {
            // Changing a status needs the manager or driver role; the default test identity is an admin
            using HttpRequestMessage request = new(HttpMethod.Put, $"/api/Job/{jobId}/status")
            {
                Content = JsonContent.Create(new { status })
            };
            request.Headers.Add("X-Test-Role", "Manager");
            return await _client.SendAsync(request);
        }

        private void VerifyAdminSendOnce(string jobId, JobStatus status)
        {
            GroupSend send = Assert.Single(_signalR.GroupSends,
                g => g.Group == RealtimeGroups.Admins && g.Method == s_jobStatusUpdated);
            Assert.Equal(s_jobStatusUpdated, send.Method);
            Assert.Equal(new object[] { jobId, status }, send.Args);
        }

        private async Task<int> CreateDriverAsync()
        {
            string email = $"test.broadcast.{Guid.NewGuid():N}@test.com";
            Cleanup.TrackDriverEmail(email);
            using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/Drivers", new DriverDto
            {
                FirstName = "Broadcast",
                LastName = "Driver",
                Email = email,
                PhoneNumber = "(555) 123-4569",
                LicenseNumber = $"DRV-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
                LicenseExpiryDate = DateTime.UtcNow.AddYears(3),
                IsActive = true
            });
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Driver creation failed with {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            }

            DriverDto? driver = await response.Content.ReadFromJsonAsync<DriverDto>();
            Assert.NotNull(driver);
            Cleanup.TrackDriver(driver.Id);
            return driver.Id;
        }

        private async Task<Job> CreateJobAsync(string idPrefix)
        {
            string id = $"test-{idPrefix}-{Guid.NewGuid():N}";
            Job job = NewJob(id, JobStatus.Pending);

            using HttpResponseMessage response = await _client.PostAsJsonAsync("/api/Job", job);
            response.EnsureSuccessStatusCode();
            Cleanup.TrackJob(id);
            Job? created = await response.Content.ReadFromJsonAsync<Job>();
            Assert.NotNull(created);
            return created;
        }

        private static Job NewJob(string id, JobStatus status)
        {
            DateTime pickupTime = DateTime.UtcNow.AddHours(2);
            return new Job
            {
                Id = id,
                CustomerId = "cust-001", // Seeded customer, only referenced
                Title = "Own status broadcast job",
                PickupLocation = new Location
                {
                    Address = "1 Own Pickup St",
                    City = "OwnCity",
                    State = "CA",
                    PostalCode = "94043",
                    Country = "USA",
                    Latitude = 37.4220m,
                    Longitude = -122.0841m
                },
                DeliveryLocation = new Location
                {
                    Address = "2 Own Delivery Ave",
                    City = "OwnCity",
                    State = "CA",
                    PostalCode = "94041",
                    Country = "USA",
                    Latitude = 37.3861m,
                    Longitude = -122.0839m
                },
                Amount = 150m,
                Cargo = new CargoDetails
                {
                    Description = "Own test cargo",
                    Weight = 25,
                    IsHazardous = false,
                    Quantity = 1,
                    Value = 100
                },
                Status = status,
                Priority = JobPriority.Medium,
                Pricing = new PricingDetails
                { BaseRate = 100, MileageRate = 1.5m, TotalAmount = 150, Currency = "USD" },
                ScheduledPickupTime = pickupTime,
                EstimatedDeliveryTime = pickupTime.AddHours(8),
                SpecialInstructions = "Created by an integration test"
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _client.Dispose();
            }

            base.Dispose(disposing);
        }

        private sealed class TestCommunicationChannel(string type) : ICommunicationService
        {
            public string Type => type;

            public Task<bool> SendAsync(CommunicationMessage message, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(true);
            }
        }
    }

    /// <summary>
    ///     One message sent to a SignalR group.
    /// </summary>
    internal sealed record GroupSend(string Group, string Method, object[] Args);

    /// <summary>
    ///     Records the SignalR sends instead of delivering them.
    /// </summary>
    internal sealed class RecordingSignalRClient : ISignalRClientWrapper
    {
        private readonly ConcurrentQueue<GroupSend> _groupSends = new();

        public IReadOnlyCollection<GroupSend> GroupSends => [.. _groupSends];

        public void Clear()
        {
            _groupSends.Clear();
        }

        public Task SendToGroupAsync(string groupName, string methodName, params object[] args)
        {
            _groupSends.Enqueue(new GroupSend(groupName, methodName, args));
            return Task.CompletedTask;
        }

        public Task SendToUserAsync(string userId, string methodName, params object[] args)
        {
            return Task.CompletedTask;
        }

        public Task SendToAllAsync(string methodName, params object[] args)
        {
            return Task.CompletedTask;
        }

        public Task SendToCallerAsync(string methodName, params object[] args)
        {
            return Task.CompletedTask;
        }
    }
}
