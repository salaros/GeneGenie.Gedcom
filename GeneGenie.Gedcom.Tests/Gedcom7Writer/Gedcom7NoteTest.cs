// <copyright file="Gedcom7NoteTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests how <see cref="Gedcom7RecordWriter"/> writes notes. The migration guide (migrate.md, NOTE_RECORD) turns only a
/// 5.5.1 note record into a shared note record; a note with its text in place, in 5.5.1 or 7.0, stays a NOTE with
/// its text, CONT lines, MIME, LANG, TRAN and source citations (grammar.gedstruct, NOTE_STRUCTURE).
/// </summary>
public sealed class Gedcom7NoteTest : IDisposable
{
    // The records of the official notes-1.ged, after its header.
    private static readonly string[] NotesFile =
    [
        "0 @1@ SUBM",
        "1 NAME Luther Tychonievich",
        "1 NOTE An inline submission note",
        "1 SNOTE @4@",
        "0 @2@ SOUR",
        "1 SNOTE @3@",
        "1 SNOTE @4@",
        "1 SNOTE @5@",
        "0 @3@ SNOTE A single-use note record",
        "1 CHAN",
        "2 DATE 25 MAY 2021",
        "0 @4@ SNOTE A dual-use note record",
        "1 CHAN",
        "2 DATE 25 MAY 2021",
        "0 @5@ SNOTE A cyclic note record",
        "1 SOUR @2@",
    ];

    // A line longer than the 248 characters the 5.5.1 writer puts on one line before it adds a CONC.
    private static readonly string LongLine = string.Concat(Enumerable.Repeat("abcdefghij ", 40)) + "END";

    // Where the long line is split into CONT and CONC in a 5.5.1 file: inside a word, as 5.5.1 asks.
    private const int ConcSplit = 200;

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 5.5.1 note with its text in place is written in place.
    /// </summary>
    [Fact]
    public void Inline_note_is_written_inline()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE Inline text");

        Assert.Equal(["0 @I1@ INDI", "1 NOTE Inline text"], Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// The note written in place leaves no shared note record behind.
    /// </summary>
    [Fact]
    public void Inline_note_gets_no_shared_note_record()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE Inline text");

        Assert.DoesNotContain(lines, line => line.EndsWith(" SNOTE Inline text", StringComparison.Ordinal));
    }

    /// <summary>
    /// The note's line breaks are kept as CONT lines under it.
    /// </summary>
    [Fact]
    public void Inline_note_keeps_its_line_breaks()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE First line", "2 CONT Second line");

        Assert.Equal(["1 NOTE First line", "2 CONT Second line"], Gedcom7Output.Structure(lines, "1 NOTE First line"));
    }

    /// <summary>
    /// A 7.0 note's continuation line longer than a 5.5.1 line is written back whole as one CONT line, not joined to
    /// the note's first line (gedcom-1-hierarchical-container-format.md: 7.0 has no line length limit and no CONC).
    /// </summary>
    [Fact]
    public void Gedcom7_note_keeps_a_long_continuation_line()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 NOTE First line", $"2 CONT {LongLine}");

        Assert.Equal(["1 NOTE First line", $"2 CONT {LongLine}"], Gedcom7Output.Structure(lines, "1 NOTE First line"));
    }

    /// <summary>
    /// A 7.0 shared note's continuation line longer than a 5.5.1 line is written back whole as one CONT line.
    /// </summary>
    [Fact]
    public void Gedcom7_shared_note_keeps_a_long_continuation_line()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @N1@ SNOTE First line", $"1 CONT {LongLine}");

        Assert.Equal(["0 @N1@ SNOTE First line", $"1 CONT {LongLine}"], Gedcom7Output.Structure(lines, "0 @N1@ SNOTE First line"));
    }

    /// <summary>
    /// A 5.5.1 note's continuation line split with CONC, too long for the 5.5.1 writer to put back on one line, is
    /// written to 7.0 whole as one CONT line, not joined to the note's first line (5.5.1 NOTE_STRUCTURE: CONC
    /// continues the line before it).
    /// </summary>
    [Fact]
    public void Gedcom551_note_keeps_a_long_continuation_line_split_with_conc()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE First line", $"2 CONT {LongLine[..ConcSplit]}", $"2 CONC {LongLine[ConcSplit..]}");

        Assert.Equal(["1 NOTE First line", $"2 CONT {LongLine}"], Gedcom7Output.Structure(lines, "1 NOTE First line"));
    }

    /// <summary>
    /// A source citation under the note stays under it.
    /// </summary>
    [Fact]
    public void Inline_note_keeps_its_source_citation()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE Text", "2 SOUR @S1@", "3 PAGE 12", "0 @S1@ SOUR", "1 TITL Letter");

        Assert.Equal(["1 NOTE Text", "2 SOUR @S1@", "3 PAGE 12"], Gedcom7Output.Structure(lines, "1 NOTE Text"));
    }

    /// <summary>
    /// The date in a source citation's DATA under the note stays under the citation.
    /// </summary>
    [Fact]
    public void Inline_note_keeps_the_date_of_its_source_citation()
    {
        string[] note = ["1 NOTE Text", "2 SOUR @S1@", "3 DATA", "4 DATE 1 JAN 2000"];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. note, "0 @S1@ SOUR", "1 TITL Letter"]);

        Assert.Equal(note, Gedcom7Output.Structure(lines, note[0]));
    }

    /// <summary>
    /// A note under an event is written in place under the event.
    /// </summary>
    [Fact]
    public void Inline_note_under_an_event_is_written_inline()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 NOTE Born at home");

        Assert.Equal(["1 BIRT", "2 NOTE Born at home"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }

    /// <summary>
    /// Note text that looks like a pointer is still text, so its leading at sign is doubled (grammar.abnf, lineStr).
    /// </summary>
    [Fact]
    public void Inline_note_text_shaped_like_a_pointer_has_its_leading_at_sign_doubled()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @@x@@");

        Assert.Equal(["0 @I1@ INDI", "1 NOTE @@x@"], Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// The escaped note from the official maximal70.ged comes back as it was.
    /// </summary>
    [Fact]
    public void Gedcom7_note_with_escaped_at_signs_is_written_back_inline()
    {
        string[] note =
        [
            "1 NOTE me@example.com is an example email address.",
            "2 CONT @@me and @I are example social media handles.",
            "2 CONT @@@@@ has four @ characters where only the first is escaped.",
        ];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. note]);

        Assert.Equal(note, Gedcom7Output.Structure(lines, note[0]));
    }

    /// <summary>
    /// The note from the official maximal70.ged with MIME, LANG, translations and source citations comes back with
    /// all of them. Substructures with different tags may be reordered (gedcom-1-hierarchical-container-format.md),
    /// so each kind is compared in its own order.
    /// </summary>
    [Fact]
    public void Gedcom7_note_keeps_its_media_type_language_translations_and_sources()
    {
        string[] note =
        [
            "1 NOTE American English",
            "2 MIME text/plain",
            "2 LANG en-US",
            "2 TRAN British English",
            "3 MIME text/plain",
            "3 LANG en-GB",
            "2 TRAN Canadian English",
            "3 MIME text/plain",
            "3 LANG en-CA",
            "2 SOUR @S1@",
            "3 PAGE 1",
            "2 SOUR @S2@",
            "3 PAGE 2",
        ];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. note, "0 @S1@ SOUR", "1 TITL One", "0 @S2@ SOUR", "1 TITL Two"]);

        Assert.Equal(BySubstructure(note), BySubstructure(Gedcom7Output.Structure(lines, note[0])));
    }

    /// <summary>
    /// A note under a change date, as in maximal70.ged, is written in place under the change date.
    /// </summary>
    [Fact]
    public void Gedcom7_note_under_a_change_date_is_written_inline()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 CHAN", "2 DATE 27 MAR 2022", "2 NOTE Change date note 1");

        Assert.Contains("2 NOTE Change date note 1", Gedcom7Output.Structure(lines, "1 CHAN"));
    }

    /// <summary>
    /// The 5.5.1 writer writes an inline note's source citation one level below the note record it writes, as
    /// 5.5.1's NOTE_RECORD has it, not at the level it had under the inline note.
    /// </summary>
    [Fact]
    public void Gedcom551_writer_writes_an_inline_note_citation_under_the_note_record()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NOTE Text", "2 SOUR @S1@", "3 PAGE 12", "0 @S1@ SOUR", "1 TITL Letter")), replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 SOUR @S1@", "2 PAGE 12"], lines.SkipWhile(line => !line.EndsWith(" NOTE Text", StringComparison.Ordinal)).Skip(1).Take(2));
    }

    /// <summary>
    /// The 5.5.1 writer writes a note on a change date under CHAN, beside its DATE, as 5.5.1's CHANGE_DATE has it.
    /// </summary>
    [Fact]
    public void Gedcom551_writer_writes_a_change_date_note_under_chan()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2000", "2 NOTE @N1@", "0 @N1@ NOTE Changed")), replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 CHAN", "2 DATE 1 JAN 2000", "2 NOTE @N1@"], lines.Select(line => line.TrimEnd()).SkipWhile(line => line != "1 CHAN").Take(3));
    }

    /// <summary>
    /// In the official notes-1.ged, the submitter has an inline note and a pointer to a shared note, and both
    /// come back as they were.
    /// </summary>
    [Fact]
    public void Gedcom7_inline_note_and_shared_note_pointer_are_both_kept()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SUBM @1@"], NotesFile);

        Assert.Equal(["0 @1@ SUBM", "1 NAME Luther Tychonievich", "1 NOTE An inline submission note", "1 SNOTE @4@"], Gedcom7Output.Structure(lines, "0 @1@ SUBM"));
    }

    /// <summary>
    /// A shared note record that only one structure points to, as in notes-1.ged, is still a shared note record.
    /// </summary>
    [Fact]
    public void Single_use_shared_note_record_stays_a_record()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SUBM @1@"], NotesFile);

        Assert.Contains("1 SNOTE @3@", Gedcom7Output.Structure(lines, "0 @2@ SOUR"));
    }

    /// <summary>
    /// A note created in code and marked inline is written in place.
    /// </summary>
    [Fact]
    public void Note_created_inline_in_code_is_written_inline()
    {
        var database = new GedcomDatabase();
        var individual = new GedcomIndividualRecord(database);
        var note = new GedcomNoteRecord(database) { Text = "Made in code", IsInline = true };
        individual.Notes.Add(note.XRefID);

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 NOTE Made in code", Gedcom7Output.Structure(lines, $"0 @{individual.XRefID}@ INDI"));
    }

    /// <summary>
    /// A note created in code is a note record unless it is marked inline.
    /// </summary>
    [Fact]
    public void Note_created_in_code_is_a_shared_note_record()
    {
        var database = new GedcomDatabase();
        var individual = new GedcomIndividualRecord(database);
        var note = new GedcomNoteRecord(database) { Text = "Made in code" };
        individual.Notes.Add(note.XRefID);

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains($"0 @{note.XRefID}@ SNOTE Made in code", lines);
    }

    /// <summary>
    /// A note marked inline that two records point to can't be in two places, so it is written as a shared note
    /// record rather than copied.
    /// </summary>
    [Fact]
    public void Inline_note_that_two_records_point_to_is_a_shared_note_record()
    {
        var database = new GedcomDatabase();
        var first = new GedcomIndividualRecord(database);
        var second = new GedcomIndividualRecord(database);
        var note = new GedcomNoteRecord(database) { Text = "Shared in code", IsInline = true };
        first.Notes.Add(note.XRefID);
        second.Notes.Add(note.XRefID);

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains($"0 @{note.XRefID}@ SNOTE Shared in code", lines);
    }

    /// <summary>
    /// Editing an inline note in code gives it a change date, which an inline NOTE has no place for. The holder's
    /// change date already takes the note's, so the note stays inline.
    /// </summary>
    [Fact]
    public void Edited_inline_note_is_still_written_inline()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NOTE Old text")), replaceXRefs: false).Database;
        database.Notes.Single().Text = "New text";

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NOTE New text"], Gedcom7Output.Structure(lines, "1 NOTE New text"));
    }

    /// <summary>
    /// A 5.5.1 note with a REFN, which a NOTE structure can't hold in 7.0, is written as a shared note record so
    /// that the REFN isn't lost.
    /// </summary>
    [Fact]
    public void Inline_note_with_a_user_reference_is_a_shared_note_record()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE Numbered", "2 REFN 42");

        Assert.Contains(lines, line => line.StartsWith("0 @", StringComparison.Ordinal) && line.EndsWith(" SNOTE Numbered", StringComparison.Ordinal));
    }

    /// <summary>
    /// The 5.5.1 writer still writes an inline note as a note record and a pointer to it.
    /// </summary>
    [Fact]
    public void Gedcom551_writer_writes_an_inline_note_as_a_record()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NOTE Inline text")), replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(lines, line => line.StartsWith("0 @", StringComparison.Ordinal) && line.EndsWith(" NOTE Inline text", StringComparison.Ordinal));
    }

    // Groups a structure's lines by the substructure each belongs to, keeping the order within each tag, so that
    // two structures whose substructures differ only in the order of different tags compare equal.
    private static string[] BySubstructure(string[] structure)
    {
        var substructures = new List<List<string>>();

        foreach (var line in structure.Skip(1))
        {
            if (line.StartsWith("2 ", StringComparison.Ordinal))
            {
                substructures.Add([]);
            }

            substructures[^1].Add(line);
        }

        var ordered = substructures.OrderBy(lines => lines[0].Split(' ')[1], StringComparer.Ordinal).SelectMany(lines => lines);
        return [structure[0], .. ordered];
    }
}
