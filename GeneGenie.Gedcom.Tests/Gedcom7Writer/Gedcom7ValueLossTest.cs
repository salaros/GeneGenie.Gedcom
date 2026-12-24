// <copyright file="Gedcom7ValueLossTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that a value of a 5.5.1 file that 7.0 has no place for isn't left out of the 7.0 file, nor takes the lines around it
/// with it.
/// </summary>
public sealed class Gedcom7ValueLossTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The text is in a NOTE, a PHRASE or an extension structure, and what else the structure holds stays.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT, Census|3 DATE FROM 1900 TO 1901|3 PLAC Rome", "1 DATA|2 EVEN BIRT|3 DATE FROM 1900 TO 1901|3 PLAC Rome|2 NOTE Events: Census")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN Census|3 DATE FROM 1900 TO 1901", "1 DATA|2 EVEN EVEN|3 DATE FROM 1900 TO 1901|2 NOTE Events: Census")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN Census", "1 DATA|2 EVEN EVEN|2 NOTE Events: Census")]
    [InlineData("0 @I1@ INDI|1 SEX N", "0 @I1@ INDI|1 SEX U|1 NOTE Sex: N")]
    [InlineData("0 @I1@ INDI|1 SEX Male", "0 @I1@ INDI|1 SEX M")]
    [InlineData("0 @I1@ INDI|1 SEX F|1 SEX Neither", "0 @I1@ INDI|1 SEX F|1 _SEX Neither")]
    [InlineData("0 @I1@ INDI|1 NAME Ann|2 ROMN An|3 TYPE Wade-Giles", "2 TRAN An|3 LANG und-Latn|3 _TYPE Wade-Giles")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT COMPLETED|3 DATE 1 JAN 1950|3 DATE summer", "2 STAT COMPLETED|3 DATE 1 JAN 1950|3 _DATE summer")]
    public void Value_gedcom7_has_no_place_for_is_kept(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }
}
