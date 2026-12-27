// <copyright file="Gedcom7InGedcom551Test.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 files and writes them as GEDCOM 5.5.1, which must then be valid 5.5.1
/// (ged551.pdf): a value that 7.0 writes in its own form, such as a BCE epoch, a BCP 47 language tag or a media
/// type, is written in 5.5.1's form, and a structure that 5.5.1 doesn't have there is left out. A 5.5.1 file's
/// values are written back as read.
/// </summary>
public sealed class Gedcom7InGedcom551Test : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 7.0 names the epoch before the common era BCE (grammar.abnf: <c>epoch = %s"BCE" / extTag</c>), where 5.5.1
    /// writes B.C. after the year (ged551.pdf, DATE_GREG: <c>&lt;YEAR_GREG&gt;[B.C.]</c>).
    /// </summary>
    /// <param name="date">The 7.0 date.</param>
    /// <param name="expected">The DATE line 5.5.1 writes.</param>
    [Theory]
    [InlineData("1042 BCE", "2 DATE 1042 B.C.")]
    [InlineData("OCT 1401 BCE", "2 DATE OCT 1401 B.C.")]
    [InlineData("TO DEC 1042 BCE", "2 DATE TO DEC 1042 B.C.")]
    [InlineData("FROM JAN 1689 TO 15 NOV 314 BCE", "2 DATE FROM JAN 1689 TO 15 NOV 314 B.C.")]
    [InlineData("BET 10 BCE AND 5 BCE", "2 DATE BET 10 B.C. AND 5 B.C.")]
    [InlineData("TO JULIAN 1042 BCE", "2 DATE TO @#DJULIAN@ 1042 B.C.")]
    public void Date_before_the_common_era_is_written_with_the_gedcom551_epoch(string date, string expected)
    {
        var database = Read($"0 @I1@ INDI|1 BIRT|2 DATE {date}");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 BIRT", expected], Gedcom7Output.Structure(written, "1 BIRT"));
    }

    /// <summary>
    /// A 5.5.1 file's date is written as read, even with a 7.0 epoch, which 5.5.1 doesn't have.
    /// </summary>
    [Fact]
    public void Gedcom551_date_with_a_gedcom7_epoch_is_written_as_read()
    {
        var database = ReadGedcom551("0 @I1@ INDI|1 BIRT|2 DATE 1042 BCE");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("2 DATE 1042 BCE", written);
    }

    /// <summary>
    /// 7.0's LANG is a BCP 47 language tag ("<c>LANG</c> payloads are now language tags", changelog), where 5.5.1's
    /// LANGUAGE_ID names the language in English, such as English. A tag is written as the name 5.5.1 has for its
    /// language, and a tag whose language 5.5.1 doesn't name is left out, as LANG is optional there.
    /// </summary>
    /// <param name="tag">The 7.0 header's LANG.</param>
    /// <param name="expected">The LANG lines the 5.5.1 header has.</param>
    [Theory]
    [InlineData("en-US", "1 LANG English")]
    [InlineData("en", "1 LANG English")]
    [InlineData("ca-ES", "1 LANG Catalan_Spn")]
    [InlineData("cmn", "1 LANG Mandrin")]
    [InlineData("und", "")]
    [InlineData("tlh", "")]
    public void Header_language_tag_is_written_as_the_gedcom551_language_name(string tag, string expected)
    {
        var path = files.Write(Gedcom7Files.WithHeader([$"1 LANG {tag}"], []));
        var database = GedcomRecordReader.CreateReader(path).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Lines(expected), written.Where(line => line.StartsWith("1 LANG", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A submitter's languages are written as 5.5.1 language names, each once, and at most three of them, as
    /// 5.5.1 allows (SUBMITTER_RECORD: <c>+1 LANG &lt;LANGUAGE_PREFERENCE&gt; {0:3}</c>).
    /// </summary>
    /// <param name="languages">The 7.0 submitter's LANG lines, with a bar between them.</param>
    /// <param name="expected">The 5.5.1 submitter's LANG lines, with a bar between them.</param>
    [Theory]
    [InlineData("1 LANG en-US|1 LANG en-GB", "1 LANG English")]
    [InlineData("1 LANG af|1 LANG sq|1 LANG am|1 LANG en|1 LANG ja", "1 LANG Afrikaans|1 LANG Albanian|1 LANG Amharic")]
    [InlineData("1 LANG und|1 LANG de", "1 LANG German")]
    public void Submitter_language_tags_are_written_as_gedcom551_language_names(string languages, string expected)
    {
        var database = Read($"0 @U1@ SUBM|1 NAME Ann|{languages}");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Lines(expected), Gedcom7Output.Structure(written, "0 @U1@ SUBM").Where(line => line.StartsWith("1 LANG", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A 5.5.1 file's language is written as read.
    /// </summary>
    [Fact]
    public void Gedcom551_language_is_written_as_read()
    {
        var database = ReadGedcom551("0 @U1@ SUBM|1 NAME Ann|1 LANG en");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 LANG en", written);
    }

    /// <summary>
    /// 7.0's FORM is a media type, where 5.5.1's MULTIMEDIA_FORMAT is a file format word, one of bmp, gif, jpg, ole,
    /// pcx, tif and wav (migrate.md, Non-pointer OBJE Substructures, gives the mapping). A media type 5.5.1 has no
    /// word for is written as the file name's extension, the form 5.5.1 uses, or else as its subtype.
    /// </summary>
    /// <param name="file">The 7.0 file name.</param>
    /// <param name="mediaType">The 7.0 FORM.</param>
    /// <param name="expected">The FORM line 5.5.1 writes.</param>
    [Theory]
    [InlineData("a.jpg", "image/jpeg", "2 FORM jpg")]
    [InlineData("a", "image/jpeg", "2 FORM jpg")]
    [InlineData("a", "image/tiff", "2 FORM tif")]
    [InlineData("a", "image/bmp", "2 FORM bmp")]
    [InlineData("a", "image/gif", "2 FORM gif")]
    [InlineData("a", "application/ole", "2 FORM ole")]
    [InlineData("a", "image/vnd.zbrush.pcx", "2 FORM pcx")]
    [InlineData("a", "audio/wav", "2 FORM wav")]
    [InlineData("a", "text/plain", "2 FORM txt")]
    [InlineData("a", "text/vnd.familysearch.gedcom", "2 FORM ged")]
    [InlineData("media/original.mp3", "audio/mp3", "2 FORM mp3")]
    [InlineData("https://example.org/Bront%C3%AB_2.jpg", "image/jpg", "2 FORM jpg")]
    [InlineData("a", "application/x-other", "2 FORM other")]
    public void Media_type_is_written_as_a_gedcom551_format(string file, string mediaType, string expected)
    {
        var database = Read($"0 @O1@ OBJE|1 FILE {file}|2 FORM {mediaType}");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal([$"1 FILE {file}", expected], Gedcom7Output.Structure(written, $"1 FILE {file}"));
    }

    /// <summary>
    /// A 5.5.1 file's format is written as read.
    /// </summary>
    [Fact]
    public void Gedcom551_format_is_written_as_read()
    {
        var database = ReadGedcom551("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("2 FORM image/jpeg", written);
    }

    /// <summary>
    /// 7.0's MEDI OTHER names its medium in a PHRASE, which 5.5.1 doesn't have, and OTHER isn't a 5.5.1
    /// SOURCE_MEDIA_TYPE. As the medium is optional in 5.5.1, it is left out, under a file's FORM and under a call
    /// number.
    /// </summary>
    /// <param name="lines">The 7.0 records, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|3 MEDI OTHER|4 PHRASE Portrait")]
    [InlineData("0 @S1@ SOUR|1 TITL Letters|1 REPO @R1@|2 CALN 123|3 MEDI OTHER|4 PHRASE Scrapbook|0 @R1@ REPO|1 NAME Archive")]
    public void Other_medium_is_left_out_of_gedcom551(string lines)
    {
        var database = Read(lines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(written, line => line.EndsWith(" OTHER", StringComparison.Ordinal));
    }

    /// <summary>
    /// 5.5.1's ROLE_IN_EVENT is CHIL, HUSB, WIFE, MOTH, FATH, SPOU or a descriptor in brackets
    /// (<c>(&lt;ROLE_DESCRIPTOR&gt;)</c>). A 7.0 role 5.5.1 doesn't have is written as a descriptor: ROLE OTHER's
    /// PHRASE, or the role's name in words.
    /// </summary>
    /// <param name="role">The 7.0 ROLE and the lines under it, with a bar between lines.</param>
    /// <param name="expected">The ROLE line 5.5.1 writes.</param>
    [Theory]
    [InlineData("4 ROLE OTHER|5 PHRASE Godfather", "4 ROLE (Godfather)")]
    [InlineData("4 ROLE OTHER", "4 ROLE (Other)")]
    [InlineData("4 ROLE WITN", "4 ROLE (Witness)")]
    [InlineData("4 ROLE FRIEND", "4 ROLE (Friend)")]
    [InlineData("4 ROLE HUSB", "4 ROLE HUSB")]
    public void Citation_role_is_written_as_a_gedcom551_role(string role, string expected)
    {
        var database = Read($"0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 EVEN BIRT|{role}|0 @S1@ SOUR|1 TITL Register");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["3 EVEN BIRT", expected], Gedcom7Output.Structure(written, "3 EVEN BIRT"));
    }

    /// <summary>
    /// 5.5.1's RELA is free text and required (ASSOCIATION_STRUCTURE: <c>+1 RELA &lt;RELATION_IS_DESCRIPTOR&gt;
    /// {1:1}</c>). A 7.0 role is written as its name in words, which the 7.0 writer reads back as the same role
    /// (migrate.md, RELA), and an association without a role as Other, as the 7.0 writer gives it ROLE OTHER.
    /// </summary>
    /// <param name="role">The 7.0 lines under ASSO, with a bar between lines.</param>
    /// <param name="expected">The RELA line 5.5.1 writes.</param>
    [Theory]
    [InlineData("|2 ROLE FRIEND", "2 RELA Friend")]
    [InlineData("|2 ROLE OTHER", "2 RELA Other")]
    [InlineData("|2 ROLE GODP", "2 RELA Godparent")]
    [InlineData("|2 ROLE OTHER|3 PHRASE Honorary uncle", "2 RELA Honorary uncle")]
    [InlineData("", "2 RELA Other")]
    public void Association_role_is_written_as_a_gedcom551_relation(string role, string expected)
    {
        var database = Read($"0 @I1@ INDI|1 ASSO @I2@{role}|0 @I2@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 ASSO @I2@", expected], Gedcom7Output.Structure(written, "1 ASSO @I2@"));
    }

    /// <summary>
    /// A 5.5.1 file's RELA is written as read.
    /// </summary>
    [Fact]
    public void Gedcom551_relation_is_written_as_read()
    {
        var database = ReadGedcom551("0 @I1@ INDI|1 ASSO @I2@|2 RELA FRIEND|0 @I2@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("2 RELA FRIEND", written);
    }

    /// <summary>
    /// 7.0 made the PLAC under a source's DATA.EVEN a full place structure (changelog), where 5.5.1's is a
    /// SOURCE_JURISDICTION_PLACE, a value with nothing under it. Only the place's name is written to 5.5.1.
    /// </summary>
    [Fact]
    public void Place_of_a_recorded_event_is_written_to_gedcom551_as_its_name()
    {
        var database = Read("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 PLAC Some City|4 FORM City|4 MAP|5 LATI N1|5 LONG E1|4 NOTE Big");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["3 PLAC Some City"], Gedcom7Output.Structure(written, "3 PLAC Some City"));
    }

    /// <summary>
    /// 7.0 allows a TITL and a CROP under an OBJE pointer, where 5.5.1's MULTIMEDIA_LINK by pointer has nothing
    /// under it (<c>n OBJE @&lt;XREF:OBJE&gt;@ {1:1}</c>), so they are left out of 5.5.1.
    /// </summary>
    /// <param name="link">The lines under the pointer, with a bar between lines.</param>
    [Theory]
    [InlineData("2 TITL Fifth birthday party")]
    [InlineData("2 CROP|3 TOP 0|3 LEFT 0|3 HEIGHT 100|3 WIDTH 100")]
    public void Lines_under_a_multimedia_pointer_are_left_out_of_gedcom551(string link)
    {
        var database = Read($"0 @I1@ INDI|1 OBJE @O1@|{link}|0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 OBJE @O1@"], Gedcom7Output.Structure(written, "1 OBJE @O1@"));
    }

    /// <summary>
    /// A 5.5.1 file's TITL under an OBJE pointer is written as read.
    /// </summary>
    [Fact]
    public void Gedcom551_title_under_a_multimedia_pointer_is_written_as_read()
    {
        var database = ReadGedcom551("0 @I1@ INDI|1 OBJE @O1@|2 TITL Party|0 @O1@ OBJE|1 FILE a.jpg|2 FORM jpg");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 OBJE @O1@", "2 TITL Party"], Gedcom7Output.Structure(written, "1 OBJE @O1@"));
    }

    /// <summary>
    /// 7.0 allows a TIME under any exact date, where 5.5.1's DATE under an LDS spouse sealing's STAT has none
    /// (LDS_SPOUSE_SEALING: <c>+2 STAT</c>, <c>+3 DATE &lt;CHANGE_DATE&gt;</c>), so it is left out.
    /// </summary>
    [Fact]
    public void Time_of_a_sealing_status_is_left_out_of_gedcom551()
    {
        var database = Read("0 @F1@ FAM|1 SLGS|2 STAT COMPLETED|3 DATE 27 MAR 2022|4 TIME 15:48");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 SLGS", "2 STAT COMPLETED", "3 DATE 27 MAR 2022"], Gedcom7Output.Structure(written, "1 SLGS"));
    }

    /// <summary>
    /// 7.0 made the header's SUBM optional (changelog), where 5.5.1 requires one (HEADER: <c>+1 SUBM
    /// @&lt;XREF:SUBM&gt;@ {1:1}</c>). A 7.0 file without one gets a pointer to a submitter named Unknown, the name the
    /// writers give a submitter with no name.
    /// </summary>
    [Fact]
    public void Header_of_a_gedcom7_file_without_a_submitter_points_to_one()
    {
        var database = Read("0 @I1@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 SUBM @SUBM@", Gedcom7Output.Structure(written, "0 HEAD"));
    }

    /// <summary>
    /// The submitter the header points to is written, with the NAME 5.5.1 requires.
    /// </summary>
    [Fact]
    public void Submitter_the_header_points_to_is_written()
    {
        var database = Read("0 @I1@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @SUBM@ SUBM", "1 NAME Unknown"], Gedcom7Output.Structure(written, "0 @SUBM@ SUBM"));
    }

    /// <summary>
    /// The submitter gets an id no record in the file has.
    /// </summary>
    [Fact]
    public void Submitter_the_header_points_to_has_an_id_of_its_own()
    {
        var database = Read("0 @SUBM@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 SUBM @SUBM1@", Gedcom7Output.Structure(written, "0 HEAD"));
    }

    /// <summary>
    /// A 7.0 file with a submitter keeps it.
    /// </summary>
    [Fact]
    public void Header_of_a_gedcom7_file_keeps_its_submitter()
    {
        var path = files.Write(Gedcom7Files.WithHeader(["1 SUBM @U1@"], ["0 @U1@ SUBM", "1 NAME Ann"]));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 SUBM @U1@"], written.Where(line => line.StartsWith("1 SUBM", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A header with no file name has no FILE line, rather than one with no value, which 5.5.1 doesn't allow
    /// (FILE_NAME: <c>{Size=1:90}</c>).
    /// </summary>
    /// <param name="isGedcom7">Whether the file read is a 7.0 file.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Header_without_a_file_name_has_no_file_line(bool isGedcom7)
    {
        var database = isGedcom7 ? Read("0 @I1@ INDI") : ReadGedcom551("0 @I1@ INDI");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(written, line => line.TrimEnd() == "1 FILE");
    }

    private static string[] Lines(string barSeparatedLines)
    {
        return barSeparatedLines.Length == 0 ? [] : Gedcom7Files.Lines(barSeparatedLines);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }

    private GedcomDatabase ReadGedcom551(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
