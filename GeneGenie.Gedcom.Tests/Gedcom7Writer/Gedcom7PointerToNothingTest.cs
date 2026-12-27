// <copyright file="Gedcom7PointerToNothingTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes no pointer to a record the file doesn't have. In 7.0 a
/// pointer's id "must occur as the cross-reference identifier of a structure within the document", and "pointers
/// to a removed structure should be replaced with <c>voidPtr</c>s" (gedcom-1-hierarchical-container-format.md), so a
/// pointer to a record that is missing from the file, or that was deleted in code, is written as <c>@VOID@</c>.
/// </summary>
public sealed class Gedcom7PointerToNothingTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 5.5.1 pointer to a record that isn't in the file is written as a void pointer, with the lines under it kept.
    /// An extension's pointer is written as read (see the official extensions.ged in Gedcom7OfficialFileTest).
    /// </summary>
    /// <param name="pointer">The pointer, with the lines under it, and a bar between lines.</param>
    /// <param name="expected">The structure as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData("1 FAMC @F9@", "1 FAMC @VOID@")]
    [InlineData("1 FAMS @F9@", "1 FAMS @VOID@")]
    [InlineData("1 ASSO @I9@|2 RELA Friend", "1 ASSO @VOID@|2 ROLE FRIEND")]
    [InlineData("1 SOUR @S9@|2 PAGE 12", "1 SOUR @VOID@|2 PAGE 12")]
    [InlineData("1 OBJE @O9@", "1 OBJE @VOID@")]
    [InlineData("1 NOTE @N9@", "1 SNOTE @VOID@")]
    public void Pointer_to_a_missing_record_is_written_as_void(string pointer, string expected)
    {
        var expectedLines = Gedcom7SpecTests.Gedcom7Files.Lines(expected);
        string[] individual = ["0 @I1@ INDI", .. Gedcom7SpecTests.Gedcom7Files.Lines(pointer)];

        var lines = Gedcom7Output.FromGedcom551(files, individual);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(lines, expectedLines[0]));
    }

    /// <summary>
    /// The header's pointer to a submitter that isn't in the file, as in SubmitterReference.ged, is written as a void
    /// pointer, which 7.0 allows in HEAD.SUBM.
    /// </summary>
    [Fact]
    public void Header_pointer_to_a_missing_submitter_is_written_as_void()
    {
        string[] file =
        [
            "0 HEAD",
            "1 SUBM @S@",
            "1 CHAR UTF-8",
            "1 GEDC",
            "2 VERS 5.5.1",
            "2 FORM LINEAGE-LINKED",
            "0 @I1@ INDI",
            "1 NAME John /Smith/",
            "0 TRLR",
        ];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Contains("1 SUBM @VOID@", Gedcom7Output.Structure(lines, "0 HEAD"));
    }

    /// <summary>
    /// A 5.5.1 NOTE with no text, which the reader drops, leaves no pointer to a note record that isn't written.
    /// </summary>
    /// <param name="note">The empty note, with a bar between lines.</param>
    [Theory]
    [InlineData("1 NOTE")]
    [InlineData("1 NOTE ")]
    [InlineData("1 NOTE @N1@|0 @N1@ NOTE")]
    public void Empty_note_is_left_out(string note)
    {
        string[] records = ["0 @I1@ INDI", "1 NAME John /Smith/", .. Gedcom7SpecTests.Gedcom7Files.Lines(note)];

        var lines = Gedcom7Output.FromGedcom551(files, records);

        Assert.Equal(["0 @I1@ INDI", "1 NAME John /Smith/"], Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A 7.0 pointer kept as read, such as an event's ASSO or a NO's SNOTE, to a record deleted in code is written as
    /// a void pointer, with the lines under it kept.
    /// </summary>
    /// <param name="deletedId">The id of the record deleted.</param>
    /// <param name="expected">The structure as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData("I2", "2 ASSO @VOID@|3 ROLE WITN")]
    [InlineData("N1", "2 SNOTE @VOID@")]
    [InlineData("I3", "1 ASSO @VOID@|2 ROLE FRIEND")]
    public void Kept_pointer_to_a_deleted_record_is_written_as_void(string deletedId, string expected)
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7(
            "0 @I1@ INDI",
            "1 BIRT",
            "2 ASSO @I2@",
            "3 ROLE WITN",
            "1 NO DEAT",
            "2 SNOTE @N1@",
            "1 ASSO @I3@",
            "2 ROLE FRIEND",
            "0 @I2@ INDI",
            "0 @I3@ INDI",
            "0 @N1@ SNOTE Shared"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        database[deletedId].Delete();
        var expectedLines = Gedcom7SpecTests.Gedcom7Files.Lines(expected);

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(lines, expectedLines[0]));
    }

    /// <summary>
    /// A NOTE under a FAMC or FAMS link is written under that link, not as a shared note record nothing points to.
    /// </summary>
    /// <param name="link">The link's line.</param>
    [Theory]
    [InlineData("1 FAMC @F1@")]
    [InlineData("1 FAMS @F1@")]
    public void Note_under_a_family_link_is_written_under_it(string link)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", link, "2 NOTE Link note", "0 @F1@ FAM");

        Assert.Equal([link, "2 NOTE Link note"], Gedcom7Output.Structure(lines, link));
    }
}
