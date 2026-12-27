namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     The number of stored jobs in each supported status at one moment.
    /// </summary>
    /// <param name="Pending">The pending job count.</param>
    /// <param name="Assigned">The assigned job count.</param>
    /// <param name="EnRoute">The en-route job count.</param>
    /// <param name="Received">The received job count.</param>
    public sealed record JobStatusSummaryDto(int Pending, int Assigned, int EnRoute, int Received);
}
