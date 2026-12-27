// <copyright file="Gedcom7RecordWithoutIdTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 records that have no cross-reference identifier. In 7.0 a record that nothing
/// points to may leave out its id (gedcom-1-hierarchical-container-format.md), and is still part of the file.
/// 5.5.1 requires one.
/// </summary>
public sealed class Gedcom7RecordWithoutIdTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The lines of a record without an id are read into the record.
    /// </summary>
    [Fact]
    public void Lines_of_a_record_without_an_id_are_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 INDI", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("John /Smith/", reader.Database.Individuals.Single().Names.Single().Name);
    }

    /// <summary>
    /// A record without an id is given one, so the library can hold it and other records can be linked to it.
    /// </summary>
    [Fact]
    public void Record_without_an_id_is_given_an_id()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 INDI", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.False(string.IsNullOrEmpty(reader.Database.Individuals.Single().XRefID));
    }

    /// <summary>
    /// Each id must be unique within a file, so the id a record is given is one no other record has, whether the
    /// file's own ids are kept or replaced.
    /// </summary>
    /// <param name="replaceXRefs">Whether the reader replaces the file's ids.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Record_without_an_id_is_given_an_id_no_other_record_has(bool replaceXRefs)
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 INDI", "0 @I1@ INDI", "0 @INDI1@ INDI", "0 @XREF1@ INDI", "0 INDI"));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs);

        Assert.Equal(5, reader.Database.Individuals.Select(individual => individual.XRefID).Distinct().Count());
    }

    /// <summary>
    /// A record of any kind may leave out its id, and it is written back to 7.0 with its lines.
    /// </summary>
    /// <param name="lines">The record, with a bar between lines.</param>
    /// <param name="expected">A line under the record, as it must be written.</param>
    [Theory]
    [InlineData("0 INDI|1 NAME John /Smith/", "1 NAME John /Smith/")]
    [InlineData("0 FAM|1 NCHI 2", "1 NCHI 2")]
    [InlineData("0 OBJE|1 FILE photo.jpg|2 FORM image/jpeg", "1 FILE photo.jpg")]
    [InlineData("0 REPO|1 NAME Library", "1 NAME Library")]
    [InlineData("0 SNOTE Shared|1 CONT text", "1 CONT text")]
    [InlineData("0 SOUR|1 TITL Letter", "1 TITL Letter")]
    [InlineData("0 SUBM|1 NAME Clerk", "1 NAME Clerk")]
    public void Record_without_an_id_is_written_back_to_gedcom7(string lines, string expected)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines)))).Database;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// 5.5.1 requires every record to have an id, so a record read without one is written to 5.5.1 with the id it
    /// was given.
    /// </summary>
    [Fact]
    public void Record_without_an_id_is_written_to_gedcom551_with_an_id()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7("0 INDI", "1 NAME John /Smith/"))).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains(File.ReadAllLines(output), line => line.StartsWith("0 @", StringComparison.Ordinal) && line.EndsWith("@ INDI", StringComparison.Ordinal));
    }

    /// <summary>
    /// A 5.5.1 file is read as before: a record without an id is reported and dropped.
    /// </summary>
    [Fact]
    public void Record_without_an_id_in_a_gedcom551_file_is_still_dropped()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 INDI", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Database.Individuals);
    }
}
