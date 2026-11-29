namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Provides aggregate counts for each persisted job status.
    /// </summary>
    /// <param name="Pending">The number of pending jobs.</param>
    /// <param name="Assigned">The number of assigned jobs.</param>
    /// <param name="EnRoute">The number of jobs en route.</param>
    /// <param name="Received">The number of received jobs.</param>
    public sealed record JobStatusCountsDto(long Pending, long Assigned, long EnRoute, long Received);
}
