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
    /// GEDCOM 7.0 requires a media type for every format, not only those in the migration guide's table. The guide's
    /// own example writes jpg as image/jpeg, and the other media types are those the IANA registers for the format.
    /// </summary>
    /// <param name="format">The 5.5.1 format.</param>
    /// <param name="mediaType">The 7.0 media type.</param>
    [Theory]
    [InlineData("jpg", "image/jpeg")]
    [InlineData("JPG", "image/jpeg")]
    [InlineData("tif", "image/tiff")]
    [InlineData("png", "image/png")]
    [InlineData("svg", "image/svg+xml")]
    [InlineData("webp", "image/webp")]
    [InlineData("mp3", "audio/mpeg")]
    [InlineData("mp4", "video/mp4")]
    [InlineData("mpg", "video/mpeg")]
    [InlineData("mov", "video/quicktime")]
    [InlineData("pdf", "application/pdf")]
    [InlineData("doc", "application/msword")]
    [InlineData("rtf", "application/rtf")]
    [InlineData("xml", "application/xml")]
    [InlineData("txt", "text/plain")]
    [InlineData("htm", "text/html")]
    [InlineData("html", "text/html")]
    [InlineData("ged", "text/vnd.familysearch.gedcom")]
    public void File_format_outside_the_guide_table_is_written_as_its_media_type(string format, string mediaType)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", $"2 FORM {format}");

        Assert.Equal(["1 FILE scan", $"2 FORM {mediaType}"], Gedcom7Output.Structure(lines, "1 FILE scan").Take(2));
    }

    /// <summary>
    /// A format with no registered media type is written as an unregistered application type (RFC 2045 section 5.1
    /// allows x- subtypes), keeping only the characters a subtype may have (RFC 6838 section 4.2).
    /// </summary>
    /// <param name="format">The 5.5.1 format.</param>
    /// <param name="mediaType">The 7.0 media type.</param>
    [Theory]
    [InlineData("dat", "application/x-dat")]
    [InlineData("My Format", "application/x-myformat")]
    [InlineData("???", "application/octet-stream")]
    public void File_format_with_no_media_type_is_written_as_an_unregistered_type(string format, string mediaType)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", $"2 FORM {format}");

        Assert.Equal(["1 FILE scan", $"2 FORM {mediaType}"], Gedcom7Output.Structure(lines, "1 FILE scan").Take(2));
    }

    /// <summary>
    /// A file added in code takes its format from the file name's extension, dot included, which is still written
    /// as the media type.
    /// </summary>
    [Fact]
    public void Format_of_a_file_added_in_code_is_written_as_a_media_type()
    {
        var database = new GedcomDatabase();
        var media = new GedcomMultimediaRecord(database);
        media.AddMultimediaFile("scan.jpg");

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("2 FORM image/jpeg", Gedcom7Output.Structure(lines, "1 FILE scan.jpg"));
    }

    /// <summary>
    /// A media type read from a 7.0 file, such as maximal70.ged's audio/mp3, is already a 7.0 format and is kept.
    /// </summary>
    [Fact]
    public void Gedcom7_media_type_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @O1@ OBJE", "1 FILE media/original.mp3", "2 FORM audio/mp3");

        Assert.Equal(["1 FILE media/original.mp3", "2 FORM audio/mp3"], Gedcom7Output.Structure(lines, "1 FILE media/original.mp3"));
    }

    /// <summary>
    /// GEDCOM 7.0 writes a file's location as a URL (FilePath, a WHATWG valid URL string). A 5.5.1 path becomes a file
    /// URL when it is absolute, in RFC 8089's form (file:///c:/windows/absolute in the official filename-1.ged), and a
    /// relative URL with slashes when it is relative. A character a URL can't hold as it is, such as a space, # or a
    /// lone %, is percent-encoded; a letter outside ASCII is allowed in a valid URL string and is kept.
    /// </summary>
    /// <param name="path">The 5.5.1 path.</param>
    /// <param name="url">The 7.0 URL.</param>
    [Theory]
    [InlineData(@"d:\Media\1896-02-04-John-Smith.jpg", "file:///d:/Media/1896-02-04-John-Smith.jpg")]
    [InlineData(@"C:\My Photos\scan 1.jpg", "file:///C:/My%20Photos/scan%201.jpg")]
    [InlineData("C:/Photos/scan.jpg", "file:///C:/Photos/scan.jpg")]
    [InlineData(@"C:\Fotos\Brontë.jpg", "file:///C:/Fotos/Brontë.jpg")]
    [InlineData(@"\\server\share\scan.jpg", "file://server/share/scan.jpg")]
    [InlineData("/home/ann/scan.jpg", "file:///home/ann/scan.jpg")]
    [InlineData(@"media\scan.jpg", "media/scan.jpg")]
    [InlineData(@"media\photo #2.jpg", "media/photo%20%232.jpg")]
    [InlineData("100%.jpg", "100%25.jpg")]
    [InlineData("https://example.com/scan.jpg", "https://example.com/scan.jpg")]
    public void File_path_is_written_as_a_url(string path, string url)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", $"1 FILE {path}", "2 FORM jpg");

        Assert.Contains($"1 FILE {url}", lines);
    }

    /// <summary>
    /// A URL read from a 7.0 file is already a 7.0 file path and is written back as it is. The values are the official
    /// filename-1.ged's, which include percent-encoded bytes that must not be encoded again.
    /// </summary>
    /// <param name="url">The 7.0 URL.</param>
    [Theory]
    [InlineData("file:///unix/absolute")]
    [InlineData("file:///c:/windows/absolute")]
    [InlineData("file://host.example.com/server")]
    [InlineData("a/relative/path")]
    [InlineData("most/paths%3Fget%23escaped%5Blike%5Dthis")]
    [InlineData("https%3a//not.a.url/even-though-similar")]
    [InlineData("https://host.example.com?with=args#and-frags")]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/1/16/Charlotte_Brontë_2.jpg")]
    [InlineData("https://upload.wikimedia.org/wikipedia/commons/1/16/Charlotte_Bront%C3%AB_2.jpg")]
    [InlineData("META-INF/example")]
    public void Gedcom7_file_url_is_kept(string url)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @O1@ OBJE", $"1 FILE {url}", "2 FORM image/bmp");

        Assert.Contains($"1 FILE {url}", lines);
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
    /// A title that runs over several lines keeps its CONT lines when it moves under the file.
    /// </summary>
    [Fact]
    public void Title_under_the_file_keeps_its_line_breaks()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", "2 FORM jpeg", "1 TITL Multi", "2 CONT line two");

        Assert.Equal(["1 FILE scan", "2 FORM image/jpeg", "2 TITL Multi", "3 CONT line two"], Gedcom7Output.Structure(lines, "1 FILE scan"));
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

    /// <summary>
    /// 7.0 gives a file's medium under its format, FILE.FORM.MEDI, as the official obje-1.ged does, and a 7.0 file
    /// read and saved keeps it there.
    /// </summary>
    [Fact]
    public void Gedcom7_file_medium_is_written_back_under_the_format()
    {
        string[] file = ["1 FILE example.jpg", "2 FORM image/jpeg", "3 MEDI PHOTO"];

        var lines = Gedcom7Output.FromGedcom7(files, [], ["0 @O1@ OBJE", .. file]);

        Assert.Equal(file, Gedcom7Output.Structure(lines, "1 FILE example.jpg"));
    }

    /// <summary>
    /// 5.5.1's FILE.FORM.TYPE is 7.0's FILE.FORM.MEDI, whose value is an enumeration, so a 5.5.1 medium is written as
    /// the 7.0 value of the same name.
    /// </summary>
    [Fact]
    public void Gedcom551_file_medium_is_written_as_medi_under_the_format()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE scan", "2 FORM jpeg", "3 TYPE photo");

        Assert.Equal(["1 FILE scan", "2 FORM image/jpeg", "3 MEDI PHOTO"], Gedcom7Output.Structure(lines, "1 FILE scan"));
    }

    /// <summary>
    /// A multimedia object written in place becomes a record, so a source citation under it, and what is under that,
    /// moves up with it.
    /// </summary>
    /// <param name="lines">The object where it is written in place, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 OBJE|2 FILE a.jpg|3 FORM jpg|2 SOUR @S1@|3 PAGE 3|3 DATA|4 DATE 1 JAN 2000|4 TEXT t")]
    [InlineData("1 BIRT|2 OBJE|3 FILE a.jpg|4 FORM jpg|3 SOUR @S1@|4 PAGE 3|4 DATA|5 DATE 1 JAN 2000|5 TEXT t")]
    public void Source_citation_of_media_written_in_place_moves_with_it(string lines)
    {
        var written = Gedcom7Output.FromGedcom551(files, ["0 @I1@ INDI", .. lines.Split('|'), "0 @S1@ SOUR", "1 TITL Album"]);

        Assert.Equal(["1 SOUR @S1@", "2 PAGE 3", "2 DATA", "3 DATE 1 JAN 2000", "3 TEXT t"], Gedcom7Output.Structure(written, "1 SOUR @S1@"));
    }
}
