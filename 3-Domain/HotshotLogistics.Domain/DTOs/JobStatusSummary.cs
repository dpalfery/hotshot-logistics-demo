namespace HotshotLogistics.Domain.DTOs;

/// <summary>
///     Counts jobs in each of the four supported statuses from one repository snapshot.
/// </summary>
public sealed record JobStatusSummary
{
    /// <summary>
    ///     Gets the number of pending jobs.
    /// </summary>
    public int Pending { get; init; }

    /// <summary>
    ///     Gets the number of assigned jobs.
    /// </summary>
    public int Assigned { get; init; }

    /// <summary>
    ///     Gets the number of en-route jobs.
    /// </summary>
    public int EnRoute { get; init; }

    /// <summary>
    ///     Gets the number of received jobs.
    /// </summary>
    public int Received { get; init; }
}
