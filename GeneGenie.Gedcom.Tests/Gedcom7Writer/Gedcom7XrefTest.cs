// <copyright file="Gedcom7XrefTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the cross-reference identifiers <see cref="Gedcom7RecordWriter"/> writes. GEDCOM 7.0 allows only upper-case
/// letters, digits and underscores in one (grammar.abnf, Xref and tagchar), and keeps <c>@VOID@</c> for the pointer
/// to nothing, so an id read from a 5.5.1 file with <c>replaceXRefs: false</c> may need a new name.
/// </summary>
public sealed class Gedcom7XrefTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A character 7.0 doesn't allow in an id becomes an underscore.
    /// </summary>
    [Fact]
    public void Id_with_a_hyphen_is_written_with_an_underscore()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I-1@ INDI", "1 NAME John /Smith/");

        Assert.Contains("0 @I_1@ INDI", lines);
    }

    /// <summary>
    /// A lower-case letter in an id is written in upper case.
    /// </summary>
    [Fact]
    public void Lower_case_id_is_written_in_upper_case()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @f1@ FAM", "1 MARR Y");

        Assert.Contains("0 @F1@ FAM", lines);
    }

    /// <summary>
    /// A pointer to a record whose id was renamed points to the new id.
    /// </summary>
    [Fact]
    public void Pointer_to_a_renamed_individual_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I-1@ INDI", "1 FAMS @f.1@", "0 @f.1@ FAM", "1 HUSB @I-1@");

        Assert.Contains("1 HUSB @I_1@", Gedcom7Output.Structure(lines, "0 @F_1@ FAM"));
    }

    /// <summary>
    /// The pointers back from the individual to the family use the family's new id too.
    /// </summary>
    [Fact]
    public void Pointer_to_a_renamed_family_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I-1@ INDI", "1 FAMS @f.1@", "0 @f.1@ FAM", "1 HUSB @I-1@");

        Assert.Contains("1 FAMS @F_1@", Gedcom7Output.Structure(lines, "0 @I_1@ INDI"));
    }

    /// <summary>
    /// A pointer to a renamed note record is written as a shared note pointer to the new id.
    /// </summary>
    [Fact]
    public void Pointer_to_a_renamed_note_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @n-1@", "0 @n-1@ NOTE Shared");

        Assert.Contains("1 SNOTE @N_1@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// An extension's pointer to a renamed record uses the new id.
    /// </summary>
    [Fact]
    public void Extension_pointer_to_a_renamed_individual_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 _FRIEND @i-2@", "0 @i-2@ INDI");

        Assert.Contains("1 _FRIEND @I_2@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// The header's pointer to a renamed submitter uses the new id.
    /// </summary>
    [Fact]
    public void Header_submitter_pointer_uses_the_new_id()
    {
        string[] file =
        [
            "0 HEAD",
            "1 SUBM @u-1@",
            "1 CHAR UTF-8",
            "1 GEDC",
            "2 VERS 5.5.1",
            "2 FORM LINEAGE-LINKED",
            "0 @u-1@ SUBM",
            "1 NAME Luther",
            "0 TRLR",
        ];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Contains("1 SUBM @U_1@", Gedcom7Output.Structure(lines, "0 HEAD"));
    }

    /// <summary>
    /// When the new id is one another record already has, a number is added to make it unique.
    /// </summary>
    [Fact]
    public void Renamed_id_that_is_already_taken_gets_a_number()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I_1@ INDI", "1 NAME Kept /Valid/", "0 @I-1@ INDI", "1 NAME Renamed /Invalid/");

        Assert.Contains("1 NAME Renamed /Invalid/", Gedcom7Output.Structure(lines, "0 @I_1_2@ INDI"));
    }

    /// <summary>
    /// A valid id keeps its name, even when an invalid id would be renamed to it.
    /// </summary>
    [Fact]
    public void Valid_id_is_kept_when_a_renamed_id_would_take_it()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I-1@ INDI", "1 NAME Renamed /Invalid/", "0 @I_1@ INDI", "1 NAME Kept /Valid/");

        Assert.Contains("1 NAME Kept /Valid/", Gedcom7Output.Structure(lines, "0 @I_1@ INDI"));
    }

    /// <summary>
    /// Two ids that differ only in case stay two records.
    /// </summary>
    [Fact]
    public void Ids_that_differ_only_in_case_stay_apart()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Upper /Case/", "0 @i1@ INDI", "1 NAME Lower /Case/");

        Assert.Contains("1 NAME Lower /Case/", Gedcom7Output.Structure(lines, "0 @I1_2@ INDI"));
    }

    /// <summary>
    /// A 5.5.1 record with the id VOID is renamed, because 7.0 keeps @VOID@ for the pointer to nothing.
    /// </summary>
    [Fact]
    public void Record_with_the_id_void_is_renamed()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @VOID@ INDI", "1 NAME John /Smith/");

        Assert.Contains("0 @VOID_2@ INDI", lines);
    }

    /// <summary>
    /// A 5.5.1 pointer to a record with the id VOID points to the record's new id, not to nothing.
    /// </summary>
    [Fact]
    public void Pointer_to_a_record_with_the_id_void_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 FAMS @VOID@", "0 @VOID@ FAM", "1 HUSB @I1@");

        Assert.Contains("1 FAMS @VOID_2@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A pointer to a shared note with the id VOID points to its new id, though 5.5.1 has another tag for it.
    /// </summary>
    [Fact]
    public void Pointer_to_a_note_with_the_id_void_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NOTE @VOID@", "0 @VOID@ NOTE Text");

        Assert.Contains("1 SNOTE @VOID_2@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A pointer that 7.0 needs to be void, because the file doesn't have or doesn't name the record, points to nothing,
    /// even when the file has a record with the id VOID. It once pointed to that record, which gave a person a family that
    /// isn't theirs.
    /// </summary>
    /// <param name="personLines">The lines under the person, separated by a bar.</param>
    /// <param name="expected">The pointer to nothing.</param>
    [Theory]
    [InlineData("1 FAMC @F9@", "1 FAMC @VOID@")]
    [InlineData("1 FAMC @VOID_2@", "1 FAMC @VOID@")]
    [InlineData("1 NOTE @VOID_2@", "1 SNOTE @VOID@")]
    [InlineData("1 SLGC|2 DATE 3 JAN 1950", "2 FAMC @VOID@")]
    public void Pointer_to_nothing_is_not_taken_for_one_to_a_record_with_the_id_void(string personLines, string expected)
    {
        string[] records = ["0 @I1@ INDI", .. personLines.Split('|'), "0 @I2@ INDI", "0 @VOID@ FAM", "1 HUSB @I2@"];

        var lines = Gedcom7Output.FromGedcom551(files, records);

        Assert.Contains(expected, Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A pointer where the version has none is written as an extension structure, and still points to the record.
    /// </summary>
    /// <param name="line">The line under the person.</param>
    /// <param name="expected">The line written.</param>
    [Theory]
    [InlineData("1 FAM @VOID@", "1 _FAM @VOID_2@")]
    [InlineData("1 DATE @VOID@", "1 _DATE @VOID_2@")]
    [InlineData("1 _X @VOID@", "1 _X @VOID_2@")]
    public void Misplaced_pointer_to_a_record_with_the_id_void_uses_the_new_id(string line, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", line, "0 @VOID@ FAM", "1 NCHI 2");

        Assert.Contains(expected, Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A pointer where the version has text, such as a submitter's name, is written as text with the record's new id.
    /// </summary>
    [Fact]
    public void Pointer_in_a_text_to_a_record_with_the_id_void_uses_the_new_id()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME @VOID@", "0 @VOID@ INDI");

        Assert.Contains("1 NAME @@VOID_2@", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A name that looks like a pointer is text, so it stays as it is when a record has that id, with 7.0's second @ in
    /// front of text that starts with one.
    /// </summary>
    [Fact]
    public void Text_that_looks_like_a_pointer_to_the_id_void_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME @@VOID@@", "0 @VOID@ INDI");

        Assert.Contains("1 NAME @@VOID@", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A lower-case id that would become VOID is renamed too.
    /// </summary>
    [Fact]
    public void Lower_case_id_void_is_not_written_as_void()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @void@ INDI", "1 NAME John /Smith/");

        Assert.Contains("0 @VOID_2@ INDI", lines);
    }

    /// <summary>
    /// A 7.0 file's pointer to nothing is written back as @VOID@ (the official voidptr.ged).
    /// </summary>
    [Fact]
    public void Void_pointer_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 FAMC @VOID@", "2 PEDI ADOPTED");

        Assert.Contains("1 FAMC @VOID@", Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// Ids that 7.0 allows are written as they are (the official xref.ged).
    /// </summary>
    /// <param name="record">The record's line.</param>
    [Theory]
    [InlineData("0 @I@ INDI")]
    [InlineData("0 @1@ INDI")]
    [InlineData("0 @_@ INDI")]
    [InlineData("0 @0XFFFFFFFF@ INDI")]
    [InlineData("0 @THEXREFPRODUCTIONDOESNOTHAVEAMAXIMUMLENGTHSOTHISISATESTOFALONGCROSSREFERENCEIDENTIFIER@ INDI")]
    public void Valid_id_is_kept(string record)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], record, "1 SEX M");

        Assert.Contains(record, lines);
    }

    /// <summary>
    /// The 5.5.1 writer still writes the ids as they were read, since 5.5.1 allows them.
    /// </summary>
    [Fact]
    public void Gedcom551_writer_keeps_the_id()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I-1@ INDI", "1 NAME John /Smith/")), replaceXRefs: false).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("0 @I-1@ INDI", File.ReadAllLines(output));
    }
}
