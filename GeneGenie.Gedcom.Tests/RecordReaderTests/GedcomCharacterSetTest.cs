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
    [InlineData("WINDOWS-1252", Utf8, "José")]
    [InlineData("ISO-8859-1", Utf8, "José")]
    [InlineData("ANSI", Utf8, "José")]
    [InlineData("UNICODE", "utf-16", "a\uFFFDb")]
    [InlineData("UNICODE", "utf-16BE", "Иван")]
    public void Named_character_set_is_read(string charValue, string encoding, string name)
    {
        var reader = Read(charValue, encoding, name);

        var read = (reader.Database.Repositories.Single().Name, reader.Warnings.Count);

        Assert.Equal((name, 0), read);
    }

    /// <summary>
    /// A file that starts with a byte order mark is read as what the mark says.
    /// </summary>
    /// <param name="encoding">The encoding the file is written in.</param>
    [Theory]
    [InlineData("utf-16")]
    [InlineData("utf-16BE")]
    [InlineData("utf-32")]
    [InlineData("utf-32BE")]
    public void File_with_a_byte_order_mark_is_read(string encoding)
    {
        var reader = Read("UNICODE", encoding, "Иван", byteOrderMark: "\uFEFF");

        var read = (reader.Database.Repositories.Single().Name, reader.Warnings.Count);

        Assert.Equal(("Иван", 0), read);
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
    /// A name in the wrong case is still a character set the library knows.
    /// </summary>
    [Fact]
    public void Character_set_in_lower_case_is_known()
    {
        var reader = Read("utf-8", "windows-1252", "José");

        var message = reader.Warnings.Single().Message;

        Assert.StartsWith("Some of the file's text isn't in UTF-8", message);
    }

    /// <summary>
    /// GEDCOM 7.0 is always UTF-8 and has no CHAR.
    /// </summary>
    /// <param name="charValue">The CHAR a program wrote anyway.</param>
    [Theory]
    [InlineData("WINDOWS-1251")]
    [InlineData("ANSEL")]
    [InlineData("ANSI")]
    public void Gedcom_7_0_file_is_read_as_utf_8(string charValue)
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.WithHeader([$"1 CHAR {charValue}"], ["0 @R1@ REPO", "1 NAME José"]));

        var database = GedcomRecordReader.CreateReader(path).Database;

        Assert.Equal("José", database.Repositories.Single().Name);
    }

    /// <summary>
    /// What a reader found in one file says nothing of the next one it reads.
    /// </summary>
    [Fact]
    public void Second_file_a_reader_reads_gets_no_warnings_of_the_first()
    {
        var firstPath = files.NewPath();
        File.WriteAllBytes(firstPath, Encoding.Latin1.GetBytes(string.Join('\n', TempGedcomFiles.Gedcom("ANSEL", "0 @R1@ REPO", "1 NAME a\u00FCb"))));
        var reader = GedcomRecordReader.CreateReader(firstPath);

        reader.ReadGedcom(files.Write(TempGedcomFiles.Gedcom("ANSEL", "0 @R1@ REPO", "1 NAME ab")));

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// A database stays as it was read when its reader reads another file.
    /// </summary>
    [Fact]
    public void Second_file_a_reader_reads_leaves_the_first_database_alone()
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SEX M", "1 SEX F")), replaceXRefs: false);
        var firstDatabase = reader.Database;
        firstDatabase.Individuals.Single().Sex = GedcomSex.Female;
        reader.ReadGedcom(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI")));

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, firstDatabase);

        Assert.Single(written, line => line == "1 SEX F");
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

    private GedcomRecordReader Read(string charValue, string encoding, string name, string byteOrderMark = "")
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var path = files.NewPath();
        var text = byteOrderMark + string.Join('\n', TempGedcomFiles.Gedcom(charValue, "0 @R1@ REPO", $"1 NAME {name}"));
        File.WriteAllBytes(path, Encoding.GetEncoding(encoding).GetBytes(text));
        return GedcomRecordReader.CreateReader(path, replaceXRefs: false);
    }
}
