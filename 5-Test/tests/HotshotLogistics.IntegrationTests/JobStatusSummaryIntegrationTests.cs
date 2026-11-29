// <copyright file="JobStatusSummaryIntegrationTests.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using HotshotLogistics.Core.Enums;
using HotshotLogistics.Domain.Entities;
using HotshotLogistics.Domain.ValueObjects;
using Microsoft.Data.SqlClient;

namespace HotshotLogistics.IntegrationTests
{
    /// <summary>
    ///     End-to-end integration tests for <c>GET /api/Job/summary/by-status</c> and the real-time
    ///     <c>JobStatusCountsUpdated</c> SignalR broadcast against the SQL Server test database.
    /// </summary>
    [Collection(DatabaseCollection.Name)]
    public sealed class JobStatusSummaryIntegrationTests : IntegrationTestBase, IAsyncLifetime
    {
        private const char s_recordSeparator = '\u001e';

        private readonly List<string> _parkedReceivedJobIds = [];

        /// <summary>
        ///     Initializes a new instance of the <see cref="JobStatusSummaryIntegrationTests" /> class.
        /// </summary>
        /// <param name="factory">The shared web application factory.</param>
        public JobStatusSummaryIntegrationTests(CustomWebApplicationFactory<Program> factory)
            : base(factory)
        {
            Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Test");
        }

        /// <inheritdoc />
        public new async ValueTask DisposeAsync()
        {
            try
            {
                if (_parkedReceivedJobIds.Count > 0)
                {
                    await RestoreParkedReceivedJobsAsync(_parkedReceivedJobIds);
                    _parkedReceivedJobIds.Clear();
                }
            }
            finally
            {
                await base.DisposeAsync();
            }
        }

        [Fact]
        public async Task SummaryAndLiveBroadcast_WithMultiStatusStoredJobsIncludingZero_MatchesDatabaseAndMovesOnStatusChange()
        {
            string connectionString = TestDatabaseHelper.GetConnectionString();
            string suffix = Guid.NewGuid().ToString("N")[..10];

            // Temporarily park existing Received rows in EnRoute so Received has a genuine stored count of zero.
            List<string> parkedIds = await ParkExistingReceivedJobsAsync(connectionString);
            _parkedReceivedJobIds.AddRange(parkedIds);

            // Arrange: store 4 test-owned jobs across 3 statuses (2 Pending, 1 Assigned, 1 EnRoute, 0 Received)
            Job pendingOne = await CreateJobWithStatusAsync("cust-001", $"test-sum-1-{suffix}", JobStatus.Pending);
            _ = await CreateJobWithStatusAsync("cust-001", $"test-sum-2-{suffix}", JobStatus.Pending);
            _ = await CreateJobWithStatusAsync("cust-001", $"test-sum-3-{suffix}", JobStatus.Assigned);
            _ = await CreateJobWithStatusAsync("cust-001", $"test-sum-4-{suffix}", JobStatus.EnRoute);

            (int dbPending, int dbAssigned, int dbEnRoute, int dbReceived, int dbTotal) =
                await ReadStoredDatabaseCountsAsync(connectionString);

            dbPending.Should().BeGreaterThanOrEqualTo(2);
            dbAssigned.Should().BeGreaterThanOrEqualTo(1);
            dbEnRoute.Should().BeGreaterThanOrEqualTo(1);
            dbReceived.Should().Be(0);

            // Act 1: single-request summary from API (including from Driver role client)
            using HttpRequestMessage driverRequest = new(HttpMethod.Get, "/api/Job/summary/by-status");
            driverRequest.Headers.Add("X-Test-Role", "Driver");
            using HttpResponseMessage initialResponse = await Client.SendAsync(driverRequest);

            // Assert 1: exact stored counts, genuine zero for Received, adds up to total, counts-only wire shape
            initialResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            string initialJson = await initialResponse.Content.ReadAsStringAsync();
            using JsonDocument initialDoc = JsonDocument.Parse(initialJson);
            JsonElement initialRoot = initialDoc.RootElement;
            initialRoot.EnumerateObject().Select(p => p.Name)
                .Should().BeEquivalentTo(["pending", "assigned", "enRoute", "received"]);
            int pending = initialRoot.GetProperty("pending").GetInt32();
            int assigned = initialRoot.GetProperty("assigned").GetInt32();
            int enRoute = initialRoot.GetProperty("enRoute").GetInt32();
            int received = initialRoot.GetProperty("received").GetInt32();

            pending.Should().Be(dbPending);
            assigned.Should().Be(dbAssigned);
            enRoute.Should().Be(dbEnRoute);
            received.Should().Be(0, "no Received jobs exist, so the count must be a genuine zero");
            (pending + assigned + enRoute + received).Should().Be(dbTotal);

            // Act 2: connect a real SignalR WebSocket client to /realtime, join Admins, and transition job-sum-1 -> Received
            using WebSocket ws = await ConnectAdminHubAsync();
            await PutJobStatusAsync(pendingOne.Id, JobStatus.Received);

            JsonElement pushedCounts = await ReadNextCountsBroadcastAsync(ws);

            // Assert 2: both the real-time SignalR push and the API summary reflect the updated counts
            pushedCounts.GetProperty("pending").GetInt32().Should().Be(dbPending - 1);
            pushedCounts.GetProperty("assigned").GetInt32().Should().Be(dbAssigned);
            pushedCounts.GetProperty("enRoute").GetInt32().Should().Be(dbEnRoute);
            pushedCounts.GetProperty("received").GetInt32().Should().Be(1);

            using HttpResponseMessage afterResponse = await Client.GetAsync("/api/Job/summary/by-status");
            afterResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            using JsonDocument afterDoc = JsonDocument.Parse(await afterResponse.Content.ReadAsStringAsync());
            int afterPending = afterDoc.RootElement.GetProperty("pending").GetInt32();
            int afterAssigned = afterDoc.RootElement.GetProperty("assigned").GetInt32();
            int afterEnRoute = afterDoc.RootElement.GetProperty("enRoute").GetInt32();
            int afterReceived = afterDoc.RootElement.GetProperty("received").GetInt32();

            afterPending.Should().Be(dbPending - 1);
            afterAssigned.Should().Be(dbAssigned);
            afterEnRoute.Should().Be(dbEnRoute);
            afterReceived.Should().Be(1);
            (afterPending + afterAssigned + afterEnRoute + afterReceived).Should().Be(dbTotal);
        }

        private async Task<Job> CreateJobWithStatusAsync(string customerId, string id, JobStatus targetStatus)
        {
            DateTime pickup = DateTime.UtcNow.AddHours(2);
            Job job = new()
            {
                Id = id,
                CustomerId = customerId,
                Title = $"Summary test {id}",
                PickupLocation = new Location
                {
                    Address = "100 Test Pickup",
                    City = "Austin",
                    State = "TX",
                    PostalCode = "78701",
                    Country = "USA",
                    Latitude = 30.2672m,
                    Longitude = -97.7431m,
                },
                DeliveryLocation = new Location
                {
                    Address = "200 Test Delivery",
                    City = "Dallas",
                    State = "TX",
                    PostalCode = "75201",
                    Country = "USA",
                    Latitude = 32.7767m,
                    Longitude = -96.7970m,
                },
                Amount = 200m,
                Cargo = new CargoDetails
                {
                    Description = "Test freight",
                    Weight = 50,
                    Quantity = 1,
                    Value = 500,
                },
                Status = JobStatus.Pending,
                Priority = JobPriority.Medium,
                Pricing = new PricingDetails
                {
                    BaseRate = 150,
                    MileageRate = 2.0m,
                    TotalAmount = 200m,
                    Currency = "USD",
                },
                ScheduledPickupTime = pickup,
                EstimatedDeliveryTime = pickup.AddHours(6),
            };

            using HttpResponseMessage createResp = await Client.PostAsJsonAsync("/api/Job", job);
            createResp.EnsureSuccessStatusCode();
            Job created = (await createResp.Content.ReadFromJsonAsync<Job>())!;
            Cleanup.TrackJob(created.Id);

            if (targetStatus != JobStatus.Pending)
            {
                await PutJobStatusAsync(created.Id, targetStatus);
            }

            return created;
        }

        private async Task PutJobStatusAsync(string jobId, JobStatus status)
        {
            using HttpRequestMessage req = new(HttpMethod.Put, $"/api/Job/{jobId}/status")
            {
                Content = JsonContent.Create(new { status }),
            };
            req.Headers.Add("X-Test-Role", "Manager");
            using HttpResponseMessage resp = await Client.SendAsync(req);
            resp.EnsureSuccessStatusCode();
        }

        private async Task<WebSocket> ConnectAdminHubAsync()
        {
            Microsoft.AspNetCore.TestHost.WebSocketClient wsClient = Factory.Server.CreateWebSocketClient();
            Uri hubUri = new(Factory.Server.BaseAddress, "/realtime?access_token=test-token");
            WebSocket ws = await wsClient.ConnectAsync(hubUri, CancellationToken.None);

            await SendSignalRFrameAsync(ws, "{\"protocol\":\"json\",\"version\":1}");
            _ = await ReceiveFramesUntilAsync(ws, doc => doc.RootElement.ValueKind == JsonValueKind.Object);

            await SendSignalRFrameAsync(
                ws,
                "{\"type\":1,\"invocationId\":\"join-admin\",\"target\":\"JoinAdminGroup\",\"arguments\":[]}");
            _ = await ReceiveFramesUntilAsync(
                ws,
                doc => doc.RootElement.TryGetProperty("type", out JsonElement t) && t.GetInt32() == 3);

            return ws;
        }

        private static async Task<List<string>> ParkExistingReceivedJobsAsync(string connectionString)
        {
            List<string> ids = [];
            await using SqlConnection conn = new(connectionString);
            await conn.OpenAsync();

            const string sql = @"
                UPDATE Jobs
                SET Status = @EnRoute
                OUTPUT DELETED.Id
                WHERE Status = @Received;";
            await using SqlCommand cmd = new(sql, conn);
            cmd.Parameters.AddWithValue("@EnRoute", (int)JobStatus.EnRoute);
            cmd.Parameters.AddWithValue("@Received", (int)JobStatus.Received);
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                ids.Add(reader.GetString(0));
            }

            return ids;
        }

        private static async Task RestoreParkedReceivedJobsAsync(IReadOnlyList<string> ids)
        {
            string connectionString = TestDatabaseHelper.GetConnectionString();
            await using SqlConnection conn = new(connectionString);
            await conn.OpenAsync();

            foreach (string[] batch in ids.Chunk(500))
            {
                string[] paramNames = new string[batch.Length];
                await using SqlCommand updateCmd = new() { Connection = conn };
                updateCmd.Parameters.AddWithValue("@Received", (int)JobStatus.Received);
                for (int i = 0; i < batch.Length; i++)
                {
                    string name = $"@id{i}";
                    paramNames[i] = name;
                    updateCmd.Parameters.AddWithValue(name, batch[i]);
                }

                updateCmd.CommandText = $"UPDATE Jobs SET Status = @Received WHERE Id IN ({string.Join(", ", paramNames)});";
                await updateCmd.ExecuteNonQueryAsync();
            }
        }

        private static async Task<(int Pending, int Assigned, int EnRoute, int Received, int Total)> ReadStoredDatabaseCountsAsync(
            string connectionString)
        {
            Dictionary<int, int> byStatus = [];
            await using SqlConnection conn = new(connectionString);
            await conn.OpenAsync();

            await using (SqlCommand cmd = new("SELECT Status, COUNT(*) FROM Jobs GROUP BY Status;", conn))
            {
                await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    byStatus[reader.GetInt32(0)] = reader.GetInt32(1);
                }
            }

            await using SqlCommand totalCmd = new("SELECT COUNT(*) FROM Jobs;", conn);
            int total = Convert.ToInt32(await totalCmd.ExecuteScalarAsync(), CultureInfo.InvariantCulture);

            return (
                byStatus.GetValueOrDefault((int)JobStatus.Pending),
                byStatus.GetValueOrDefault((int)JobStatus.Assigned),
                byStatus.GetValueOrDefault((int)JobStatus.EnRoute),
                byStatus.GetValueOrDefault((int)JobStatus.Received),
                total);
        }

        private static async Task<JsonElement> ReadNextCountsBroadcastAsync(WebSocket ws)
        {
            using JsonDocument doc = await ReceiveFramesUntilAsync(
                ws,
                candidate => candidate.RootElement.TryGetProperty("target", out JsonElement target) &&
                             target.GetString() == "JobStatusCountsUpdated");
            return doc.RootElement.GetProperty("arguments")[0].Clone();
        }

        private static async Task SendSignalRFrameAsync(WebSocket ws, string json)
        {
            byte[] payload = Encoding.UTF8.GetBytes(json + s_recordSeparator);
            await ws.SendAsync(payload, WebSocketMessageType.Text, true, CancellationToken.None);
        }

        private static async Task<JsonDocument> ReceiveFramesUntilAsync(
            WebSocket ws,
            Func<JsonDocument, bool> predicate)
        {
            using CancellationTokenSource cts = new(TimeSpan.FromSeconds(10));
            byte[] buffer = new byte[4096];
            StringBuilder pending = new();

            while (!cts.IsCancellationRequested)
            {
                WebSocketReceiveResult result = await ws.ReceiveAsync(buffer, cts.Token);
                pending.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));

                string accumulated = pending.ToString();
                int separatorIndex;
                while ((separatorIndex = accumulated.IndexOf(s_recordSeparator)) >= 0)
                {
                    string frame = accumulated[..separatorIndex];
                    accumulated = accumulated[(separatorIndex + 1)..];
                    if (string.IsNullOrWhiteSpace(frame))
                    {
                        continue;
                    }

                    JsonDocument doc = JsonDocument.Parse(frame);
                    if (predicate(doc))
                    {
                        return doc;
                    }

                    doc.Dispose();
                }

                pending.Clear();
                pending.Append(accumulated);
            }

            throw new TimeoutException("Timed out waiting for expected SignalR frame.");
        }
    }
}
