// <copyright file="Gedcom7Coordinates.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Turns a place's LATI and LONG into FamilySearch GEDCOM 7.0 coordinates (grammar.abnf, Latitude and Longitude): a
/// direction and then degrees, such as N18.15.
/// </summary>
internal static partial class Gedcom7Coordinates
{
    private const int MostLatitude = 90;
    private const int MostLongitude = 180;

    /// <summary>
    /// Converts a latitude.
    /// </summary>
    /// <param name="text">The latitude as read, such as N18.15, 18.15N or -18.15, or null if there is none.</param>
    /// <param name="latitude">The 7.0 latitude, or null if the text isn't one.</param>
    /// <returns>True if the text is a latitude.</returns>
    internal static bool TryConvertLatitude(string text, out string latitude)
    {
        return TryConvert(text, "N", "S", MostLatitude, out latitude);
    }

    /// <summary>
    /// Converts a longitude.
    /// </summary>
    /// <param name="text">The longitude as read, such as E168.15, 168.15E or -168.15, or null if there is none.</param>
    /// <param name="longitude">The 7.0 longitude, or null if the text isn't one.</param>
    /// <returns>True if the text is a longitude.</returns>
    internal static bool TryConvertLongitude(string text, out string longitude)
    {
        return TryConvert(text, "E", "W", MostLongitude, out longitude);
    }

    // Degrees with a sign are positive to the north and east, as maps give them.
    private static bool TryConvert(string text, string positive, string negative, int mostDegrees, out string coordinate)
    {
        coordinate = null;
        var match = Coordinate().Match(text?.Trim() ?? string.Empty);

        if (!match.Success)
        {
            return false;
        }

        var direction = (match.Groups["direction"].Value.ToUpperInvariant(), match.Groups["sign"].Value) switch
        {
            ("", "-") => negative,
            ("", _) => positive,
            var (given, _) => given,
        };
        var degrees = match.Groups["degrees"].Value;

        if ((direction != positive && direction != negative)
            || !decimal.TryParse(degrees, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var size) || size > mostDegrees)
        {
            return false;
        }

        // 7.0 allows a longitude three digits before the point, such as 005, but a latitude only two.
        const int LatitudeDigits = 2;
        var isTooLong = mostDegrees == MostLatitude && degrees.TakeWhile(char.IsAsciiDigit).Count() > LatitudeDigits;

        coordinate = direction + (isTooLong ? degrees[1..] : degrees);
        return true;
    }

    [GeneratedRegex("^(?:(?<direction>[NSEW]) ?|(?<sign>[+-]))?(?<degrees>[0-9]{1,3}(?:\\.[0-9]+)?)(?(direction)|(?(sign)| ?(?<direction>[NSEW])?))$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Coordinate();
}
