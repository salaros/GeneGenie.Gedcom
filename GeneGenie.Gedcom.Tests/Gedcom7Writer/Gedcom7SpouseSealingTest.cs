// <copyright file="Gedcom7SpouseSealingTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes back every LDS spouse sealing a 7.0 family has
/// (cardinalities.tsv: record-FAM SLGS {0:M}), each with what was under it.
/// </summary>
public sealed class Gedcom7SpouseSealingTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The official warnings70.ged gives a family four sealings with different statuses; each is a separate
    /// ordinance, so a file read and saved must keep them all, in order.
    /// </summary>
    [Fact]
    public void Every_sealing_of_a_family_is_written_to_gedcom7_in_order()
    {
        string[] family = ["0 @F1@ FAM", "1 SLGS", "2 STAT COMPLETED", "3 DATE 27 MAR 2022", "1 SLGS", "2 STAT EXCLUDED", "3 DATE 27 MAR 2022"];

        var lines = Gedcom7Output.FromGedcom7(files, [], family);

        Assert.Equal(family, Gedcom7Output.Structure(lines, "0 @F1@ FAM"));
    }

    /// <summary>
    /// A note written inside an earlier sealing belongs to that sealing, so it stays there and isn't left behind as a
    /// shared note record that nothing points to.
    /// </summary>
    [Fact]
    public void Note_inside_an_earlier_sealing_is_written_inside_it()
    {
        string[] family = ["0 @F1@ FAM", "1 SLGS", "2 NOTE Note text", "1 SLGS", "2 TEMP LOGAN"];

        var lines = Gedcom7Output.FromGedcom7(files, [], family);

        Assert.Equal(family, Gedcom7Output.Structure(lines, "0 @F1@ FAM"));
    }

    /// <summary>
    /// 7.0's SLGS has no payload (payloads.tsv), but Spouse-sealing.ged and Sealing-test_2016-10-21.ged give a 5.5.1
    /// sealing text, which the library reads and writes back. The text is kept in a NOTE under the sealing, as an
    /// event's text other than Y is.
    /// </summary>
    /// <param name="sealing">The 5.5.1 sealing, lines separated by a bar.</param>
    /// <param name="expected">The sealing as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 SLGS Sealing description", "1 SLGS|2 NOTE Sealing description")]
    [InlineData("1 SLGS Sealing description|2 TEMP LOGAN", "1 SLGS|2 NOTE Sealing description|2 TEMP LOGAN")]
    public void Sealing_text_is_written_in_a_note(string sealing, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, ["0 @F1@ FAM", .. sealing.Split('|')]);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// 7.0 gives a sealing every status it gives an individual's ordinance (enumerationsets.tsv, enumset-ord-STAT), four
    /// of which 5.5.1 doesn't have for a sealing.
    /// </summary>
    /// <param name="status">The status.</param>
    [Theory]
    [InlineData("BIC")]
    [InlineData("CHILD")]
    [InlineData("INFANT")]
    [InlineData("STILLBORN")]
    public void Sealing_status_that_7_0_added_is_written_back(string status)
    {
        string[] sealing = ["1 SLGS", $"2 STAT {status}", "3 DATE 1 JAN 1900"];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @F1@ FAM", .. sealing]);

        Assert.Equal(sealing, Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// 5.5.1 doesn't have those four for a sealing (LDS_SPOUSE_SEALING_DATE_STATUS), so they are left out of 5.5.1 output.
    /// </summary>
    [Fact]
    public void Sealing_status_that_7_0_added_is_left_out_of_5_5_1()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "2 STAT CHILD", "3 DATE 1 JAN 1900"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 SLGS", "2 TEMP LOGAN"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// A sealing's place is a full place structure in 7.0 (substructures.tsv: SLGS PLAC), as an event's is.
    /// </summary>
    [Fact]
    public void Sealing_place_is_written_back_with_everything_under_it()
    {
        string[] sealing =
        [
            "1 SLGS", "2 PLAC Logan", "3 NOTE The temple", "3 EXID 1", "4 TYPE http://example.com", "3 LANG en", "3 TRAN Logan UT", "4 LANG en-US",
            "3 FORM City", "3 MAP", "4 LATI N41.7", "4 LONG W111.8",
        ];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @F1@ FAM", .. sealing]);

        Assert.Equal(sealing, Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// 5.5.1's sealing has only the place's name (PLACE_LIVING_ORDINANCE), so the rest is left out of 5.5.1 output.
    /// </summary>
    [Fact]
    public void Sealing_place_is_written_to_5_5_1_by_name()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @F1@ FAM", "1 SLGS", "2 PLAC Logan", "3 LANG en", "3 MAP", "4 LATI N41.7", "4 LONG W111.8"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 SLGS", "2 PLAC Logan"], Gedcom7Output.Structure(lines, "1 SLGS"));
    }

    /// <summary>
    /// A 5.5.1 file's sealing with a status that only 7.0 has is read without it, with a warning, as with any other status
    /// 5.5.1 doesn't have.
    /// </summary>
    [Fact]
    public void Sealing_status_that_7_0_added_is_reported_in_a_gedcom551_file()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN", "2 STAT CHILD"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(GedcomReaderWarningCode.InvalidValue, reader.Warnings.Single().Code);
    }

    /// <summary>
    /// A status that only 7.0 has is left out of 5.5.1 output when it was set in code too.
    /// </summary>
    [Fact]
    public void Sealing_status_that_7_0_added_and_code_sets_is_left_out_of_gedcom551()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SLGS", "2 TEMP LOGAN"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        database.Families.Single().SpouseSealings.Single().Status = SpouseSealingDateStatus.CHILD;

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain("2 STAT CHILD", written);
    }
}
