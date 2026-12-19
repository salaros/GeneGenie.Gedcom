// <copyright file="GedcomEmptyNoteTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests that a NOTE with no text is dropped together with the links to it, as the reader's EmptyNoteDropped warning
/// says. A link left behind points to a note record that isn't there, so the 5.5.1 writer would write a pointer to
/// nothing, which GEDCOM 5.5.1 doesn't allow.
/// </summary>
public sealed class GedcomEmptyNoteTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The person keeps no link to an empty note, whether it was written in place or as a record before or after the
    /// pointer to it.
    /// </summary>
    /// <param name="lines">The records, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NOTE")]
    [InlineData("0 @I1@ INDI|1 NOTE ")]
    [InlineData("0 @I1@ INDI|1 NOTE @N1@|0 @N1@ NOTE")]
    [InlineData("0 @N1@ NOTE|0 @I1@ INDI|1 NOTE @N1@")]
    public void Empty_note_leaves_no_link(string lines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", Gedcom7SpecTests.Gedcom7Files.Lines(lines)));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Empty(reader.Database.Individuals.Single().Notes);
    }

    /// <summary>
    /// An event keeps no link to an empty note under it.
    /// </summary>
    [Fact]
    public void Empty_note_under_an_event_leaves_no_link()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 BIRT", "2 DATE 1900", "2 NOTE"));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Empty(reader.Database.Individuals.Single().Events.Single().Notes);
    }

    /// <summary>
    /// A source keeps no link to an empty note under its DATA.
    /// </summary>
    [Fact]
    public void Empty_note_under_a_source_data_leaves_no_link()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @S1@ SOUR", "1 TITL Census", "1 DATA", "2 AGNC Office", "2 NOTE"));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Empty(reader.Database.Sources.Single().DataNotes);
    }

    /// <summary>
    /// The 5.5.1 writer writes no NOTE pointer for an empty note, so the file it writes has no pointer to nothing.
    /// </summary>
    [Fact]
    public void Gedcom551_writer_writes_no_pointer_to_an_empty_note()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/", "1 NOTE"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(lines, line => line.StartsWith("1 NOTE", StringComparison.Ordinal));
    }
}
