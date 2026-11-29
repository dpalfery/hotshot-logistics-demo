using HotshotLogistics.Application.Hubs;
using HotshotLogistics.Contracts.Hubs;
using HotshotLogistics.Contracts.Repositories;
using HotshotLogistics.Contracts.Services;
using HotshotLogistics.Domain.DTOs;
using Microsoft.Extensions.Logging;

namespace HotshotLogistics.Application.Services
{
    /// <summary>
    ///     Reads ordered job status count snapshots and publishes them to the admin dashboard audience.
    /// </summary>
    public sealed class JobStatusCountsService : IJobStatusCountsService
    {
        private readonly IJobRepository _jobRepository;
        private readonly ILogger<JobStatusCountsService> _logger;
        private readonly JobStatusCountsReadOrder _readOrder;
        private readonly ISignalRClientWrapper _signalRClient;

        /// <summary>
        ///     Initializes a new instance of the <see cref="JobStatusCountsService" /> class.
        /// </summary>
        /// <param name="jobRepository">The job repository.</param>
        /// <param name="signalRClient">The SignalR client wrapper.</param>
        /// <param name="readOrder">The process-local ordering gate and revision counter.</param>
        /// <param name="logger">The logger.</param>
        public JobStatusCountsService(
            IJobRepository jobRepository,
            ISignalRClientWrapper signalRClient,
            JobStatusCountsReadOrder readOrder,
            ILogger<JobStatusCountsService> logger)
        {
            ArgumentNullException.ThrowIfNull(jobRepository);
            ArgumentNullException.ThrowIfNull(signalRClient);
            ArgumentNullException.ThrowIfNull(readOrder);
            ArgumentNullException.ThrowIfNull(logger);

            _jobRepository = jobRepository;
            _signalRClient = signalRClient;
            _readOrder = readOrder;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<JobStatusCountsSnapshotDto> ReadAsync(CancellationToken cancellationToken = default)
        {
            using (await _readOrder.EnterAsync(cancellationToken))
            {
                JobStatusCountsDto counts = await _jobRepository.GetStatusCountsAsync(cancellationToken);
                long revision = _readOrder.NextRevision();
                return new JobStatusCountsSnapshotDto(counts, revision);
            }
        }

        /// <inheritdoc />
        public async Task PublishAsync(CancellationToken cancellationToken = default)
        {
            JobStatusCountsSnapshotDto snapshot = await ReadAsync(cancellationToken);
            await _signalRClient.SendToGroupAsync(
                RealtimeGroups.Admins,
                nameof(IRealtimeHubClient.JobStatusCountsUpdated),
                snapshot);
            _logger.LogDebug("Published job status counts snapshot at revision {Revision}", snapshot.Revision);
        }
    }
}
