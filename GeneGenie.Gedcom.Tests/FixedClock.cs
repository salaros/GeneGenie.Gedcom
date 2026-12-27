// <copyright file="FixedClock.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// A clock that stands still, in a time zone where the local date isn't the UTC date.
/// </summary>
internal sealed class FixedClock : TimeProvider
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 3, 23, 5, 9, TimeSpan.Zero);

    /// <inheritdoc/>
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("UTC+2", TimeSpan.FromHours(2), "UTC+2", "UTC+2");

    /// <inheritdoc/>
    public override DateTimeOffset GetUtcNow()
    {
        return UtcNow;
    }
}
