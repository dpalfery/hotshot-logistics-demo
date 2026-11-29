namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>A snapshot of the number of stored jobs in each status.</summary>
    public sealed record JobStatusCounts(int Pending, int Assigned, int EnRoute, int Received);
}
