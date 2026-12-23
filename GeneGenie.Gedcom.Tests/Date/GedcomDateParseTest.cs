// <copyright file="GedcomDateParseTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom.Date.Tests;

/// <summary>
/// Unit tests and data for ensuring dates can be parsed from GEDCOM files.
/// </summary>

public class GedcomDateParseTest
{
    /// <summary>
    /// Years on their own, with and without surrounding spaces, and the first day each should be read as.
    /// </summary>
    /// <returns>The date strings and expected dates.</returns>
    public static IEnumerable<object[]> SinglePartDateData()
    {
        yield return new object[] { "1899", new DateTime(1899, 1, 1) };
        yield return new object[] { " 1899", new DateTime(1899, 1, 1) };
        yield return new object[] { "1899 ", new DateTime(1899, 1, 1) };
        yield return new object[] { " 1899 ", new DateTime(1899, 1, 1) };
        yield return new object[] { "  1899  ", new DateTime(1899, 1, 1) };
    }

    /// <summary>
    /// Months with years, written as names or numbers, and the first day each should be read as.
    /// </summary>
    /// <returns>The date strings and expected dates.</returns>
    public static IEnumerable<object[]> TwoPartDateData()
    {
        yield return new object[] { "Feb 1896", new DateTime(1896, 2, 1) };
        yield return new object[] { "2 1896", new DateTime(1896, 2, 1) };
        yield return new object[] { "02 1896", new DateTime(1896, 2, 1) };
        yield return new object[] { "12 1896", new DateTime(1896, 12, 1) };
        yield return new object[] { "Dec 1896", new DateTime(1896, 12, 1) };
    }

    /// <summary>
    /// Dates that don't exist but can be corrected, with the corrected date and the warning the reader should give.
    /// </summary>
    /// <returns>The date strings, corrected dates and expected warnings.</returns>
    public static IEnumerable<object[]> WarningDateData()
    {
        yield return new object[] { "29 Feb 2015", new DateTime(2015, 2, 28), ParserMessageIds.DayOfDateAdjusted };
    }

    /// <summary>
    /// Partial dates with the range each should cover and the message saying how it was read.
    /// </summary>
    /// <returns>The date strings, ranges and expected messages.</returns>
    public static IEnumerable<object[]> PartialDatesForExpandingData()
    {
        yield return new object[] { "2015", new DateTime(2015, 1, 1), new DateTime(2015, 12, 31, 23, 59, 59), ParserMessageIds.InterpretedAsYearRange };
        yield return new object[] { "Feb 2015", new DateTime(2015, 2, 1), new DateTime(2015, 2, 28, 23, 59, 59), ParserMessageIds.InterpretedAsMonthRange };

        // The last year a DateTime has.
        yield return new object[] { "9999", new DateTime(9999, 1, 1), new DateTime(9999, 12, 31, 23, 59, 59), ParserMessageIds.InterpretedAsYearRange };
        yield return new object[] { "Dec 9999", new DateTime(9999, 12, 1), new DateTime(9999, 12, 31, 23, 59, 59), ParserMessageIds.InterpretedAsMonthRange };
        yield return new object[] { "Nov 9999", new DateTime(9999, 11, 1), new DateTime(9999, 11, 30, 23, 59, 59), ParserMessageIds.InterpretedAsMonthRange };
    }

    /// <summary>
    /// Dates that can't be read, with the error the reader should give.
    /// </summary>
    /// <returns>The date strings and expected errors.</returns>
    public static IEnumerable<object[]> ErrorDateData()
    {
        yield return new object[] { "32 13 2015", ParserMessageIds.DateIsNotValid };
    }

    [Theory]
    [MemberData(nameof(SinglePartDateData))]
    private void Single_part_string_is_treated_as_year(string dateText, DateTime expectedDate1)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(expectedDate1, date.DateTime1);
    }

    [Theory]
    [MemberData(nameof(TwoPartDateData))]
    private void Two_part_string_is_treated_as_year_and_month(string dateText, DateTime expectedDate1)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(expectedDate1, date.DateTime1);
    }

    /// <summary>
    /// ABT is a keyword of its own in GEDCOM 5.5.1 and 7.0, "about, meaning not exact", and not EST, "estimated based
    /// on an algorithm", so it is read as about; the year is still read.
    /// </summary>
    [Fact]
    public void About_indicator_causes_year_to_be_imported_as_about()
    {
        var date = new GedcomDate();

        date.ParseDateString("ABT 1997");

        Assert.Equal((GedcomDatePeriod.About, 1997), (date.DatePeriod, date.DateTime1.Value.Year));
    }

    [Theory]
    [InlineData("EST 97", 97)]
    [InlineData("97 ?", 97)]
    [InlineData("1999 ?", 1999)]
    [InlineData("   1999 ?   ", 1999)]
    private void Estimate_indicators_cause_years_to_be_imported_as_estimates(string dateText, int expectedYear)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(GedcomDatePeriod.Estimate, date.DatePeriod);
        Assert.Equal(expectedYear, date.DateTime1.Value.Year);
    }

    [Theory]
    [MemberData(nameof(WarningDateData))]
    private void Dates_are_corrected_and_marked_with_warning_for_user_review(string dateText, DateTime expectedDate, ParserMessageIds expectedMessage)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(expectedDate, date.DateTime1);
        Assert.Equal(expectedMessage, date.ParserMessages.Single().MessageId);
    }

    /// <summary>
    /// What looks like a calendar escape in a date's phrase is part of the text, so the date keeps its own calendar.
    /// </summary>
    /// <param name="dateText">The date.</param>
    /// <param name="dateType">Its calendar.</param>
    [Theory]
    [InlineData("INT 5 MAY 1700 (per page @#4@)", GedcomDateType.Gregorian)]
    [InlineData("(per page @#4@)", GedcomDateType.Gregorian)]
    [InlineData("@#DJULIAN@ INT 5 MAY 1700 (per page @#4@)", GedcomDateType.Julian)]
    [InlineData("INT @#DISLAMIC@ 5 MAY 1700 (a)", GedcomDateType.Unknown)]
    public void Escape_in_a_phrase_is_not_a_calendar(string dateText, GedcomDateType dateType)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(dateType, date.DateType);
    }

    [Theory]
    [MemberData(nameof(PartialDatesForExpandingData))]
    private void Partial_dates_are_interpreted_as_ranges_and_noted_as_changed(string dateText, DateTime dateFrom, DateTime dateTo, ParserMessageIds expectedMessage)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(GedcomDatePeriod.Range, date.DatePeriod);
        Assert.Equal(dateFrom, date.DateTime1);
        Assert.Equal(dateTo, date.DateTime2);
        Assert.Equal(expectedMessage, date.ParserMessages.Single().MessageId);
    }

    [Theory]
    [MemberData(nameof(ErrorDateData))]
    private void Dates_are_faulty_and_marked_with_error_for_user_review(string dateText, ParserMessageIds expectedMessage)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(expectedMessage, date.ParserMessages.Single().MessageId);
    }

    /// <summary>
    /// In the GEDCOM 5.5.1 grammar the calendar escape belongs to each DATE, so it follows a keyword such as BEF or
    /// FROM. A period whose dates name different calendars reports the calendar of its first date.
    /// </summary>
    /// <param name="dateText">The date as written.</param>
    /// <param name="expected">The calendar of the first date.</param>
    [Theory]
    [InlineData("BEF @#DFRENCH R@ 1 VEND 8", GedcomDateType.French)]
    [InlineData("BEF @#DJULIAN@ 1 JAN 1700", GedcomDateType.Julian)]
    [InlineData("FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750", GedcomDateType.Julian)]
    public void Calendar_escape_after_a_keyword_names_the_calendar(string dateText, GedcomDateType expected)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(expected, date.DateType);
    }

    /// <summary>
    /// A date whose calendar escape follows a keyword is read in that calendar: 1 JAN 1700 Julian is 11 JAN 1700
    /// Gregorian.
    /// </summary>
    /// <param name="dateText">The date as written.</param>
    [Theory]
    [InlineData("BEF @#DJULIAN@ 1 JAN 1700")]
    [InlineData("FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750")]
    public void First_date_is_read_in_the_calendar_its_escape_names(string dateText)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(new DateTime(1700, 1, 11), date.DateTime1);
    }

    /// <summary>
    /// The second date of a period or range may name its own calendar, and a date that names none is Gregorian, the
    /// GEDCOM 5.5.1 default. 1 JAN 1750 Julian is 12 JAN 1750 Gregorian.
    /// </summary>
    /// <param name="dateText">The date as written.</param>
    /// <param name="year">The Gregorian year of the second date.</param>
    /// <param name="month">The Gregorian month of the second date.</param>
    /// <param name="day">The Gregorian day of the second date.</param>
    [Theory]
    [InlineData("FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750", 1750, 2, 2)]
    [InlineData("BET 1 JAN 1700 AND @#DJULIAN@ 1 JAN 1750", 1750, 1, 12)]
    [InlineData("BET @#DJULIAN@ 1 JAN 1700 AND 2 FEB 1750", 1750, 2, 2)]
    public void Second_date_is_read_in_its_own_calendar(string dateText, int year, int month, int day)
    {
        var date = new GedcomDate();

        date.ParseDateString(dateText);

        Assert.Equal(new DateTime(year, month, day), date.DateTime2);
    }
}
