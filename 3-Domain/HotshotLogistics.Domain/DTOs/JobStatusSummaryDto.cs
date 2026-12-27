namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Fixed-size snapshot of stored jobs in each supported status.
    /// </summary>
    public sealed record JobStatusSummaryDto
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
    }
}
