using HotshotLogistics.Domain.DTOs;

namespace HotshotLogistics.Application.Services
{
    /// <summary>
    ///     Coordinates summary reads and serializes broadcasts so an older snapshot cannot be sent last.
    /// </summary>
    public sealed class JobStatusSummaryBroadcastCoordinator : IDisposable
    {
        private readonly SemaphoreSlim _broadcastGate = new(1, 1);
        private long _latestRequest;

        /// <summary>
        ///     Reads a current summary and coordinates its broadcast with newer requests.
        /// </summary>
        /// <param name="readSummary">Reads the current stored summary.</param>
        /// <param name="broadcastSummary">Broadcasts the summary that was read.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task representing the serialized read and broadcast.</returns>
        public async Task ExecuteAsync(
            Func<CancellationToken, Task<JobStatusSummaryDto>> readSummary,
            Func<JobStatusSummaryDto, Task> broadcastSummary,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(readSummary);
            ArgumentNullException.ThrowIfNull(broadcastSummary);

            long request = Interlocked.Increment(ref _latestRequest);
            JobStatusSummaryDto summary = await readSummary(cancellationToken);

            await _broadcastGate.WaitAsync(CancellationToken.None);
            try
            {
                if (request < Volatile.Read(ref _latestRequest))
                {
                    return;
                }

                await broadcastSummary(summary);
            }
            finally
            {
                _broadcastGate.Release();
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _broadcastGate.Dispose();
        }
    }
}
