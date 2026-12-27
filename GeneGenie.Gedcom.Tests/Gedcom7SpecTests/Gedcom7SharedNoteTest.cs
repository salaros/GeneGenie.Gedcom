// <copyright file="Gedcom7SharedNoteTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 shared notes and writes them again. In 7.0 a shared note record is
/// <c>0 @N1@ SNOTE text</c> and a pointer to it is <c>SNOTE @N1@</c>; 5.5.1 wrote both with NOTE, and 7.0 keeps
/// NOTE for a note's text alone (migrate.md). Where SNOTE may appear is from the specification's substructures.tsv.
/// </summary>
public sealed class Gedcom7SharedNoteTest : IDisposable
{
    // A shared note that the header and an individual both point to.
    private const string PointedToFromTheHeader = "0 @I1@ INDI|1 SNOTE @N1@|0 @N1@ SNOTE Shared text";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A pointer to a shared note under a record links the record to the note.
    /// </summary>
    [Fact]
    public void Pointer_to_a_shared_note_is_read()
    {
        var path = Write("0 @I1@ INDI|1 SNOTE @N1@|0 @N1@ SNOTE Shared text");

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Equal(["N1"], reader.Database.Individuals.Single().Notes);
    }

    /// <summary>
    /// A pointer to a shared note under an event links the event to the note.
    /// </summary>
    [Fact]
    public void Pointer_to_a_shared_note_under_an_event_is_read()
    {
        var path = Write("0 @I1@ INDI|1 BIRT|2 SNOTE @N1@|0 @N1@ SNOTE Shared text");

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Equal(["N1"], reader.Database.Individuals.Single().Birth.Notes);
    }

    /// <summary>
    /// A shared note's text goes on in CONT lines, each one a new line of the text.
    /// </summary>
    [Fact]
    public void Shared_note_text_goes_on_in_cont_lines()
    {
        var path = Write("0 @N1@ SNOTE First line|1 CONT Second line");

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("First line" + Environment.NewLine + "Second line", reader.Database.Notes.Single().Text);
    }

    /// <summary>
    /// A shared note record may have MIME, LANG, EXID and CREA (substructures.tsv, record-SNOTE), which load without
    /// a warning about them or the lines under them.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @N1@ SNOTE Shared text|1 MIME text/plain|1 LANG en-GB")]
    [InlineData("0 @N1@ SNOTE Shared text|1 EXID 9|2 TYPE http://example.com/notes")]
    [InlineData("0 @N1@ SNOTE Shared text|1 CREA|2 DATE 1 JAN 2000")]
    public void Shared_note_substructure_loads_without_warnings(string lines)
    {
        var path = Write(lines);

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// A shared note and the pointers to it come back as SNOTE when the file is written as 7.0.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The first line of the structure that holds the note or the pointer.</param>
    /// <param name="expected">That structure as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text")]
    [InlineData("0 @N1@ SNOTE First line|1 CONT Second line", "0 @N1@ SNOTE First line", "0 @N1@ SNOTE First line|1 CONT Second line")]
    [InlineData("0 @N1@ SNOTE Shared text|1 TRAN Texte partagé|2 LANG fr", "0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text|1 TRAN Texte partagé|2 LANG fr")]
    [InlineData("0 @I1@ INDI|1 SNOTE @N1@|0 @N1@ SNOTE Shared text", "0 @I1@ INDI", "0 @I1@ INDI|1 SNOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SNOTE @N1@|0 @N1@ SNOTE Shared text", "1 BIRT", "1 BIRT|2 SNOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 SNOTE @N1@|0 @N1@ SNOTE Shared text", "1 BAPL", "1 BAPL|2 SNOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 NO NATU|2 SNOTE @N1@|0 @N1@ SNOTE Shared text", "1 NO NATU", "1 NO NATU|2 SNOTE @N1@")]
    [InlineData("0 @N1@ SNOTE Shared text|1 MIME text/plain|1 LANG en-GB", "0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text|1 MIME text/plain|1 LANG en-GB")]
    [InlineData("0 @N1@ SNOTE Shared text|1 EXID 9|2 TYPE http://example.com/notes", "0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text|1 EXID 9|2 TYPE http://example.com/notes")]
    [InlineData("0 @N1@ SNOTE Shared text|1 CREA|2 DATE 1 JAN 2000", "0 @N1@ SNOTE Shared text", "0 @N1@ SNOTE Shared text|1 CREA|2 DATE 1 JAN 2000")]
    public void Shared_note_is_written_back_to_gedcom7(string lines, string firstLine, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// GEDCOM 5.5.1 writes a shared note as a NOTE record and a pointer to it as NOTE.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="expected">The line that 5.5.1 must hold.</param>
    [Theory]
    [InlineData("0 @N1@ SNOTE Shared text", "0 @N1@ NOTE Shared text")]
    [InlineData("0 @I1@ INDI|1 SNOTE @N1@|0 @N1@ SNOTE Shared text", "1 NOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 SNOTE @N1@|0 @N1@ SNOTE Shared text", "2 NOTE @N1@")]
    public void Shared_note_is_written_to_gedcom551_as_a_note(string lines, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// A note's translation is 7.0 only, so writing a shared note as 5.5.1 leaves it out.
    /// </summary>
    [Fact]
    public void Shared_note_translation_is_left_out_of_gedcom551()
    {
        var database = Read("0 @N1@ SNOTE Shared text|1 TRAN Texte partagé|2 LANG fr");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(written, line => line.Split(' ')[1] == "TRAN");
    }

    /// <summary>
    /// SNOTE is read only from a file whose header says 7.0. A 5.5.1 file that uses it keeps it as a
    /// record the reader doesn't know, and reports it.
    /// </summary>
    [Fact]
    public void Shared_note_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @N1@ SNOTE Shared text"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.UnknownTagKept);
    }

    /// <summary>
    /// The header may point to a shared note (grammar.gedstruct: HEADER has a NOTE_STRUCTURE, which may be
    /// <c>SNOTE @XREF:SNOTE@</c>). The note stays a record, so the other structures that point to it still find it.
    /// </summary>
    [Fact]
    public void Shared_note_the_header_points_to_stays_a_record()
    {
        var database = ReadWithHeaderPointer();

        var notes = database.Notes.Select(note => note.XRefID);

        Assert.Equal(["N1"], notes);
    }

    /// <summary>
    /// Every pointer to the shared note the header points to finds the note, so none is reported as missing.
    /// </summary>
    [Fact]
    public void Header_pointer_to_a_shared_note_loads_without_warnings()
    {
        var path = files.Write(Gedcom7Files.WithHeader(["1 SNOTE @N1@"], Gedcom7Files.Lines(PointedToFromTheHeader)));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// The header's pointer to a shared note comes back as SNOTE when the file is written as 7.0.
    /// </summary>
    [Fact]
    public void Header_pointer_to_a_shared_note_is_written_back_to_gedcom7()
    {
        var database = ReadWithHeaderPointer();

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 SNOTE @N1@", Gedcom7Output.Structure(written, "0 HEAD"));
    }

    /// <summary>
    /// 5.5.1's header NOTE is the text that describes the file (GEDCOM_CONTENT_DESCRIPTION), not a pointer, so the
    /// shared note's text is written there.
    /// </summary>
    [Fact]
    public void Header_pointer_to_a_shared_note_is_written_to_gedcom551_as_its_text()
    {
        var database = ReadWithHeaderPointer();

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 NOTE Shared text", Gedcom7Output.Structure(written, "0 HEAD"));
    }

    /// <summary>
    /// The shared note the header points to is written as a record to 5.5.1, so the pointers to it from records
    /// still point to a record.
    /// </summary>
    [Fact]
    public void Shared_note_the_header_points_to_is_written_to_gedcom551()
    {
        var database = ReadWithHeaderPointer();

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("0 @N1@ NOTE Shared text", written);
    }

    private string Write(string lines)
    {
        return files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines)));
    }

    private GedcomDatabase ReadWithHeaderPointer()
    {
        var path = files.Write(Gedcom7Files.WithHeader(["1 SNOTE @N1@"], Gedcom7Files.Lines(PointedToFromTheHeader)));

        return GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(Write(lines), replaceXRefs: false).Database;
    }
}
