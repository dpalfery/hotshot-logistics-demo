namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of all jobs by status at a single point in time.
    /// </summary>
    public sealed record JobStatusSummaryDto(int Pending, int Assigned, int EnRoute, int Received);
}
