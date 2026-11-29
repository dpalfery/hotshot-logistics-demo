// <copyright file="JobStatusSummaryResponse.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace HotshotLogistics.Api.Models
{
    /// <summary>
    ///     Point-in-time job counts grouped by the four platform job statuses.
    /// </summary>
    public sealed record JobStatusSummaryResponse
    {
        /// <summary>
        ///     Gets the number of jobs in Pending status.
        /// </summary>
        public int Pending { get; init; }

        /// <summary>
        ///     Gets the number of jobs in Assigned status.
        /// </summary>
        public int Assigned { get; init; }

        /// <summary>
        ///     Gets the number of jobs in EnRoute status.
        /// </summary>
        public int EnRoute { get; init; }

        /// <summary>
        ///     Gets the number of jobs in Received status.
        /// </summary>
        public int Received { get; init; }
    }
}
