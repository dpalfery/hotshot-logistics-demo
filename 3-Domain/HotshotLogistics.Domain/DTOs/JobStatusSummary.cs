namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of all stored jobs by status at one point in time.
    /// </summary>
    public sealed record JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
}
