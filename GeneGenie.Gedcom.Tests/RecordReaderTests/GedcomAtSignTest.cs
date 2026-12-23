// <copyright file="GedcomAtSignTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests for at signs in the text of a GEDCOM 5.5.1 file. In 5.5.1 every at sign in a line value is
/// written twice, "@@", and the value read back has one.
/// </summary>
public sealed class GedcomAtSignTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A value that starts with a doubled at sign is text, not a pointer, and reads back with one at sign.
    /// </summary>
    [Fact]
    public void Leading_doubled_at_sign_is_read_as_one()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/", "2 NPFX @@me"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("@me", reader.Database.Individuals.Single().Names.Single().Prefix);
    }

    /// <summary>
    /// A doubled at sign inside a value reads back as one at sign.
    /// </summary>
    [Fact]
    public void Doubled_at_sign_inside_text_is_read_as_one()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/", "2 NPFX one @@ two"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("one @ two", reader.Database.Individuals.Single().Names.Single().Prefix);
    }

    /// <summary>
    /// A value that starts like a calendar escape, such as <c>@#DJULIAN@</c>, but has no second at sign isn't valid
    /// 5.5.1, which doubles an at sign in text. It is read as text, as other text with a single at sign is.
    /// </summary>
    /// <param name="value">The NAME value.</param>
    [Theory]
    [InlineData("@#x /S/")]
    [InlineData("@#")]
    [InlineData("Ann @#x")]
    public void Unfinished_escape_is_read_as_text(string value)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", $"1 NAME {value}"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(value, reader.Database.Individuals.Single().Names.Single().WrittenName);
    }

    /// <summary>
    /// The version of the program that wrote the file, HEAD.SOUR.VERS, says nothing about the GEDCOM version,
    /// so a 5.5.1 file written by version 7.0 of a program still reads a doubled at sign as one.
    /// </summary>
    /// <param name="header">The header lines, with a bar between lines.</param>
    [Theory]
    [InlineData("0 HEAD|1 SOUR APP|2 VERS 7.0|1 GEDC|2 VERS 5.5.1|2 FORM LINEAGE-LINKED|1 CHAR UTF-8")]
    [InlineData("0 HEAD|1 GEDC|2 VERS 5.5.1|2 FORM LINEAGE-LINKED|1 SOUR APP|2 VERS 7.0|1 CHAR UTF-8")]
    public void Program_version_seven_does_not_make_the_file_gedcom7(string header)
    {
        var path = files.Write([.. header.Split('|'), "0 @I1@ INDI", "1 NAME John /Smith/", "2 NPFX one @@ two", "0 TRLR"]);

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("one @ two", reader.Database.Individuals.Single().Names.Single().Prefix);
    }
}
