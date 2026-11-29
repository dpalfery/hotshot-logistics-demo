namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Provides an ordered snapshot of aggregate job status counts.
    /// </summary>
    /// <param name="Counts">The aggregate counts for each persisted job status.</param>
    /// <param name="Revision">A positive, monotonically increasing per-host revision number.</param>
    public sealed record JobStatusCountsSnapshotDto(JobStatusCountsDto Counts, long Revision);
}
