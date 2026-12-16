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
}
