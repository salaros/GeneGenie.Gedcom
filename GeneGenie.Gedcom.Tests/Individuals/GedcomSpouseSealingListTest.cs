// <copyright file="GedcomSpouseSealingListTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests that a family keeps every LDS spouse sealing it has. 5.5.1 (LDS_SPOUSE_SEALING, 0:M) and 7.0
/// (cardinalities.tsv: FAM SLGS {0:M}) both allow a family more than one, such as a sealing that was cancelled
/// and done again.
/// </summary>
public sealed class GedcomSpouseSealingListTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Each sealing is a separate ordinance with its own temple, date and status, so reading a second one mustn't
    /// replace the first.
    /// </summary>
    [Fact]
    public void Every_sealing_of_a_family_is_read_in_order()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "1 SLGS", "2 TEMP MANTI"));

        var family = GedcomRecordReader.CreateReader(path).Database.Families.Single();

        Assert.Equal(["LOGAN", "MANTI"], family.SpouseSealings.Select(sealing => sealing.TempleCode));
    }

    /// <summary>
    /// A family read and saved as 5.5.1 must keep every sealing, or saving loses an ordinance with its temple, date and
    /// citations.
    /// </summary>
    [Fact]
    public void Every_sealing_of_a_family_is_written_to_gedcom551_in_order()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "1 SLGS", "2 TEMP MANTI"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "1 SLGS", "2 TEMP MANTI"], Gedcom7Output.Structure(lines, "0 @F1@ FAM"));
    }

    /// <summary>
    /// Code written when a family had one sealing reads SpouseSealing, which held the last sealing read, so it still
    /// does.
    /// </summary>
    [Fact]
    public void Spouse_sealing_is_the_last_of_several()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "1 SLGS", "2 TEMP MANTI"));

        var family = GedcomRecordReader.CreateReader(path).Database.Families.Single();

        Assert.Equal("MANTI", family.SpouseSealing.TempleCode);
    }

    /// <summary>
    /// Setting SpouseSealing gave a family that one sealing, so it still replaces every sealing the family had.
    /// </summary>
    [Fact]
    public void Setting_the_spouse_sealing_makes_it_the_only_one()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "1 SLGS", "2 TEMP MANTI"));
        var family = GedcomRecordReader.CreateReader(path).Database.Families.Single();
        var sealing = new GedcomSpouseSealingRecord { TempleCode = "PROVO" };

        family.SpouseSealing = sealing;

        Assert.Equal([sealing], family.SpouseSealings);
    }
}
