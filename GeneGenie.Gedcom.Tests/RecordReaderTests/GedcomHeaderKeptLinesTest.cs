// <copyright file="GedcomHeaderKeptLinesTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the lines of a 5.5.1 header (HEADER in 5.5.1) that the library has no property for. They are written back, or a
/// warning says that they aren't.
/// </summary>
public sealed class GedcomHeaderKeptLinesTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The system the file is for, the submission it belongs to, the form of its places and a program's own tags are
    /// written back with the lines under them.
    /// </summary>
    /// <param name="headerLines">The lines under HEAD, separated by a bar.</param>
    [Theory]
    [InlineData("1 DEST ANSTFILE")]
    [InlineData("1 SUBN @N1@")]
    [InlineData("1 PLAC|2 FORM City, County, State")]
    [InlineData("1 _HME @I1@|2 _NOTE Home person|3 _X y")]
    [InlineData("1 FOO Bar|2 BAZ Qux")]
    public void Header_line_without_a_property_is_written_back(string headerLines)
    {
        var expected = headerLines.Split('|');
        var database = Read(expected).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(lines, expected[0]));
    }

    /// <summary>
    /// A 7.0 header has a DEST, a PLAC and extension structures too, but no SUBN.
    /// </summary>
    [Fact]
    public void Header_lines_7_0_has_are_written_to_7_0()
    {
        var database = Read("1 DEST ANSTFILE", "1 SUBN @N1@", "1 PLAC", "2 FORM City, County", "1 _HME @I1@").Database;

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 DEST ANSTFILE", "1 PLAC", "2 FORM City, County", "1 _HME @I1@"], lines.Where(line => line.Contains("DEST") || line.Contains("PLAC") || line.Contains("City") || line.Contains("_HME") || line.Contains("SUBN")));
    }

    /// <summary>
    /// A submitter written in the header, where 5.5.1 has a pointer, becomes a record of its own with every line read.
    /// </summary>
    [Fact]
    public void Submitter_written_in_the_header_keeps_its_name()
    {
        var database = Read("1 SUBM", "2 NAME Ann").Database;

        var name = database.Header.Submitter.Name;

        Assert.Equal("Ann", name);
    }

    /// <summary>
    /// A tag the reader doesn't know deeper in the header is reported as dropped.
    /// </summary>
    /// <param name="headerLines">The lines under HEAD, separated by a bar.</param>
    [Theory]
    [InlineData("1 COPR Someone|2 DATE 19 MAR 2016")]
    [InlineData("1 LANG English|2 NAME foo")]
    [InlineData("1 LANG English|2 TIME foo")]
    [InlineData("1 LANG English|2 CORP foo")]
    [InlineData("1 LANG English|2 DATA foo")]
    [InlineData("1 SOUR MyApp|2 DATA a|2 DATA b")]
    [InlineData("1 SOUR MyApp|2 DATA a|3 DATE 1 JAN 1900|3 DATE 2 JAN 1901")]
    [InlineData("1 SOUR MyApp|2 DATA a|3 COPR c|3 COPR d")]
    [InlineData("1 SOUR MyApp|2 CORP Company|3 FOO Bar")]
    [InlineData("1 SOUR MyApp|2 CORP Company|3 ADDR Street|4 FOO Bar")]
    public void Unknown_tag_deeper_in_the_header_is_reported(string headerLines)
    {
        var reader = Read(headerLines.Split('|'));

        var codes = reader.Warnings.Select(warning => warning.Code);

        Assert.Equal([GedcomReaderWarningCode.UnknownTag], codes);
    }

    /// <summary>
    /// Every line 5.5.1's HEADER has is known, so none of them is reported.
    /// </summary>
    [Fact]
    public void Header_with_every_5_5_1_line_has_no_warnings()
    {
        var reader = Read(
            "1 SOUR MyApp", "2 VERS 1", "2 NAME My App", "2 CORP Company", "3 ADDR Street", "4 CONT Town", "4 ADR1 a", "4 CITY b", "4 STAE c",
            "4 POST d", "4 CTRY e", "3 PHON 1", "3 EMAIL a", "3 FAX 2", "3 WWW w", "2 DATA Census", "3 DATE 1 JAN 1998", "3 COPR Someone",
            "4 CONT else", "1 DEST MyApp", "1 DATE 1 JAN 2000", "2 TIME 10:00", "1 SUBN @N1@", "1 FILE a.ged", "1 COPR Someone", "2 CONT else",
            "1 LANG English", "1 PLAC", "2 FORM City", "1 NOTE Text", "2 CONT more");

        var warnings = reader.Warnings;

        Assert.Empty(warnings);
    }

    private GedcomRecordReader Read(params string[] headerLines)
    {
        string[] file =
        [
            "0 HEAD", .. headerLines, "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "2 VERS 1",
            "0 @I1@ INDI", "0 @N1@ SUBN", "0 TRLR",
        ];

        return GedcomRecordReader.CreateReader(files.Write(file), replaceXRefs: false);
    }
}
