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
}
