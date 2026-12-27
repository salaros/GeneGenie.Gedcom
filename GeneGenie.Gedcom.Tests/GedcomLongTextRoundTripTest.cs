// <copyright file="GedcomLongTextRoundTripTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests for writing text too long for one GEDCOM 5.5.1 line. The writer splits it over CONC lines, and
/// the specification requires that a CONC split neither drops nor adds characters.
/// </summary>
public sealed class GedcomLongTextRoundTripTest : IDisposable
{
    /// <summary>
    /// Where the input file splits <see cref="LongText"/> with CONC: in the middle of a word, as the specification recommends.
    /// </summary>
    private const int InputSplit = 200;

    /// <summary>
    /// Text with spaces, longer than fits on one GEDCOM 5.5.1 line.
    /// </summary>
    private static readonly string LongText = string.Join(" ", Enumerable.Repeat("Born in the village of Kilmore, she moved to Dublin as a young woman.", 5));

    /// <summary>
    /// Text with no spaces, longer than fits on one GEDCOM 5.5.1 line, made of characters outside the
    /// Basic Multilingual Plane. In .NET each of them is a pair of UTF-16 code units, and the leading
    /// letter shifts the pairs so that one of them straddles the writer's line length limit.
    /// </summary>
    private static readonly string SupplementaryText = "a" + string.Concat(Enumerable.Repeat("\U0001F600", 150));

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A long note that is read and saved again reads back with exactly the text it had, spaces included,
    /// however the writer chooses to split it.
    /// </summary>
    [Fact]
    public void Long_note_text_keeps_every_space_when_saved_and_read_again()
    {
        var input = files.Write(TempGedcomFiles.Gedcom("UTF-8", $"0 @N1@ NOTE {LongText[..InputSplit]}", $"1 CONC {LongText[InputSplit..]}"));
        var database = GedcomRecordReader.CreateReader(input).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Equal(LongText, ReadNoteText(output));
    }

    /// <summary>
    /// A CONC split only moves where the text is broken, so it must not cut a character in two. Cutting a
    /// UTF-16 surrogate pair leaves halves that UTF-8 cannot encode, and they are written as U+FFFD.
    /// </summary>
    [Fact]
    public void Long_note_text_outside_the_basic_multilingual_plane_is_unchanged_when_saved_and_read_again()
    {
        var input = files.Write(TempGedcomFiles.Gedcom("UTF-8", $"0 @N1@ NOTE {SupplementaryText[..201]}", $"1 CONC {SupplementaryText[201..]}"));
        var database = GedcomRecordReader.CreateReader(input).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Equal(SupplementaryText, ReadNoteText(output));
    }

    private static string ReadNoteText(string path)
    {
        return GedcomRecordReader.CreateReader(path).Database.Notes.Single().Text;
    }
}
