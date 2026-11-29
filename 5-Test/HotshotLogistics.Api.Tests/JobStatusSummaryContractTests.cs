using System.Net;
using System.Text.Json;
using HotshotLogistics.Contracts.Repositories;
using HotshotLogistics.Domain.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;
using Xunit;

namespace HotshotLogistics.Api.Tests
{
    public class JobStatusSummaryContractTests
    {
        private const string s_summaryPath = "/api/job/status-summary";

        [Theory]
        [InlineData(null, HttpStatusCode.Unauthorized)]
        [InlineData("Customer", HttpStatusCode.Forbidden)]
        [InlineData("Driver", HttpStatusCode.OK)]
        [InlineData("Manager", HttpStatusCode.OK)]
        [InlineData("Admin", HttpStatusCode.OK)]
        public async Task Summary_UsesJobAccessRolesAndReturnsOnlyCounts(string? role, HttpStatusCode expectedStatus)
        {
            Mock<IJobRepository> repository = new(MockBehavior.Strict);
            repository.Setup(r => r.GetStatusSummaryAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new JobStatusSummary(2, 0, 4, 1));
            await using WebApplicationFactory<Program> factory =
                ApiHostFactory.Create(configureServices: services => services.ReplaceScoped(repository.Object));
            using HttpClient client = role == null ? factory.CreateClient() : factory.CreateAuthenticatedClient(role);
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;

            using HttpResponseMessage response = await client.GetAsync(s_summaryPath, cancellationToken);

            Assert.Equal(expectedStatus, response.StatusCode);
            if (expectedStatus != HttpStatusCode.OK)
            {
                repository.VerifyNoOtherCalls();
                return;
            }

            using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            Assert.Equal(
                new (string Name, long Value)[] { ("assigned", 0), ("enRoute", 4), ("pending", 2), ("received", 1) },
                document.RootElement.EnumerateObject().OrderBy(p => p.Name).Select(p => (p.Name, p.Value.GetInt64())));
            repository.Verify(r => r.GetStatusSummaryAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task OpenApi_DocumentsTheJobStatusSummaryResponse()
        {
            await using WebApplicationFactory<Program> factory = ApiHostFactory.Create();
            using HttpClient client = factory.CreateClient();
            using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync(
                "/swagger/v1/swagger.json", TestContext.Current.CancellationToken));

            JsonElement schema = document.RootElement.GetProperty("paths").EnumerateObject()
                .Single(path => string.Equals(path.Name, s_summaryPath, StringComparison.OrdinalIgnoreCase)).Value
                .GetProperty("get").GetProperty("responses").GetProperty("200").GetProperty("content")
                .GetProperty("application/json").GetProperty("schema");

            Assert.Equal("#/components/schemas/JobStatusSummary", schema.GetProperty("$ref").GetString());
            JsonElement properties = document.RootElement.GetProperty("components").GetProperty("schemas")
                .GetProperty("JobStatusSummary").GetProperty("properties");
            Assert.Equal(new[] { "assigned", "enRoute", "pending", "received" },
                properties.EnumerateObject().Select(p => p.Name).Order());
        }
    }
}
