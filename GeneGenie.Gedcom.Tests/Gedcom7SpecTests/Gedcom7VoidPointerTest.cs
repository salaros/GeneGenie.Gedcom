// <copyright file="Gedcom7VoidPointerTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 pointers to nothing and writes them again. <c>@VOID@</c> is the grammar's
/// <c>voidPtr</c>, a null pointer, and no record may have it as its id (gedcom-1-hierarchical-container-format.md).
/// A structure with a void pointer, such as <c>1 ASSO @VOID@</c> with a PHRASE naming the person, is kept with all
/// its lines and written back to 7.0. 5.5.1 has no null pointer, so it is left out of 5.5.1.
/// </summary>
public sealed class Gedcom7VoidPointerTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A void pointer points to no record, so it isn't reported as a pointer to a missing one.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@")]
    [InlineData("0 @I1@ INDI|1 FAMS @VOID@")]
    [InlineData("0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE Unknown father")]
    [InlineData("0 @F1@ FAM|1 CHIL @VOID@|2 PHRASE Stillborn son")]
    [InlineData("0 @I1@ INDI|1 ASSO @VOID@|2 PHRASE Mr Stockdale|2 ROLE OTHER|3 PHRASE Teacher")]
    [InlineData("0 @I1@ INDI|1 BAPM|2 ASSO @VOID@|3 PHRASE Godfather|3 ROLE GODP")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @VOID@")]
    [InlineData("0 @I1@ INDI|1 _FRIEND @VOID@")]
    public void Void_pointer_is_not_reported(string lines)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines)));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// A FAMC that points to nothing doesn't make the person a child of any family.
    /// </summary>
    [Fact]
    public void Void_family_pointer_makes_no_family_link()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 FAMC @VOID@"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Database.Individuals.Single().ChildIn);
    }

    /// <summary>
    /// A FAM's HUSB that points to nothing gives the family no husband.
    /// </summary>
    [Fact]
    public void Void_husband_pointer_gives_the_family_no_husband()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 HUSB @VOID@"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.True(string.IsNullOrEmpty(reader.Database.Families.Single().Husband));
    }

    /// <summary>
    /// A structure with a void pointer comes back, with every line under it, when the file is written as 7.0,
    /// whether the reader keeps the file's ids or replaces them.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The structure's first line.</param>
    /// <param name="expected">The structure as it must be written, with a bar between lines.</param>
    /// <param name="replaceXRefs">Whether the reader replaces the file's ids.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@", "1 FAMC @VOID@", "1 FAMC @VOID@", false)]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@", "1 FAMC @VOID@", "1 FAMC @VOID@", true)]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@|2 PEDI FOSTER|3 PHRASE Raised by neighbours", "1 FAMC @VOID@", "1 FAMC @VOID@|2 PEDI FOSTER|3 PHRASE Raised by neighbours", false)]
    [InlineData("0 @I1@ INDI|1 FAMS @VOID@", "1 FAMS @VOID@", "1 FAMS @VOID@", false)]
    [InlineData("0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE Unknown father", "1 HUSB @VOID@", "1 HUSB @VOID@|2 PHRASE Unknown father", false)]
    [InlineData("0 @F1@ FAM|1 WIFE @VOID@|2 PHRASE Unknown mother", "1 WIFE @VOID@", "1 WIFE @VOID@|2 PHRASE Unknown mother", true)]
    [InlineData("0 @F1@ FAM|1 CHIL @VOID@|2 PHRASE Stillborn son", "1 CHIL @VOID@", "1 CHIL @VOID@|2 PHRASE Stillborn son", false)]
    [InlineData("0 @I1@ INDI|1 ASSO @VOID@|2 PHRASE Mr Stockdale|2 ROLE OTHER|3 PHRASE Teacher", "1 ASSO @VOID@", "1 ASSO @VOID@|2 PHRASE Mr Stockdale|2 ROLE OTHER|3 PHRASE Teacher", false)]
    [InlineData("0 @I1@ INDI|1 BAPM|2 ASSO @VOID@|3 PHRASE Godfather|3 ROLE GODP", "2 ASSO @VOID@", "2 ASSO @VOID@|3 PHRASE Godfather|3 ROLE GODP", false)]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @VOID@", "1 SLGC", "1 SLGC|2 FAMC @VOID@", false)]
    public void Void_pointer_is_written_back_to_gedcom7(string lines, string firstLine, string expected, bool replaceXRefs)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs).Database;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// 7.0 keeps the order of substructures with the same tag ("Substructures with the same structure type are in a
    /// fixed order", gedcom-1-hierarchical-container-format.md), so a void pointer is written back in its place among
    /// the structures with its tag, not before or after them all.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="recordLine">The first line of the record that holds the structures.</param>
    /// <param name="expected">The record's lines with the structures' tag, at the level under the record, in the
    /// order written, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|1 CHIL @VOID@|2 PHRASE Stillborn son|1 CHIL @I2@|0 @I1@ INDI|1 FAMC @F1@|0 @I2@ INDI|1 FAMC @F1@", "0 @F1@ FAM", "1 CHIL @I1@|1 CHIL @VOID@|1 CHIL @I2@")]
    [InlineData("0 @F1@ FAM|1 ASSO @I1@|2 ROLE CLERGY|1 ASSO @VOID@|2 ROLE WITN|0 @I1@ INDI", "0 @F1@ FAM", "1 ASSO @I1@|1 ASSO @VOID@")]
    [InlineData("0 @F1@ FAM|1 SUBM @U1@|1 SUBM @VOID@|1 SUBM @U2@|0 @U1@ SUBM|1 NAME One|0 @U2@ SUBM|1 NAME Two", "0 @F1@ FAM", "1 SUBM @U1@|1 SUBM @VOID@|1 SUBM @U2@")]
    [InlineData("0 @I1@ INDI|1 ANCI @U1@|1 ANCI @VOID@|0 @U1@ SUBM|1 NAME One", "0 @I1@ INDI", "1 ANCI @U1@|1 ANCI @VOID@")]
    [InlineData("0 @I1@ INDI|1 DESI @U1@|1 DESI @VOID@|0 @U1@ SUBM|1 NAME One", "0 @I1@ INDI", "1 DESI @U1@|1 DESI @VOID@")]
    [InlineData("0 @I1@ INDI|1 ALIA @I2@|1 ALIA @VOID@|0 @I2@ INDI", "0 @I1@ INDI", "1 ALIA @I2@|1 ALIA @VOID@")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE FRIEND|1 ASSO @VOID@|2 ROLE NGHBR|0 @I2@ INDI", "0 @I1@ INDI", "1 ASSO @I2@|1 ASSO @VOID@")]
    [InlineData("0 @I1@ INDI|1 SUBM @U1@|1 SUBM @VOID@|0 @U1@ SUBM|1 NAME One", "0 @I1@ INDI", "1 SUBM @U1@|1 SUBM @VOID@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 FAMC @VOID@|2 PEDI FOSTER|0 @F1@ FAM|1 CHIL @I1@", "0 @I1@ INDI", "1 FAMC @F1@|1 FAMC @VOID@")]
    [InlineData("0 @I1@ INDI|1 FAMS @F1@|1 FAMS @VOID@|2 NOTE Second wife|1 FAMS @F2@|0 @F1@ FAM|1 HUSB @I1@|0 @F2@ FAM|1 HUSB @I1@", "0 @I1@ INDI", "1 FAMS @F1@|1 FAMS @VOID@|1 FAMS @F2@")]
    [InlineData("0 @I1@ INDI|1 OBJE @VOID@|2 TITL Lost photograph|1 OBJE @O1@|0 @O1@ OBJE|1 FILE photo.jpg|2 FORM image/jpeg", "0 @I1@ INDI", "1 OBJE @VOID@|1 OBJE @O1@")]
    [InlineData("0 @I1@ INDI|1 SOUR @VOID@|2 PAGE Entire source|1 SOUR @S1@|0 @S1@ SOUR|1 TITL Book", "0 @I1@ INDI", "1 SOUR @VOID@|1 SOUR @S1@")]
    [InlineData("0 @I1@ INDI|1 SNOTE @VOID@|1 SNOTE @N1@|0 @N1@ SNOTE Shared note", "0 @I1@ INDI", "1 SNOTE @VOID@|1 SNOTE @N1@")]
    [InlineData("0 @S1@ SOUR|1 TITL Book|1 REPO @R1@|1 REPO @VOID@|2 CALN 42|0 @R1@ REPO|1 NAME Archive", "0 @S1@ SOUR", "1 REPO @R1@|1 REPO @VOID@")]
    public void Void_pointer_keeps_its_place_among_structures_with_its_tag(string lines, string recordLine, string expected)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), LinesWithTagOf(Gedcom7Output.Structure(written, recordLine), expected));
    }

    /// <summary>
    /// 5.5.1 has no pointer to nothing, so writing a 7.0 file as 5.5.1 leaves the structure out.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="replaceXRefs">Whether the reader replaces the file's ids.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@", false)]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@", true)]
    [InlineData("0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE Unknown father", false)]
    [InlineData("0 @F1@ FAM|1 CHIL @VOID@|2 PHRASE Stillborn son", false)]
    [InlineData("0 @I1@ INDI|1 ASSO @VOID@|2 ROLE OTHER", false)]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @VOID@", false)]
    public void Void_pointer_is_left_out_of_gedcom551(string lines, bool replaceXRefs)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(written, line => line.Split(' ') is [_, "FAMC" or "HUSB" or "CHIL" or "ASSO" or "PHRASE" or "ROLE", ..]);
    }

    /// <summary>
    /// 5.5.1 has no pointer to nothing, so a void pointer among others with its tag is left out of 5.5.1 and the others
    /// keep their order.
    /// </summary>
    [Fact]
    public void Void_pointer_among_others_is_left_out_of_gedcom551()
    {
        var lines = Gedcom7Files.Lines("0 @F1@ FAM|1 CHIL @I1@|1 CHIL @VOID@|1 CHIL @I2@|0 @I1@ INDI|1 FAMC @F1@|0 @I2@ INDI|1 FAMC @F1@");
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(lines)), replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7Files.Lines("1 CHIL @I1@|1 CHIL @I2@"), LinesWithTagOf(Gedcom7Output.Structure(written, "0 @F1@ FAM"), "1 CHIL"));
    }

    // The lines one level under a record whose tag is the tag of the first expected line.
    private static string[] LinesWithTagOf(string[] record, string expected)
    {
        var levelAndTag = string.Join(' ', expected.Split(' ').Take(2)) + " ";
        return record.Where(line => line.StartsWith(levelAndTag, StringComparison.Ordinal)).ToArray();
    }
}
