// <copyright file="Gedcom7DateTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the dates <see cref="Gedcom7RecordWriter"/> writes.
/// </summary>
public sealed class Gedcom7DateTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 names a date's calendar with a keyword, where 5.5.1 used an escape such as <c>@#DJULIAN@</c>.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    /// <param name="expected">The 7.0 date.</param>
    [Theory]
    [InlineData("@#DJULIAN@ 1 JAN 1700", "JULIAN 1 JAN 1700")]
    [InlineData("@#DHEBREW@ 1 TSH 5500", "HEBREW 1 TSH 5500")]
    [InlineData("@#DFRENCH R@ 1 VEND 10", "FRENCH_R 1 VEND 10")]
    [InlineData("BEF @#DJULIAN@ 1700", "BEF JULIAN 1700")]
    [InlineData("FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750", "FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750")]
    [InlineData("@#DROMAN@ 71", "_ROMAN 71")]
    [InlineData("@#DUNKNOWN@ 71", "_UNKNOWN 71")]
    public void Calendar_escape_is_written_as_a_keyword(string date, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", $"2 DATE {date}");

        Assert.Contains($"2 DATE {expected}", lines);
    }

    /// <summary>
    /// GEDCOM 7.0 reads BET as "no earlier than" and AND as "no later than", so the earlier date goes first.
    /// </summary>
    [Fact]
    public void Range_is_written_earliest_first()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE BET 1900 AND 1880");

        Assert.Contains("2 DATE BET 1880 AND 1900", lines);
    }

    /// <summary>
    /// ABT is a GEDCOM 7.0 keyword as it is in 5.5.1 (DateApprox), so an about date is written with ABT.
    /// </summary>
    [Fact]
    public void About_date_is_written_with_abt()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE ABT 1900");

        Assert.Contains("2 DATE ABT 1900", lines);
    }

    /// <summary>
    /// GEDCOM 7.0 has no dual years: the date gives the later year, and a phrase keeps the date as written.
    /// </summary>
    [Fact]
    public void Dual_year_is_written_as_the_later_year_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 DATE 30 JAN 1648/9");

        Assert.Equal(["1 BIRT", "2 DATE 30 JAN 1649", "3 PHRASE 30 JAN 1648/9"], Gedcom7Output.Structure(lines, "1 BIRT"));
    }
}
