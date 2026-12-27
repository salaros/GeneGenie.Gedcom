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

    /// <summary>
    /// A 5.5.1 range is written earliest first whatever each of its dates gives: a year, a month or a day.
    /// </summary>
    /// <param name="date">The 5.5.1 range.</param>
    /// <param name="expected">The 7.0 range.</param>
    [Theory]
    [InlineData("BET MAR 1910 AND FEB 1910", "BET FEB 1910 AND MAR 1910")]
    [InlineData("BET 5 MAR 1910 AND 1909", "BET 1909 AND 5 MAR 1910")]
    [InlineData("BET 1910 AND FEB 1909", "BET FEB 1909 AND 1910")]
    [InlineData("BET 5 MAR 1910 AND 4 MAR 1910", "BET 4 MAR 1910 AND 5 MAR 1910")]
    [InlineData("BET MAR 1900 B.C. AND FEB 1900 B.C.", "BET FEB 1900 BCE AND MAR 1900 BCE")]
    [InlineData("BET @#DHEBREW@ 1 NSN 5000 AND @#DHEBREW@ 1 TSH 5000", "BET HEBREW 1 TSH 5000 AND HEBREW 1 NSN 5000")]
    [InlineData("BET @#DFRENCH R@ COMP 5 AND @#DFRENCH R@ VEND 5", "BET FRENCH_R VEND 5 AND FRENCH_R COMP 5")]
    [InlineData("BET MAR 1701 AND @#DJULIAN@ MAR 1700", "BET JULIAN MAR 1700 AND MAR 1701")]
    [InlineData("BET 1 FEB 1702 AND @#DJULIAN@ 1701", "BET JULIAN 1701 AND 1 FEB 1702")]
    [InlineData("BET @#DHEBREW@ TSH 5701 AND MAR 1940", "BET MAR 1940 AND HEBREW TSH 5701")]
    [InlineData("BET 7 APR 2023 AND @#DHEBREW@ ADR 5783", "BET HEBREW ADR 5783 AND 7 APR 2023")]
    [InlineData("BET DEC 1940 AND @#DHEBREW@ 5700", "BET HEBREW 5700 AND DEC 1940")]
    [InlineData("BET @#DHEBREW@ 5 TSH 5001 AND 5 MAR 1240", "BET 5 MAR 1240 AND HEBREW 5 TSH 5001")]
    [InlineData("BET 5 DEC 1 B.C. AND @#DHEBREW@ 1 ADR 3760", "BET HEBREW 1 ADR 3760 AND 5 DEC 1 BCE")]
    [InlineData("BET 1 JAN 1803 AND @#DFRENCH R@ 1 VEND 10", "BET FRENCH_R 1 VEND 10 AND 1 JAN 1803")]
    [InlineData("BET @#DJULIAN@ 500 B.C. AND 501 B.C.", "BET 501 BCE AND JULIAN 500 BCE")]
    [InlineData("BET @#DJULIAN@ 2 JAN 1 AND 5 MAR 1 B.C.", "BET 5 MAR 1 BCE AND JULIAN 2 JAN 1")]
    [InlineData("BET 1 JAN 1810 AND @#DFRENCH R@ 1 VEND 10", "BET FRENCH_R 1 VEND 10 AND 1 JAN 1810")]
    [InlineData("BET @#DHEBREW@ 3000 AND 500 B.C.", "BET HEBREW 3000 AND 500 BCE")]
    [InlineData("BET @#DHEBREW@ 5000 AND 500 B.C.", "BET 500 BCE AND HEBREW 5000")]
    [InlineData("BET @#DJULIAN@ 2 MAR 1700 AND 1 MAR 1700", "BET 1 MAR 1700 AND JULIAN 2 MAR 1700")]
    public void Range_of_any_precision_is_written_earliest_first(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal([$"2 DATE {expected}"], Gedcom7Output.Structure(lines, $"2 DATE {expected}"));
    }

    /// <summary>
    /// A range whose dates could be in either order, as 1910 and MAR 1910 could, keeps the order it has.
    /// </summary>
    /// <param name="date">The range.</param>
    [Theory]
    [InlineData("BET 1910 AND MAR 1910")]
    [InlineData("BET MAR 1910 AND 1910")]
    [InlineData("BET 5 MAR 1910 AND MAR 1910")]
    [InlineData("BET FEB 1910 AND MAR 1910")]
    [InlineData("BET 1910 _EPOCH AND 1900")]
    public void Range_with_no_clear_order_is_written_as_it_is(string date)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Contains($"2 DATE {date}", lines);
    }

    /// <summary>
    /// 7.0's calendars "restrict day to be between 1 and a month-specific maximum" (gedcom-2-data-types.md, Date), so a
    /// date with another day is written as a PHRASE, as other text that isn't a date is.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    [Theory]
    [InlineData("31 FEB 1900")]
    [InlineData("29 FEB 1900")]
    [InlineData("0 JAN 1900")]
    [InlineData("45 JAN 1900")]
    [InlineData("BET 31 APR 1900 AND 1901")]
    [InlineData("@#DHEBREW@ 30 TVT 5000")]
    [InlineData("@#DFRENCH R@ 31 VEND 5")]
    [InlineData("@#DFRENCH R@ 7 COMP 3")]
    public void Date_with_a_day_the_month_does_not_have_is_written_as_a_phrase(string date)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Equal(["2 DATE", $"3 PHRASE {date.Replace("@#", "@@#")}"], Gedcom7Output.Structure(lines, "2 DATE"));
    }

    /// <summary>
    /// The last day a month can have is a date, including 29 February in the leap years of each calendar.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("29 FEB 2000", "29 FEB 2000")]
    [InlineData("29 FEB 1904", "29 FEB 1904")]
    [InlineData("29 FEB 5 B.C.", "29 FEB 5 BCE")]
    [InlineData("@#DJULIAN@ 29 FEB 1700", "JULIAN 29 FEB 1700")]
    [InlineData("@#DHEBREW@ 30 CSH 5000", "HEBREW 30 CSH 5000")]
    [InlineData("@#DFRENCH R@ 6 COMP 3", "FRENCH_R 6 COMP 3")]
    public void Last_day_of_a_month_is_written_as_a_date(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Contains($"2 DATE {expected}", lines);
    }

    /// <summary>
    /// A 7.0 file's change date, and what is under it, is written back as read, even with a day its month doesn't have.
    /// </summary>
    [Fact]
    public void Gedcom7_change_date_with_a_day_the_month_does_not_have_is_written_back()
    {
        string[] change = ["1 CHAN", "2 DATE 31 APR 1900", "2 NOTE Checked"];

        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. change]);

        Assert.Equal(change, Gedcom7Output.Structure(written, "1 CHAN"));
    }

    /// <summary>
    /// A 7.0 file's DATE that isn't a date keeps its text in the one PHRASE 7.0 allows, with the PHRASE it has.
    /// </summary>
    /// <param name="dateLines">The date read, lines separated by a bar.</param>
    /// <param name="expected">The date written, lines separated by a bar.</param>
    [Theory]
    [InlineData("2 DATE summer|3 PHRASE a", "2 DATE|3 PHRASE summer (a)")]
    [InlineData("2 DATE summer|3 PHRASE a|4 CONT b", "2 DATE|3 PHRASE summer (a|4 CONT b)")]
    [InlineData("2 DATE CIRCA 1900|3 PHRASE x", "2 DATE EST 1900|3 PHRASE CIRCA 1900 (x)")]
    [InlineData("2 DATE (about harvest)|3 PHRASE x", "2 DATE|3 PHRASE about harvest (x)")]
    [InlineData("2 DATE (about harvest)|3 PHRASE a|4 CONT b", "2 DATE|3 PHRASE about harvest (a|4 CONT b)")]
    [InlineData("2 DATE INT 1 JAN 1900 (new year)|3 PHRASE x", "2 DATE 1 JAN 1900|3 PHRASE new year (x)")]
    [InlineData("2 DATE 30 JAN 1648/9|3 PHRASE x", "2 DATE 30 JAN 1649|3 PHRASE 30 JAN 1648/9 (x)")]
    public void Text_of_a_gedcom7_date_that_is_not_a_date_joins_its_phrase(string dateLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", "1 BIRT", .. dateLines.Split('|')]);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// A 5.5.1 date with a phrase and a dual year keeps both in the PHRASE.
    /// </summary>
    [Fact]
    public void Dual_year_of_a_date_with_a_phrase_is_kept_in_the_phrase()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 DATE INT 30 JAN 1648/9 (Charles)");

        Assert.Equal(["2 DATE 30 JAN 1649", "3 PHRASE 30 JAN 1648/9 (Charles)"], Gedcom7Output.Structure(written, "2 DATE 30 JAN 1649"));
    }

    /// <summary>
    /// The day another calendar's date fell on decides which end of a range is earlier, to the day.
    /// </summary>
    /// <param name="date">A date in another calendar, in 5.5.1.</param>
    /// <param name="dayBefore">The Gregorian date of the day before.</param>
    /// <param name="sameDay">The Gregorian date of the same day.</param>
    [Theory]
    [InlineData("@#DHEBREW@ 1 TSH 5701", "2 OCT 1940", "3 OCT 1940")]
    [InlineData("@#DHEBREW@ 14 NSN 5784", "21 APR 2024", "22 APR 2024")]
    [InlineData("@#DHEBREW@ 15 NSN 5783", "5 APR 2023", "6 APR 2023")]
    [InlineData("@#DHEBREW@ 14 ADR 5783", "6 MAR 2023", "7 MAR 2023")]
    [InlineData("@#DHEBREW@ 14 ADS 5783", "6 MAR 2023", "7 MAR 2023")]
    [InlineData("@#DHEBREW@ 14 ADS 5784", "23 MAR 2024", "24 MAR 2024")]
    [InlineData("@#DHEBREW@ 25 KSL 5784", "7 DEC 2023", "8 DEC 2023")]
    [InlineData("@#DFRENCH R@ 1 VEND 1", "21 SEP 1792", "22 SEP 1792")]
    [InlineData("@#DFRENCH R@ 18 BRUM 8", "8 NOV 1799", "9 NOV 1799")]
    [InlineData("@#DFRENCH R@ 9 THER 2", "26 JUL 1794", "27 JUL 1794")]
    [InlineData("@#DJULIAN@ 25 DEC 1700", "4 JAN 1701", "5 JAN 1701")]
    [InlineData("@#DJULIAN@ 1 JAN 1", "29 DEC 1 B.C.", "30 DEC 1 B.C.")]
    [InlineData("@#DJULIAN@ 15 MAR 44 B.C.", "12 MAR 44 B.C.", "13 MAR 44 B.C.")]
    public void Range_in_two_calendars_is_ordered_to_the_day(string date, string dayBefore, string sameDay)
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE BET {date} AND {dayBefore}", "1 DEAT", $"2 DATE BET {date} AND {sameDay}");

        var ends = written.Where(line => line.StartsWith("2 DATE", StringComparison.Ordinal)).Select(line => line["2 DATE BET ".Length..].Split(" AND ")).ToList();

        Assert.Equal([dayBefore.Replace("B.C.", "BCE"), sameDay.Replace("B.C.", "BCE")], [ends[0][0], ends[1][1]]);
    }
}
