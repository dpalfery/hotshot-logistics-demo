namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts all stored jobs by their current status.
    /// </summary>
    public sealed record JobStatusSummaryDto
    {
        public int Pending { get; init; }

        public int Assigned { get; init; }

        public int EnRoute { get; init; }

        public int Received { get; init; }

        public DateTime GeneratedAtUtc { get; init; }
    }
}
