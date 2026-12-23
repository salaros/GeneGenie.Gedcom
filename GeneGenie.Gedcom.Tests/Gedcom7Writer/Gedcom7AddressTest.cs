// <copyright file="Gedcom7AddressTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the address structures <see cref="Gedcom7RecordWriter"/> writes: ADDR with the lines under it, and PHON,
/// EMAIL, FAX and WWW, which are ADDR's siblings in 7.0 (substructures.tsv).
/// </summary>
public sealed class Gedcom7AddressTest : IDisposable
{
    // Longer than any of 5.5.1's address limits, the longest of which is 120 characters for EMAIL and WWW.
    private const string LongValue = "The Old Rectory, Church Lane, Little Snoring, near Fakenham, Norfolk, England, United Kingdom of Great Britain and Northern Ireland";

    // The longest web address 5.5.1 allows (ADDRESS_WEB_PAGE {5:120}).
    private const int Gedcom551WebAddressLength = 120;

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 7.0 has no line length limit and gives the address values none of 5.5.1's lengths, so a 7.0 file read and
    /// saved keeps each value whole, as the official long-url.ged's WWW must be.
    /// </summary>
    /// <param name="tagLine">The value's level and tag.</param>
    [Theory]
    [InlineData("1 ADDR")]
    [InlineData("2 ADR1")]
    [InlineData("2 ADR2")]
    [InlineData("2 ADR3")]
    [InlineData("2 CITY")]
    [InlineData("2 STAE")]
    [InlineData("2 POST")]
    [InlineData("2 CTRY")]
    [InlineData("1 PHON")]
    [InlineData("1 EMAIL")]
    [InlineData("1 FAX")]
    [InlineData("1 WWW")]
    public void Long_address_value_is_written_whole_to_gedcom7(string tagLine)
    {
        var line = $"{tagLine} {LongValue}";
        string[] address = tagLine.StartsWith('2') ? ["1 ADDR Main Street", line] : [line];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @R1@ REPO", "1 NAME Library", .. address]);

        Assert.Contains(line, lines);
    }

    /// <summary>
    /// PHON, EMAIL, FAX and WWW are ADDR's siblings in 7.0, not its substructures (substructures.tsv), so a submitter
    /// with only a web address, as in the official long-url.ged, is written with no ADDR.
    /// </summary>
    [Fact]
    public void Contact_without_an_address_is_written_to_gedcom7_with_no_addr()
    {
        string[] submitter = ["0 @U1@ SUBM", "1 NAME John Doe", "1 WWW https://example.com/"];

        var lines = Gedcom7Output.FromGedcom7(files, [], submitter);

        Assert.Equal(submitter, Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// 5.5.1 still limits a web address to 120 characters (ADDRESS_WEB_PAGE {5:120}), so the 5.5.1 writer cuts the
    /// same value there.
    /// </summary>
    [Fact]
    public void Long_web_address_is_cut_to_the_gedcom551_length_by_the_gedcom551_writer()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @R1@ REPO", "1 NAME Library", $"1 WWW {LongValue}"));
        var database = GedcomRecordReader.CreateReader(path).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains($"1 WWW {LongValue[..Gedcom551WebAddressLength]}", lines);
    }
}
