using System.ComponentModel.DataAnnotations;
using System.Globalization;
using HotshotLogistics.Domain.DTOs;

namespace HotshotLogistics.Api.Models
{
    /// <summary>Four job counts, each encoded as ten zero-padded decimal digits.</summary>
    public sealed record JobStatusCountsResponse
    {
        private const string s_countPattern = "^[0-9]{10}$";

        [Required]
        [RegularExpression(s_countPattern)]
        public required string Pending { get; init; }

        [Required]
        [RegularExpression(s_countPattern)]
        public required string Assigned { get; init; }

        [Required]
        [RegularExpression(s_countPattern)]
        public required string EnRoute { get; init; }

        [Required]
        [RegularExpression(s_countPattern)]
        public required string Received { get; init; }

        internal static JobStatusCountsResponse FromCounts(JobStatusCounts counts) => new()
        {
            Pending = Format(counts.Pending),
            Assigned = Format(counts.Assigned),
            EnRoute = Format(counts.EnRoute),
            Received = Format(counts.Received)
        };

        private static string Format(int count) => count.ToString("D10", CultureInfo.InvariantCulture);
    }
}
