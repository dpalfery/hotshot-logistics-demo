namespace HotshotLogistics.Domain.DTOs;

/// <summary>Counts of jobs in each status from one consistent read.</summary>
public readonly record struct JobStatusSummary(long Pending, long Assigned, long EnRoute, long Received);
