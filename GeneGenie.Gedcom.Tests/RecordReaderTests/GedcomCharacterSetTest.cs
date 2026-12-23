// <copyright file="GedcomCharacterSetTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests that a file's letters are read in the character set it was written in, or that a warning says which one was taken
/// instead.
/// </summary>
public sealed class GedcomCharacterSetTest : IDisposable
{
    private const string Utf8 = "utf-8";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 5.5.1 allows ANSEL, UTF-8, UNICODE and ASCII, but programs name others too. .NET can read most of them.
    /// </summary>
    /// <param name="charValue">The header's CHAR.</param>
    /// <param name="encoding">The character set of the bytes in the file.</param>
    /// <param name="name">A repository's name.</param>
    [Theory]
    [InlineData("MACINTOSH", "macintosh", "José")]
    [InlineData("CP1251", "windows-1251", "Иван")]
    [InlineData("WINDOWS-1251", "windows-1251", "Иван")]
    [InlineData("ISO-8859-2", "iso-8859-2", "Łucja")]
    [InlineData("WINDOWS-1252", "windows-1252", "José")]
    [InlineData("ANSI", "windows-1252", "José")]
    [InlineData("ASCII", Utf8, "José")]
    [InlineData("UNICODE", Utf8, "José")]
    public void Named_character_set_is_read(string charValue, string encoding, string name)
    {
        var reader = Read(charValue, encoding, name);

        var read = (reader.Database.Repositories.Single().Name, reader.Warnings.Count);

        Assert.Equal((name, 0), read);
    }

    /// <summary>
    /// Text that isn't in the character set the header names is read as Windows-1252, and the warning names both.
    /// </summary>
    /// <param name="charValue">The header's CHAR.</param>
    [Theory]
    [InlineData("ASCII")]
    [InlineData("UTF-8")]
    [InlineData("KLINGON")]
    public void Text_in_another_character_set_is_reported(string charValue)
    {
        var reader = Read(charValue, "windows-1252", "José");

        var warning = reader.Warnings.Single();

        Assert.Equal(("José", 5, true), (reader.Database.Repositories.Single().Name, warning.LineNumber, warning.Message.Contains(charValue)));
    }

    /// <summary>
    /// A byte ANSEL doesn't define can't be read, so it is reported.
    /// </summary>
    [Fact]
    public void Byte_that_ansel_does_not_define_is_reported()
    {
        var path = files.NewPath();
        File.WriteAllBytes(path, Encoding.Latin1.GetBytes(string.Join('\n', TempGedcomFiles.Gedcom("ANSEL", "0 @R1@ REPO", "1 NAME a\u00FCb"))));

        var warnings = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Warnings;

        Assert.Equal([(GedcomReaderWarningCode.InvalidValue, 5)], warnings.Select(warning => (warning.Code, warning.LineNumber)));
    }

    private GedcomRecordReader Read(string charValue, string encoding, string name)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var path = files.NewPath();
        var text = string.Join('\n', TempGedcomFiles.Gedcom(charValue, "0 @R1@ REPO", $"1 NAME {name}"));
        File.WriteAllBytes(path, Encoding.GetEncoding(encoding).GetBytes(text));
        return GedcomRecordReader.CreateReader(path, replaceXRefs: false);
    }
}
