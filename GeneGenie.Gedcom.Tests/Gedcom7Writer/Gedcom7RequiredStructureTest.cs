// <copyright file="Gedcom7RequiredStructureTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes every substructure GEDCOM 7.0 requires ({1:1} or {1:M} in
/// cardinalities.tsv), with a neutral placeholder where the 5.5.1 data has no value for it.
/// </summary>
public sealed class Gedcom7RequiredStructureTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// ASSO requires a ROLE, so an association with no RELA gets ROLE OTHER.
    /// </summary>
    [Fact]
    public void Association_without_a_relation_is_written_with_role_other()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 ASSO @I2@", "0 @I2@ INDI");

        Assert.Equal(["1 ASSO @I2@", "2 ROLE OTHER"], Gedcom7Output.Structure(lines, "1 ASSO @I2@"));
    }

    /// <summary>
    /// FACT, IDNO and EVEN, of an individual or a family, require a TYPE, so one with no TYPE gets a placeholder
    /// that names what it is.
    /// </summary>
    /// <param name="recordLines">The 5.5.1 record, lines separated by |.</param>
    /// <param name="firstLine">The structure's first line.</param>
    /// <param name="expected">The structure expected in the 7.0 output, lines separated by |.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FACT Blue eyes", "1 FACT Blue eyes", "1 FACT Blue eyes|2 TYPE Fact")]
    [InlineData("0 @I1@ INDI|1 IDNO 123", "1 IDNO 123", "1 IDNO 123|2 TYPE Identification number")]
    [InlineData("0 @I1@ INDI|1 EVEN|2 DATE 1900", "1 EVEN", "1 EVEN|2 TYPE Event|2 DATE 1900")]
    [InlineData("0 @F1@ FAM|1 EVEN|2 DATE 1900", "1 EVEN", "1 EVEN|2 TYPE Event|2 DATE 1900")]
    public void Structure_without_a_type_gets_a_placeholder_type(string recordLines, string firstLine, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));

        Assert.Equal(Gedcom7SpecTests.Gedcom7Files.Lines(expected), Gedcom7Output.Structure(lines, firstLine));
    }

    /// <summary>
    /// A family FACT kept from a 7.0 file that has no TYPE gets the same placeholder as an individual's.
    /// </summary>
    [Fact]
    public void Gedcom7_family_fact_without_a_type_gets_a_placeholder_type()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @F1@ FAM", "1 FACT Farmers");

        Assert.Equal(["1 FACT Farmers", "2 TYPE Fact"], Gedcom7Output.Structure(lines, "1 FACT Farmers"));
    }

    /// <summary>
    /// A TYPE that is there is kept, with no placeholder beside it.
    /// </summary>
    [Fact]
    public void Type_that_is_given_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 IDNO 123", "2 TYPE Passport");

        Assert.Equal(["1 IDNO 123", "2 TYPE Passport"], Gedcom7Output.Structure(lines, "1 IDNO 123"));
    }

    /// <summary>
    /// An ordinance's STAT requires a DATE, so a status with none gets the ordinance's own date.
    /// </summary>
    [Fact]
    public void Ordinance_status_without_a_date_gets_the_ordinance_date()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 DATE 1 JAN 1900", "2 STAT COMPLETED");

        Assert.Equal(["1 SLGS", "2 DATE 1 JAN 1900", "2 STAT COMPLETED", "3 DATE 1 JAN 1900"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// When neither the status nor the ordinance has a date, the status is left out and a NOTE gives it instead.
    /// </summary>
    [Fact]
    public void Ordinance_status_with_no_date_at_all_is_written_as_a_note()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 STAT COMPLETED");

        Assert.Equal(["1 SLGS", "2 NOTE Status: COMPLETED"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// A status's DATE is an exact date (DATE-exact), so an ordinance date that isn't exact can't stand in for it,
    /// and the status is written as a NOTE.
    /// </summary>
    [Fact]
    public void Ordinance_status_is_written_as_a_note_when_the_ordinance_date_is_not_exact()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 DATE ABT 1900", "2 STAT COMPLETED");

        Assert.Equal(["1 SLGS", "2 DATE ABT 1900", "2 NOTE Status: COMPLETED"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// The status's copy of the ordinance date is an exact date, so it has no PHRASE even where the ordinance's date
    /// keeps its 5.5.1 wording in one.
    /// </summary>
    [Fact]
    public void Ordinance_date_given_to_the_status_has_no_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 DATE 1 January 1900", "2 STAT COMPLETED");

        Assert.Equal(["2 STAT COMPLETED", "3 DATE 1 JAN 1900"], Gedcom7Output.Structure(lines, "2 STAT COMPLETED"));
    }

    /// <summary>
    /// An ordinance date that names the Gregorian calendar is still a day, month and year in that calendar, so the
    /// status gets it as an exact date (grammar.abnf, DateExact), which names no calendar.
    /// </summary>
    [Fact]
    public void Ordinance_date_that_names_the_gregorian_calendar_is_given_to_the_status_without_it()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 DATE @#DGREGORIAN@ 1 JAN 1900", "2 STAT COMPLETED");

        Assert.Equal(["2 STAT COMPLETED", "3 DATE 1 JAN 1900"], Gedcom7Output.Structure(lines, "2 STAT COMPLETED"));
    }

    /// <summary>
    /// A status with its own date keeps it.
    /// </summary>
    [Fact]
    public void Ordinance_status_with_a_date_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 SLGS", "2 DATE 1 JAN 1900", "2 STAT COMPLETED", "3 DATE 2 JAN 1950");

        Assert.Equal(["1 SLGS", "2 DATE 1 JAN 1900", "2 STAT COMPLETED", "3 DATE 2 JAN 1950"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// An individual ordinance kept from a 7.0 file whose STAT has no DATE is written the same way.
    /// </summary>
    /// <param name="ordinance">The ordinance's lines, separated by |.</param>
    /// <param name="expected">The ordinance expected in the output, lines separated by |.</param>
    [Theory]
    [InlineData("1 BAPL|2 DATE 1 JAN 1999|2 STAT COMPLETED", "1 BAPL|2 DATE 1 JAN 1999|2 STAT COMPLETED|3 DATE 1 JAN 1999")]
    [InlineData("1 INIL|2 STAT COMPLETED", "1 INIL|2 NOTE Status: COMPLETED")]
    public void Gedcom7_individual_ordinance_status_without_a_date_is_written_the_same_way(string ordinance, string expected)
    {
        var expectedLines = Gedcom7SpecTests.Gedcom7Files.Lines(expected);

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. Gedcom7SpecTests.Gedcom7Files.Lines(ordinance)]);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(lines, expectedLines[0]));
    }

    /// <summary>
    /// MAP requires both LATI and LONG, so a map with one of them is left out and a NOTE under the place gives the
    /// coordinate instead.
    /// </summary>
    /// <param name="coordinate">The map's one coordinate line.</param>
    /// <param name="note">The NOTE expected under the place.</param>
    [Theory]
    [InlineData("4 LATI N1.5", "3 NOTE Latitude: N1.5")]
    [InlineData("4 LONG E1.5", "3 NOTE Longitude: E1.5")]
    public void Map_with_only_one_coordinate_is_written_as_a_note(string coordinate, string note)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 PLAC Home", "3 MAP", coordinate);

        Assert.Equal(["2 PLAC Home", note], Gedcom7Output.Structure(lines, "2 PLAC Home"));
    }

    /// <summary>
    /// A map with neither coordinate is not written, as MAP with no LATI and LONG would be invalid.
    /// </summary>
    [Fact]
    public void Map_with_no_coordinate_is_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 PLAC Home", "3 MAP");

        Assert.Equal(["2 PLAC Home"], Gedcom7Output.Structure(lines, "2 PLAC Home"));
    }

    /// <summary>
    /// A map with both coordinates is kept as it is.
    /// </summary>
    [Fact]
    public void Map_with_both_coordinates_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 PLAC Home", "3 MAP", "4 LATI N1.5", "4 LONG E1.5");

        Assert.Equal(["2 PLAC Home", "3 MAP", "4 LATI N1.5", "4 LONG E1.5"], Gedcom7Output.Structure(lines, "2 PLAC Home"));
    }

    /// <summary>
    /// A repository record requires a NAME, so one with none gets the placeholder the writers already give a
    /// submitter.
    /// </summary>
    [Fact]
    public void Repository_without_a_name_gets_a_placeholder_name()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @R1@ REPO", "1 ADDR Main Street");

        Assert.Equal(["0 @R1@ REPO", "1 NAME Unknown", "1 ADDR Main Street"], Gedcom7Output.Structure(lines, "0 @R1@ REPO"));
    }

    /// <summary>
    /// A submitter record requires a NAME, and one with none gets a placeholder.
    /// </summary>
    [Fact]
    public void Submitter_without_a_name_gets_a_placeholder_name()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM");

        Assert.Equal(["0 @U1@ SUBM", "1 NAME Unknown"], Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A FILE requires a FORM holding a media type, so a file with no format gets application/octet-stream, the
    /// media type of arbitrary data (RFC 2046 section 4.5.1), not the 5.5.1 writer's Unknown.
    /// </summary>
    [Fact]
    public void File_without_a_format_gets_the_media_type_of_arbitrary_data()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE photo.jpg");

        Assert.Equal(["1 FILE photo.jpg", "2 FORM application/octet-stream"], Gedcom7Output.Structure(lines, "1 FILE photo.jpg"));
    }

    /// <summary>
    /// A format another program wrote as unknown, in any case, says the same as the 5.5.1 writer's Unknown, so the
    /// file gets the media type of arbitrary data, not application/x-unknown.
    /// </summary>
    /// <param name="format">The 5.5.1 FORM.</param>
    [Theory]
    [InlineData("unknown")]
    [InlineData("UNKNOWN")]
    public void File_with_an_unknown_format_gets_the_media_type_of_arbitrary_data(string format)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE photo.jpg", $"2 FORM {format}");

        Assert.Equal(["1 FILE photo.jpg", "2 FORM application/octet-stream"], Gedcom7Output.Structure(lines, "1 FILE photo.jpg"));
    }

    /// <summary>
    /// A change date requires a DATE, so a CHAN with none is left out.
    /// </summary>
    [Fact]
    public void Change_date_without_a_date_is_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 CHAN", "2 NOTE Changed");

        Assert.DoesNotContain("1 CHAN", lines);
    }

    /// <summary>
    /// HUSB and WIFE under a family event require an AGE, which they are written with.
    /// </summary>
    [Fact]
    public void Spouse_under_a_family_event_is_written_with_the_age()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 MARR", "2 HUSB", "3 AGE 25y", "2 WIFE", "3 AGE 20y");

        Assert.Equal(["1 MARR", "2 HUSB", "3 AGE 25y", "2 WIFE", "3 AGE 20y"], Gedcom7Output.Structure(lines, "1 MARR"));
    }
}
