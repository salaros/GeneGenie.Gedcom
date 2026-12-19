// <copyright file="Gedcom7DateTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the dates <see cref="Gedcom7RecordWriter"/> writes.
/// </summary>
public sealed class Gedcom7DateTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 names a date's calendar with a keyword, where 5.5.1 used an escape such as <c>@#DJULIAN@</c>.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("@#DJULIAN@ 1 JAN 1700", "JULIAN 1 JAN 1700")]
    [InlineData("@#DHEBREW@ 1 TSH 5500", "HEBREW 1 TSH 5500")]
    [InlineData("@#DFRENCH R@ 1 VEND 10", "FRENCH_R 1 VEND 10")]
    [InlineData("BEF @#DJULIAN@ 1700", "BEF JULIAN 1700")]
    [InlineData("FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750", "FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750")]
    [InlineData("@#DROMAN@ 71", "_ROMAN 71")]
    [InlineData("@#DUNKNOWN@ 71", "_UNKNOWN 71")]
    public void Calendar_escape_is_written_as_a_keyword(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Contains($"2 DATE {expected}", lines);
    }

    /// <summary>
    /// GEDCOM 7.0 reads BET as "no earlier than" and AND as "no later than", so the earlier date goes first.
    /// </summary>
    [Fact]
    public void Range_is_written_earliest_first()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE BET 1900 AND 1880");

        Assert.Contains("2 DATE BET 1880 AND 1900", lines);
    }

    /// <summary>
    /// ABT is a GEDCOM 7.0 keyword as it is in 5.5.1 (DateApprox), so an about date is written with ABT.
    /// </summary>
    [Fact]
    public void About_date_is_written_with_abt()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE ABT 1900");

        Assert.Contains("2 DATE ABT 1900", lines);
    }

    /// <summary>
    /// GEDCOM 7.0 has no dual years: the date gives the later year, and a phrase keeps the date as written.
    /// </summary>
    [Fact]
    public void Dual_year_is_written_as_the_later_year_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE 30 JAN 1648/9");

        Assert.Equal(["1 BIRT", "2 DATE 30 JAN 1649", "3 PHRASE 30 JAN 1648/9"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// Years before the common era count down, so of the dual years 1700/01 B.C. the later one is 1700 BCE.
    /// </summary>
    [Fact]
    public void Dual_year_before_the_common_era_is_written_as_the_later_year_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE 1 JAN 1700/01 B.C.");

        Assert.Equal(["1 BIRT", "2 DATE 1 JAN 1700 BCE", "3 PHRASE 1 JAN 1700/01 B.C."], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// GEDCOM 7.0 has no INT: the date goes in the payload and the wording that was interpreted in a PHRASE.
    /// </summary>
    [Fact]
    public void Interpreted_date_is_written_with_its_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE INT 1900 (about then)");

        Assert.Equal(["1 BIRT", "2 DATE 1900", "3 PHRASE about then"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// GEDCOM 7.0 has no date in brackets: a 5.5.1 date phrase is an empty date with a PHRASE.
    /// </summary>
    [Fact]
    public void Date_phrase_is_written_as_an_empty_date_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE (unknown)");

        Assert.Equal(["1 BIRT", "2 DATE", "3 PHRASE unknown"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// An INT written in lower case is still an interpreted date.
    /// </summary>
    [Fact]
    public void Lower_case_interpreted_date_is_written_with_its_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE int 1 jan 1900 (New year)");

        Assert.Equal(["1 BIRT", "2 DATE 1 JAN 1900", "3 PHRASE New year"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// The keywords and months of a 7.0 date are upper case only (grammar.abnf, %s strings), so a date written in
    /// another case is written in upper case. Only the case changes, so no PHRASE is needed.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("abt 1900", "ABT 1900")]
    [InlineData("est 1900", "EST 1900")]
    [InlineData("cal 1900", "CAL 1900")]
    [InlineData("bef 1900", "BEF 1900")]
    [InlineData("Aft 1900", "AFT 1900")]
    [InlineData("1 jan 1911", "1 JAN 1911")]
    [InlineData("bet 1900 and 1910", "BET 1900 AND 1910")]
    [InlineData("from 1900 to 1910", "FROM 1900 TO 1910")]
    [InlineData("@#DJULIAN@ 1 jan 1700", "JULIAN 1 JAN 1700")]
    public void Date_in_another_case_is_written_in_upper_case(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {expected}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// A 5.5.1 approximation spelt another way is written with the 7.0 keyword it is read as, and the date as
    /// written is kept in a PHRASE. ABT and ABOUT are read as about; CIRCA, C. and ? as an estimate.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("Abt. 1900", "ABT 1900")]
    [InlineData("about 1900", "ABT 1900")]
    [InlineData("circa 1910", "EST 1910")]
    [InlineData("c. 1910", "EST 1910")]
    [InlineData("? 1910", "EST 1910")]
    [InlineData("Est. 1910", "EST 1910")]
    [InlineData("Cal. 1910", "CAL 1910")]
    [InlineData("Bef. 1910", "BEF 1910")]
    [InlineData("Aft. 1910", "AFT 1910")]
    public void Approximation_spelt_another_way_is_written_with_its_keyword_and_a_phrase(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {expected}", $"3 PHRASE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// A month spelt another way is written as the 7.0 month, and the date as written is kept in a PHRASE.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("Jan. 1900", "JAN 1900")]
    [InlineData("September 1900", "SEP 1900")]
    public void Month_spelt_another_way_is_written_as_the_month_with_a_phrase(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {expected}", $"3 PHRASE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// Text that isn't a date goes in a PHRASE under an empty date, since none of it can be expressed as a 7.0 date.
    /// </summary>
    [Fact]
    public void Text_that_is_not_a_date_is_written_as_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE UNKNOWN");

        Assert.Equal(["1 BIRT", "2 DATE", "3 PHRASE UNKNOWN"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// 5.5.1 writes the era as B.C.; 7.0 calls the epoch BCE.
    /// </summary>
    [Fact]
    public void Before_common_era_is_written_as_bce()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE 44 B.C.");

        Assert.Equal(["1 BIRT", "2 DATE 44 BCE"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// In 7.0 the calendar belongs to the date after the keyword (<c>date = [calendar D] ...</c>), so a calendar
    /// written in front of the whole date goes after the keyword, and after AND when both dates are in it.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("@#DJULIAN@ BEF 1700", "BEF JULIAN 1700")]
    [InlineData("@#DJULIAN@ ABT 1 JAN 1700", "ABT JULIAN 1 JAN 1700")]
    [InlineData("@#DJULIAN@ BET 1700 AND 1710", "BET JULIAN 1700 AND JULIAN 1710")]
    public void Calendar_in_front_of_a_keyword_is_written_after_it(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {expected}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// A change date is an exact date (payloads.tsv: DATE-exact is type-Date#exact), written in upper case.
    /// </summary>
    [Fact]
    public void Change_date_is_written_in_upper_case()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 CHAN", "2 DATE 1 jan 2000");

        Assert.Equal(["1 CHAN", "2 DATE 1 JAN 2000"], Gedcom7Output.Structure(lines, "1 CHAN"));
    }

    /// <summary>
    /// A change date must be an exact date, which can't hold a PHRASE, so a change date that isn't one is left out.
    /// </summary>
    [Fact]
    public void Change_date_that_is_not_exact_is_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 CHAN", "2 DATE ABT 2000");

        Assert.DoesNotContain("1 CHAN", lines);
    }

    /// <summary>
    /// A 7.0 time is on a 24-hour clock with two-digit minutes and seconds ("Time = hour ":" minute [":" second ["."
    /// fraction]] [%s"Z"]", gedcom-2-data-types.md), so a 5.5.1 time on a 12-hour clock, or with one-digit minutes or
    /// seconds, is written that way.
    /// </summary>
    /// <param name="time">The 5.5.1 time.</param>
    /// <param name="expected">The 7.0 time.</param>
    [Theory]
    [InlineData("1:2:3", "1:02:03")]
    [InlineData("10:00 PM", "22:00")]
    [InlineData("10:00pm", "22:00")]
    [InlineData("12:30:15.5 AM", "00:30:15.5")]
    [InlineData("12:00 P.M.", "12:00")]
    [InlineData("13:45:00", "13:45:00")]
    [InlineData("9:05Z", "9:05Z")]
    public void Change_time_is_written_on_a_24_hour_clock(string time, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2000", $"3 TIME {time}");

        Assert.Equal(["1 CHAN", "2 DATE 1 JAN 2000", $"3 TIME {expected}"], Gedcom7Output.Structure(lines, "1 CHAN"));
    }

    /// <summary>
    /// A time that can't be read as one, such as a word or an hour past 23, has nowhere to go in 7.0, where TIME is a
    /// time, so the change date is written without it.
    /// </summary>
    /// <param name="time">The 5.5.1 time.</param>
    [Theory]
    [InlineData("noon")]
    [InlineData("25:00")]
    [InlineData("13:00 PM")]
    [InlineData("10:60")]
    public void Change_time_that_is_not_a_time_is_left_out(string time)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2000", $"3 TIME {time}");

        Assert.Equal(["1 CHAN", "2 DATE 1 JAN 2000"], Gedcom7Output.Structure(lines, "1 CHAN"));
    }

    /// <summary>
    /// A 7.0 date that is only a PHRASE is written back as an empty date with the PHRASE.
    /// </summary>
    [Fact]
    public void Gedcom7_date_that_is_only_a_phrase_is_written_back()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", "2 DATE", "3 PHRASE Sometime");

        Assert.Equal(["1 BIRT", "2 DATE", "3 PHRASE Sometime"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// The extension calendar the 7.0 writer uses for 5.5.1's ROMAN (migrate.md) is written back as it was read.
    /// </summary>
    [Fact]
    public void Gedcom7_roman_date_is_written_back()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", "2 DATE _ROMAN 71");

        Assert.Equal(["1 BIRT", "2 DATE _ROMAN 71"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// Extension calendars and months from the official date.ged are written back as they were read.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    [Theory]
    [InlineData("_UNKNOWN 13 _MONTH 17")]
    [InlineData("BEF _UNKNOWN 5 _MONTH 26")]
    [InlineData("FROM _UNKNOWN 21 _MONTH 77")]
    [InlineData("BET FRENCH_R 2 _JOUR 8 AND _CALENDRIER 4 COMP 8")]
    public void Gedcom7_extension_calendar_date_is_written_back(string date)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// A BET date before the common era from the official date.ged is already earliest first, and is written back
    /// as it was read.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    [Theory]
    [InlineData("BET 12 OCT 1950 BCE AND JUN 648")]
    [InlineData("BET GREGORIAN 12 OCT 1950 BCE AND JULIAN APR 944 BCE")]
    public void Gedcom7_date_between_before_common_era_is_written_back(string date)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// 7.0 puts the earlier date of a BET date first (migrate.md, Date Ranges), and a date before the common era is
    /// earlier than one after it.
    /// </summary>
    [Fact]
    public void Date_between_with_the_date_before_common_era_last_is_written_earliest_first()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE BET 1900 AND 44 B.C.");

        Assert.Equal(["1 BIRT", "2 DATE BET 44 BCE AND 1900"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// GEDCOM 7.0 can name the default calendar, GREGORIAN, in front of a date (grammar.abnf, date), as the official
    /// date.ged does, and the date is written back as it was read.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    [Theory]
    [InlineData("GREGORIAN 1601")]
    [InlineData("GREGORIAN 12 AUG 1401")]
    [InlineData("GREGORIAN OCT 1601 BCE")]
    public void Gedcom7_gregorian_date_is_written_back(string date)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// 7.0.18 gives a BET date's two dates no order (grammar.abnf, dateRange), and the official date.ged has
    /// BET 1950 AND 302, so a 7.0 date is written back in the order it was read. The migration guide's rule that the
    /// earlier date goes first is for 5.5.1 dates.
    /// </summary>
    /// <param name="date">The 7.0 date, its later date first.</param>
    [Theory]
    [InlineData("BET 1950 AND 302")]
    [InlineData("BET 1950 AND 302 BCE")]
    [InlineData("BET GREGORIAN 1950 AND JULIAN 1 FEB 1918 BCE")]
    public void Gedcom7_date_between_with_the_later_date_first_is_written_back(string date)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["1 BIRT", $"2 DATE {date}"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }
}
