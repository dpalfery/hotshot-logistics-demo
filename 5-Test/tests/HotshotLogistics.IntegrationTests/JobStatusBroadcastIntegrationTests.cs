using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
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
    ///     once, through the real controller, service and database. Only the final SignalR send is faked.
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
                services.AddScoped<ISignalRClientWrapper>(_ => _signalR))).CreateClient();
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
        public async Task StatusCounts_MatchStoredJobsAndReachTwoConnectedDashboardsAfterAChange()
        {
            Client.DefaultRequestHeaders.Authorization = new("Test");
            using (IServiceScope scope = Factory.Services.CreateScope())
            {
                INotificationService notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
                Assert.True(await notifications.UpdateNotificationPreferencesAsync("cust-001",
                    new NotificationPreferencesDto { UserId = "cust-001" }));
            }

            JobStatusCounts before = await ReadStoredCountsAsync();
            Job pending = await CreateJobAsync("bc-pending", Client);
            Job enRoute = await CreateJobAsync("bc-enroute", Client);
            using (HttpResponseMessage transition = await PutStatusAsync(enRoute.Id, JobStatus.EnRoute, Client))
            {
                transition.EnsureSuccessStatusCode();
            }

            JobStatusCounts expected = before with { Pending = before.Pending + 1, EnRoute = before.EnRoute + 1 };
            Assert.Equal(expected, await ReadStoredCountsAsync());
            Assert.Equal(expected, await ReadApiCountsAsDriverAsync());

            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(15));
            using WebSocket admin = await OpenSubscribedDashboardAsync("Admin", timeout.Token);
            using WebSocket manager = await OpenSubscribedDashboardAsync("Manager", timeout.Token);
            using HttpResponseMessage changed = await PutStatusAsync(pending.Id, JobStatus.Assigned, Client);
            changed.EnsureSuccessStatusCode();

            expected = expected with { Pending = expected.Pending - 1, Assigned = expected.Assigned + 1 };
            Assert.Equal(expected, await ReadStoredCountsAsync());
            Assert.Equal(expected, await ReadApiCountsAsDriverAsync());
            Assert.Equal(expected, await ReadPushedCountsAsync(admin, timeout.Token));
            Assert.Equal(expected, await ReadPushedCountsAsync(manager, timeout.Token));
            await admin.CloseAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
            await manager.CloseAsync(WebSocketCloseStatus.NormalClosure, null, timeout.Token);
        }

        [Theory]
        [InlineData(null, HttpStatusCode.Unauthorized)]
        [InlineData("Customer", HttpStatusCode.Forbidden)]
        public async Task StatusCounts_RequireAnAuthorizedJobRole(string? role, HttpStatusCode expected)
        {
            using HttpRequestMessage request = new(HttpMethod.Get, "/api/job/status-counts");
            if (role is not null)
            {
                request.Headers.Authorization = new("Test");
                request.Headers.Add("X-Test-Role", role);
            }

            using HttpResponseMessage response = await Client.SendAsync(request);
            Assert.Equal(expected, response.StatusCode);
        }

        private static async Task<JobStatusCounts> ReadStoredCountsAsync()
        {
            await using SqlConnection connection = new(GetConnectionString());
            await connection.OpenAsync();
            await using SqlCommand command = new("SELECT Status, COUNT_BIG(*) FROM Jobs GROUP BY Status", connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            Dictionary<JobStatus, long> counts = [];
            while (await reader.ReadAsync())
            {
                JobStatus status = (JobStatus)reader.GetInt32(0);
                Assert.True(Enum.IsDefined(status), $"Unexpected persisted job status: {status}");
                counts.Add(status, reader.GetInt64(1));
            }

            return new JobStatusCounts(counts.GetValueOrDefault(JobStatus.Pending),
                counts.GetValueOrDefault(JobStatus.Assigned), counts.GetValueOrDefault(JobStatus.EnRoute),
                counts.GetValueOrDefault(JobStatus.Received));
        }

        private async Task<JobStatusCounts> ReadApiCountsAsDriverAsync()
        {
            using HttpRequestMessage request = new(HttpMethod.Get, "/api/job/status-counts");
            request.Headers.Add("X-Test-Role", "Driver");
            using HttpResponseMessage response = await Client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return ParseCounts(body.RootElement);
        }

        private async Task<WebSocket> OpenSubscribedDashboardAsync(string role, CancellationToken token)
        {
            WebSocketClient transport = Factory.Server.CreateWebSocketClient();
            transport.ConfigureRequest = request =>
            {
                request.Headers.Authorization = "Test";
                request.Headers["X-Test-Role"] = role;
            };
            WebSocket socket = await transport.ConnectAsync(new Uri(Factory.Server.BaseAddress, "/realtime"), token);
            try
            {
                await SendFrameAsync(socket, """{"protocol":"json","version":1}""", token);
                Assert.Equal("{}", await ReadFrameAsync(socket, token));
                await SendFrameAsync(socket,
                    """{"type":1,"invocationId":"1","target":"SubscribeToJobStatusCounts","arguments":[]}""", token);
                using JsonDocument completion = JsonDocument.Parse(await ReadFrameAsync(socket, token));
                Assert.Equal(3, completion.RootElement.GetProperty("type").GetInt32());
                Assert.False(completion.RootElement.TryGetProperty("error", out _));
                return socket;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        private static async Task<JobStatusCounts> ReadPushedCountsAsync(WebSocket socket, CancellationToken token)
        {
            while (true)
            {
                string frames = await ReadFrameAsync(socket, token);
                foreach (string frame in frames.Split('\u001e', StringSplitOptions.RemoveEmptyEntries))
                {
                    using JsonDocument message = JsonDocument.Parse(frame);
                    if (message.RootElement.TryGetProperty("target", out JsonElement target) &&
                        target.GetString() == "JobStatusCountsUpdated")
                    {
                        return ParseCounts(Assert.Single(message.RootElement.GetProperty("arguments").EnumerateArray()));
                    }
                }
            }
        }

        private static JobStatusCounts ParseCounts(JsonElement payload)
        {
            string[] properties = [.. payload.EnumerateObject().Select(property => property.Name).Order()];
            Assert.Equal(new[] { "assigned", "enRoute", "pending", "received" }, properties);
            return new JobStatusCounts(payload.GetProperty("pending").GetInt64(), payload.GetProperty("assigned").GetInt64(),
                payload.GetProperty("enRoute").GetInt64(), payload.GetProperty("received").GetInt64());
        }

        private static Task SendFrameAsync(WebSocket socket, string json, CancellationToken token)
        {
            return socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(json + '\u001e')),
                WebSocketMessageType.Text, true, token);
        }

        private static async Task<string> ReadFrameAsync(WebSocket socket, CancellationToken token)
        {
            byte[] buffer = new byte[4096];
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), token);
            Assert.True(result.EndOfMessage);
            Assert.Equal(WebSocketMessageType.Text, result.MessageType);
            return Encoding.UTF8.GetString(buffer, 0, result.Count).TrimEnd('\u001e');
        }

        private async Task<HttpResponseMessage> PutStatusAsync(string jobId, JobStatus status, HttpClient? client = null)
        {
            // Changing a status needs the manager or driver role; the default test identity is an admin
            using HttpRequestMessage request = new(HttpMethod.Put, $"/api/Job/{jobId}/status")
            {
                Content = JsonContent.Create(new { status })
            };
            request.Headers.Add("X-Test-Role", "Manager");
            return await (client ?? _client).SendAsync(request);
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

        private async Task<Job> CreateJobAsync(string idPrefix, HttpClient? client = null)
        {
            string id = $"test-{idPrefix}-{Guid.NewGuid():N}";
            Cleanup.TrackJob(id);
            Job job = NewJob(id, JobStatus.Pending);

            using HttpResponseMessage response = await (client ?? _client).PostAsJsonAsync("/api/Job", job);
            response.EnsureSuccessStatusCode();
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
