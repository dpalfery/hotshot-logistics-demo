namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     The counts of jobs in each status at a single point in time.
    /// </summary>
    public sealed record JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
}
