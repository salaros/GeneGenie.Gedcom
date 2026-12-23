// <copyright file="Gedcom7MultimediaWithoutFileTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests a multimedia record with no file. 7.0 requires at least one FILE in it (cardinalities.tsv), and none can be
/// made up, so the record is left out of 7.0 output, and the reader warns about it before that.
/// </summary>
public sealed class Gedcom7MultimediaWithoutFileTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The record is left out, and a pointer to it is a void one, as a pointer to any other missing record is.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OBJE @O1@|0 @O1@ OBJE|1 TITL Portrait|1 NOTE Lost")]
    [InlineData("0 @I1@ INDI|1 OBJE @O1@|0 @O1@ OBJE|1 FILE|2 FORM jpg")]
    [InlineData("0 @I1@ INDI|1 OBJE|2 TITL Portrait")]
    public void Record_without_a_file_is_left_out(string recordLines)
    {
        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(["0 @I1@ INDI", "1 OBJE @VOID@", "0 TRLR"], written.SkipWhile(line => line != "0 @I1@ INDI"));
    }

    /// <summary>
    /// What an extension's pointer points to is up to the extension, so one to a record the file never had is written as
    /// read. One to the record that is left out would point to nothing because of this, so it is a void one too.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The extension's line in the 7.0 file.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 _PHOTO @O1@", "1 _PHOTO @VOID@")]
    [InlineData("0 @I1@ INDI|1 _ALBUM|2 _PHOTO @O1@", "2 _PHOTO @VOID@")]
    [InlineData("0 @X1@ _ALBUM|1 _PHOTO @O1@", "1 _PHOTO @VOID@")]
    [InlineData("0 @I1@ INDI|1 _PHOTO @O9@", "1 _PHOTO @O9@")]
    public void Extension_pointer_to_a_record_left_out_is_void(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom551(files, [.. recordLines.Split('|'), "0 @O1@ OBJE", "1 TITL Portrait"]);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// A record with a file is written, though another of its files has no name. That one is left out with the lines
    /// under it, which don't become the other file's.
    /// </summary>
    /// <param name="fileLines">The record's files, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 FILE|2 FORM png|2 TITL Lost|1 FILE a.jpg|2 FORM jpg|2 TITL Kept")]
    [InlineData("1 FILE a.jpg|2 FORM jpg|2 TITL Kept|1 FILE|2 FORM png|2 TITL Lost")]
    [InlineData("1 FILE|2 TITL Lost|1 FILE a.jpg|2 FORM jpg|2 TITL Kept|1 FILE")]
    public void Record_with_a_file_is_written(string fileLines)
    {
        var written = Gedcom7Output.FromGedcom551(files, ["0 @O1@ OBJE", .. fileLines.Split('|')]);

        Assert.Equal(["0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg", "2 TITL Kept"], Gedcom7Output.Structure(written, "0 @O1@ OBJE"));
    }

    /// <summary>
    /// A FILE line with no name and nothing under it says nothing, so it isn't written to 5.5.1 either.
    /// </summary>
    [Fact]
    public void File_with_nothing_under_it_is_not_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "1 FILE"));

        var database = GedcomRecordReader.CreateReader(path).Database;

        Assert.Equal(["a.jpg"], database.Media.Single().Files.Select(file => file.Filename));
    }

    /// <summary>
    /// A 7.0 file's lines under a FILE with no name are kept as read, so the reader warns about that file as about one
    /// with a format or title.
    /// </summary>
    /// <param name="keptLines">The lines under the FILE, separated by a bar.</param>
    [Theory]
    [InlineData("2 _X x")]
    [InlineData("2 TRAN b.jpg|3 FORM image/jpeg")]
    public void Reader_warns_about_a_file_without_a_name_that_has_lines_kept_as_read(string keptLines)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(["0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg", "1 FILE", .. keptLines.Split('|')]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([GedcomReaderWarningCode.MultimediaWithoutFile], reader.Warnings.Select(warning => warning.Code));
    }

    /// <summary>
    /// 5.5.1 output still has the file with no name and the extension line under it.
    /// </summary>
    [Fact]
    public void Extension_under_a_file_without_a_name_is_written_to_5_5_1()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg", "1 FILE", "2 _X x"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "1 FILE ", "2 FORM Unknown", "2 _X x"], Gedcom7Output.Structure(written, "0 @O1@ OBJE"));
    }

    /// <summary>
    /// A FORM or primary flag before the FILE lines is of the FILE after it, which is the first that says anything.
    /// </summary>
    /// <param name="fileLines">The record's lines, separated by a bar.</param>
    /// <param name="expected">The files read: name, format, title and whether it is the primary one.</param>
    [Theory]
    [InlineData("1 FORM jpg|1 FILE|2 TITL T", "|jpg|T|False")]
    [InlineData("1 FILE|1 FILE|2 TITL T", "||T|False")]
    [InlineData("1 FORM jpg|1 FILE|1 FILE a.jpg", "a.jpg|jpg||False")]
    [InlineData("1 FORM jpg|1 FILE||1 FILE a.jpg", "a.jpg|jpg||False")]
    [InlineData("1 _PRIM Y|1 FILE|1 FILE a.jpg|2 FORM jpg", "a.jpg|jpg||True")]
    public void Lines_before_a_file_without_a_name_are_of_one_file(string fileLines, string expected)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", ["0 @O1@ OBJE", .. fileLines.Split('|')]));

        var database = GedcomRecordReader.CreateReader(path).Database;

        Assert.Equal([expected], database.Media.Single().Files.Select(file => $"{file.Filename}|{file.Format}|{file.Title}|{file.IsPrimary}"));
    }

    /// <summary>
    /// Two files with no name are two files, each with what is under it.
    /// </summary>
    [Fact]
    public void Files_without_a_name_stay_apart()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE", "2 TITL One", "1 FILE", "2 TITL Two"));

        var database = GedcomRecordReader.CreateReader(path).Database;

        Assert.Equal(["One", "Two"], database.Media.Single().Files.Select(file => file.Title));
    }

    /// <summary>
    /// 5.5 put FORM beside FILE, before it, so a file with a name that follows such a FORM is the one it describes.
    /// </summary>
    [Fact]
    public void Form_beside_a_file_is_still_that_files()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 OBJE", "2 FORM jpg", "2 FILE a.jpg");

        Assert.Contains("2 FORM image/jpeg", written);
    }

    /// <summary>
    /// 5.5.1 output still has the record, so nothing is lost there.
    /// </summary>
    [Fact]
    public void Record_without_a_file_is_written_to_5_5_1()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 RIN 5"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @O1@ OBJE", "1 RIN 5"], Gedcom7Output.Structure(written, "0 @O1@ OBJE"));
    }

    /// <summary>
    /// The reader warns about the record, with the line it starts on.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="line">The line after the header the warning is about.</param>
    [Theory]
    [InlineData("0 @O1@ OBJE|1 TITL Portrait", 1)]
    [InlineData("0 @O1@ OBJE|1 FILE|2 FORM jpg", 1)]
    [InlineData("0 @I1@ INDI|1 OBJE|2 TITL Portrait|1 SEX M", 2)]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM jpg|1 FILE|2 FORM png", 1)]
    public void Reader_warns_about_a_record_without_a_file(string recordLines, int line)
    {
        string[] file = ["0 HEAD", "1 GEDC", "2 VERS 5.5.1", .. recordLines.Split('|'), "0 TRLR"];
        const int HeaderLines = 3;

        var reader = GedcomRecordReader.CreateReader(files.Write(file));

        Assert.Equal([(GedcomReaderWarningCode.MultimediaWithoutFile, HeaderLines + line)], reader.Warnings.Select(warning => (warning.Code, warning.LineNumber)));
    }

    /// <summary>
    /// The warning has the id the reader gave the record, which isn't the file's when an earlier record has that.
    /// </summary>
    [Fact]
    public void Warning_has_the_id_the_record_was_given()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "0 @O1@ OBJE", "1 TITL Portrait"));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        var warning = reader.Warnings.Single(warning => warning.Code == GedcomReaderWarningCode.MultimediaWithoutFile);
        Assert.Equal("Portrait", ((GedcomMultimediaRecord)reader.Database[warning.XRefId]).Title);
    }

    /// <summary>
    /// A record with a file, or a pointer to one, isn't warned about.
    /// </summary>
    [Fact]
    public void Reader_does_not_warn_about_a_record_with_a_file()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 OBJE @O1@", "1 OBJE", "2 FILE b.jpg", "0 @O1@ OBJE", "1 FILE a.jpg"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }
}
