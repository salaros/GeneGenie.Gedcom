// <copyright file="Gedcom7ReaderTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads small FamilySearch GEDCOM 7.0.18 files and checks what reaches the <see cref="GedcomDatabase"/>.
/// Each file is valid 7.0, so the structures are taken from the specification's substructures.tsv and the
/// examples in it.
/// </summary>
public sealed class Gedcom7ReaderTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A valid 7.0 file must load without the reader dropping or rejecting any of it. Each row is one
    /// structure that 7.0 added or changed; the reader reports anything it drops as a warning.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NAME John /Smith/|2 TYPE BIRTH")]
    [InlineData("0 @I1@ INDI|1 NAME John /Smith/|2 TYPE PROFESSIONAL")]
    [InlineData("0 @I1@ INDI|1 SEX X")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 PHRASE New year's day")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI BIRTH|0 @F1@ FAM|1 CHIL @I1@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT CHALLENGED|0 @F1@ FAM|1 CHIL @I1@")]
    [InlineData("0 @I1@ INDI|1 RESN CONFIDENTIAL")]
    [InlineData("0 @I1@ INDI|1 NOTE Plain text|2 SOUR @S1@|0 @S1@ SOUR|1 TITL Letter")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC Москва|3 MAP|4 LATI N55.7558|4 LONG E37.6173")]
    [InlineData("0 @O1@ OBJE|1 FILE photo.jpg|2 FORM image/jpeg")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI OTHER|3 PHRASE Raised by his aunt|0 @F1@ FAM|1 CHIL @I1@", Skip = Gedcom7Gap.Prefix + "PEDI OTHER is reported as an invalid pedigree type, and PHRASE under it is dropped.")]
    [InlineData("0 @I1@ INDI|1 RESN CONFIDENTIAL, LOCKED")]
    [InlineData("0 @N1@ SNOTE Shared text", Skip = Gedcom7Gap.Prefix + "Shared note records (SNOTE) are dropped.")]
    [InlineData("0 @I1@ INDI|1 SNOTE @N1@|0 @N1@ SNOTE Shared text", Skip = Gedcom7Gap.Prefix + "Shared note records and the pointers to them are dropped.")]
    [InlineData("0 INDI|1 NAME John /Smith/", Skip = Gedcom7Gap.Prefix + "A record that nothing points to may have no id in 7.0, but the reader drops it.")]
    [InlineData("0 @I1@ INDI|1 FAMC @VOID@", Skip = Gedcom7Gap.Prefix + "@VOID@ is reported as a pointer to a missing record.")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE GODP|0 @I2@ INDI")]
    [InlineData("0 @I1@ INDI|1 BAPM|2 ASSO @I2@|3 ROLE GODP|0 @I2@ INDI")]
    [InlineData("0 @I1@ INDI|1 EXID 123456789|2 TYPE https://gedcom.io/terms/v7/AFN", Skip = Gedcom7Gap.Prefix + "EXID, which replaced AFN, RFN and RIN, is dropped.")]
    [InlineData("0 @I1@ INDI|1 NO NATU", Skip = Gedcom7Gap.Prefix + "NO, the negative assertion, is dropped.")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1 JAN 2000", Skip = Gedcom7Gap.Prefix + "CREA, the creation date, is dropped.")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 1 JAN 2000|3 TIME 12:00:00Z")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SDATE 1900")]
    [InlineData("0 @F1@ FAM|1 UID 8a2fb8a4-bf7b-4b7e-8f3b-5d6e3fbb1d3f", Skip = Gedcom7Gap.Prefix + "UID is only read on individuals.")]
    [InlineData("0 @I1@ INDI|1 NOTE Plain text|2 LANG en")]
    [InlineData("0 @I1@ INDI|1 NOTE <b>Bold</b>|2 MIME text/html")]
    [InlineData("0 @I1@ INDI|1 NAME /橘/ 逸勢|2 TRAN /Tachibana/ no Hayanari|3 LANG ja-Latn")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000", Skip = Gedcom7Gap.Prefix + "The BAPL ordinance is dropped.")]
    [InlineData("0 @I1@ INDI|1 CONL|2 DATE 1 JAN 2000", Skip = Gedcom7Gap.Prefix + "The CONL ordinance is dropped.")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 DATE 1 JAN 2000", Skip = Gedcom7Gap.Prefix + "The ENDL ordinance is dropped.")]
    [InlineData("0 @I1@ INDI|1 INIL|2 DATE 1 JAN 2000", Skip = Gedcom7Gap.Prefix + "The INIL ordinance, which replaced WAC, is dropped.")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", Skip = Gedcom7Gap.Prefix + "The SLGC ordinance is dropped.")]
    [InlineData("0 @F1@ FAM|1 FACT Lived together|2 TYPE Relationship", Skip = Gedcom7Gap.Prefix + "FACT on a family is dropped.")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE 25y")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE|3 PHRASE Infant")]
    [InlineData("0 @I1@ INDI|1 NOTE American English|2 TRAN British English|3 LANG en-GB", Skip = Gedcom7Gap.Prefix + "TRAN under a note, and the LANG and MIME under it, are dropped.")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE 27 MAR 2022|3 TIME 15:47", Skip = Gedcom7Gap.Prefix + "TIME under the date of an LDS ordinance is dropped.")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE 27 MAR 2022|3 PHRASE Afternoon", Skip = Gedcom7Gap.Prefix + "PHRASE under the date of an LDS ordinance is dropped.")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|2 PHRASE Husband|0 @I1@ INDI|1 FAMS @F1@", Skip = Gedcom7Gap.Prefix + "PHRASE under a family's HUSB or WIFE pointer is dropped.")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT CHALLENGED|3 PHRASE Disputed|0 @F1@ FAM|1 CHIL @I1@", Skip = Gedcom7Gap.Prefix + "PHRASE under FAMC.STAT is dropped.")]
    [InlineData("0 @S1@ SOUR|1 REPO @R1@|2 CALN 123|3 MEDI BOOK|4 PHRASE Booklet|0 @R1@ REPO|1 NAME Library", Skip = Gedcom7Gap.Prefix + "PHRASE under MEDI is dropped.")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 DATE FROM 1700 TO 1800|4 PHRASE 18th century", Skip = Gedcom7Gap.Prefix + "PHRASE under the date of SOUR.DATA.EVEN is dropped.")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 HUSB|3 AGE 25y", Skip = Gedcom7Gap.Prefix + "HUSB and WIFE under a family attribute such as NCHI are dropped.")]
    [InlineData("0 @F1@ FAM|1 ASSO @I1@|2 ROLE WITN|0 @I1@ INDI", Skip = Gedcom7Gap.Prefix + "ASSO on a family is dropped.")]
    public void Standard_structure_loads_without_warnings(string lines)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines)));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// HEAD.SCHMA declares the URI behind each extension tag the file uses.
    /// </summary>
    [Fact]
    public void Extension_schema_in_the_header_loads_without_warnings()
    {
        var path = files.Write(Gedcom7Files.WithHeader(["1 SCHMA", "2 TAG _SKYPEID http://xmlns.com/foaf/0.1/skypeID"], ["0 @I1@ INDI", "1 _SKYPEID example"]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// A 7.0 file has no CHAR line because UTF-8 is the only encoding allowed, so text must be read as UTF-8.
    /// </summary>
    [Fact]
    public void File_without_a_char_line_is_read_as_utf8()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NAME José /Núñez/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("Núñez", reader.Database.Individuals.Single().Names.Single().Surname);
    }

    /// <summary>
    /// 7.0 writes PEDI values in upper case, where 5.5.1 wrote them in lower case.
    /// </summary>
    /// <param name="value">The PEDI payload.</param>
    /// <param name="expected">The pedigree type it names.</param>
    [Theory]
    [InlineData("ADOPTED", PedigreeLinkageType.Adopted)]
    [InlineData("BIRTH", PedigreeLinkageType.Birth)]
    [InlineData("FOSTER", PedigreeLinkageType.Foster)]
    [InlineData("SEALING", PedigreeLinkageType.Sealing)]
    public void Upper_case_pedigree_is_read(string value, PedigreeLinkageType expected)
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 FAMC @F1@", $"2 PEDI {value}", "0 @F1@ FAM", "1 CHIL @I1@"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected, reader.Database.Individuals.Single().ChildIn.Single().Pedigree);
    }

    /// <summary>
    /// 7.0 writes FAMC.STAT values in upper case.
    /// </summary>
    /// <param name="value">The STAT payload.</param>
    /// <param name="expected">The status it names.</param>
    [Theory]
    [InlineData("CHALLENGED", ChildLinkageStatus.Challenged)]
    [InlineData("DISPROVEN", ChildLinkageStatus.Disproven)]
    [InlineData("PROVEN", ChildLinkageStatus.Proven)]
    public void Upper_case_child_link_status_is_read(string value, ChildLinkageStatus expected)
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 FAMC @F1@", $"2 STAT {value}", "0 @F1@ FAM", "1 CHIL @I1@"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected, reader.Database.Individuals.Single().ChildIn.Single().Status);
    }

    /// <summary>
    /// 7.0 writes RESN values in upper case.
    /// </summary>
    /// <param name="value">The RESN payload.</param>
    /// <param name="expected">The restriction it names.</param>
    [Theory]
    [InlineData("CONFIDENTIAL", GedcomRestrictionNotice.Confidential)]
    [InlineData("LOCKED", GedcomRestrictionNotice.Locked)]
    [InlineData("PRIVACY", GedcomRestrictionNotice.Privacy)]
    public void Upper_case_restriction_is_read(string value, GedcomRestrictionNotice expected)
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", $"1 RESN {value}"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected, reader.Database.Individuals.Single().RestrictionNotice);
    }

    /// <summary>
    /// SEX X, for intersex people, is new in 7.0 and must not be lost.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "SEX X is read without a warning but kept as U, so the value is lost.")]
    public void Intersex_is_kept()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 SEX X"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("X", reader.Database.Individuals.Single().SexChar);
    }

    /// <summary>
    /// MAP.LATI and MAP.LONG hold a place's coordinates. 7.0.18 corrected the Longitude grammar, which 7.0.17
    /// had broken, so both are checked.
    /// </summary>
    [Fact]
    public void Place_latitude_is_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 BIRT", "2 PLAC Москва", "3 MAP", "4 LATI N55.7558", "4 LONG E37.6173"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("N55.7558", reader.Database.Individuals.Single().Birth.Place.Latitude);
    }

    /// <summary>
    /// <inheritdoc cref="Place_latitude_is_read" path="/summary"/>
    /// </summary>
    [Fact]
    public void Place_longitude_is_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 BIRT", "2 PLAC Москва", "3 MAP", "4 LATI N55.7558", "4 LONG E37.6173"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("E37.6173", reader.Database.Individuals.Single().Birth.Place.Longitude);
    }

    /// <summary>
    /// SNOTE replaced 5.5.1's NOTE record, and its text must be readable.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "Shared note records (SNOTE) are dropped.")]
    public void Shared_note_text_is_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @N1@ SNOTE Shared text"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("Shared text", reader.Database.Notes.Single().Text);
    }

    /// <summary>
    /// A record that nothing points to may leave out its id in 7.0, and is still part of the file.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "A record without an id is dropped.")]
    public void Record_without_an_id_is_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 INDI", "1 NAME John /Smith/"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Single(reader.Database.Individuals);
    }

    /// <summary>
    /// The time of a change is part of the change date in 7.0.
    /// </summary>
    [Fact]
    public void Change_time_is_read()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2000", "3 TIME 12:00:00Z"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("12:00:00Z", reader.Database.Individuals.Single().ChangeDate.Time);
    }

    /// <summary>
    /// In 7.0 two at signs inside a text payload are two characters; only a leading one is doubled.
    /// The reader must apply that rule to a file whose header says 7.0.
    /// </summary>
    [Fact]
    public void Doubled_at_sign_inside_text_stays_doubled_in_a_gedcom7_file()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NAME John /Smith/", "2 NPFX one @@ two"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("one @@ two", reader.Database.Individuals.Single().Names.Single().Prefix);
    }

    /// <summary>
    /// 7.0 sets no limit on the level of a line, so a structure nested deeper than 5.5.1's 99 levels loads.
    /// </summary>
    [Fact]
    public void Structure_nested_below_level_ninety_nine_loads()
    {
        var deepLines = Enumerable.Range(1, 100).Select(level => $"{level} _DEEP");
        var path = files.Write(Gedcom7Files.Gedcom7(["0 @I1@ INDI", "1 NAME John /Smith/", .. deepLines]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("Smith", reader.Database.Individuals.Single().Names.Single().Surname);
    }
}
