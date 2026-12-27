// <copyright file="Gedcom7EmptyStructureWarningTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Tests that the reader warns about a substructure of a GEDCOM 7.0 file that has neither a payload nor
/// substructures, which 7.0 doesn't allow ("A structure must have either a non-empty payload or at least 1
/// substructure", gedcom-1-hierarchical-container-format.md) and which the 7.0 writer leaves out. 5.5.1 allows such
/// a line, so a 5.5.1 file gets no warning.
/// </summary>
public sealed class Gedcom7EmptyStructureWarningTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An empty structure in a 7.0 file is reported on its own line, so the person who made the file can find what
    /// the 7.0 writer leaves out.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="emptyLine">The empty structure's line.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEAT", "1 DEAT")]
    [InlineData("0 @I1@ INDI|1 BIRT|1 NAME John /Smith/", "1 BIRT")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC|2 DATE 1900", "2 PLAC")]
    [InlineData("0 @F1@ FAM|1 MARR|0 @I1@ INDI", "1 MARR")]
    [InlineData("0 @I1@ INDI|1 _EXT", "1 _EXT")]
    public void Empty_structure_in_a_gedcom7_file_is_reported_on_its_line(string recordLines, string emptyLine)
    {
        var file = Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines)).ToList();
        var lineNumber = file.IndexOf(emptyLine) + 1;
        var path = files.Write(file);

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue && warning.LineNumber == lineNumber);
    }

    /// <summary>
    /// A record with nothing under it is valid, as FamilySearch's own xref.ged shows, and a structure with a payload or
    /// a substructure is too, so neither is reported.
    /// </summary>
    [Fact]
    public void Record_with_nothing_under_it_is_not_reported()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 DEAT Y", "1 BIRT", "2 DATE 1900", "0 @I2@ INDI"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// An empty structure the reader already reports, such as an empty NOTE, gets no second warning.
    /// </summary>
    [Fact]
    public void Empty_note_is_reported_once()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NOTE", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Single(reader.Warnings);
    }

    /// <summary>
    /// 5.5.1 allows a line with no value and nothing under it, such as an event with no details, so a 5.5.1 file
    /// gets no warning for one.
    /// </summary>
    [Fact]
    public void Empty_structure_in_a_gedcom551_file_is_not_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 DEAT", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }
}
