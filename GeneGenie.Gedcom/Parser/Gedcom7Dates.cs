// <copyright file="Gedcom7Dates.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Turns the text of a GEDCOM 5.5.1 date into a FamilySearch GEDCOM 7.0 date (grammar.abnf, DateValue): upper case,
/// with the 7.0 keyword for each way of writing a period that the date parser reads (<see cref="StaticDateData.PeriodMappings"/>),
/// and the calendar after the keyword.
/// </summary>
internal static partial class Gedcom7Dates
{
    private static readonly string[] StandardCalendars = ["GREGORIAN", "JULIAN", "FRENCH_R", "HEBREW"];

    private static readonly string[] GregorianMonths = ["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"];

    private static readonly string[] FrenchMonths = ["VEND", "BRUM", "FRIM", "NIVO", "PLUV", "VENT", "GERM", "FLOR", "PRAI", "MESS", "THER", "FRUC", "COMP"];

    private static readonly string[] HebrewMonths = ["TSH", "CSH", "KSL", "TVT", "SHV", "ADR", "ADS", "NSN", "IYR", "SVN", "TMZ", "AAV", "ELL"];

    // Month names that aren't 7.0 months but that 5.5.1 files use for the Gregorian and Julian months, such as
    // SEPTEMBER and SEPT, with the 7.0 month they stand for.
    private static readonly Dictionary<string, string> GregorianMonthNames = CultureInfo.InvariantCulture.DateTimeFormat.MonthNames
        .Take(GregorianMonths.Length)
        .Select((name, index) => (Name: name.ToUpperInvariant(), Month: GregorianMonths[index]))
        .Append((Name: "SEPT", Month: "SEP"))
        .ToDictionary(month => month.Name, month => month.Month);

    /// <summary>
    /// Converts a 5.5.1 date, with its calendars already named the 7.0 way (JULIAN rather than @#DJULIAN@).
    /// </summary>
    /// <param name="text">The 5.5.1 date, without an INT phrase.</param>
    /// <param name="date">The 7.0 date, or null if the text isn't a date 7.0 can express.</param>
    /// <param name="isReworded">True if more than the letter case changed, such as CIRCA written as EST.</param>
    /// <returns>True if the text is a date 7.0 can express, which may be empty.</returns>
    internal static bool TryConvert(string text, out string date, out bool isReworded)
    {
        var words = text.ToUpperInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        isReworded = false;
        date = null;

        // The library writes the calendar of a whole date in front of it, as in @#DJULIAN@ BEF 1700, where 7.0 names
        // it after the keyword, for each date.
        string wholeCalendar = null;

        if (words.Count > 1 && IsCalendar(words[0]) && KeywordAtStart(words.Skip(1).ToList()) != null)
        {
            wholeCalendar = words[0];
            words.RemoveAt(0);
        }

        var keyword = KeywordAtStart(words);
        string gedcom7Keyword = null;

        if (keyword != null)
        {
            gedcom7Keyword = Gedcom7Keyword(keyword);
            isReworded = keyword.Text != gedcom7Keyword;
            words.RemoveRange(0, keyword.Text.Split(' ').Length);
        }
        else if (words.Count > 0 && words[^1].EndsWith('?'))
        {
            // A question mark after a date, as in 1910?, reads as an estimate.
            gedcom7Keyword = "EST";
            isReworded = true;
            words[^1] = words[^1].TrimEnd('?');
            words.RemoveAll(word => word.Length == 0);
        }

        var dates = gedcom7Keyword switch
        {
            "BET" => Split(words, "AND"),
            "FROM" => words.Contains("TO") ? Split(words, "TO") : [words],
            _ => [words],
        };

        if (dates == null || (dates.Count == 1 && dates[0].Count == 0 && gedcom7Keyword != null))
        {
            return false;
        }

        var converted = new List<string>();

        foreach (var dateWords in dates)
        {
            if (dateWords.Count == 0 && gedcom7Keyword == null)
            {
                break;
            }

            var single = ConvertDate(dateWords, wholeCalendar, ref isReworded);

            if (single == null)
            {
                return false;
            }

            converted.Add(single);
        }

        date = gedcom7Keyword switch
        {
            null => string.Join(' ', converted),
            "BET" => $"BET {converted[0]} AND {converted[1]}",
            "FROM" when converted.Count > 1 => $"FROM {converted[0]} TO {converted[1]}",
            _ => $"{gedcom7Keyword} {converted[0]}",
        };

        return true;
    }

    /// <summary>
    /// Whether a 7.0 date is an exact date: a day, month and year in the Gregorian calendar (grammar.abnf, DateExact),
    /// as a change date must be. A date that names the Gregorian calendar is one, once written without the name.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    /// <returns>True if the date is exact.</returns>
    internal static bool IsExact(string date)
    {
        var words = WithoutGregorianCalendar(date).Split(' ');
        const int DayMonthYear = 3;

        return words.Length == DayMonthYear && IsInteger(words[0]) && GregorianMonths.Contains(words[1]) && IsInteger(words[2]);
    }

    /// <summary>
    /// Takes GREGORIAN, the default calendar, off the front of a 7.0 date, as an exact date (grammar.abnf, DateExact)
    /// names no calendar.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    /// <returns>The date without GREGORIAN in front.</returns>
    internal static string WithoutGregorianCalendar(string date)
    {
        const string Gregorian = "GREGORIAN ";

        return date.StartsWith(Gregorian, StringComparison.Ordinal) ? date[Gregorian.Length..] : date;
    }

    private static GedcomDatePeriodParserMapping KeywordAtStart(List<string> words)
    {
        var text = string.Join(' ', words) + " ";

        return StaticDateData.PeriodMappings.Find(mapping =>
            mapping.TextPosition == GedcomDatePeriodPosition.Prefix && text.StartsWith(mapping.Text + " ", StringComparison.Ordinal));
    }

    // The 7.0 keyword for the way the date parser reads a 5.5.1 keyword, or null for INT, which 7.0 doesn't have.
    private static string Gedcom7Keyword(GedcomDatePeriodParserMapping keyword)
    {
        return keyword.MapsTo switch
        {
            GedcomDatePeriod.About => "ABT",
            GedcomDatePeriod.After => "AFT",
            GedcomDatePeriod.Before => "BEF",
            GedcomDatePeriod.Between => "BET",
            GedcomDatePeriod.Calculated => "CAL",
            GedcomDatePeriod.Estimate => "EST",
            GedcomDatePeriod.Range when keyword.Text.StartsWith("TO", StringComparison.Ordinal) => "TO",
            GedcomDatePeriod.Range => "FROM",
            _ => null,
        };
    }

    // The two dates either side of AND or TO, or null if the word isn't there once with a date on each side.
    private static List<List<string>> Split(List<string> words, string separator)
    {
        var index = words.IndexOf(separator);

        if (index < 1 || index == words.Count - 1 || words.LastIndexOf(separator) != index)
        {
            return null;
        }

        return [words[..index], words[(index + 1)..]];
    }

    // One date: date = [calendar D] [[day D] month D] year [D epoch]. Null if the words aren't one.
    private static string ConvertDate(List<string> words, string wholeCalendar, ref bool isReworded)
    {
        var calendar = wholeCalendar;
        var rest = words;

        if (words.Count > 1 && IsCalendar(words[0]))
        {
            calendar = words[0];
            rest = words[1..];
        }

        string epoch = null;

        if (rest.Count > 1 && (rest[^1] is "BCE" or "B.C." || IsExtensionTag(rest[^1])))
        {
            epoch = rest[^1] == "B.C." ? "BCE" : rest[^1];
            rest = rest[..^1];
        }

        const int MostParts = 3;

        if (rest.Count is 0 or > MostParts || !IsInteger(rest[^1]) || (rest.Count == MostParts && !IsInteger(rest[0])))
        {
            return null;
        }

        string month = null;

        if (rest.Count > 1)
        {
            month = Month(rest[^2], calendar, ref isReworded);

            if (month == null)
            {
                return null;
            }
        }

        string[] parts = [calendar, rest.Count == MostParts ? rest[0] : null, month, rest[^1], epoch];
        return string.Join(' ', parts.Where(part => part != null));
    }

    // The 7.0 month for a month word in a calendar, or null if it isn't one. An extension calendar can be documented
    // as a standard one, as _CALENDRIER is as FRENCH_R in the official extensions.ged, so it takes any month tag.
    private static string Month(string word, string calendar, ref bool isReworded)
    {
        if (IsExtensionTag(word) || (calendar != null && IsExtensionTag(calendar) && MonthTag().IsMatch(word)))
        {
            return word;
        }

        var months = calendar switch
        {
            null or "GREGORIAN" or "JULIAN" => GregorianMonths,
            "FRENCH_R" => FrenchMonths,
            "HEBREW" => HebrewMonths,
            _ => [],
        };

        if (months.Contains(word))
        {
            return word;
        }

        var withoutStop = word.TrimEnd('.');

        if (months.Contains(withoutStop) || (months == GregorianMonths && GregorianMonthNames.ContainsKey(withoutStop)))
        {
            isReworded = true;
            return GregorianMonthNames.GetValueOrDefault(withoutStop, withoutStop);
        }

        return null;
    }

    private static bool IsCalendar(string word)
    {
        return StandardCalendars.Contains(word) || IsExtensionTag(word);
    }

    private static bool IsInteger(string word)
    {
        return word.Length > 0 && word.All(char.IsAsciiDigit);
    }

    /// <summary>
    /// Tells whether a word is a 7.0 extension tag, an underscore and upper-case letters, digits and underscores
    /// (grammar.abnf extTag).
    /// </summary>
    /// <param name="word">The word.</param>
    /// <returns>True if the word is an extension tag.</returns>
    internal static bool IsExtensionTag(string word)
    {
        return ExtensionTag().IsMatch(word);
    }

    [GeneratedRegex("^_[A-Z0-9_]+$")]
    private static partial Regex ExtensionTag();

    // A standard month tag (grammar.abnf, stdTag), such as COMP.
    [GeneratedRegex("^[A-Z][A-Z0-9_]*$")]
    private static partial Regex MonthTag();
}
