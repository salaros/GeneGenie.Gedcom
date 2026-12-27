// <copyright file="GedcomMalformedLineTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests that a line that breaks GEDCOM's grammar, as in a file that was cut off or joined to another, is reported and never
/// throws, hangs or gives a file that can't be read.
/// </summary>
public sealed class GedcomMalformedLineTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A line with an id needs a tag, and a value can't start with a control character.
    /// </summary>
    /// <param name="line">The line.</param>
    [Theory]
    [InlineData("0 @I2@")]
    [InlineData("0 @I2@ ")]
    [InlineData("1 OCCU \u0007b")]
    [InlineData("1 OCCU \fb")]
    [InlineData("2 CONT \u0007b")]
    public void Line_that_cannot_be_read_is_reported(string line)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NOTE a", line));

        var warnings = GedcomRecordReader.CreateReader(path).Warnings;

        Assert.Contains(warnings, warning => (warning.Code, warning.LineNumber) == (GedcomReaderWarningCode.ParseError, 8));
    }

    /// <summary>
    /// A line with only a level says nothing, so it is reported and the rest of the file is read.
    /// </summary>
    /// <param name="line">The line.</param>
    [Theory]
    [InlineData("1")]
    [InlineData("1 ")]
    [InlineData("  2  ")]
    public void Line_with_only_a_level_is_skipped(string line)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", line, "1 SEX M"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal((GedcomReaderWarningCode.UnknownTag, 7, GedcomSex.Male), (reader.Warnings.Single().Code, reader.Warnings.Single().LineNumber, reader.Database.Individuals.Single().Sex));
    }

    /// <summary>
    /// Two files joined into one have two headers. The first is the file's, and the second is reported.
    /// </summary>
    [Fact]
    public void Second_header_is_reported()
    {
        string[] secondFile = ["0 HEAD", "1 SOUR Y", "2 VERS 1", "1 CHAR ANSEL", "0 @I1@ INDI"];
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", secondFile));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([(GedcomReaderWarningCode.UnknownTag, 6)], reader.Warnings.Select(warning => (warning.Code, warning.LineNumber)));
    }

    /// <summary>
    /// A line whose level skips one is under the line before it, and so is the next with its level.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The record in the 5.5.1 file.</param>
    /// <param name="expectedInGedcom7">The record in the 7.0 file.</param>
    [Theory]
    [InlineData("0 @L1@ _LOC|2 _X a|2 _Y b|1 _Z c", "0 @L1@ _LOC|1 _X a|1 _Y b|1 _Z c", "0 @L1@ _LOC|1 _X a|1 _Y b|1 _Z c")]
    [InlineData("0 @L1@ _LOC|1 NAME a|3 _X b|2 _Y c", "0 @L1@ _LOC|1 NAME a|2 _X b|2 _Y c", "0 @L1@ _LOC|1 NAME a|2 _X b|2 _Y c")]
    [InlineData("0 @U1@ SUBM|1 NAME q|1 SOUR abc|2 CONT second|3 CONT x|4 CREM en", "0 @U1@ SUBM|1 NAME q|1 SOUR abc|2 CONT second|3 CONT x|4 CREM en", "0 @U1@ SUBM|1 NAME q|1 _SOUR abc|2 CONT second|2 CONT x|2 CREM en")]
    public void Line_with_a_level_too_deep_goes_under_the_line_before_it(string recordLines, string expected, string expectedInGedcom7)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        var record = recordLines.Split('|')[0];

        var written = Gedcom7Output.Structure(Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database), record);
        var writtenAsGedcom7 = Gedcom7Output.Structure(Gedcom7Output.FromDatabase(files, database), record);

        Assert.Equal((expected, expectedInGedcom7), (string.Join('|', written), string.Join('|', writtenAsGedcom7)));
    }

    /// <summary>
    /// The trailer has nothing on it or under it, so anything there is reported.
    /// </summary>
    /// <param name="trailer">The trailer and what follows, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 TRLR x")]
    [InlineData("0 TRLR|1 NAME abc|2 GIVN a")]
    public void Lines_of_the_trailer_are_reported(string trailer)
    {
        var path = files.Write(["0 HEAD", "1 GEDC", "2 VERS 5.5.1", "0 @I1@ INDI", .. trailer.Split('|')]);

        var warnings = GedcomRecordReader.CreateReader(path).Warnings;

        Assert.Single(warnings);
    }
}
