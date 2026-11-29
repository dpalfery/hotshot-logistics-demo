using FluentAssertions;
using HotshotLogistics.Application.Hubs;
using HotshotLogistics.Application.Services;
using HotshotLogistics.Contracts.Hubs;
using HotshotLogistics.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace HotshotLogistics.Tests.Jobs
{
    /// <summary>
    ///     Every path through <see cref="JobService" /> that changes a job's status tells the dashboard once.
    /// </summary>
    public class JobServiceStatusBroadcastTests
    {
        private readonly Mock<IDriverRepository> _driverRepository = new();
        private readonly Mock<IJobRepository> _jobRepository = new();
        private readonly Mock<IJobStatusCountsService> _jobStatusCountsService = new();
        private readonly Mock<ILogger<JobService>> _logger = new();
        private readonly Mock<IRealtimeService> _realtimeService = new();
        private readonly JobService _service;

        public JobServiceStatusBroadcastTests()
        {
            Mock<ICustomerRepository> customerRepository = new();
            customerRepository.Setup(r => r.GetByIdAsync("CUST001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Customer { Id = "CUST001", IsActive = true });
            Mock<IMappingService> mappingService = new();
            mappingService
                .Setup(m => m.ReverseGeocodeAsync(It.IsAny<decimal>(), It.IsAny<decimal>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ReverseGeocodingResult { IsValid = true });

            _service = new JobService(_jobRepository.Object, customerRepository.Object, _driverRepository.Object,
                Mock.Of<INotificationService>(), mappingService.Object, _realtimeService.Object,
                _jobStatusCountsService.Object, _logger.Object);
        }

        [Fact]
        public async Task CreateJobAsync_BroadcastsThePendingJobOnce()
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.CreateJobAsync(job, It.IsAny<CancellationToken>())).ReturnsAsync(job);

            await _service.CreateJobAsync(job);

            VerifyBroadcastOnce(job.Id, JobStatus.Pending);
        }

        [Fact]
        public async Task UpdateJobAsync_WhenTheStatusChanges_BroadcastsTheNewStatusOnce()
        {
            Job stored = NewJob(JobStatus.Pending);
            Job changes = NewJob(JobStatus.EnRoute, stored.Id);
            _jobRepository.Setup(r => r.GetJobByIdAsync(stored.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(stored);
            _jobRepository.Setup(r => r.UpdateJobAsync(stored.Id, changes, It.IsAny<CancellationToken>()))
                .ReturnsAsync(changes);

            await _service.UpdateJobAsync(stored.Id, changes);

            VerifyBroadcastOnce(stored.Id, JobStatus.EnRoute);
        }

        [Fact]
        public async Task UpdateJobAsync_WhenTheStatusIsUnchanged_BroadcastsNothing()
        {
            Job stored = NewJob(JobStatus.Assigned);
            Job changes = NewJob(JobStatus.Assigned, stored.Id);
            _jobRepository.Setup(r => r.GetJobByIdAsync(stored.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(stored);
            _jobRepository.Setup(r => r.UpdateJobAsync(stored.Id, changes, It.IsAny<CancellationToken>()))
                .ReturnsAsync(changes);

            await _service.UpdateJobAsync(stored.Id, changes);

            _realtimeService.Verify(r => r.BroadcastJobStatusUpdate(It.IsAny<string>(), It.IsAny<JobStatus>()),
                Times.Never);
        }

        [Fact]
        public async Task AssignDriverAsync_BroadcastsAssignedOnce()
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            _jobRepository.Setup(r => r.UpdateJobAsync(job.Id, job, It.IsAny<CancellationToken>()))
                .ReturnsAsync(job);
            _jobRepository.Setup(r => r.GetByDriverIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Job>());
            _driverRepository.Setup(r => r.GetDriverByIdAsync(7, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Driver { Id = 7, IsActive = true });

            await _service.AssignDriverAsync(job.Id, 7);

            VerifyBroadcastOnce(job.Id, JobStatus.Assigned);
        }

        [Theory]
        [InlineData(JobStatus.Assigned)]
        [InlineData(JobStatus.EnRoute)]
        [InlineData(JobStatus.Received)]
        public async Task UpdateJobStatusAsync_BroadcastsTheNewStatusOnce(JobStatus status)
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            _jobRepository.Setup(r => r.UpdateJobAsync(job.Id, job, It.IsAny<CancellationToken>()))
                .ReturnsAsync(job);

            await _service.UpdateJobStatusAsync(job.Id, status);

            VerifyBroadcastOnce(job.Id, status);
        }

        [Fact]
        public async Task UpdateJobStatusAsync_WhenTheJobCannotBeSaved_BroadcastsNothing()
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            _jobRepository.Setup(r => r.UpdateJobAsync(job.Id, job, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Job?)null);

            Func<Task> act = () => _service.UpdateJobStatusAsync(job.Id, JobStatus.EnRoute);

            await act.Should().ThrowAsync<InvalidOperationException>();
            _realtimeService.Verify(r => r.BroadcastJobStatusUpdate(It.IsAny<string>(), It.IsAny<JobStatus>()),
                Times.Never);
        }

        [Fact]
        public async Task UpdateJobStatusAsync_WhenTheBroadcastFails_StillReturnsTheSavedJobAndLogsAWarning()
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            _jobRepository.Setup(r => r.UpdateJobAsync(job.Id, job, It.IsAny<CancellationToken>()))
                .ReturnsAsync(job);
            _realtimeService.Setup(r => r.BroadcastJobStatusUpdate(job.Id, JobStatus.EnRoute))
                .ThrowsAsync(new InvalidOperationException("hub unavailable"));

            Job result = await _service.UpdateJobStatusAsync(job.Id, JobStatus.EnRoute);

            result.Should().BeSameAs(job);
            _logger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) => v!.ToString()!.Contains(job.Id)),
                    It.IsAny<InvalidOperationException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task CountsPublications_IndependentOfLegacyFailure()
        {
            Job job = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(job.Id, It.IsAny<CancellationToken>())).ReturnsAsync(job);
            _jobRepository.Setup(r => r.UpdateJobAsync(job.Id, job, It.IsAny<CancellationToken>()))
                .ReturnsAsync(job);
            _realtimeService.Setup(r => r.BroadcastJobStatusUpdate(job.Id, JobStatus.EnRoute))
                .ThrowsAsync(new InvalidOperationException("legacy hub failed"));

            Job result = await _service.UpdateJobStatusAsync(job.Id, JobStatus.EnRoute);

            result.Should().BeSameAs(job);
            _jobStatusCountsService.Verify(s => s.PublishAsync(It.IsAny<CancellationToken>()), Times.Once);

            _realtimeService.Reset();
            _jobStatusCountsService.Reset();
            Job secondJob = NewJob(JobStatus.Pending);
            _jobRepository.Setup(r => r.GetJobByIdAsync(secondJob.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondJob);
            _jobRepository.Setup(r => r.UpdateJobAsync(secondJob.Id, secondJob, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondJob);
            _jobStatusCountsService.Setup(s => s.PublishAsync(It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("counts hub failed"));

            Job secondResult = await _service.UpdateJobStatusAsync(secondJob.Id, JobStatus.EnRoute);

            secondResult.Should().BeSameAs(secondJob);
            _realtimeService.Verify(r => r.BroadcastJobStatusUpdate(secondJob.Id, JobStatus.EnRoute), Times.Once);
            _logger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, _) =>
                        v!.ToString()!.Contains(secondJob.Id) &&
                        !v.ToString()!.Contains(secondJob.CustomerId)),
                    It.IsAny<InvalidOperationException>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Fact]
        public async Task SnapshotRevisions_TrackReadOrder()
        {
            TaskCompletionSource firstEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource releaseFirst = new(TaskCreationOptions.RunContinuationsAsynchronously);
            int callCount = 0;
            Mock<IJobRepository> repo = new();
            repo.Setup(r => r.GetStatusCountsAsync(It.IsAny<CancellationToken>()))
                .Returns(async () =>
                {
                    int current = Interlocked.Increment(ref callCount);
                    if (current == 1)
                    {
                        firstEntered.SetResult();
                        await releaseFirst.Task;
                        return new JobStatusCountsDto(1, 0, 0, 0);
                    }

                    return new JobStatusCountsDto(0, 1, 0, 0);
                });

            TaskCompletionSource firstSendStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource releaseFirstSend = new(TaskCreationOptions.RunContinuationsAsynchronously);
            int sendCount = 0;
            List<JobStatusCountsSnapshotDto> sentSnapshots = [];
            Mock<ISignalRClientWrapper> wrapper = new();
            wrapper.Setup(w => w.SendToGroupAsync(
                    RealtimeGroups.Admins,
                    nameof(IRealtimeHubClient.JobStatusCountsUpdated),
                    It.IsAny<object[]>()))
                .Returns(async (string _, string _, object[] args) =>
                {
                    int currentSend = Interlocked.Increment(ref sendCount);
                    lock (sentSnapshots)
                    {
                        sentSnapshots.Add((JobStatusCountsSnapshotDto)args[0]);
                    }

                    if (currentSend == 1)
                    {
                        firstSendStarted.SetResult();
                        await releaseFirstSend.Task;
                    }
                });

            using JobStatusCountsReadOrder readOrder = new();
            JobStatusCountsService service = new(
                repo.Object,
                wrapper.Object,
                readOrder,
                NullLogger<JobStatusCountsService>.Instance);

            Task firstPublish = service.PublishAsync(CancellationToken.None);
            await firstEntered.Task;

            Task secondPublish = service.PublishAsync(CancellationToken.None);
            secondPublish.IsCompleted.Should().BeFalse("second read must wait on the ordering gate");

            releaseFirst.SetResult();
            await firstSendStarted.Task;

            // Gate is released before sending, so secondPublish completes even while first send is blocked
            await secondPublish;
            firstPublish.IsCompleted.Should().BeFalse();

            releaseFirstSend.SetResult();
            await firstPublish;

            sentSnapshots.Should().HaveCount(2);
            sentSnapshots[0].Revision.Should().Be(1);
            sentSnapshots[0].Counts.Should().Be(new JobStatusCountsDto(1, 0, 0, 0));
            sentSnapshots[1].Revision.Should().Be(2);
            sentSnapshots[1].Counts.Should().Be(new JobStatusCountsDto(0, 1, 0, 0));
        }

        private void VerifyBroadcastOnce(string jobId, JobStatus status)
        {
            _realtimeService.Verify(r => r.BroadcastJobStatusUpdate(jobId, status), Times.Once);
            _realtimeService.Verify(r => r.BroadcastJobStatusUpdate(It.IsAny<string>(), It.IsAny<JobStatus>()),
                Times.Once);
        }

        private static Job NewJob(JobStatus status, string? id = null)
        {
            return new Job
            {
                Id = id ?? $"test-job-{Guid.NewGuid():N}",
                CustomerId = "CUST001",
                Title = "Status broadcast job",
                Status = status,
                PickupLocation = new Location
                {
                    Address = "123 Pickup St",
                    City = "New York",
                    State = "NY",
                    PostalCode = "10001",
                    Latitude = 40.7128m,
                    Longitude = -74.0060m
                },
                DeliveryLocation = new Location
                {
                    Address = "456 Delivery Ave",
                    City = "New York",
                    State = "NY",
                    PostalCode = "10002",
                    Latitude = 40.7589m,
                    Longitude = -73.9851m
                },
                Cargo = new CargoDetails { Description = "Test cargo", Weight = 100, Value = 1000, Quantity = 1 },
                Pricing = new PricingDetails
                {
                    BaseRate = 100,
                    MileageRate = 2.5m,
                    FuelSurcharge = 10,
                    TollCharges = 5,
                    AdditionalCharges = 0,
                    TotalAmount = 115,
                    Discount = 0,
                    Tax = 0,
                    TaxRate = 0
                },
                ScheduledPickupTime = DateTime.UtcNow.AddHours(2),
                EstimatedDeliveryTime = DateTime.UtcNow.AddHours(8)
            };
        }
    }
}
