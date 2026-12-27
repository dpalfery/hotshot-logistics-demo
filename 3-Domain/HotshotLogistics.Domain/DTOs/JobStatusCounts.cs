namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of stored jobs by status from a single consistent read.
    /// </summary>
    public sealed record JobStatusCounts(long Pending, long Assigned, long EnRoute, long Received);
}
