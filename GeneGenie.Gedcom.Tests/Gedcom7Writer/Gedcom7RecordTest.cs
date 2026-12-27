// <copyright file="Gedcom7RecordTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the records <see cref="Gedcom7RecordWriter"/> writes.
/// </summary>
public sealed class Gedcom7RecordTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The people in the database are written, with their ids.
    /// </summary>
    [Fact]
    public void Individual_is_written()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME John /Smith/");

        Assert.Equal(["0 @I1@ INDI", "1 NAME John /Smith/"], Gedcom7Output.Structure(lines, "0 @I1@ INDI").Take(2));
    }

    /// <summary>
    /// GEDCOM 7.0 has no CONC and no line length limit, so text the 5.5.1 writer splits is joined again.
    /// </summary>
    [Fact]
    public void Long_text_is_written_on_one_line()
    {
        var title = string.Concat(Enumerable.Repeat("A long source title. ", 20));
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", $"1 TITL {title}");

        Assert.Equal(["0 @S1@ SOUR", $"1 TITL {title}"], Gedcom7Output.Structure(lines, "0 @S1@ SOUR").Take(2));
    }

    /// <summary>
    /// A line break in text becomes a CONT line, one level down.
    /// </summary>
    [Fact]
    public void Line_break_is_written_as_cont()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 TITL First", "2 CONT Second");

        Assert.Equal(["0 @S1@ SOUR", "1 TITL First", "2 CONT Second"], Gedcom7Output.Structure(lines, "0 @S1@ SOUR").Take(3));
    }

    /// <summary>
    /// GEDCOM 7.0 doubles an at sign only at the start of a payload, so one inside text is written once.
    /// </summary>
    [Fact]
    public void At_sign_inside_text_is_written_once()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 TITL Letters to me@@example.com");

        Assert.Equal(["0 @S1@ SOUR", "1 TITL Letters to me@example.com"], Gedcom7Output.Structure(lines, "0 @S1@ SOUR").Take(2));
    }

    /// <summary>
    /// An at sign that starts a text payload is doubled, so it can't be taken for a pointer.
    /// </summary>
    [Fact]
    public void Leading_at_sign_is_doubled()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @S1@ SOUR", "1 TITL Home")), replaceXRefs: false).Database;
        database.Sources.Single().Title = "@home";
        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 TITL @@home", Gedcom7Output.Structure(lines, "0 @S1@ SOUR"));
    }

    /// <summary>
    /// A shared note's text that looks like a pointer is still text, so its leading at sign is doubled (grammar.abnf,
    /// lineStr).
    /// </summary>
    [Fact]
    public void Note_text_shaped_like_a_pointer_has_its_leading_at_sign_doubled()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @N1@", "0 @N1@ NOTE @@x@@");

        Assert.Contains("0 @N1@ SNOTE @@x@", lines);
    }

    /// <summary>
    /// A CONT line holds text, so a leading at sign on it is doubled even when the line looks like a pointer.
    /// </summary>
    [Fact]
    public void Cont_text_shaped_like_a_pointer_has_its_leading_at_sign_doubled()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 TITL First", "2 CONT @@x@@");

        Assert.Equal(["0 @S1@ SOUR", "1 TITL First", "2 CONT @@x@"], Gedcom7Output.Structure(lines, "0 @S1@ SOUR").Take(3));
    }

    /// <summary>
    /// An extension's text that looks like a pointer is written as text, with its leading at sign doubled.
    /// </summary>
    [Fact]
    public void Extension_text_shaped_like_a_pointer_has_its_leading_at_sign_doubled()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 _HANDLE @@x@@");

        Assert.Contains("1 _HANDLE @@x@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// An extension's pointer to a record stays a pointer.
    /// </summary>
    [Fact]
    public void Extension_pointer_is_written_as_a_pointer()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 _FRIEND @I2@", "0 @I2@ INDI");

        Assert.Contains("1 _FRIEND @I2@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A 5.5.1 note record is a shared note in 7.0.
    /// </summary>
    [Fact]
    public void Note_record_is_written_as_a_shared_note()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @N1@", "0 @N1@ NOTE Shared text");

        Assert.Equal("0 @N1@ SNOTE Shared text", lines.Single(line => line.StartsWith("0 @N1@", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A pointer to a note record is a shared note pointer in 7.0.
    /// </summary>
    [Fact]
    public void Pointer_to_a_note_record_is_written_as_a_shared_note_pointer()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @N1@", "0 @N1@ NOTE Shared text");

        Assert.Contains("1 SNOTE @N1@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A pointer is written as the id alone, with nothing after it.
    /// </summary>
    [Fact]
    public void Repository_pointer_is_written_without_a_trailing_space()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 TITL Census", "1 REPO @R1@", "0 @R1@ REPO", "1 NAME Archive");

        Assert.Contains("1 REPO @R1@", Gedcom7Output.Structure(lines, "0 @S1@ SOUR"));
    }

    /// <summary>
    /// GEDCOM 7.0 removed the submission record, so it isn't written.
    /// </summary>
    [Fact]
    public void Submission_record_is_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551File(files, ["0 HEAD", "1 CHAR UTF-8", "1 SUBN @SN1@", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "0 @SN1@ SUBN", "1 FAMF Family file", "0 TRLR"]);

        Assert.DoesNotContain(lines, line => line.Contains("SUBN", StringComparison.Ordinal));
    }

    /// <summary>
    /// GEDCOM 7.0 has no source citation without a pointer, so the text becomes a source record's title.
    /// </summary>
    [Fact]
    public void Citation_without_a_pointer_is_written_as_a_source_record()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 DATE 1910", "2 SOUR Letter from Alice Smith, 13 April 1946", "3 TEXT My father passed away back in 1910.");
        var pointer = Gedcom7Output.Structure(lines, "1 DEAT").Single(line => line.StartsWith("2 SOUR ", StringComparison.Ordinal))[7..];

        Assert.Contains("1 TITL Letter from Alice Smith, 13 April 1946", Gedcom7Output.Structure(lines, $"0 {pointer} SOUR"));
    }
}
