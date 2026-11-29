namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Represents the count of jobs in each status at a single moment.
    /// </summary>
    public sealed record JobStatusSummaryDto
    {
        /// <summary>
        ///     Gets the number of jobs in <see cref="Core.Enums.JobStatus.Pending" /> status.
        /// </summary>
        public int Pending { get; init; }

        /// <summary>
        ///     Gets the number of jobs in <see cref="Core.Enums.JobStatus.Assigned" /> status.
        /// </summary>
        public int Assigned { get; init; }

        /// <summary>
        ///     Gets the number of jobs in <see cref="Core.Enums.JobStatus.EnRoute" /> status.
        /// </summary>
        public int EnRoute { get; init; }

        /// <summary>
        ///     Gets the number of jobs in <see cref="Core.Enums.JobStatus.Received" /> status.
        /// </summary>
        public int Received { get; init; }
    }
}
