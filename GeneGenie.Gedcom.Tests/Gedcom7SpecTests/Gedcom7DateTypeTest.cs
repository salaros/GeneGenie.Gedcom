// <copyright file="Gedcom7DateTypeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Checks <see cref="GedcomDate"/> against the Date data type of FamilySearch GEDCOM 7.0.18 (the Date rules of
/// grammar.abnf, and section 2.4 of the specification).
/// </summary>
public class Gedcom7DateTypeTest
{
    /// <summary>
    /// 7.0 names the calendar with a keyword in front of the date, where 5.5.1 used an escape such as @#DJULIAN@.
    /// </summary>
    /// <param name="payload">The DATE payload.</param>
    /// <param name="expected">The calendar the payload names.</param>
    [Theory]
    [InlineData("GREGORIAN 20 AUG 1970", GedcomDateType.Gregorian)]
    [InlineData("JULIAN 1 JAN 1700", GedcomDateType.Julian)]
    [InlineData("HEBREW 2 TSH 5760", GedcomDateType.Hebrew)]
    public void Calendar_keyword_names_the_calendar(string payload, GedcomDateType expected)
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString(payload);

        Assert.Equal(expected, date.DateType);
    }

    /// <summary>
    /// FRENCH_R is the 7.0 keyword for the French Republican calendar.
    /// </summary>
    [Fact]
    public void French_republican_keyword_names_the_calendar()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("FRENCH_R 1 VEND 8");

        Assert.Equal(GedcomDateType.French, date.DateType);
    }

    /// <summary>
    /// The calendar keyword isn't part of the date itself, so the day, month and year still give a date.
    /// </summary>
    [Fact]
    public void Date_after_a_calendar_keyword_is_still_parsed()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("GREGORIAN 20 AUG 1970");

        Assert.Equal(new DateTime(1970, 8, 20), date.DateTime1);
    }

    /// <summary>
    /// "Single-digit years are allowed": the year is an Integer of any length.
    /// </summary>
    [Fact]
    public void Single_digit_year_is_parsed()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("5 MAY 8");

        Assert.Equal(new DateTime(8, 5, 5), date.DateTime1);
    }

    /// <summary>
    /// dateRange, dateApprox and DatePeriod each start with a keyword that says how the date is to be understood.
    /// </summary>
    /// <param name="payload">The DATE payload.</param>
    /// <param name="expected">What the keyword means.</param>
    [Theory]
    [InlineData("BET 1880 AND 1900", GedcomDatePeriod.Between)]
    [InlineData("AFT 1900", GedcomDatePeriod.After)]
    [InlineData("BEF 1900", GedcomDatePeriod.Before)]
    [InlineData("CAL 1900", GedcomDatePeriod.Calculated)]
    [InlineData("EST 1900", GedcomDatePeriod.Estimate)]
    [InlineData("FROM 1900 TO 1910", GedcomDatePeriod.Range)]
    [InlineData("FROM 1900", GedcomDatePeriod.Range)]
    [InlineData("TO 1910", GedcomDatePeriod.Range)]
    public void Date_keyword_is_read(string payload, GedcomDatePeriod expected)
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString(payload);

        Assert.Equal(expected, date.DatePeriod);
    }

    /// <summary>
    /// ABT means "exact date unknown, but near this date", which is not the same claim as EST.
    /// </summary>
    [Fact]
    public void About_keyword_is_read_as_about()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("ABT 1900");

        Assert.Equal(GedcomDatePeriod.About, date.DatePeriod);
    }

    /// <summary>
    /// A period runs from its first date to its second.
    /// </summary>
    [Fact]
    public void Period_ends_at_its_second_date()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("FROM 1 JAN 1900 TO 2 FEB 1910");

        Assert.Equal(new DateTime(1910, 2, 2), date.DateTime2);
    }

    /// <summary>
    /// In 7.0 the calendar belongs to each date, so the two dates of a period or range may name different calendars.
    /// </summary>
    [Fact]
    public void Second_date_of_a_period_may_name_its_own_calendar()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750");

        Assert.Equal(new DateTime(1750, 2, 2), date.DateTime2);
    }

    /// <summary>
    /// The first date of a period is read in the calendar it names: 1 JAN 1700 Julian is 11 JAN 1700 Gregorian.
    /// </summary>
    [Fact]
    public void First_date_of_a_period_is_read_in_its_own_calendar()
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString("FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750");

        Assert.Equal(new DateTime(1700, 1, 11), date.DateTime1);
    }

    /// <summary>
    /// <c>date = [calendar D] ...</c> follows the keyword of a DateApprox, DateRange or DatePeriod, so the calendar
    /// can come after BEF or FROM. A period whose dates name different calendars reports the calendar of its first date.
    /// </summary>
    /// <param name="payload">The DATE payload.</param>
    /// <param name="expected">The calendar of the first date.</param>
    [Theory]
    [InlineData("BEF FRENCH_R 1 VEND 8", GedcomDateType.French)]
    [InlineData("ABT HEBREW 2 TSH 5760", GedcomDateType.Hebrew)]
    [InlineData("FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750", GedcomDateType.Julian)]
    public void Calendar_keyword_after_a_date_keyword_names_the_calendar(string payload, GedcomDateType expected)
    {
        var date = new GedcomDate(new GedcomDatabase());

        date.ParseDateString(payload);

        Assert.Equal(expected, date.DateType);
    }
}
