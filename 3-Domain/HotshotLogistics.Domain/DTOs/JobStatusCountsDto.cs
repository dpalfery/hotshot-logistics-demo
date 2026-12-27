// <copyright file="JobStatusCountsDto.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace HotshotLogistics.Domain.DTOs
{
    /// <summary>
    ///     Counts of all jobs by status from a single database snapshot.
    /// </summary>
    /// <param name="Pending">The number of pending jobs.</param>
    /// <param name="Assigned">The number of assigned jobs.</param>
    /// <param name="EnRoute">The number of jobs en route.</param>
    /// <param name="Received">The number of received jobs.</param>
    public sealed record JobStatusCountsDto(long Pending, long Assigned, long EnRoute, long Received);
}
