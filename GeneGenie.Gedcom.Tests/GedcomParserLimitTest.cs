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
