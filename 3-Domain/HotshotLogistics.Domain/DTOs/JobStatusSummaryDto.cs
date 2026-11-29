namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     The number of jobs in each status, all counted in one statement so they describe a single moment
    ///     and add up to <see cref="Total" />.
    /// </summary>
    public class JobStatusSummaryDto
    {
        /// <summary>
        ///     Gets or sets the number of jobs that are <c>Pending</c>.
        /// </summary>
        public int Pending { get; set; }

        /// <summary>
        ///     Gets or sets the number of jobs that are <c>Assigned</c>.
        /// </summary>
        public int Assigned { get; set; }

        /// <summary>
        ///     Gets or sets the number of jobs that are <c>EnRoute</c>.
        /// </summary>
        public int EnRoute { get; set; }

        /// <summary>
        ///     Gets or sets the number of jobs that are <c>Received</c>.
        /// </summary>
        public int Received { get; set; }

        /// <summary>
        ///     Gets the total number of jobs, the sum of the four counts.
        /// </summary>
        public int Total => Pending + Assigned + EnRoute + Received;
    }
}
