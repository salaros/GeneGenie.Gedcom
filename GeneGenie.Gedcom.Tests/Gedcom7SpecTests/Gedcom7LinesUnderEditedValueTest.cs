// <copyright file="Gedcom7LinesUnderEditedValueTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads the GEDCOM 7.0.18 lines that describe a NAME, PLAC or NOTE payload, which the library keeps as read: a
/// TRAN, "A type of TRAN for unstructured human-readable text" or name that is a translation of its superstructure's
/// payload (https://gedcom.io/terms/v7/NOTE-TRAN, https://gedcom.io/terms/v7/NAME-TRAN), a LANG, "The primary
/// human language of the superstructure" (https://gedcom.io/terms/v7/LANG), and a MIME, "Indicates the media type
/// of the payload of the superstructure" (https://gedcom.io/terms/v7/MIME). Each describes the payload as read, so
/// it is written back only while that payload is unchanged.
/// </summary>
public sealed class Gedcom7LinesUnderEditedValueTest : IDisposable
{
    private const string NameWithTranslation = "0 @I1@ INDI|1 NAME Ivan /Petrov/|2 TRAN Iwan /Pietrow/|3 LANG pl";
    private const string PlaceWithLanguage = "0 @I1@ INDI|1 BIRT|2 PLAC Moskva|3 LANG ru|3 TRAN Moscow|4 LANG en";
    private const string NoteInPlace = "0 @I1@ INDI|1 NOTE <b>Bold</b>|2 MIME text/html|2 LANG en|2 TRAN Fett|3 LANG de";
    private const string SharedNote = "0 @N1@ SNOTE <i>Shared</i>|1 MIME text/html|1 LANG en|1 TRAN Geteilt|2 LANG de";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A NAME's translation is of the name as read, so it isn't written once a piece of the name is changed.
    /// </summary>
    [Fact]
    public void Translation_of_a_changed_name_is_not_written()
    {
        var database = Read(NameWithTranslation);
        ((GedcomIndividualRecord)database["I1"]).Names[0].Given = "Pyotr";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.DoesNotContain("2 TRAN Iwan /Pietrow/", written);
    }

    /// <summary>
    /// A PLAC's language and translations are of the place name as read, so they aren't written once the name is
    /// changed.
    /// </summary>
    /// <param name="keptLine">A line kept under the place name.</param>
    [Theory]
    [InlineData("3 LANG ru")]
    [InlineData("3 TRAN Moscow")]
    public void Line_under_a_changed_place_name_is_not_written(string keptLine)
    {
        var database = Read(PlaceWithLanguage);
        ((GedcomIndividualRecord)database["I1"]).Events[0].Place.Name = "Kyiv";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.DoesNotContain(keptLine, written);
    }

    /// <summary>
    /// A note's media type, language and translations are of the note's text as read, so they aren't written once
    /// the text is changed; plain text set in code doesn't become HTML.
    /// </summary>
    /// <param name="recordLines">7.0 records with one note, lines separated by a bar.</param>
    /// <param name="keptLine">A line kept under the note's text.</param>
    [Theory]
    [InlineData(NoteInPlace, "2 MIME text/html")]
    [InlineData(NoteInPlace, "2 LANG en")]
    [InlineData(NoteInPlace, "2 TRAN Fett")]
    [InlineData(SharedNote, "1 MIME text/html")]
    [InlineData(SharedNote, "1 LANG en")]
    [InlineData(SharedNote, "1 TRAN Geteilt")]
    public void Line_under_a_changed_note_is_not_written(string recordLines, string keptLine)
    {
        var database = Read(recordLines);
        database.Notes.Single().Text = "Plain 5 < 6 text";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.DoesNotContain(keptLine, written);
    }

    /// <summary>
    /// The lines kept under a NAME, PLAC or NOTE are written back while it is unchanged, including when the name's
    /// pieces come after its translation or the note's text goes on in CONT lines.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="parentLine">The line the kept line is under, as the 7.0 output writes it.</param>
    /// <param name="keptLine">The kept line.</param>
    [Theory]
    [InlineData(NameWithTranslation, "1 NAME Ivan /Petrov/", "2 TRAN Iwan /Pietrow/")]
    [InlineData("0 @I1@ INDI|1 NAME Ivan /Petrov/|2 TRAN Iwan /Pietrow/|2 GIVN Ivan|2 SURN Petrov", "1 NAME Ivan /Petrov/", "2 TRAN Iwan /Pietrow/")]
    [InlineData(PlaceWithLanguage, "2 PLAC Moskva", "3 LANG ru")]
    [InlineData(PlaceWithLanguage, "2 PLAC Moskva", "3 TRAN Moscow")]
    [InlineData(NoteInPlace, "1 NOTE <b>Bold</b>", "2 MIME text/html")]
    [InlineData("0 @I1@ INDI|1 NOTE <b>Bold</b>|2 CONT <i>On</i>|2 MIME text/html", "1 NOTE <b>Bold</b>", "2 MIME text/html")]
    [InlineData(SharedNote, "0 @N1@ SNOTE <i>Shared</i>", "1 TRAN Geteilt")]
    public void Line_under_an_unchanged_value_is_written(string recordLines, string parentLine, string keptLine)
    {
        var database = Read(recordLines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(keptLine, Gedcom7Output.Structure(written, parentLine));
    }

    private GedcomDatabase Read(string recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
    }
}
