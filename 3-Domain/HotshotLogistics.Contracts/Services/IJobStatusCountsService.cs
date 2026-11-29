using HotshotLogistics.Domain.DTOs;

namespace HotshotLogistics.Contracts.Services
{
    /// <summary>
    ///     Reads and publishes ordered aggregate job status count snapshots.
    /// </summary>
    public interface IJobStatusCountsService
    {
        /// <summary>
        ///     Reads the current aggregate job status counts with a monotonically increasing revision.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The ordered status counts snapshot.</returns>
        Task<JobStatusCountsSnapshotDto> ReadAsync(CancellationToken cancellationToken = default);

        /// <summary>
        ///     Reads the current aggregate job status counts and publishes the snapshot to authorized dashboard clients.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task representing the asynchronous publish operation.</returns>
        Task PublishAsync(CancellationToken cancellationToken = default);
    }
}
