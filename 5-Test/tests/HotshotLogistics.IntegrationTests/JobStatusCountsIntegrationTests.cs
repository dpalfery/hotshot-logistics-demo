using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HotshotLogistics.Application.Hubs;
using HotshotLogistics.Contracts.Hubs;
using HotshotLogistics.Contracts.Repositories;
using HotshotLogistics.Core.Enums;
using HotshotLogistics.Domain.DTOs;
using HotshotLogistics.Domain.Entities;
using HotshotLogistics.Domain.ValueObjects;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace HotshotLogistics.IntegrationTests
{
    /// <summary>
    ///     <c>GET api/Job/status-counts</c> answers the stored count per status through the real controller,
    ///     repository and database, and a status change moves it and pushes the new counts. The jobs belong to a
    ///     customer id only this test uses, so seed rows and other tests never change the outcome.
    /// </summary>
    [Collection(DatabaseCollection.Name)]
    public class JobStatusCountsIntegrationTests : IntegrationTestBase
    {
        private const string s_jobStatusCountsUpdated = "JobStatusCountsUpdated";

        private readonly HttpClient _client;
        private readonly string _customerId = $"test-counts-{Guid.NewGuid():N}";
        private readonly RecordingSignalRClient _signalR = new();

        public JobStatusCountsIntegrationTests(CustomWebApplicationFactory<Program> factory) : base(factory)
        {
            _client = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddScoped<ISignalRClientWrapper>(_ => _signalR))).CreateClient();
            _client.DefaultRequestHeaders.Authorization = new("Test");
        }

        [Fact]
        public async Task GetStatusCounts_ReturnsTheStoredCountPerStatusWithAZeroAndTheTotal()
        {
            await StoreJobsAsync(JobStatus.Pending, JobStatus.Pending, JobStatus.EnRoute, JobStatus.Received);

            using JsonDocument body = await GetCountsAsync();

            Assert.Equal(new Dictionary<string, int>
            {
                ["pending"] = 2,
                ["assigned"] = 0,
                ["enRoute"] = 1,
                ["received"] = 1,
                ["total"] = 4
            }, ReadCounts(body));
        }

        [Fact]
        public async Task GetStatusCounts_ReturnsOnlyTheFiveCountsHoweverManyJobsExist()
        {
            await StoreJobsAsync(Enumerable.Repeat(JobStatus.Assigned, 12).ToArray());

            using JsonDocument body = await GetCountsAsync();

            Assert.Equal(["pending", "assigned", "enRoute", "received", "total"],
                body.RootElement.EnumerateObject().Select(p => p.Name));
            Assert.All(body.RootElement.EnumerateObject(), p => Assert.Equal(JsonValueKind.Number, p.Value.ValueKind));
            Assert.Equal(12, body.RootElement.GetProperty("assigned").GetInt32());
        }

        [Fact]
        public async Task UpdateJobStatus_MovesTheCountsAndPushesTheNewCountsToTheAdminsGroupOnce()
        {
            string[] ids = await StoreJobsAsync(JobStatus.Pending, JobStatus.Assigned);
            _signalR.Clear();

            using HttpResponseMessage response = await PutStatusAsync(ids[0], JobStatus.EnRoute);

            response.EnsureSuccessStatusCode();
            using JsonDocument body = await GetCountsAsync();
            Assert.Equal(new Dictionary<string, int>
            {
                ["pending"] = 0,
                ["assigned"] = 1,
                ["enRoute"] = 1,
                ["received"] = 0,
                ["total"] = 2
            }, ReadCounts(body));

            GroupSend push = Assert.Single(_signalR.GroupSends, g => g.Method == s_jobStatusCountsUpdated);
            Assert.Equal(RealtimeGroups.Admins, push.Group);
            JobStatusCounts pushed = Assert.IsType<JobStatusCounts>(Assert.Single(push.Args));
            Assert.Equal(pushed.Total, pushed.Pending + pushed.Assigned + pushed.EnRoute + pushed.Received);
            Assert.True(pushed.EnRoute >= 1, "the job moved to EnRoute is counted in the pushed counts");
        }

        [Fact]
        public async Task GetJobById_StillResolvesBesideTheStatusCountsRoute()
        {
            string[] ids = await StoreJobsAsync(JobStatus.Pending);

            using HttpResponseMessage response = await _client.GetAsync($"/api/Job/{ids[0]}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Job? job = await response.Content.ReadFromJsonAsync<Job>();
            Assert.Equal(ids[0], job?.Id);
        }

        private async Task<JsonDocument> GetCountsAsync()
        {
            using HttpResponseMessage response =
                await _client.GetAsync($"/api/Job/status-counts?customerId={_customerId}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        }

        private static Dictionary<string, int> ReadCounts(JsonDocument body)
        {
            return body.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32());
        }

        private async Task<HttpResponseMessage> PutStatusAsync(string jobId, JobStatus status)
        {
            using HttpRequestMessage request = new(HttpMethod.Put, $"/api/Job/{jobId}/status")
            {
                Content = JsonContent.Create(new { status })
            };
            request.Headers.Add("X-Test-Role", "Manager");
            return await _client.SendAsync(request);
        }

        private async Task<string[]> StoreJobsAsync(params JobStatus[] statuses)
        {
            using IServiceScope scope = Factory.Services.CreateScope();
            IJobRepository repository = scope.ServiceProvider.GetRequiredService<IJobRepository>();
            List<string> ids = [];
            foreach (JobStatus status in statuses)
            {
                string id = $"test-counts-{Guid.NewGuid():N}";
                Cleanup.TrackJob(id);
                await repository.CreateJobAsync(new Job
                {
                    Id = id,
                    CustomerId = _customerId,
                    Title = "Status counts job",
                    PickupLocation = new Location { Address = "1 Counts Pickup St" },
                    DeliveryLocation = new Location { Address = "2 Counts Delivery Ave" },
                    Status = status,
                    Priority = JobPriority.Medium,
                    Pricing = new PricingDetails { TotalAmount = 100m },
                    ScheduledPickupTime = DateTime.UtcNow.AddHours(2),
                    EstimatedDeliveryTime = DateTime.UtcNow.AddHours(8),
                    SpecialInstructions = "Created by an integration test"
                });
                ids.Add(id);
            }

            return [.. ids];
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
}
