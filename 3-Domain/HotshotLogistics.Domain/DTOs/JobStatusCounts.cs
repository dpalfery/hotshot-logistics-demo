namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     The number of stored jobs in each status at one point in time.
    /// </summary>
    public sealed record JobStatusCounts(long Pending, long Assigned, long EnRoute, long Received);
}
