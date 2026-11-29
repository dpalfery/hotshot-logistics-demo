namespace HotshotLogistics.Application.Services
{
    /// <summary>
    ///     Coordinates process-local ordering for job status count reads and revision allocation.
    /// </summary>
    public sealed class JobStatusCountsReadOrder : IDisposable
    {
        private readonly SemaphoreSlim _gate = new(1, 1);
        private long _revision;

        /// <summary>
        ///     Acquires the ordering gate so a repository read and revision allocation execute together.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="IDisposable" /> that releases the gate when disposed.</returns>
        public async Task<IDisposable> EnterAsync(CancellationToken cancellationToken = default)
        {
            await _gate.WaitAsync(cancellationToken);
            return new GateReleaser(_gate);
        }

        /// <summary>
        ///     Allocates the next positive, monotonically increasing revision number.
        /// </summary>
        /// <returns>The next revision number.</returns>
        public long NextRevision()
        {
            return Interlocked.Increment(ref _revision);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _gate.Dispose();
        }

        private sealed class GateReleaser(SemaphoreSlim gate) : IDisposable
        {
            private int _released;

            public void Dispose()
            {
                if (Interlocked.Exchange(ref _released, 1) == 0)
                {
                    gate.Release();
                }
            }
        }
    }
}
