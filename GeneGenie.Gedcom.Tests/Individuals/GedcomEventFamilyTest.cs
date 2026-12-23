// <copyright file="GedcomEventFamilyTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests the family under a person's birth, christening or adoption, which GEDCOM 5.5.1 and 7.0 give as FAMC, with
/// ADOP under an adoption's FAMC saying which parent adopted (5.5.1 INDIVIDUAL_EVENT_STRUCTURE; 7.0 BIRT, CHR and
/// ADOP).
/// </summary>
public sealed class GedcomEventFamilyTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An event's family is written back to 5.5.1.
    /// </summary>
    /// <param name="eventLines">The event, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 BIRT|2 FAMC @F1@")]
    [InlineData("1 CHR|2 FAMC @F1@")]
    [InlineData("1 ADOP|2 FAMC @F1@")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP HUSB")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP WIFE")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP BOTH")]
    public void Event_family_is_written_to_gedcom_5_5_1(string eventLines)
    {
        var expected = eventLines.Split('|');
        var database = Read(TempGedcomFiles.Gedcom("UTF-8", ["0 @I1@ INDI", .. expected, "0 @F1@ FAM"]));

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(written, expected[0]));
    }

    /// <summary>
    /// An event's family is written to 7.0, with what a 7.0 file has under it: a PHRASE saying more about who adopted, an
    /// extension value and extension structures. An adoption that says nothing but the family isn't left out as empty.
    /// </summary>
    /// <param name="eventLines">The event, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 BIRT|2 FAMC @F1@")]
    [InlineData("1 CHR|2 FAMC @F1@")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP HUSB")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP BOTH|4 PHRASE By both, a year apart|4 _X x")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 ADOP _AUNT|4 PHRASE By his aunt")]
    [InlineData("1 ADOP|2 FAMC @F1@|3 _X x")]
    public void Event_family_is_written_to_gedcom_7(string eventLines)
    {
        var expected = eventLines.Split('|');

        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. expected, "0 @F1@ FAM"]);

        Assert.Equal(expected, Gedcom7Output.Structure(written, expected[0]));
    }

    /// <summary>
    /// 5.5.1 has no PHRASE, so the wording under a 7.0 adoption's ADOP is left out of it.
    /// </summary>
    [Fact]
    public void Adoption_phrase_is_left_out_of_gedcom_5_5_1()
    {
        var database = Read(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 ADOP", "2 FAMC @F1@", "3 ADOP BOTH", "4 PHRASE A year apart", "0 @F1@ FAM"));

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 ADOP", "2 FAMC @F1@", "3 ADOP BOTH"], Gedcom7Output.Structure(written, "1 ADOP"));
    }

    /// <summary>
    /// 5.5.1's values for who adopted are HUSB, WIFE and BOTH. Another one can't be read, so the caller is told.
    /// </summary>
    [Fact]
    public void Unknown_adopting_parent_is_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 ADOP", "2 FAMC @F1@", "3 ADOP Aunt", "0 @F1@ FAM"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue && warning.Message.StartsWith("Aunt "));
    }

    /// <summary>
    /// A pedigree the file gives on the person's own FAMC line is what the file says, so an event that names the same
    /// family doesn't replace it. An adopted child's BIRT may name the adoptive family too.
    /// </summary>
    /// <param name="recordLines">The person's lines, separated by a bar.</param>
    /// <param name="expected">The pedigree the file gives.</param>
    [Theory]
    [InlineData("1 BIRT|2 FAMC @F1@|1 FAMC @F1@|2 PEDI adopted", PedigreeLinkageType.Adopted)]
    [InlineData("1 ADOP|2 FAMC @F1@|1 FAMC @F1@|2 PEDI foster", PedigreeLinkageType.Foster)]
    public void Pedigree_given_for_the_family_is_kept(string recordLines, PedigreeLinkageType expected)
    {
        string[] family = ["0 @F1@ FAM", "1 CHIL @I1@"];
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", ["0 @I1@ INDI", .. recordLines.Split('|'), .. family]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected, reader.Database.Individuals.Single().ChildIn.Single().Pedigree);
    }

    /// <summary>
    /// A 7.0 pedigree with an extension value is kept beside the Pedigree property, which stays unknown, so an event that
    /// names the same family doesn't replace that either.
    /// </summary>
    [Fact]
    public void Extension_pedigree_given_for_the_family_is_kept()
    {
        string[] person = ["0 @I1@ INDI", "1 BIRT", "2 FAMC @F1@", "1 FAMC @F1@", "2 PEDI _STEP"];

        var written = Gedcom7Output.FromGedcom7(files, [], [.. person, "0 @F1@ FAM", "1 CHIL @I1@"]);

        Assert.Equal(["1 FAMC @F1@", "2 PEDI _STEP"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// Taking a child out of a family in code takes the family off the child's events too, so the saved file doesn't
    /// still say the child was born to it.
    /// </summary>
    [Fact]
    public void Family_a_child_is_removed_from_is_taken_off_its_events()
    {
        var database = Read(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 BIRT", "2 FAMC @F1@", "0 @F1@ FAM", "1 CHIL @I1@"));
        var child = database.Individuals.Single();

        database.Families.Single().RemoveChild(child);

        Assert.Null(child.Events.Single().Famc);
    }

    private GedcomDatabase Read(IEnumerable<string> lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(lines), replaceXRefs: false).Database;
    }

    /// <summary>
    /// An adopting parent the library has no value for is kept as text. 5.5.1 gets it back, and 7.0, whose ADOP has a
    /// PHRASE, gets it there.
    /// </summary>
    /// <param name="isGedcom7Output">Whether the 7.0 writer or the 5.5.1 writer writes it.</param>
    /// <param name="expected">The lines under the event, separated by a bar.</param>
    [Theory]
    [InlineData(false, "2 FAMC @F1@|3 ADOP Aunt")]
    [InlineData(true, "2 FAMC @F1@|3 ADOP BOTH|4 PHRASE Aunt")]
    public void Unknown_adopting_parent_is_kept(bool isGedcom7Output, string expected)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 ADOP", "2 FAMC @F1@", "3 ADOP Aunt", "0 @F1@ FAM", "1 CHIL @I1@"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = isGedcom7Output ? Gedcom7Output.FromDatabase(files, database) : Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, "2 FAMC @F1@"));
    }
}
