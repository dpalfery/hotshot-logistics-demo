// <copyright file="JobSummaryAuthorizationAndRoutingTests.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

using System.Net;
using System.Text.Json;
using FluentAssertions;
using HotshotLogistics.Application.Authorization;
using HotshotLogistics.Contracts.Services;
using HotshotLogistics.Core.Enums;
using HotshotLogistics.Domain.DTOs;
using HotshotLogistics.Domain.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Moq;
using Xunit;

namespace HotshotLogistics.Api.Tests
{
    /// <summary>
    ///     Verifies authorization, constant count-only wire contract, OpenAPI documentation, and route
    ///     non-shadowing for <c>GET /api/Job/summary/by-status</c>.
    /// </summary>
    public class JobSummaryAuthorizationAndRoutingTests
    {
        private const string s_summaryPath = "/api/Job/summary/by-status";

        private static readonly string[] s_expectedFields =
        [
            "pending", "assigned", "enRoute", "received",
        ];

        [Fact]
        public async Task GetJobStatusSummary_WithoutCredentials_Returns401AndCallsNoService()
        {
            Mock<IJobService> jobs = new(MockBehavior.Strict);
            await using WebApplicationFactory<Program> factory = CreateFactory(jobs);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync(
                s_summaryPath,
                TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            jobs.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task GetJobStatusSummary_WithCustomerRole_Returns403AndCallsNoService()
        {
            Mock<IJobService> jobs = new(MockBehavior.Strict);
            await using WebApplicationFactory<Program> factory = CreateFactory(jobs);
            using HttpClient client = factory.CreateAuthenticatedClient(AuthorizationPolicies.Customer);

            using HttpResponseMessage response = await client.GetAsync(
                s_summaryPath,
                TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
            jobs.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(AuthorizationPolicies.Admin)]
        [InlineData(AuthorizationPolicies.Manager)]
        [InlineData(AuthorizationPolicies.Driver)]
        public async Task GetJobStatusSummary_WithOperationalClientRole_ReturnsCountsOnlyAndNeverJobRecords(string role)
        {
            Mock<IJobService> jobs = new();
            jobs.Setup(s => s.GetJobStatusSummaryAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new JobStatusSummaryDto
                {
                    Pending = 7,
                    Assigned = 0,
                    EnRoute = 4,
                    Received = 19,
                });
            await using WebApplicationFactory<Program> factory = CreateFactory(jobs);
            using HttpClient client = factory.CreateAuthenticatedClient(role);

            using HttpResponseMessage response = await client.GetAsync(
                s_summaryPath,
                TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            string raw = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            using JsonDocument document = JsonDocument.Parse(raw);
            JsonElement root = document.RootElement;
            root.ValueKind.Should().Be(JsonValueKind.Object);
            root.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(s_expectedFields);
            root.GetProperty("pending").GetInt32().Should().Be(7);
            root.GetProperty("assigned").GetInt32().Should().Be(0);
            root.GetProperty("enRoute").GetInt32().Should().Be(4);
            root.GetProperty("received").GetInt32().Should().Be(19);
        }

        [Fact]
        public async Task GetJobStatusSummary_IsPublishedInOpenApiJobContract()
        {
            Mock<IJobService> jobs = new();
            await using WebApplicationFactory<Program> factory = CreateFactory(jobs);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.GetAsync(
                "/swagger/v1/swagger.json",
                TestContext.Current.CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            string swaggerJson = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            using JsonDocument doc = JsonDocument.Parse(swaggerJson);
            JsonElement paths = doc.RootElement.GetProperty("paths");
            paths.TryGetProperty(s_summaryPath, out JsonElement summaryPathElement)
                .Should().BeTrue("the job status summary endpoint must be documented in the OpenAPI contract");
            summaryPathElement.TryGetProperty("get", out _).Should().BeTrue();

            JsonElement schemas = doc.RootElement.GetProperty("components").GetProperty("schemas");
            schemas.TryGetProperty("JobStatusSummaryResponse", out JsonElement schema).Should().BeTrue();
            JsonElement properties = schema.GetProperty("properties");
            properties.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(s_expectedFields);
        }

        [Fact]
        public async Task GetJobStatusSummary_DoesNotShadowGetJobById()
        {
            Mock<IJobService> jobs = new();
            jobs.Setup(s => s.GetJobStatusSummaryAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new JobStatusSummaryDto { Pending = 1, Assigned = 2, EnRoute = 3, Received = 4 });
            jobs.Setup(s => s.GetJobByIdAsync("summary", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Job { Id = "summary", Title = "Literal summary ID", Status = JobStatus.Pending });
            jobs.Setup(s => s.GetJobByIdAsync("job-99", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Job { Id = "job-99", Title = "Standard job ID", Status = JobStatus.EnRoute });

            await using WebApplicationFactory<Program> factory = CreateFactory(jobs);
            using HttpClient client = factory.CreateAuthenticatedClient(AuthorizationPolicies.Admin);

            using HttpResponseMessage summaryResponse = await client.GetAsync(
                s_summaryPath,
                TestContext.Current.CancellationToken);
            using HttpResponseMessage literalIdResponse = await client.GetAsync(
                "/api/Job/summary",
                TestContext.Current.CancellationToken);
            using HttpResponseMessage standardIdResponse = await client.GetAsync(
                "/api/Job/job-99",
                TestContext.Current.CancellationToken);

            summaryResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            literalIdResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            standardIdResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            jobs.Verify(s => s.GetJobStatusSummaryAsync(It.IsAny<CancellationToken>()), Times.Once);
            jobs.Verify(s => s.GetJobByIdAsync("summary", It.IsAny<CancellationToken>()), Times.Once);
            jobs.Verify(s => s.GetJobByIdAsync("job-99", It.IsAny<CancellationToken>()), Times.Once);
        }

        private static WebApplicationFactory<Program> CreateFactory(Mock<IJobService> jobs)
        {
            return ApiHostFactory.Create(
                new Dictionary<string, string?> { ["ConnectionStrings:DefaultConnection"] = string.Empty },
                services => services.ReplaceScoped(jobs.Object));
        }
    }
}
