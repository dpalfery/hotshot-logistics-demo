namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of all jobs by status in one database snapshot.
    /// </summary>
    public sealed record JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
}
