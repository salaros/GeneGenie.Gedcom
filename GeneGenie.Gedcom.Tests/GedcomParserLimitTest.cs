// <copyright file="GedcomParserLimitTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// The GEDCOM 5.5.1 limits on a line, which the parser applies unless the header says the file is 7.0.
/// </summary>
public class GedcomParserLimitTest
{
    /// <summary>
    /// 5.5.1 allows levels up to 99.
    /// </summary>
    [Fact]
    public void Level_above_ninety_nine_is_rejected()
    {
        var parser = new GedcomParser();

        var error = parser.GedcomParse("100 NOTE deep\n");

        Assert.Equal(GedcomErrorState.LevelInvalid, error);
    }

    /// <summary>
    /// A level too big for a number is rejected in both versions, though 7.0 has no limit. It once wrapped round to a
    /// small one, 4294967297 to 1, so the line went under a line it isn't under.
    /// </summary>
    /// <param name="version">The version in the header.</param>
    /// <param name="level">The level.</param>
    [Theory]
    [InlineData("5.5.1", "4294967297")]
    [InlineData("5.5.1", "18446744073709551617")]
    [InlineData("7.0", "4294967297")]
    [InlineData("7.0", "18446744073709551617")]
    [InlineData("7.0", "2147483648")]
    public void Level_too_big_for_a_number_is_rejected(string version, string level)
    {
        var parser = new GedcomParser();

        var error = parser.GedcomParse($"0 HEAD\n1 GEDC\n2 VERS {version}\n{level} NOTE deep\n");

        Assert.Equal(GedcomErrorState.LevelInvalid, error);
    }

    /// <summary>
    /// 7.0 has no limit on levels, so one above 5.5.1's is read.
    /// </summary>
    [Fact]
    public void Level_above_ninety_nine_is_read_in_gedcom7()
    {
        var parser = new GedcomParser();

        _ = parser.GedcomParse("0 HEAD\n1 GEDC\n2 VERS 7.0\n100 NOTE deep\n");

        Assert.Equal(100, parser.Level);
    }

    /// <summary>
    /// 5.5.1 limits an xref to 22 characters, so one of 36 is rejected.
    /// </summary>
    [Fact]
    public void Xref_longer_than_twenty_two_characters_is_rejected()
    {
        var parser = new GedcomParser();

        var error = parser.GedcomParse("0 @ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789@ INDI\n");

        Assert.Equal(GedcomErrorState.XrefIDTooLong, error);
    }
}
