// <copyright file="GedcomDeepLineTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the lines two or more levels under a 5.5.1 record that the library has no property for. None of them may be lost
/// without a warning: a custom tag is kept with the value it is under, and any other line is reported as dropped.
/// </summary>
public sealed class GedcomDeepLineTest : IDisposable
{
    private readonly TempGedcomFiles files = new();
    private string[] linesRead;

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A tag the reader doesn't know is reported once, wherever it is, and nothing else is.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar, the last of which has the unknown tag.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 REFN 7|2 FOO x")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 FOO x")]
    [InlineData("0 @F1@ FAM|1 MARR Y|2 HUSB|3 FOO x")]
    [InlineData("0 @F1@ FAM|1 MARR Y|2 HUSB|3 AGE 42y|4 FOO x")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT SUBMITTED|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 SEX M|2 FOO x")]
    [InlineData("0 @I2@ INDI|1 REFN 7|2 FOO x")]
    [InlineData("0 @I2@ INDI|1 NOTE @N1@|2 SOUR @S1@")]
    [InlineData("0 @I2@ INDI|1 NAME Ann /Smith/|2 GIVN Ann|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 NAME Ann /Smith/|2 ROMN Ann|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 DATE 1900|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 TYPE t|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 ADDR a|3 CITY b|4 FOO x")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 PLAC Leeds|3 FORM City|4 FOO x")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 PLAC Leeds|3 MAP|4 FOO x")]
    [InlineData("0 @I2@ INDI|1 ADOP|2 FAMC @F2@|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 PAGE 1|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 DATA|3 FOO x")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 DATA|3 TEXT t|4 FOO x")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 DATA|3 WWW w|4 FOO x")]
    [InlineData("0 @I2@ INDI|1 CHAN|2 FOO x")]
    [InlineData("0 @I2@ INDI|1 CHAN|2 DATE 1 JAN 2000|3 FOO x")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FOO x")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|3 FOO x")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|3 CONT x")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|1 RIN 7|2 FOO x")]
    [InlineData("0 @N2@ NOTE Text|1 REFN 7|2 FOO x")]
    [InlineData("0 @R1@ REPO|1 NAME n|1 ADDR a|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 TITL t|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 AUTH t|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 PUBL t|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 TEXT t|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 ABBR t|2 FOO x")]
    [InlineData("0 @S2@ SOUR|1 DATA|2 EVEN BIRT|3 FOO x")]
    [InlineData("0 @S2@ SOUR|1 REPO @R2@|2 CALN 1|3 FOO x")]
    [InlineData("0 @U2@ SUBM|1 NAME Bob|2 FOO x")]
    [InlineData("0 @U2@ SUBM|1 NAME Bob|1 ADDR a|2 FOO x")]
    public void Unknown_tag_deeper_in_a_record_is_reported(string recordLines)
    {
        var lines = recordLines.Split('|');
        var reader = Read(lines);

        var reported = reader.Warnings.Select(warning => (warning.Code, linesRead[warning.LineNumber - 1]));

        Assert.Equal([(GedcomReaderWarningCode.UnknownTag, lines[^1])], reported);
    }

    /// <summary>
    /// The lines under a tag that is reported are dropped with it, so they have no warning of their own.
    /// </summary>
    /// <param name="reportedLine">The line that is reported, which has another under it.</param>
    [Theory]
    [InlineData("3 FOO x")]
    [InlineData("3 TIME 10:00")]
    public void Line_under_an_unknown_tag_is_not_reported_too(string reportedLine)
    {
        var reader = Read("0 @I2@ INDI", "1 BIRT", "2 DATE 1900", reportedLine, "4 BAR y");

        var reported = reader.Warnings.Select(warning => (warning.Code, linesRead[warning.LineNumber - 1]));

        Assert.Equal([(GedcomReaderWarningCode.UnknownTag, reportedLine)], reported);
    }

    /// <summary>
    /// A custom tag, which 5.5.1 allows anywhere, is written back under the value it was read under, with its own lines.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _X a|3 _Y b")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 DATE 1900|3 _X a|4 _Y b")]
    [InlineData("0 @I2@ INDI|1 BIRT|2 PLAC Leeds|3 MAP|4 LATI N1|4 LONG E1|4 _X a")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 PAGE 1|3 _X a|4 FOO b")]
    [InlineData("0 @S2@ SOUR|1 TITL t|2 _X a")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|3 _X a")]
    public void Custom_tag_under_a_value_is_written_back(string recordLines)
    {
        var expected = recordLines.Split('|');
        var database = Read(expected).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(lines, expected[0]));
    }

    /// <summary>
    /// A custom tag under a line that has nothing to keep it with is reported once, whatever is under it.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar, with the custom tag in the one before the last.</param>
    [Theory]
    [InlineData("0 @I2@ INDI|1 SEX M|2 _X a|3 FOO b")]
    [InlineData("0 @I2@ INDI|1 SOUR @S1@|2 QUAY 1|3 _X a|4 DATE 1900")]
    [InlineData("0 HEAD|1 SOUR MyApp|2 _TREE a|3 RIN 5")]
    public void Custom_tag_that_cannot_be_kept_is_reported(string recordLines)
    {
        var lines = recordLines.Split('|');
        var reader = Read(lines);

        var reported = reader.Warnings.Select(warning => (warning.Code, linesRead[warning.LineNumber - 1]));

        Assert.Equal([(GedcomReaderWarningCode.UnknownTag, lines[^2])], reported);
    }

    /// <summary>
    /// The custom tags the reader does read under a value are read, not kept or reported.
    /// </summary>
    [Fact]
    public void Custom_tags_the_reader_reads_have_no_warnings()
    {
        var reader = Read("0 @F1@ FAM", "1 CHIL @I1@", "2 _FREL Natural", "2 _MREL Adopted", "0 @M1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "2 _PRIM Y");

        var warnings = reader.Warnings;

        Assert.Empty(warnings);
    }

    /// <summary>
    /// 5.5.1 allows an address three of each kind of contact, but some files have more. The further ones are written
    /// back after them.
    /// </summary>
    /// <param name="tag">The contact's tag.</param>
    [Theory]
    [InlineData("PHON")]
    [InlineData("EMAIL")]
    [InlineData("FAX")]
    [InlineData("WWW")]
    public void Fourth_contact_is_written_back(string tag)
    {
        string[] contacts = [$"1 {tag} a", $"1 {tag} b", $"1 {tag} c", $"1 {tag} d", $"1 {tag} e"];
        var database = Read(["0 @R1@ REPO", "1 NAME n", "1 ADDR x", .. contacts]).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(contacts, lines.Where(line => line.StartsWith($"1 {tag} ", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A date's PHRASE, which only 7.0 has, is read from a 5.5.1 file into the date, so it isn't reported.
    /// </summary>
    [Fact]
    public void Date_phrase_that_is_read_has_no_warning()
    {
        var reader = Read("0 @I2@ INDI", "1 BIRT", "2 DATE 27 MAR 2022", "3 PHRASE Afternoon");

        var warnings = reader.Warnings;

        Assert.Empty(warnings);
    }

    private GedcomRecordReader Read(params string[] recordLines)
    {
        string[] header = recordLines[0] == "0 HEAD" ? [] : ["0 HEAD", "1 SOUR MyApp"];
        string[] headerLines = recordLines[0] == "0 HEAD" ? recordLines : [];
        linesRead =
        [
            .. header, .. headerLines, "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 SUBM @U1@", "0 @U1@ SUBM", "1 NAME Bob",
            .. headerLines.Length > 0 ? [] : recordLines, "0 @I1@ INDI", "0 @F2@ FAM", "0 @N1@ NOTE Shared", "0 @S1@ SOUR", "1 TITL Title", "0 @R2@ REPO", "1 NAME r",
            "0 TRLR",
        ];

        return GedcomRecordReader.CreateReader(files.Write(linesRead), replaceXRefs: false);
    }
}
