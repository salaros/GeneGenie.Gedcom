// <copyright file="Gedcom7Times.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Turns the text of a GEDCOM 5.5.1 time into a FamilySearch GEDCOM 7.0 time (grammar.abnf, Time): on a 24-hour clock
/// ("23:00 rather than 11:00 PM", gedcom-2-data-types.md), with two-digit minutes and seconds.
/// </summary>
internal static partial class Gedcom7Times
{
    private const int LastHour = 23;
    private const int HoursOnTheClock = 12;
    private const int LastMinute = 59;

    /// <summary>
    /// Converts a 5.5.1 time, such as 1:2:3 or 10:00 PM.
    /// </summary>
    /// <param name="written">The 5.5.1 time.</param>
    /// <param name="time">The 7.0 time, or null if the text isn't a time.</param>
    /// <returns>True if the text is a time.</returns>
    internal static bool TryConvert(string written, out string time)
    {
        time = null;
        var match = Time().Match(written.Trim());

        if (!match.Success)
        {
            return false;
        }

        var hour = int.Parse(match.Groups["hour"].Value, CultureInfo.InvariantCulture);
        var minute = int.Parse(match.Groups["minute"].Value, CultureInfo.InvariantCulture);
        var second = match.Groups["second"].Success ? int.Parse(match.Groups["second"].Value, CultureInfo.InvariantCulture) : 0;
        var meridiem = match.Groups["meridiem"];

        if (minute > LastMinute || second > LastMinute || (meridiem.Success ? hour is 0 or > HoursOnTheClock : hour > LastHour))
        {
            return false;
        }

        // 12 AM is midnight and 12 PM is noon.
        var writtenHour = meridiem.Success
            ? ((hour % HoursOnTheClock) + (char.ToUpperInvariant(meridiem.Value[0]) == 'P' ? HoursOnTheClock : 0)).ToString("D2", CultureInfo.InvariantCulture)
            : match.Groups["hour"].Value;

        time = $"{writtenHour}:{minute:D2}";

        if (match.Groups["second"].Success)
        {
            time += $":{second:D2}";
        }

        if (match.Groups["fraction"].Success)
        {
            time += $".{match.Groups["fraction"].Value}";
        }

        if (match.Groups["utc"].Success)
        {
            time += "Z";
        }

        return true;
    }

    [GeneratedRegex(@"^(?<hour>[0-9]{1,2}):(?<minute>[0-9]{1,2})(?::(?<second>[0-9]{1,2})(?:\.(?<fraction>[0-9]+))?)?(?:(?<utc>Z)|\s*(?<meridiem>[AP])\.?M\.?)?$", RegexOptions.IgnoreCase)]
    private static partial Regex Time();
}
