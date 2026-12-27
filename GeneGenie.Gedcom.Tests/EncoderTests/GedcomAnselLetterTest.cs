// <copyright file="GedcomAnselLetterTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.EncoderTests;

/// <summary>
/// Tests each of ANSEL's letters and symbols against the table in GEDCOM 5.5.1's appendix C (ANSEL/ISO Latin alphabet), which
/// names them.
/// </summary>
public class GedcomAnselLetterTest
{
    /// <summary>
    /// Each byte is read as the character the table names.
    /// </summary>
    /// <param name="character">The first byte.</param>
    /// <param name="expected">The characters from that byte on.</param>
    [Theory]
    [InlineData(0xA1, "\u0141\u00D8\u0110\u00DE\u00C6\u0152\u02B9\u00B7\u266D\u00AE\u00B1\u01A0\u01AF\u02BE")]
    [InlineData(0xB0, "\u02BF\u0142\u00F8\u0111\u00FE\u00E6\u0153\u02BA\u0131\u00A3\u00F0")]
    [InlineData(0xBC, "\u01A1\u01B0\u25A1\u25A0\u00B0\u2113\u2117\u00A9\u266F\u00BF\u00A1")]
    [InlineData(0xCD, "eo\u00DF")]
    public void Byte_is_read_as_the_letter_in_the_table(int character, string expected)
    {
        var bytes = Enumerable.Range(character, expected.Length).Select(value => (byte)value).ToArray();
        using var reader = new StreamReader(new MemoryStream(bytes), new AnselEncoder());

        var text = reader.ReadToEnd();

        Assert.Equal(expected, text);
    }
}
