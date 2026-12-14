// <copyright file="Gedcom7EnumerationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes enumeration values as GEDCOM 7.0 spells them.
/// </summary>
public sealed class Gedcom7EnumerationTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 enumeration values are upper case, where 5.5.1 had some in lower case.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The line the 7.0 file should have.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI adopted|0 @F1@ FAM|1 CHIL @I1@", "2 PEDI ADOPTED")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI foster|0 @F1@ FAM|1 CHIL @I1@", "2 PEDI FOSTER")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT challenged|0 @F1@ FAM|1 CHIL @I1@", "2 STAT CHALLENGED")]
    [InlineData("0 @I1@ INDI|1 RESN confidential", "1 RESN CONFIDENTIAL")]
    [InlineData("0 @I1@ INDI|1 RESN privacy", "1 RESN PRIVACY")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE married", "2 TYPE MARRIED")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE aka", "2 TYPE AKA")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 REPO @R1@|2 CALN 12|3 MEDI book|0 @R1@ REPO|1 NAME Archive", "3 MEDI BOOK")]
    public void Enumeration_value_is_upper_case(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Contains(expected, lines);
    }
}
