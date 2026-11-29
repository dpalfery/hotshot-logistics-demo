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

namespace HotshotLogistics.IntegrationTests
{
    /// <summary>
    ///     Every API call that changes a job's status sends <c>JobStatusUpdated</c> to the admin dashboard group
    ///     once, through the real controller, service and database. Outbound messages are not delivered.
    /// </summary>
    [Collection(DatabaseCollection.Name)]
    public class JobStatusBroadcastIntegrationTests : IntegrationTestBase
    {
        private const string s_jobStatusUpdated = "JobStatusUpdated";

        private readonly HttpClient _client;
        private readonly RecordingSignalRClient _signalR = new();

        public JobStatusBroadcastIntegrationTests(CustomWebApplicationFactory<Program> factory) : base(factory)
        {
            _client = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            {
                services.AddScoped<ISignalRClientWrapper>(_ => _signalR);
                services.AddSingleton<ICommunicationServiceFactory, TestCommunicationServiceFactory>();
            })).CreateClient();
            _client.DefaultRequestHeaders.Authorization = new("Test");
        }

        [Fact]
        public async Task CreateJob_SendsThePendingStatusToTheAdminsGroupOnce()
        {
            Job job = await CreateJobAsync("bc-create");

            VerifyAdminSendOnce(job.Id, JobStatus.Pending);
            Assert.Single(_signalR.GroupSends,
                g => g.Group == RealtimeGroups.Admins && g.Method == "JobStatusSummaryUpdated");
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
        public async Task Summary_MatchesTheStoredCounts_AndStatusChangePushesASnapshot()
        {
            Job job = await CreateJobAsync("summary");
            _signalR.Clear();
            using HttpResponseMessage changed = await PutStatusAsync(job.Id, JobStatus.EnRoute);
            changed.EnsureSuccessStatusCode();

            using JsonDocument updatedJob = await ReadJsonAsync($"/api/Job/{job.Id}");
            Assert.Equal((int)JobStatus.EnRoute, updatedJob.RootElement.GetProperty("status").GetInt32());
            GroupSend send = Assert.Single(_signalR.GroupSends,
                g => g.Group == RealtimeGroups.Admins && g.Method == "JobStatusSummaryUpdated");
            JobStatusSummary pushed = Assert.IsType<JobStatusSummary>(Assert.Single(send.Args));
            Assert.True(pushed.EnRoute >= 1);

            await using SqlConnection connection = new(TestDatabaseHelper.GetConnectionString());
            await connection.OpenAsync();
            await using SqlTransaction snapshot = (SqlTransaction)await connection.BeginTransactionAsync();
            // Hold a shared table lock while requesting the summary so concurrent tests cannot change the comparison data.
            await using SqlCommand groupCounts = new(
                "SELECT Status, COUNT_BIG(*) AS JobCount FROM Jobs WITH (TABLOCK, HOLDLOCK) GROUP BY Status",
                connection, snapshot);
            Dictionary<JobStatus, long> stored = [];
            await using (SqlDataReader reader = await groupCounts.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    stored.Add((JobStatus)reader.GetInt32(reader.GetOrdinal("Status")),
                        reader.GetInt64(reader.GetOrdinal("JobCount")));
                }
            }

            using JsonDocument response = await ReadJsonAsync("/api/Job/status/summary");
            Assert.Equal(4, response.RootElement.EnumerateObject().Count());
            foreach (JobStatus status in Enum.GetValues<JobStatus>())
            {
                string key = JsonNamingPolicy.CamelCase.ConvertName(status.ToString());
                Assert.Equal(stored.GetValueOrDefault(status), response.RootElement.GetProperty(key).GetInt64());
            }

            Assert.Equal(stored.Values.Sum(), response.RootElement.EnumerateObject().Sum(property => property.Value.GetInt64()));
            await snapshot.RollbackAsync();
        }

        [Fact]
        public async Task Summary_IsDocumentedInTheOpenApiContract()
        {
            using JsonDocument contract = await ReadJsonAsync("/swagger/v1/swagger.json");
            JsonElement schema = contract.RootElement.GetProperty("paths").GetProperty("/api/Job/status/summary")
                .GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content")
                .GetProperty("application/json").GetProperty("schema");
            Assert.Equal("#/components/schemas/JobStatusSummary", schema.GetProperty("$ref").GetString());
        }

        [Theory]
        [InlineData("Manager", HttpStatusCode.OK)]
        [InlineData("Driver", HttpStatusCode.OK)]
        [InlineData("Customer", HttpStatusCode.Forbidden)]
        public async Task Summary_UsesExistingOperationsAndDriverRoles(string role, HttpStatusCode expectedStatus)
        {
            using HttpRequestMessage request = new(HttpMethod.Get, "/api/Job/status/summary");
            request.Headers.Add("X-Test-Role", role);

            using HttpResponseMessage response = await _client.SendAsync(request);

            Assert.Equal(expectedStatus, response.StatusCode);
        }

        private async Task<JsonDocument> ReadJsonAsync(string path)
        {
            using HttpResponseMessage response = await _client.GetAsync(path);
            response.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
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

        private sealed class TestCommunicationServiceFactory : ICommunicationServiceFactory
        {
            public ICommunicationService GetService(string type) => new TestCommunicationService(type);

            private sealed class TestCommunicationService(string type) : ICommunicationService
            {
                public string Type => type;

                public Task<bool> SendAsync(CommunicationMessage message, CancellationToken cancellationToken = default)
                {
                    return Task.FromResult(true);
                }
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
