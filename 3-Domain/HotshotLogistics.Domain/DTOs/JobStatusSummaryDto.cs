namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts all jobs by the four supported job statuses at one database read.
    /// </summary>
    public sealed class JobStatusSummaryDto
    {
        public int Pending { get; init; }

        public int Assigned { get; init; }

        public int EnRoute { get; init; }

        public int Received { get; init; }
    }
}
