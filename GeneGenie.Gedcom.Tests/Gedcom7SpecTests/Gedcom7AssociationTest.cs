// <copyright file="Gedcom7AssociationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 associations, ASSO with its required ROLE (grammar.gedstruct,
/// ASSOCIATION_STRUCTURE), on an individual and on a family, and writes them again. ROLE replaces 5.5.1's free-text
/// RELA with an enumeration, and OTHER with a PHRASE holds a role the enumeration doesn't name (migrate.md, RELA).
/// 5.5.1 has no ASSO on a family.
/// </summary>
public sealed class Gedcom7AssociationTest : IDisposable
{
    private const string FamilyWitness = "0 @F1@ FAM|1 ASSO @I1@|2 ROLE WITN|0 @I1@ INDI";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A family's ASSO is read into the family's associations, with the person it points to and its role.
    /// </summary>
    [Fact]
    public void Family_association_is_read()
    {
        var database = Read(FamilyWitness);

        var association = database.Families.Single().Associations.Single();

        Assert.Equal(("I1", "WITN"), (association.Individual, association.Description));
    }

    /// <summary>
    /// An individual's ASSO has its ROLE read as the association's description, where 5.5.1's RELA was read.
    /// </summary>
    [Fact]
    public void Role_is_read_into_an_individuals_association()
    {
        var database = Read("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|0 @I2@ INDI");

        var association = database.Individuals.Single(individual => individual.XRefID == "I1").Associations.Single();

        Assert.Equal("GODP", association.Description);
    }

    /// <summary>
    /// ROLE OTHER names its role in the PHRASE under it, so the PHRASE is the description, as the migration guide's
    /// RELA Honorary uncle becomes ROLE OTHER with PHRASE Honorary uncle.
    /// </summary>
    [Fact]
    public void Other_role_is_read_as_its_phrase()
    {
        var database = Read("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|0 @I2@ INDI");

        var association = database.Individuals.Single(individual => individual.XRefID == "I1").Associations.Single();

        Assert.Equal("Honorary uncle", association.Description);
    }

    /// <summary>
    /// An association comes back, with the lines under it, when the file is written as 7.0.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The ASSO line.</param>
    /// <param name="expected">The ASSO as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData(FamilyWitness, "1 ASSO @I1@", "1 ASSO @I1@|2 ROLE WITN")]
    [InlineData("0 @F1@ FAM|1 ASSO @I1@|2 ROLE OFFICIATOR|2 SOUR @S1@|0 @I1@ INDI|0 @S1@ SOUR|1 TITL Register", "1 ASSO @I1@", "1 ASSO @I1@|2 ROLE OFFICIATOR|2 SOUR @S1@")]
    [InlineData("0 @F1@ FAM|1 ASSO @I1@|2 ROLE WITN|1 ASSO @I2@|2 ROLE CLERGY|0 @I1@ INDI|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE CLERGY")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE GODP")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE WITN|3 PHRASE Best man|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE WITN|3 PHRASE Best man")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|2 PHRASE Godfather|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE GODP|2 PHRASE Godfather")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 _X a|4 _Y b|3 PHRASE Honorary uncle|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|3 _X a|4 _Y b")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 _X a|3 PHRASE Honorary|4 CONT uncle|3 _Y b|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary|4 CONT uncle|3 _X a|3 _Y b")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|3 _X a|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|3 _X a")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE|4 CONT Uncle|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Uncle")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 _X a|3 PHRASE|4 CONT Uncle|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Uncle|3 _X a")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE|3 PHRASE Uncle|3 _X a|0 @I2@ INDI", "1 ASSO @I2@", "1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Uncle|3 _X a")]
    public void Association_is_written_back_to_gedcom7(string lines, string firstLine, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// An individual's association is written to 5.5.1 with its role in words as RELA, the free text 5.5.1 has for
    /// it, or with OTHER's PHRASE. A PHRASE under a role the enumeration names, or under the ASSO, has no place in
    /// 5.5.1 and is left out.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="expected">The ASSO as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Godparent")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE Honorary uncle|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Honorary uncle")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE WITN|3 PHRASE Best man|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Witness")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|2 PHRASE Godfather|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Godparent")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 _X a|3 PHRASE Honorary uncle|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Honorary uncle|3 _X a")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE|4 CONT Uncle|0 @I2@ INDI", "1 ASSO @I2@|2 RELA |3 CONT Uncle")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE|3 PHRASE Uncle|3 _X a|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Uncle|3 _X a")]
    public void Role_is_written_to_gedcom551_as_a_relation(string lines, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, "1 ASSO @I2@"));
    }

    /// <summary>
    /// 5.5.1 has no ASSO on a family, so writing the file as 5.5.1 leaves it out.
    /// </summary>
    [Fact]
    public void Family_association_is_left_out_of_gedcom551()
    {
        var database = Read(FamilyWitness);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Empty(Gedcom7Output.Structure(written, "1 ASSO @I1@"));
    }

    /// <summary>
    /// A family's ASSO is read only from a file whose header says 7.0. A 5.5.1 file that uses it keeps it as
    /// a tag the reader doesn't know there, and reports it.
    /// </summary>
    [Fact]
    public void Family_association_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 ASSO @I1@", "2 RELA Witness", "0 @I1@ INDI"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.UnknownTagKept);
    }

    /// <summary>
    /// A family's associations are part of what it records, so two families that differ only by one are not the same
    /// family.
    /// </summary>
    [Fact]
    public void Families_that_differ_by_an_association_are_not_equivalent()
    {
        var families = Read("0 @F1@ FAM|1 ASSO @I1@|2 ROLE WITN|0 @F2@ FAM|0 @I1@ INDI").Families;

        var isEquivalent = families[0].IsEquivalentTo(families[1]);

        Assert.False(isEquivalent);
    }

    /// <summary>
    /// A family's change date is the latest change to it or to anything in it, its associations included.
    /// </summary>
    [Fact]
    public void Family_change_date_follows_a_change_to_its_association()
    {
        var database = Read("0 @F1@ FAM|1 ASSO @I1@|2 ROLE WITN|1 CHAN|2 DATE 1 JAN 2000|0 @I1@ INDI");
        var family = database.Families.Single();
        var later = new GedcomChangeDate(database);
        later.ParseDateString("1 JAN 2010");

        family.Associations.Single().ChangeDate = later;

        Assert.Equal("1 JAN 2010", family.ChangeDate.Date1);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
