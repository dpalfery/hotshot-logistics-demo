namespace HotshotLogistics.Domain.DTOs;

/// <summary>Counts of jobs in each status from one database snapshot.</summary>
public sealed record JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
