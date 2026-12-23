// <copyright file="GedcomKeptLineAfterEditTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the lines the reader keeps because the library has no place for them, such as a second SEX or a <c>HUSB @VOID@</c>,
/// once code changes the property they were read beside. The property says what the record is now, so they are left out
/// instead of contradicting it or taking its place.
/// </summary>
public sealed class GedcomKeptLineAfterEditTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <summary>
    /// Gets a file with a kept line, what is changed, and the record's lines written to 5.5.1 and to 7.0.
    /// </summary>
    public static TheoryData<string, Action<GedcomDatabase>, string, string> Edits => new()
    {
        { "0 @I1@ INDI|1 SEX Male", database => Person(database).Sex = GedcomSex.Female, "1 SEX F", "1 SEX F" },
        { "0 @I1@ INDI|1 SEX M|1 SEX F", database => Person(database).Sex = GedcomSex.NotSet, string.Empty, string.Empty },
        { "0 @I1@ INDI|1 SEX M|1 SEX F", database => Person(database).Sex = GedcomSex.Female, "1 SEX F", "1 SEX F" },
        { "0 @I1@ INDI|1 RESN locked|1 RESN privacy", database => Person(database).RestrictionNotice = GedcomRestrictionNotice.None, string.Empty, string.Empty },
        { "0 @I1@ INDI|1 BIRT Y|2 DATE 1900|2 DATE 1901", database => Birth(database).Date = null, "1 BIRT Y", "1 BIRT Y" },
        { "0 @I1@ INDI|1 BIRT Y|2 PLAC A|2 PLAC B", database => Birth(database).Place = null, "1 BIRT Y", "1 BIRT Y" },
        { "0 @F1@ FAM|1 _MSTAT Living", database => Family(database).StartStatus = MarriageStartStatus.Partners, "1 _MSTAT Partners", "1 _MSTAT Partners" },
        { "0 @F1@ FAM|1 SLGS|2 DATE 1 JAN 1950|2 STAT BIC|3 DATE 1 JAN 2000", database => Family(database).SpouseSealing.Status = SpouseSealingDateStatus.COMPLETED, "1 SLGS|2 DATE 1 JAN 1950|2 STAT COMPLETED", "1 SLGS|2 DATE 1 JAN 1950|2 STAT COMPLETED|3 DATE 1 JAN 1950" },
    };

    /// <summary>
    /// Gets a 7.0 family or person with a pointer to nothing, what is set in its place, and the lines written.
    /// </summary>
    public static TheoryData<string, Action<GedcomDatabase>, string> VoidPointerEdits => new()
    {
        { "0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE x|0 @I2@ INDI", database => Family(database).Husband = "I2", "0 @F1@ FAM|1 HUSB @I2@" },
        { "0 @F1@ FAM|1 WIFE @VOID@|0 @I2@ INDI", database => Family(database).Wife = "I2", "0 @F1@ FAM|1 WIFE @I2@" },
        { "0 @I1@ INDI|1 ADOP Y|2 FAMC @VOID@|3 ADOP HUSB|0 @F1@ FAM", database => Person(database).Events.Single().Famc = "F1", "0 @I1@ INDI|1 ADOP Y|2 FAMC @F1@" },
        { "0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE x", _ => { }, "0 @F1@ FAM|1 HUSB @VOID@|2 PHRASE x" },
    };

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Changing the property leaves the kept line out of a 5.5.1 file.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="edit">What is changed.</param>
    /// <param name="expected">The lines under the record, separated by a bar.</param>
    /// <param name="expectedInGedcom7">The lines in a 7.0 file.</param>
    [Theory]
    [MemberData(nameof(Edits), DisableDiscoveryEnumeration = true)]
    public void Kept_line_does_not_contradict_a_changed_property(string recordLines, Action<GedcomDatabase> edit, string expected, string expectedInGedcom7)
    {
        var record = recordLines.Split('|')[0];
        var database = Read(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));
        edit(database);

        var written = Lines(Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database), record);
        var writtenAsGedcom7 = Lines(Gedcom7Output.FromDatabase(files, database), record);

        Assert.Equal((expected, expectedInGedcom7), (written, writtenAsGedcom7));
    }

    /// <summary>
    /// A pointer set in code takes the place of the pointer to nothing that a 7.0 file had there, which stays until then.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="edit">What is changed.</param>
    /// <param name="expected">The record in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [MemberData(nameof(VoidPointerEdits), DisableDiscoveryEnumeration = true)]
    public void Pointer_to_nothing_gives_way_to_a_pointer_set_in_code(string recordLines, Action<GedcomDatabase> edit, string expected)
    {
        var expectedLines = expected.Split('|');
        var database = Read(Gedcom7SpecTests.Gedcom7Files.WithHeader([], recordLines.Split('|')));
        edit(database);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// Changing the pedigree with one parent leaves what the file said of the other.
    /// </summary>
    [Fact]
    public void Pedigree_with_the_other_parent_is_still_written()
    {
        var database = Read(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 CHIL @I1@", "2 _FREL Adopted", "0 @I1@ INDI", "1 FAMC @F1@"));
        Person(database).ChildIn[0].MotherPedigree = PedigreeLinkageType.Birth;

        var written = Lines(Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database), "0 @F1@ FAM");

        Assert.Equal("1 CHIL @I1@|2 _FREL Adopted|2 _MREL Natural", written);
    }

    /// <summary>
    /// The library's own 7.0 file says which multimedia file comes first and which parent adopted a child, and the reader
    /// reads both back.
    /// </summary>
    [Fact]
    public void Extensions_the_library_writes_to_7_0_are_read_back()
    {
        string[] records = ["0 @M1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg", "2 _PRIM Y", "0 @F1@ FAM", "1 CHIL @I1@", "2 _FREL Adopted", "2 _MREL Natural", "0 @I1@ INDI", "1 FAMC @F1@"];

        var database = Read(Gedcom7SpecTests.Gedcom7Files.WithHeader([], records));

        var read = (database.Media.Single().Files.Single().IsPrimary, Person(database).ChildIn.Single().Pedigree);
        Assert.Equal((true, PedigreeLinkageType.FatherAdopted), read);
    }

    private static GedcomIndividualRecord Person(GedcomDatabase database)
    {
        return database.Individuals.Single();
    }

    private static GedcomFamilyRecord Family(GedcomDatabase database)
    {
        return database.Families.Single();
    }

    private static GedcomIndividualEvent Birth(GedcomDatabase database)
    {
        return Person(database).Events.Single();
    }

    private static string Lines(string[] file, string record)
    {
        return string.Join('|', Gedcom7Output.Structure([.. file.Select(line => line.TrimEnd())], record).Skip(1));
    }

    private GedcomDatabase Read(IEnumerable<string> lines)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(lines), replaceXRefs: false).Database;
        database.UpdateChangeDates = false;
        return database;
    }
}
