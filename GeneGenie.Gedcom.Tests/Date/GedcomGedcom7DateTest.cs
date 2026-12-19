// <copyright file="GedcomGedcom7DateTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Date;

/// <summary>
/// Tests for reading dates written the GEDCOM 7 way, with the date's wording in a PHRASE line and the
/// calendar named without an escape, into the GEDCOM 5.5.1 dates the library writes (issue #118).
/// </summary>
public sealed class GedcomGedcom7DateTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A phrase with no date, as MyFamilyTree writes for "either 2020 or 2021", is kept as a GEDCOM 5.5.1
    /// date phrase.
    /// </summary>
    [Fact]
    public void Phrase_with_no_date_is_kept()
    {
        var path = files.Write(Birth("2 DATE", "3 PHRASE EITHER 2020 OR 2021"));

        var date = BirthDate(path);

        Assert.Equal("(EITHER 2020 OR 2021)", date.Period);
    }

    /// <summary>
    /// A phrase with no date that reads as a date, as MyFamilyTree writes for "after 2000", is used as the
    /// date.
    /// </summary>
    [Fact]
    public void Phrase_with_no_date_that_reads_as_a_date_is_the_date()
    {
        var path = files.Write(Birth("2 DATE", "3 PHRASE AFT 2000"));

        var date = BirthDate(path);

        Assert.Equal(GedcomDatePeriod.After, date.DatePeriod);
    }

    /// <summary>
    /// Wording that the forgiving date parser could misread, such as "around 1900", stays a phrase.
    /// </summary>
    /// <param name="phrase">The phrase, with no date.</param>
    [Theory]
    [InlineData("around 1900")]
    [InlineData("EITHER 2020 OR 2021")]
    public void Phrase_with_other_words_stays_a_phrase(string phrase)
    {
        var path = files.Write(Birth("2 DATE", "3 PHRASE " + phrase));

        var date = BirthDate(path);

        Assert.Equal($"({phrase})", date.Period);
    }

    /// <summary>
    /// Trying a phrase as a date doesn't leave a warning on the date when it isn't a valid one.
    /// </summary>
    [Fact]
    public void Phrase_that_is_not_a_valid_date_leaves_no_warning()
    {
        var path = files.Write(Birth("2 DATE", "3 PHRASE 13 13 2000"));

        var date = BirthDate(path);

        Assert.Empty(date.ParserMessages);
    }

    /// <summary>
    /// A phrase with no date is saved as a GEDCOM 5.5.1 date phrase.
    /// </summary>
    [Fact]
    public void Phrase_with_no_date_is_saved()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Birth("2 DATE", "3 PHRASE EITHER 2020 OR 2021"))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 DATE (EITHER 2020 OR 2021)", File.ReadAllLines(output));
    }

    /// <summary>
    /// A phrase with a date is kept as a GEDCOM 5.5.1 interpreted date, the date followed by the phrase.
    /// </summary>
    [Fact]
    public void Phrase_with_a_date_is_kept_as_an_interpreted_date()
    {
        var path = files.Write(Birth("2 DATE 1 JAN 2000", "3 PHRASE New year's day"));

        var date = BirthDate(path);

        Assert.Equal("INT 1 JAN 2000 (New year's day)", date.Period);
    }

    /// <summary>
    /// A date with a phrase is still read as a date.
    /// </summary>
    [Fact]
    public void Date_with_a_phrase_is_still_parsed()
    {
        var path = files.Write(Birth("2 DATE 1 JAN 2000", "3 PHRASE New year's day"));

        var date = BirthDate(path);

        Assert.Equal(new DateTime(2000, 1, 1), date.DateTime1);
    }

    /// <summary>
    /// A GEDCOM 5.5.1 interpreted date is parsed without the phrase that follows it.
    /// </summary>
    [Fact]
    public void Interpreted_date_is_parsed_without_its_phrase()
    {
        var path = files.Write(Birth("2 DATE INT 1 JAN 2000 (New year's day)"));

        var date = BirthDate(path);

        Assert.Equal(new DateTime(2000, 1, 1), date.DateTime1);
    }

    /// <summary>
    /// GEDCOM 5.5.1 can't hold a phrase with a date like BEF 1900, so the date is kept as it was.
    /// </summary>
    [Fact]
    public void Phrase_with_a_qualified_date_keeps_the_date()
    {
        var path = files.Write(Birth("2 DATE BEF 1900", "3 PHRASE Before the war"));

        var date = BirthDate(path);

        Assert.Equal("BEF 1900", date.Period);
    }

    /// <summary>
    /// An interpreted date is saved with its phrase.
    /// </summary>
    [Fact]
    public void Phrase_with_a_date_is_saved()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Birth("2 DATE 1 JAN 2000", "3 PHRASE New year's day"))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 DATE INT 1 JAN 2000 (New year's day)", File.ReadAllLines(output));
    }

    /// <summary>
    /// A phrase under a date the library doesn't read, such as GEDCOM 7's creation date or one inside a
    /// custom tag, doesn't change an earlier date.
    /// </summary>
    /// <param name="lines">The lines after the birth date, separated by bars.</param>
    [Theory]
    [InlineData("1 CREA|2 DATE|3 PHRASE About then")]
    [InlineData("2 _FOO|3 DATE|4 PHRASE About then")]
    public void Phrase_under_another_date_does_not_change_the_earlier_date(string lines)
    {
        var path = files.Write(Birth(["2 DATE 1 JAN 2000", .. lines.Split('|')]));

        var date = BirthDate(path);

        Assert.Equal("1 JAN 2000", date.Period);
    }

    /// <summary>
    /// A calendar named the GEDCOM 7 way, without the @#D...@ escape, is read.
    /// </summary>
    [Fact]
    public void Gedcom7_calendar_name_is_read()
    {
        var path = files.Write(Birth("2 DATE JULIAN 1 JAN 1700"));

        var date = BirthDate(path);

        Assert.Equal(GedcomDateType.Julian, date.DateType);
    }

    /// <summary>
    /// A date with a GEDCOM 7 calendar name is parsed.
    /// </summary>
    [Fact]
    public void Date_with_a_gedcom7_calendar_name_is_parsed()
    {
        var path = files.Write(Birth("2 DATE JULIAN 1 JAN 1700"));

        var date = BirthDate(path);

        Assert.NotNull(date.DateTime1);
    }

    /// <summary>
    /// A calendar is saved with the GEDCOM 5.5.1 escape spelled as the specification spells it, however
    /// the file named it.
    /// </summary>
    /// <param name="dateLine">The date as read.</param>
    [Theory]
    [InlineData("2 DATE @#DJULIAN@ 1 JAN 1700")]
    [InlineData("2 DATE JULIAN 1 JAN 1700")]
    public void Calendar_is_saved_with_its_escape(string dateLine)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Birth(dateLine))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 DATE @#DJULIAN@ 1 JAN 1700", File.ReadAllLines(output));
    }

    /// <summary>
    /// The extension calendars the 7.0 writer uses for 5.5.1's ROMAN and UNKNOWN (migrate.md) are read as those
    /// calendars, in front of a date or after a keyword.
    /// </summary>
    /// <param name="date">The 7.0 date, from date.ged where it has one.</param>
    /// <param name="expected">The calendar of the first date.</param>
    [Theory]
    [InlineData("_ROMAN 71", GedcomDateType.Roman)]
    [InlineData("ABT _ROMAN 71", GedcomDateType.Roman)]
    [InlineData("_UNKNOWN 87", GedcomDateType.Unknown)]
    [InlineData("BEF _UNKNOWN 5 _MONTH 26", GedcomDateType.Unknown)]
    public void Roman_and_unknown_extension_calendars_are_read(string date, GedcomDateType expected)
    {
        var path = files.Write(Gedcom7Birth("2 DATE " + date));

        var calendar = BirthDate(path).DateType;

        Assert.Equal(expected, calendar);
    }

    /// <summary>
    /// A calendar named by any other extension tag (<c>calendar = ... / extTag</c>) is one the library doesn't know,
    /// so the date isn't read as Gregorian.
    /// </summary>
    /// <param name="date">The 7.0 date, from extensions.ged.</param>
    [Theory]
    [InlineData("_CALENDAR 8 _MONTH 190 _EPOCH")]
    [InlineData("_CAL2 23 _MON2 88 _EP2")]
    public void Other_extension_calendar_is_read_as_unknown(string date)
    {
        var path = files.Write(Gedcom7Birth("2 DATE " + date));

        var calendar = BirthDate(path).DateType;

        Assert.Equal(GedcomDateType.Unknown, calendar);
    }

    /// <summary>
    /// A date in an extension calendar, or with an extension month, can't be converted, so it has no DateTime, as for
    /// the other calendars the library can't convert.
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    [Theory]
    [InlineData("_ROMAN 71")]
    [InlineData("_UNKNOWN 87")]
    [InlineData("_CALENDAR 8 _MONTH 190 _EPOCH")]
    [InlineData("1 _MON 1900")]
    [InlineData("BET FRENCH_R 2 _JOUR 8 AND _CALENDRIER 4 COMP 8")]
    public void Date_in_an_extension_calendar_or_month_has_no_first_date_time(string date)
    {
        var path = files.Write(Gedcom7Birth("2 DATE " + date));

        var dateTime = BirthDate(path).DateTime1;

        Assert.Null(dateTime);
    }

    /// <summary>
    /// A year in an extension calendar isn't read as a Gregorian year, so it has no end either.
    /// </summary>
    [Fact]
    public void Date_in_an_extension_calendar_has_no_second_date_time()
    {
        var path = files.Write(Gedcom7Birth("2 DATE _ROMAN 71"));

        var dateTime = BirthDate(path).DateTime2;

        Assert.Null(dateTime);
    }

    /// <summary>
    /// A date in an extension calendar keeps its text.
    /// </summary>
    [Fact]
    public void Date_in_an_extension_calendar_keeps_its_text()
    {
        var path = files.Write(Gedcom7Birth("2 DATE _CALENDAR 8 _MONTH 190 _EPOCH"));

        var text = BirthDate(path).Period;

        Assert.Equal("_CALENDAR 8 _MONTH 190 _EPOCH", text);
    }

    /// <summary>
    /// A 7.0 _ROMAN date is saved in 5.5.1 with the ROMAN escape it came from.
    /// </summary>
    [Fact]
    public void Roman_extension_calendar_is_saved_with_its_escape()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Birth("2 DATE _ROMAN 71"))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 DATE @#DROMAN@ 71", File.ReadAllLines(output));
    }

    /// <summary>
    /// A date in another extension calendar is saved with its text, and no 5.5.1 escape in front of it.
    /// </summary>
    [Fact]
    public void Other_extension_calendar_is_saved_with_its_text()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Birth("2 DATE _CAL2 23 _MON2 88 _EP2"))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 DATE _CAL2 23 _MON2 88 _EP2", File.ReadAllLines(output));
    }

    /// <summary>
    /// A Hebrew year outside the years .NET's Hebrew calendar converts (5343 to 5999), such as those in date.ged, is
    /// read with no DateTime rather than stopping the read.
    /// </summary>
    /// <param name="date">The 7.0 date, from date.ged.</param>
    [Theory]
    [InlineData("HEBREW 8")]
    [InlineData("HEBREW 26 TVT 27")]
    public void Hebrew_date_outside_the_years_net_converts_has_no_date_time(string date)
    {
        var path = files.Write(Gedcom7Birth("2 DATE " + date));

        var dateTime = BirthDate(path).DateTime1;

        Assert.Null(dateTime);
    }

    /// <summary>
    /// GEDCOM numbers the Hebrew months TSH to ELL 1 to 13 in every year (https://gedcom.io/terms/v7/cal-HEBREW), but a
    /// common year, such as 5785, has no Adar I, so ADS is its Adar and an ADR there is read as that Adar, as cal-HEBREW
    /// recommends. The expected dates are those the Hebcal converter gives (https://www.hebcal.com/converter).
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    /// <param name="year">The Gregorian year of the first day.</param>
    /// <param name="month">The Gregorian month of the first day.</param>
    /// <param name="day">The Gregorian day of the first day.</param>
    [Theory]
    [InlineData("HEBREW 1 SHV 5785", 2025, 1, 30)]
    [InlineData("HEBREW 1 ADR 5785", 2025, 3, 1)]
    [InlineData("HEBREW 1 ADS 5785", 2025, 3, 1)]
    [InlineData("HEBREW 1 NSN 5785", 2025, 3, 30)]
    [InlineData("HEBREW 1 ELL 5785", 2025, 8, 25)]
    [InlineData("HEBREW 1 ADR 5784", 2024, 2, 10)]
    [InlineData("HEBREW 1 ADS 5784", 2024, 3, 11)]
    [InlineData("HEBREW 1 NSN 5784", 2024, 4, 9)]
    [InlineData("HEBREW 1 ELL 5784", 2024, 9, 4)]
    [InlineData("ABT HEBREW ADS 5785", 2025, 3, 1)]
    public void Hebrew_month_is_read_as_that_month(string date, int year, int month, int day)
    {
        var path = files.Write(Gedcom7Birth("2 DATE " + date));

        var dateTime = BirthDate(path).DateTime1;

        Assert.Equal(new DateTime(year, month, day), dateTime);
    }

    /// <summary>
    /// A day past the end of a Hebrew month is read as its last day, as for other calendars, in a leap year's 13th month
    /// too: Elul has 29 days, and 29 ELL 5784 is 2 October 2024 (https://www.hebcal.com/converter).
    /// </summary>
    [Fact]
    public void Day_past_the_end_of_a_leap_year_elul_is_its_last_day()
    {
        var path = files.Write(Gedcom7Birth("2 DATE HEBREW 30 ELL 5784"));

        var dateTime = BirthDate(path).DateTime1;

        Assert.Equal(new DateTime(2024, 10, 2), dateTime);
    }

    /// <summary>
    /// A Hebrew month in the second date of a range is read as that month: 29 ELL 5785 is 22 September 2025, the day
    /// before 1 TSH 5786 (https://www.hebcal.com/converter).
    /// </summary>
    [Fact]
    public void Hebrew_month_in_the_second_date_is_read_as_that_month()
    {
        var path = files.Write(Gedcom7Birth("2 DATE BET HEBREW 1 TSH 5785 AND HEBREW 29 ELL 5785"));

        var dateTime = BirthDate(path).DateTime2;

        Assert.Equal(new DateTime(2025, 9, 22), dateTime);
    }

    /// <summary>
    /// A 5.5.1 Hebrew date is read with the same month numbers: 1 NSN 5785 is 30 March 2025
    /// (https://www.hebcal.com/converter).
    /// </summary>
    [Fact]
    public void Gedcom551_hebrew_month_is_read_as_that_month()
    {
        var path = files.Write(Birth("2 DATE @#DHEBREW@ 1 NSN 5785"));

        var dateTime = BirthDate(path).DateTime1;

        Assert.Equal(new DateTime(2025, 3, 30), dateTime);
    }

    private static IEnumerable<string> Gedcom7Birth(params string[] dateLines)
    {
        return Gedcom7SpecTests.Gedcom7Files.Gedcom7(["0 @I1@ INDI", "1 NAME Jan /Roe/", "1 BIRT", .. dateLines]);
    }

    private static IEnumerable<string> Birth(params string[] dateLines)
    {
        return TempGedcomFiles.Gedcom("UTF-8", ["0 @I1@ INDI", "1 NAME Jan /Roe/", "1 BIRT", .. dateLines]);
    }

    private static GedcomDate BirthDate(string path)
    {
        return GedcomRecordReader.CreateReader(path).Database.Individuals.Single().Events.Single().Date;
    }
}
