namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of stored jobs in each status at the same point in time.
    /// </summary>
    /// <param name="Pending">The number of pending jobs.</param>
    /// <param name="Assigned">The number of assigned jobs.</param>
    /// <param name="EnRoute">The number of en route jobs.</param>
    /// <param name="Received">The number of received jobs.</param>
    public sealed record JobStatusSummary(int Pending, int Assigned, int EnRoute, int Received);
}
