// <copyright file="Gedcom7MultimediaTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the multimedia structures <see cref="Gedcom7RecordWriter"/> writes.
/// </summary>
public sealed class Gedcom7MultimediaTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 gives a file's format as a media type, mapped from the 5.5.1 format by the migration guide's table.
    /// </summary>
    /// <param name="format">The 5.5.1 format.</param>
    /// <param name="mediaType">The 7.0 media type.</param>
    [Theory]
    [InlineData("bmp", "image/bmp")]
    [InlineData("gif", "image/gif")]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("ole", "application/ole")]
    [InlineData("pcx", "image/vnd.zbrush.pcx")]
    [InlineData("tiff", "image/tiff")]
    [InlineData("wav", "audio/wav")]
    public void File_format_is_written_as_a_media_type(string format, string mediaType)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", $"2 FORM {format}");

        Assert.Equal(["1 FILE scan", $"2 FORM {mediaType}"], Gedcom7Output.Structure(lines, "1 FILE scan").Take(2));
    }

    /// <summary>
    /// In GEDCOM 7.0 a multimedia record's title belongs to its file.
    /// </summary>
    [Fact]
    public void Title_is_written_under_the_file()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", "2 FORM jpeg", "2 TITL Census page");

        Assert.Equal(["1 FILE scan", "2 FORM image/jpeg", "2 TITL Census page"], Gedcom7Output.Structure(lines, "1 FILE scan"));
    }

    /// <summary>
    /// A 5.5.1 embedded multimedia link has its title beside the file; in 7.0 the title belongs to the file.
    /// </summary>
    [Fact]
    public void Title_of_an_embedded_link_is_written_under_the_file()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 OBJE", "2 FILE scan", "3 FORM jpeg", "2 TITL Census page");

        Assert.Equal(["1 FILE scan", "2 FORM image/jpeg", "2 TITL Census page"], Gedcom7Output.Structure(lines, "1 FILE scan"));
    }
}
