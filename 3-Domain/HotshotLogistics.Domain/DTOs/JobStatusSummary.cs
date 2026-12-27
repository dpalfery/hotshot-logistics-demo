namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of jobs in each status at one point in time.
    /// </summary>
    /// <param name="Pending">The number of pending jobs.</param>
    /// <param name="Assigned">The number of assigned jobs.</param>
    /// <param name="EnRoute">The number of jobs en route.</param>
    /// <param name="Received">The number of received jobs.</param>
    public sealed record JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
}
