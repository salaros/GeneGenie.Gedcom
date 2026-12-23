// <copyright file="Gedcom7ChildCountTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Tests a family's NCHI lines. 7.0 allows a family any number of them (FAMILY_ATTRIBUTE_STRUCTURE {0:M}), such as
/// one for each time the children were counted, while the library has a property for one.
/// </summary>
public sealed class Gedcom7ChildCountTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Every count comes back, with the lines under it. The property holds one that is more than none.
    /// </summary>
    /// <param name="counts">The NCHI lines, with a bar between lines.</param>
    [Theory]
    [InlineData("1 NCHI 3|2 DATE 1900|1 NCHI 4|2 DATE 1910|2 HUSB|3 AGE 40y")]
    [InlineData("1 NCHI 3|1 NCHI 3")]
    [InlineData("1 NCHI 0")]
    [InlineData("1 NCHI 0|2 DATE 1900|1 NCHI 4")]
    public void Every_number_of_children_is_written_back(string counts)
    {
        string[] family = ["0 @F1@ FAM", .. Gedcom7Files.Lines(counts)];

        var written = Gedcom7Output.FromGedcom7(files, [], family);

        Assert.Equal(family, Gedcom7Output.Structure(written, "0 @F1@ FAM"));
    }

    /// <summary>
    /// The property holds the first count, as the first of several is the preferred one.
    /// </summary>
    [Fact]
    public void Number_of_children_is_the_first_given()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 NCHI 3", "1 NCHI 4"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(3, reader.Database.Families.Single().NumberOfChildren);
    }

    /// <summary>
    /// A 5.5.1 file keeps a count that isn't a number, which some programs write, and one of no children.
    /// </summary>
    /// <param name="count">The NCHI line.</param>
    [Theory]
    [InlineData("1 NCHI three")]
    [InlineData("1 NCHI 0")]
    public void Count_the_property_cannot_hold_is_written_back_to_gedcom_5_5_1(string count)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", count));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @F1@ FAM", count], Gedcom7Output.Structure(written, "0 @F1@ FAM"));
    }

    /// <summary>
    /// A count read as none, or as text, gives way to one set in code.
    /// </summary>
    [Fact]
    public void Count_set_in_code_replaces_the_one_read_as_none()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 NCHI 0"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        database.Families.Single().NumberOfChildren = 2;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NCHI 2"], written.Where(line => line.StartsWith("1 NCHI")));
    }

    /// <summary>
    /// NCHI and NMR are whole numbers in 7.0 (payloads.tsv: xsd:nonNegativeInteger), so anything else is written as a
    /// FACT, whose payload is text, with a TYPE that says what it counts.
    /// </summary>
    /// <param name="record">The 5.5.1 record, with a bar between lines.</param>
    /// <param name="expected">The 7.0 record, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NCHI three|2 DATE 1900", "0 @I1@ INDI|1 FACT three|2 TYPE Number of children|2 DATE 1900")]
    [InlineData("0 @I1@ INDI|1 NCHI|2 DATE 1900", "0 @I1@ INDI|1 FACT|2 TYPE Number of children|2 DATE 1900")]
    [InlineData("0 @I1@ INDI|1 NMR twice|2 TYPE In church", "0 @I1@ INDI|1 FACT twice|2 TYPE Number of marriages (In church)")]
    [InlineData("0 @I1@ INDI|1 NCHI 3|1 NMR 0", "0 @I1@ INDI|1 NCHI 3|1 NMR 0")]
    [InlineData("0 @F1@ FAM|1 NCHI three", "0 @F1@ FAM|1 FACT three|2 TYPE Number of children")]
    public void Count_that_is_not_a_number_is_written_as_a_fact(string record, string expected)
    {
        var lines = Gedcom7Files.Lines(record);

        var written = Gedcom7Output.FromGedcom551(files, lines);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, lines[0]));
    }

    /// <summary>
    /// The property holds the first number above none, whatever is read before it.
    /// </summary>
    /// <param name="familyLines">The family's lines, separated by a bar.</param>
    /// <param name="expected">The number.</param>
    [Theory]
    [InlineData("1 NCHI 0|2 DATE 1900|1 NCHI 4", 4)]
    [InlineData("1 NCHI three|1 NCHI 3|1 NCHI 5", 3)]
    [InlineData("1 NCHI many|1 NCHI 0", 0)]
    public void Number_of_children_is_the_first_above_none(string familyLines, int expected)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(["0 @F1@ FAM", .. familyLines.Split('|')]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected, reader.Database.Families.Single().NumberOfChildren);
    }

    /// <summary>
    /// 5.5.1 has nothing under a family's NCHI, so what 7.0 has there is left out for every NCHI. An extension stays.
    /// </summary>
    [Fact]
    public void Number_of_children_is_written_to_gedcom551_without_what_only_7_0_has_under_it()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 NCHI 0", "2 TYPE Baptised", "1 NCHI 3", "2 DATE 1900", "1 NCHI 4", "2 DATE 1910", "2 HUSB", "3 AGE 40y", "2 _X y"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @F1@ FAM", "1 NCHI 0", "1 NCHI 3", "1 NCHI 4", "2 _X y"], Gedcom7Output.Structure(written, "0 @F1@ FAM"));
    }

    /// <summary>
    /// CONT is part of the line above it and comes before any substructure (gedcom-1-hierarchical-container-format.md,
    /// Lines), so what the 7.0 writer adds goes after it.
    /// </summary>
    /// <param name="recordLines">The 5.5.1 record, lines separated by a bar.</param>
    /// <param name="expected">The 7.0 structure, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 NCHI three|2 CONT or four", "1 FACT three|2 CONT or four|2 TYPE Number of children")]
    [InlineData("0 @I1@ INDI|1 CONF|2 AGE young|3 CONT or not", "1 CONF|2 AGE|3 PHRASE young|4 CONT or not")]
    [InlineData("0 @I1@ INDI|1 BAPL text|2 CONT more", "1 BAPL|2 NOTE text|3 CONT more")]
    public void Continuation_line_stays_right_after_its_text(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }
}
