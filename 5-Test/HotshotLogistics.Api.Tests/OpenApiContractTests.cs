using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace HotshotLogistics.Api.Tests
{
    /// <summary>
    ///     The published OpenAPI document is the job API contract a client other than the dashboard reads, so an
    ///     endpoint other clients depend on is pinned here.
    /// </summary>
    public class OpenApiContractTests
    {
        [Fact]
        public async Task SwaggerDocument_DeclaresTheJobStatusCountsEndpointAndItsFiveCounts()
        {
            await using WebApplicationFactory<Program> factory = ApiHostFactory.Create();
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response =
                await client.GetAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            JsonElement operation = document.RootElement.GetProperty("paths")
                .GetProperty("/api/Job/status-counts").GetProperty("get");
            operation.GetProperty("responses").GetProperty("200").GetRawText().Should().Contain("JobStatusCounts");
            document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("JobStatusCounts")
                .GetProperty("properties").EnumerateObject().Select(p => p.Name)
                .Should().BeEquivalentTo("pending", "assigned", "enRoute", "received", "total");
        }
    }
}
