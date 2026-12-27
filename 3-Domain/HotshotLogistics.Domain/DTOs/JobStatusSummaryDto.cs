namespace HotshotLogistics.Domain.DTOs;

/// <summary>
///     Counts of stored jobs in each status at one point in time.
/// </summary>
public sealed record JobStatusSummaryDto(long Pending, long Assigned, long EnRoute, long Received);
