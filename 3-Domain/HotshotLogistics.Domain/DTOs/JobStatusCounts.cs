namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     The number of jobs in each status, read in one statement so the counts describe the same moment and add
    ///     up to <see cref="Total" />. Served by <c>GET api/Job/status-counts</c> and pushed to the dashboard as
    ///     <c>JobStatusCountsUpdated</c>.
    /// </summary>
    public sealed record JobStatusCounts
    {
        /// <summary>
        ///     Gets the number of pending jobs.
        /// </summary>
        public int Pending { get; init; }

        /// <summary>
        ///     Gets the number of assigned jobs.
        /// </summary>
        public int Assigned { get; init; }

        /// <summary>
        ///     Gets the number of jobs en route.
        /// </summary>
        public int EnRoute { get; init; }

        /// <summary>
        ///     Gets the number of received jobs.
        /// </summary>
        public int Received { get; init; }

        /// <summary>
        ///     Gets the number of jobs counted.
        /// </summary>
        public int Total { get; init; }
    }
}
