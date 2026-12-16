// <copyright file="Gedcom7KeptLineEditTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads small FamilySearch GEDCOM 7.0.18 files with lines kept under a value the library has a property for, such
/// as a PHRASE under a family's HUSB pointer or under a call number's MEDI, changes that value in code, and writes the
/// file as 7.0. A kept line describes the value it was read under, so it stays with that value when the value moves,
/// and is left out once the value is changed or removed, rather than being written under a value it doesn't describe.
/// </summary>
public sealed class Gedcom7KeptLineEditTest : IDisposable
{
    private const string TwoCallNumbers = "0 @S1@ SOUR|1 REPO @R1@|2 CALN A|3 MEDI BOOK|4 PHRASE Booklet|2 CALN B|3 MEDI CARD|0 @R1@ REPO|1 NAME Library";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Removing the call number whose media type has a PHRASE takes the PHRASE with it, rather than leaving it under
    /// the media type of the call number that is now first.
    /// </summary>
    [Fact]
    public void Media_type_phrase_is_removed_with_its_call_number()
    {
        var database = Read(TwoCallNumbers);
        var citation = database.Sources.Single().RepositoryCitations.Single();
        citation.CallNumbers.RemoveAt(0);
        citation.MediaTypes.RemoveAt(0);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 REPO @R1@", "2 CALN B", "3 MEDI CARD"], Gedcom7Output.Structure(written, "1 REPO @R1@"));
    }

    /// <summary>
    /// A call number added in front of the one whose media type has a PHRASE leaves the PHRASE under that media type.
    /// </summary>
    [Fact]
    public void Media_type_phrase_stays_with_its_call_number_when_one_is_added_in_front()
    {
        var database = Read(TwoCallNumbers);
        var citation = database.Sources.Single().RepositoryCitations.Single();
        citation.CallNumbers.Insert(0, "Z");
        citation.MediaTypes.Insert(0, SourceMediaType.None);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 REPO @R1@", "2 CALN Z", "2 CALN A", "3 MEDI BOOK", "4 PHRASE Booklet", "2 CALN B", "3 MEDI CARD"], Gedcom7Output.Structure(written, "1 REPO @R1@"));
    }

    /// <summary>
    /// A PHRASE that explains a pedigree of OTHER doesn't describe the pedigree it is changed to.
    /// </summary>
    [Fact]
    public void Pedigree_phrase_is_left_out_once_the_pedigree_changes()
    {
        var database = Read("0 @I1@ INDI|1 FAMC @F1@|2 PEDI OTHER|3 PHRASE Raised by his aunt|0 @F1@ FAM|1 CHIL @I1@");
        database.Individuals.Single().ChildIn.Single().Pedigree = PedigreeLinkageType.Birth;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 FAMC @F1@", "2 PEDI BIRTH"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// A PHRASE that explains why a child's link to a family is challenged doesn't describe the status it is changed
    /// to.
    /// </summary>
    [Fact]
    public void Status_phrase_is_left_out_once_the_status_changes()
    {
        var database = Read("0 @I1@ INDI|1 FAMC @F1@|2 STAT CHALLENGED|3 PHRASE Disputed|0 @F1@ FAM|1 CHIL @I1@");
        database.Individuals.Single().ChildIn.Single().Status = ChildLinkageStatus.Proven;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 FAMC @F1@", "2 STAT PROVEN"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// A PHRASE under a family's HUSB pointer describes that husband, not one who replaces him.
    /// </summary>
    [Fact]
    public void Husband_phrase_is_left_out_once_the_husband_changes()
    {
        var database = Read("0 @F1@ FAM|1 HUSB @I1@|2 PHRASE First husband|0 @I1@ INDI|0 @I2@ INDI");
        database.Families.Single().Husband = "I2";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 HUSB @I2@"], Gedcom7Output.Structure(written, "1 HUSB @I2@"));
    }

    /// <summary>
    /// A PHRASE under a family's WIFE pointer describes that wife, not one who replaces her.
    /// </summary>
    [Fact]
    public void Wife_phrase_is_left_out_once_the_wife_changes()
    {
        var database = Read("0 @F1@ FAM|1 WIFE @I1@|2 PHRASE First wife|0 @I1@ INDI|0 @I2@ INDI");
        database.Families.Single().Wife = "I2";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 WIFE @I2@"], Gedcom7Output.Structure(written, "1 WIFE @I2@"));
    }

    /// <summary>
    /// The spouses' ages under NCHI were given for that number of children, so they are left out once it changes.
    /// </summary>
    [Fact]
    public void Ages_under_the_number_of_children_are_left_out_once_it_changes()
    {
        var database = Read("0 @F1@ FAM|1 NCHI 2|2 HUSB|3 AGE 25y");
        database.Families.Single().NumberOfChildren = 3;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NCHI 3"], Gedcom7Output.Structure(written, "1 NCHI 3"));
    }

    /// <summary>
    /// A PHRASE that gives a date's wording doesn't describe the date it is changed to.
    /// </summary>
    [Fact]
    public void Date_phrase_is_left_out_once_the_date_changes()
    {
        var database = Read("0 @I1@ INDI|1 BIRT|2 DATE BEF 1900|3 PHRASE Before the war");
        database.Individuals.Single().Birth.Date.ParseDateString("1 JAN 1950");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 BIRT", "2 DATE 1 JAN 1950"], Gedcom7Output.Structure(written, "1 BIRT"));
    }

    /// <summary>
    /// A PHRASE that gives an age's wording doesn't describe the age it is changed to.
    /// </summary>
    [Fact]
    public void Age_phrase_is_left_out_once_the_age_changes()
    {
        var database = Read("0 @I1@ INDI|1 DEAT|2 AGE < 1y|3 PHRASE Infant");
        database.Individuals.Single().Death.Age.Years = 5;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 DEAT", "2 AGE < 5y"], Gedcom7Output.Structure(written, "1 DEAT"));
    }

    /// <summary>
    /// An empty AGE that only has a PHRASE is replaced by an age set in code, rather than written beside it.
    /// </summary>
    [Fact]
    public void Empty_age_is_replaced_by_an_age_set_in_code()
    {
        var database = Read("0 @I1@ INDI|1 DEAT|2 AGE|3 PHRASE Infant");
        database.Individuals.Single().Death.Age = GedcomAge.Parse("5y", database);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 DEAT", "2 AGE 5y"], Gedcom7Output.Structure(written, "1 DEAT"));
    }

    /// <summary>
    /// A spouse's empty AGE that only has a PHRASE is replaced by an age set in code, rather than written beside it.
    /// </summary>
    [Fact]
    public void Empty_spouse_age_is_replaced_by_an_age_set_in_code()
    {
        var database = Read("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE|4 PHRASE Young");
        database.Families.Single().Marriage.HusbandAge = GedcomAge.Parse("25y", database);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 MARR", "2 HUSB", "3 AGE 25y"], Gedcom7Output.Structure(written, "1 MARR"));
    }

    /// <summary>
    /// A PHRASE under a role describes that role, not the one it is changed to.
    /// </summary>
    [Fact]
    public void Role_phrase_is_left_out_once_the_role_changes()
    {
        var database = Read("0 @I1@ INDI|1 ASSO @I2@|2 ROLE WITN|3 PHRASE Best man|0 @I2@ INDI");
        database.Individuals.Single(individual => individual.XRefID == "I1").Associations.Single().Description = "GODP";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 ASSO @I2@", "2 ROLE GODP"], Gedcom7Output.Structure(written, "1 ASSO @I2@"));
    }

    /// <summary>
    /// A PHRASE under a family's CHIL pointer stays with that child when a child before it is removed.
    /// </summary>
    [Fact]
    public void Child_phrase_stays_with_its_child_when_another_child_is_removed()
    {
        var database = Read("0 @F1@ FAM|1 CHIL @I1@|1 CHIL @I2@|2 PHRASE Youngest|0 @I1@ INDI|1 FAMC @F1@|0 @I2@ INDI|1 FAMC @F1@");
        database.Families.Single().Children.RemoveAt(0);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 CHIL @I2@", "2 PHRASE Youngest"], Gedcom7Output.Structure(written, "1 CHIL @I2@"));
    }

    // Changes made in code don't add a change date, which would be written among the lines the tests compare.
    private GedcomDatabase Read(string lines)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
        database.UpdateChangeDates = false;
        return database;
    }
}
