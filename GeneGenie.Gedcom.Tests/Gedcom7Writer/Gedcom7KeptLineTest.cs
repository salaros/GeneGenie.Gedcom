// <copyright file="Gedcom7KeptLineTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that a line of a 5.5.1 file that 7.0 allows only in part is written to 7.0 with nothing lost and nothing false, as
/// "All other non-standard structures are prohibited" (gedcom-1-hierarchical-container-format.md, Extensions).
/// </summary>
public sealed class Gedcom7KeptLineTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A pointer to another kind of record than 7.0 has there becomes an extension structure's, which may point to any, so
    /// the link stays.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 ASSO @F1@|2 RELA Witness|0 @F1@ FAM", "1 _ASSO @F1@|2 ROLE WITN")]
    [InlineData("0 @I1@ INDI|1 NOTE @I1@", "1 _SNOTE @I1@")]
    [InlineData("0 @F1@ FAM|1 HUSB @S1@|1 WIFE @I1@|0 @S1@ SOUR|0 @I1@ INDI", "0 @F1@ FAM|1 _HUSB @S1@|1 WIFE @I1@")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @I1@", "1 SLGC|2 _FAMC @I1@|2 FAMC @VOID@")]
    public void Pointer_to_another_kind_of_record_becomes_an_extension(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// 7.0 has one HUSB and one WIFE. The same person twice isn't a couple, but two people are.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|1 HUSB @I1@|0 @I1@ INDI", "0 @F1@ FAM|1 HUSB @I1@|1 _HUSB @I1@")]
    [InlineData("0 @F1@ FAM|1 WIFE @I1@|1 WIFE @I1@|1 WIFE @I2@|0 @I1@ INDI|0 @I2@ INDI", "0 @F1@ FAM|1 WIFE @I1@|1 _WIFE @I1@|1 HUSB @I2@")]
    public void Person_twice_in_a_family_is_not_both_partners(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// An enumeration has no empty value (grammar.abnf, Enum), so a structure with only lines under it can't be one, except
    /// for EVEN, whose value EVEN is an event of any kind.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN|3 DATE FROM 1900 TO 1910", "1 DATA|2 EVEN EVEN|3 DATE FROM 1900 TO 1910")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN|3 ROLE CHIL|0 @S1@ SOUR", "1 SOUR @S1@|2 EVEN EVEN|3 ROLE CHIL")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT|3 DATE 1 JAN 1990", "1 BAPL|2 _STAT|3 DATE 1 JAN 1990")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT|3 DATE 1 JAN 1990", "1 SLGS|2 _STAT|3 DATE 1 JAN 1990")]
    public void Enumeration_with_no_value_keeps_the_lines_under_it(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// The NOTE that says what a structure said, where 7.0 has no value for it, has the structure's other lines under it.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NO FOO|2 DATE 1900|2 NOTE why|2 SOUR @S1@|0 @S1@ SOUR", "1 NOTE FOO|2 _DATE 1900|2 _NOTE why|2 SOUR @S1@")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT Cleared|3 DATE 1 JAN 1990|3 NOTE foo", "1 BAPL|2 NOTE Status: Cleared|3 _DATE 1 JAN 1990|3 _NOTE foo")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 SOUR @S1@|3 QUAY 7|4 NOTE x|0 @S1@ SOUR", "1 BAPL|2 SOUR @S1@|3 NOTE 7|4 _NOTE x")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 PLAC x|3 MAP|4 LATI N18*15|5 _X y|4 LONG E5", "1 BAPL|2 PLAC x|3 NOTE Latitude: N18*15, longitude: E5|4 _X y")]
    public void Note_in_place_of_a_structure_has_the_lines_under_it(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// A second RIN is a number of the same program as the first.
    /// </summary>
    [Fact]
    public void Second_record_number_names_the_program_that_gave_it()
    {
        string[] file = ["0 HEAD", "1 SOUR X", "1 GEDC", "2 VERS 5.5.1", "1 CHAR UTF-8", "0 @I1@ INDI", "1 RIN 5", "1 RIN 6", "2 _Y z", "0 TRLR"];

        var written = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(["1 EXID 6", "2 TYPE https://gedcom.io/terms/v7/RIN#X", "2 _Y z"], Gedcom7Output.Structure(written, "1 EXID 6"));
    }

    /// <summary>
    /// 7.0 has a title for each file and none for the record, so one that no file can take is an extension.
    /// </summary>
    [Fact]
    public void Title_of_a_record_whose_files_have_titles_is_kept()
    {
        var written = Written("0 @O1@ OBJE|1 FILE a.jpg|2 FORM jpg|2 TITL Front|1 TITL Wedding album", "0 @O1@ OBJE");

        Assert.Equal("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|2 TITL Front|1 _TITL Wedding album", written);
    }

    /// <summary>
    /// A value that starts with what could be a pointer and goes on is text.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FOO @I1@|2 CONC  bar", "1 _FOO @@I1@ bar")]
    [InlineData("0 @I1@ INDI|1 FOO @I1@|2 CONT bar", "1 _FOO @@I1@|2 CONT bar")]
    [InlineData("0 @S1@ SOUR|1 TEXT @S1@|2 CONT foo", "1 TEXT @@S1@|2 CONT foo")]
    public void Continued_pointer_is_text(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// 7.0's tags have only upper-case letters, digits and underscores (grammar.abnf, tagchar).
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 foo x|2 bar z", "1 _FOO x|2 BAR z")]
    [InlineData("0 @I1@ INDI|1 _foo y", "1 _FOO y")]
    [InlineData("0 @I1@ INDI|1 FOO-BAR x|2 1st y", "1 _FOO_BAR x|2 _1ST y")]
    public void Tag_gets_only_the_characters_7_0_allows(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// What 7.0 requires under a structure is made up only where that says nothing false. Otherwise the structure becomes an
    /// extension.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC Smith family|2 DATE 1 JAN 1900", "1 SLGC|2 _FAMC Smith family|2 DATE 1 JAN 1900|2 FAMC @VOID@")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC x|3 MAP|4 _X y", "1 BIRT|2 PLAC x|3 _MAP|4 _X y")]
    [InlineData("0 @I1@ INDI|1 NAME A|2 TRAN B", "1 NAME A|2 TRAN B|3 LANG und")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC X|3 TRAN Y", "1 BIRT|2 PLAC X|3 TRAN Y|4 LANG und")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1900", "1 _CREA|2 DATE 1900")]
    public void Structure_has_what_7_0_requires(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// The lines under a value that 7.0 writes as more than one structure, or as another, stay under it.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NAME A|2 GIVN Ann, Lee|3 _X y", "1 NAME A|2 GIVN Ann|3 _X y|2 GIVN Lee")]
    [InlineData("0 @I1@ INDI|1 NAME A|2 SURN Smith, |3 _X y", "1 NAME A|2 SURN Smith|3 _X y")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 NICK|3 _X q", "1 NAME Ann /Lee/|2 NICK|3 _X q")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 PLAC x|3 ROMN y|4 TYPE romaji|4 _X z", "1 BAPL|2 PLAC x|3 TRAN y|4 LANG ja-Latn|4 _X z")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 PLAC x|3 ROMN y|4 TYPE romaji|5 _X z", "1 BAPL|2 PLAC x|3 TRAN y|4 LANG ja-Latn|4 _TYPE romaji|5 _X z")]
    public void Lines_under_a_migrated_value_are_kept(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// Text on a structure that has no payload in 7.0 goes in an extension structure under it, and a structure that is
    /// itself an extension has its lines as they were read.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 SOUR @S1@|3 DATA foo|4 TEXT bar|0 @S1@ SOUR", "1 BAPL|2 SOUR @S1@|3 DATA|4 _DATA foo|4 TEXT bar")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 PLAC x|3 MAP foo|4 LATI N1|4 LONG E1", "1 BAPL|2 PLAC x|3 MAP|4 _MAP foo|4 LATI N1|4 LONG E1")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 OBJE a photo|3 FILE x.jpg|3 FORM jpg", "1 BAPL|2 _OBJE a photo|3 FILE x.jpg|3 FORM jpg")]
    [InlineData("0 @I1@ INDI|1 FAMC foo|2 PEDI adopted|2 STAT Weird", "1 _FAMC foo|2 PEDI adopted|2 STAT Weird")]
    public void Text_where_7_0_has_none_is_an_extension(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// A date is written as its place in 7.0 calls for, and one that says nothing isn't written.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SDATE foo", "1 BIRT|2 SDATE|3 PHRASE foo")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SDATE @#DJULIAN@ 1700", "1 BIRT|2 SDATE JULIAN 1700")]
    [InlineData("0 @I1@ INDI|1 NO MARR|2 DATE 1900", "1 NO MARR|2 DATE|3 PHRASE 1900")]
    [InlineData("0 @I1@ INDI|1 NO MARR|2 DATE TO 1900", "1 NO MARR|2 DATE TO 1900")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 DATE 1900", "1 DATA|2 EVEN BIRT|3 DATE|4 PHRASE 1900")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 DATE ()", "1 BIRT Y")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 5 JAN 1699/00", "1 CREA|2 DATE 5 JAN 1700|3 _PHRASE 5 JAN 1699/00")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 5 JAN 1699/00", "1 CHAN|2 DATE 5 JAN 1700|3 _PHRASE 5 JAN 1699/00")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT COMPLETED|3 DATE 5 JAN 1699/00", "1 BAPL|2 STAT COMPLETED|3 DATE 5 JAN 1700|4 _PHRASE 5 JAN 1699/00")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT COMPLETED|3 DATE INT 5 JAN 1700 (old book)", "1 BAPL|2 STAT COMPLETED|3 DATE 5 JAN 1700|4 _PHRASE old book")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE @#DHEBREW@ 5700 B.C.", "1 BIRT|2 DATE|3 PHRASE @@#DHEBREW@ 5700 B.C.")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE @#DISLAMIC@ 5 JAN 1400", "1 BIRT|2 DATE|3 PHRASE @@#DISLAMIC@ 5 JAN 1400")]
    public void Date_is_one_7_0_allows_there(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// 7.0 allows no control characters, no tab or line break in a name, and no space in a URL. The control characters from
    /// U+0080 to U+009F come from programs that took Windows-1252 text for Latin-1.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @N1@ NOTE Ann\u0092s \uFFFE", "0 @N1@ SNOTE Ann\u2019s \uFFFD")]
    [InlineData("0 @I1@ INDI|1 NAME A\tB /C/", "1 NAME A B /C/")]
    [InlineData("0 @I1@ INDI|1 NAME A|2 ROMN C|3 CONT d", "1 NAME A|2 TRAN C d|3 LANG und-Latn")]
    [InlineData("0 @O1@ OBJE|1 FILE http://a.b/c d|2 FORM jpg", "1 FILE http://a.b/c%20d|2 FORM image/jpeg")]
    [InlineData("0 @O1@ OBJE|1 FILE file:///C:/a b\"<c>.jpg|2 FORM jpg", "1 FILE file:///C:/a%20b%22%3Cc%3E.jpg|2 FORM image/jpeg")]
    [InlineData("0 @O1@ OBJE|1 FILE file:///C:\\Photos\\a^d.jpg|2 FORM jpg", "1 FILE file:///C:/Photos/a%5Ed.jpg|2 FORM image/jpeg")]
    [InlineData("0 @O1@ OBJE|1 FILE http://a.b/%20c?d=[1]#e|2 FORM jpg", "1 FILE http://a.b/%20c?d=[1]#e|2 FORM image/jpeg")]
    [InlineData("0 @I1@ INDI|1 NAME A /B/|2 ROMN|3 TYPE pinyin", "1 NAME A /B/")]
    [InlineData("0 @I1@ INDI|1 NAME A /B/|2 FONE|3 TYPE kana|2 FONE c", "1 NAME A /B/|2 TRAN c|3 LANG und")]
    public void Characters_7_0_does_not_allow_are_replaced(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// The lines of a 7.0 file that the library has no property for come back, in their place and with those under them.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NAME A|2 GIVN|3 _X y|2 GIVN Ann|2 SURN|3 _Z q", "1 NAME A|2 GIVN Ann|2 GIVN|3 _X y|2 SURN|3 _Z q")]
    [InlineData("0 @I1@ INDI|1 NAME A|2 GIVN Ann|2 GIVN|3 _X y", "1 NAME A|2 GIVN Ann|2 GIVN|3 _X y")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 1 JAN 2000|2 SNOTE @VOID@", "1 CHAN|2 DATE 1 JAN 2000|2 SNOTE @VOID@")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 1 JAN 2000|2 NOTE a|2 SNOTE @VOID@", "1 CHAN|2 DATE 1 JAN 2000|2 NOTE a|2 SNOTE @VOID@")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 7 SEP 2003|2 _X @VOID@", "1 CHAN|2 DATE 7 SEP 2003|2 _X @VOID@")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 7 SEP 2003|2 NOTE a|2 _X @VOID@", "1 CHAN|2 DATE 7 SEP 2003|2 NOTE a|2 _X @VOID@")]
    [InlineData("0 @L1@ _LOC Paris|1 _LAT @VOID@|2 _Q a|1 NAME b", "0 @L1@ _LOC Paris|1 _LAT @VOID@|2 _Q a|1 NAME b")]
    [InlineData("0 @L1@ _LOC @L1@|1 NAME b", "0 @L1@ _LOC @L1@|1 NAME b")]
    [InlineData("0 @L1@ _LOC @VOID@|1 NAME b", "0 @L1@ _LOC @VOID@|1 NAME b")]
    [InlineData("0 @L1@ _PLACE @L1@|1 _X a", "0 @L1@ _PLACE @L1@|1 _X a")]
    [InlineData("0 @L1@ _PLACE @VOID@|1 _X a", "0 @L1@ _PLACE @VOID@|1 _X a")]
    [InlineData("0 @F1@ FAM|1 WIFE @I1@|2 PHRASE Partner|0 @I1@ INDI|1 SEX M|1 FAMS @F1@", "0 @F1@ FAM|1 WIFE @I1@|2 PHRASE Partner")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|0 @I1@ INDI|1 SEX F|1 FAMS @F1@", "0 @F1@ FAM|1 HUSB @I1@")]
    [InlineData("0 @I1@ INDI|1 ALIA @I2@|1 ALIA @I2@|2 PHRASE Bob|0 @I2@ INDI", "0 @I1@ INDI|1 ALIA @I2@|1 ALIA @I2@|2 PHRASE Bob")]
    [InlineData("0 @I1@ INDI|1 ALIA @I2@|2 PHRASE Ann|1 ALIA @I2@|2 PHRASE Bob|0 @I2@ INDI", "0 @I1@ INDI|1 ALIA @I2@|2 PHRASE Ann|1 ALIA @I2@|2 PHRASE Bob")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 PHRASE a|1 CHIL @I1@|2 PHRASE b|2 _X c|0 @I1@ INDI|1 FAMC @F1@", "0 @F1@ FAM|1 CHIL @I1@|2 PHRASE a|1 CHIL @I1@|2 PHRASE b|2 _X c")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 TEMP a|3 CONT b", "1 SLGS|2 TEMP a|3 CONT b")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 SNOTE @VOID@|2 SNOTE @N1@|0 @F1@ FAM|1 CHIL @I1@|0 @N1@ SNOTE a", "1 FAMC @F1@|2 SNOTE @VOID@|2 SNOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 FAMS @F1@|2 SNOTE @N1@|2 SNOTE @VOID@|2 SNOTE @N2@|0 @F1@ FAM|1 HUSB @I1@|0 @N1@ SNOTE a|0 @N2@ SNOTE b", "1 FAMS @F1@|2 SNOTE @N1@|2 SNOTE @VOID@|2 SNOTE @N2@")]
    [InlineData("0 @S1@ SOUR|1 SNOTE @N2@|1 SNOTE @N1@|1 DATA|2 SNOTE @N2@|0 @N1@ SNOTE a|0 @N2@ SNOTE b", "0 @S1@ SOUR|1 SNOTE @N2@|1 SNOTE @N1@|1 DATA|2 SNOTE @N2@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 ADOP|2 FAMC @F1@|3 ADOP BOTH|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 ADOP Y|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 BIRT|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI ADOPTED|1 ADOP|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@|2 PEDI ADOPTED")]
    [InlineData("0 @F1@ FAM|1 HUSB @VOID@|1 HUSB @I2@|1 WIFE @I3@|0 @I2@ INDI|0 @I3@ INDI", "0 @F1@ FAM|1 _HUSB @VOID@|1 HUSB @I2@|1 WIFE @I3@")]
    [InlineData("0 @F1@ FAM|1 HUSB @I2@|1 HUSB @VOID@|0 @I2@ INDI", "0 @F1@ FAM|1 _HUSB @VOID@|1 HUSB @I2@")]
    [InlineData("0 @I1@ INDI|1 ADOP Y|2 FAMC @F1@|3 ADOP HUSB|2 FAMC @VOID@|3 ADOP WIFE|0 @F1@ FAM|1 CHIL @I1@", "1 ADOP Y|2 _FAMC @VOID@|3 ADOP WIFE|2 FAMC @F1@|3 ADOP HUSB")]
    public void Line_of_a_7_0_file_comes_back_where_it_was(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom7(files, [], recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, expected.Split('|')[0]));
    }

    /// <summary>
    /// 7.0 lets a file define its own tags in SCHMA, so one that a 5.5.1 program uses for something else, such as _URL, means
    /// what the file says.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("_URL", "0 @I1@ INDI|1 BIRT Y|2 _URL 12345", "1 BIRT Y|2 _URL 12345")]
    [InlineData("_URL", "0 @S1@ SOUR|1 TITL a|1 _URL 12345", "0 @S1@ SOUR|1 _URL 12345|1 TITL a")]
    [InlineData("_URL", "0 @I1@ INDI|1 SOUR @S1@|2 DATA|3 DATE 1900|3 _URL 12345|0 @S1@ SOUR", "1 SOUR @S1@|2 DATA|3 DATE 1900|3 _URL 12345")]
    [InlineData("_URL", "0 @I1@ INDI|1 SOUR @S1@|2 DATA|3 _URL 12345|4 _X y|0 @S1@ SOUR", "1 SOUR @S1@|2 DATA|3 _URL 12345|4 _X y")]
    [InlineData("_EMAIL", "0 @I1@ INDI|1 BIRT Y|2 _EMAIL 5|3 _X y", "1 BIRT Y|2 _EMAIL 5|3 _X y")]
    [InlineData("_AKA", "0 @I1@ INDI|1 _AKA Bob|2 _X y", "0 @I1@ INDI|1 _AKA Bob|2 _X y")]
    [InlineData("_UID", "0 @I1@ INDI|1 _UID 5", "0 @I1@ INDI|1 _UID 5")]
    [InlineData("_UID", "0 @S1@ SOUR|1 _UID 5", "0 @S1@ SOUR|1 _UID 5")]
    [InlineData("_HEIG", "0 @I1@ INDI|1 _HEIG 180", "0 @I1@ INDI|1 _HEIG 180")]
    [InlineData("_WEIG", "0 @I1@ INDI|1 _WEIG 80|2 DATE 1900", "0 @I1@ INDI|1 _WEIG 80|2 DATE 1900")]
    [InlineData("_MILT", "0 @I1@ INDI|1 _MILT a", "0 @I1@ INDI|1 _MILT a")]
    [InlineData("_MDCL", "0 @I1@ INDI|1 _MDCL a", "0 @I1@ INDI|1 _MDCL a")]
    [InlineData("_MSTAT", "0 @F1@ FAM|1 _MSTAT a", "0 @F1@ FAM|1 _MSTAT a")]
    public void Tag_defined_in_the_schema_is_not_another_programs(string tag, string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom7(files, ["1 SCHMA", $"2 TAG {tag} https://example.com/a"], recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, expected.Split('|')[0]));
    }

    /// <summary>
    /// Where 7.0 has one line with a tag, a line that it can't hold doesn't take the place of one that it can.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @I1@|2 FAMC @F1@|0 @F1@ FAM", "1 SLGC|2 _FAMC @I1@|2 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC x|3 MAP|4 _X y|3 MAP|4 LATI N1|4 LONG E1", "2 PLAC x|3 _MAP|4 _X y|3 MAP|4 LATI N1|4 LONG E1")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1900|1 CREA|2 DATE 1 JAN 1900", "0 @I1@ INDI|1 _CREA|2 DATE 1900|1 CREA|2 DATE 1 JAN 1900")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT|3 DATE 1 JAN 1900|2 STAT COMPLETED|3 DATE 1 JAN 1901", "1 BAPL|2 _STAT|3 DATE 1 JAN 1900|2 STAT COMPLETED|3 DATE 1 JAN 1901")]
    [InlineData("0 @I1@ INDI|1 ADOP|2 FAMC @I1@|2 FAMC @F1@|0 @F1@ FAM", "1 ADOP|2 _FAMC @I1@|2 FAMC @F1@")]
    [InlineData("0 @F1@ FAM|1 HUSB @S1@|1 HUSB @I2@|0 @I2@ INDI|1 SEX M|0 @S1@ SOUR|1 TITL x", "0 @F1@ FAM|1 _HUSB @S1@|1 HUSB @I2@")]
    public void Line_7_0_cannot_hold_leaves_the_place_free(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// 7.0 names the program that gave a record its number, so a number that can't be given the program its file names keeps
    /// its own tag as an extension.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 RIN 5", "1 BAPL|2 _RIN 5")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 NOTE x|3 RIN 5", "1 BAPL|2 NOTE x|3 _RIN 5")]
    [InlineData("0 @I1@ INDI|1 RIN 5|1 RIN|2 _X y", "1 _RIN|2 _X y")]
    [InlineData("0 @I1@ INDI|1 RIN 5|1 RIN @I1@", "1 EXID @@I1@|2 TYPE https://gedcom.io/terms/v7/RIN")]
    [InlineData("0 @I1@ INDI|1 RIN @I1@", "1 EXID @@I1@|2 TYPE https://gedcom.io/terms/v7/RIN")]
    public void Record_number_is_not_given_to_the_saving_program(string recordLines, string expected)
    {
        var written = Written(recordLines, expected.Split('|')[0]);

        Assert.Equal(expected, written);
    }

    /// <summary>
    /// 7.0 has no structure with neither a payload nor a line under it, even where what was there can't be written.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="emptied">The line that would have nothing under it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE|3 TIME noon", "2 DATE")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE ()|3 TIME noon", "2 DATE")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SDATE|3 TIME noon", "2 SDATE")]
    public void Structure_left_empty_is_left_out(string recordLines, string emptied)
    {
        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.DoesNotContain(emptied, written);
    }

    /// <summary>
    /// The header's DATA is left out too when its DATE, which isn't an exact one, is all it had.
    /// </summary>
    [Fact]
    public void Header_data_left_empty_is_left_out()
    {
        var written = Gedcom7Output.FromGedcom551File(files, ["0 HEAD", "1 SOUR X", "2 DATA", "3 DATE 1900", "1 GEDC", "2 VERS 5.5.1", "0 @I1@ INDI", "0 TRLR"]);

        Assert.DoesNotContain("2 DATA", written);
    }

    /// <summary>
    /// A payload that 7.0 doesn't allow where it is, whichever version the file is, isn't passed on.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @O1@ OBJE|1 FILE a.pdf|2 FORM /", "1 FILE a.pdf|2 FORM application/octet-stream")]
    [InlineData("0 @O1@ OBJE|1 FILE a.pdf|2 FORM image/", "1 FILE a.pdf|2 FORM application/x-image")]
    [InlineData("0 @O1@ OBJE|1 FILE a.txt|2 FORM text/plain; charset=utf-8", "1 FILE a.txt|2 FORM text/plain; charset=utf-8")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|2 TRAN|3 FORM image/jpeg", "1 FILE a.jpg|2 FORM image/jpeg|2 _TRAN|3 FORM image/jpeg")]
    [InlineData("0 @I1@ INDI|1 NOTE a|2 MIME x", "1 NOTE a|2 _MIME x")]
    [InlineData("0 @I1@ INDI|1 NOTE a|2 MIME text/html", "1 NOTE a|2 MIME text/html")]
    public void Payload_7_0_does_not_allow_is_not_passed_on(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom7(files, [], recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, expected.Split('|')[0]));
    }

    /// <summary>
    /// A long text that isn't a media type, but nearly is, is told from one at once.
    /// </summary>
    /// <returns>A task that ends when the file is written.</returns>
    [Fact(Timeout = 20000)]
    public async Task Long_text_that_is_not_a_media_type_is_replaced_at_once()
    {
        var nearlyMediaType = "text/plain" + string.Concat(Enumerable.Repeat(";      ", 40)) + "!";

        var written = await Task.Run(() => Gedcom7Output.FromGedcom7(files, [], ["0 @O1@ OBJE", "1 FILE a.txt", $"2 FORM {nearlyMediaType}"]), TestContext.Current.CancellationToken);

        Assert.Contains(written, line => line.StartsWith("2 FORM application/", StringComparison.Ordinal));
    }

    /// <summary>
    /// Family Tree Maker's pedigree of a child with both parents is written as PEDI, even where the child's adoption, too,
    /// says it.
    /// </summary>
    /// <param name="pedigree">The pedigree with each parent.</param>
    /// <param name="eventTag">The event that names the family.</param>
    /// <param name="expected">The link to the family in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("Adopted", "ADOP", "1 FAMC @F1@|2 PEDI ADOPTED")]
    [InlineData("Natural", "BIRT", "1 FAMC @F1@|2 PEDI BIRTH")]
    public void Pedigree_that_a_family_and_an_event_give_is_written(string pedigree, string eventTag, string expected)
    {
        string[] recordLines =
        [
            "0 @F1@ FAM", "1 CHIL @I1@", $"2 _FREL {pedigree}", $"2 _MREL {pedigree}", "0 @I1@ INDI", $"1 {eventTag}", "2 FAMC @F1@", "1 FAMC @F1@",
        ];

        var written = Gedcom7Output.FromGedcom7(files, [], recordLines);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// What a 7.0 file's header has that the library has no property for comes back too.
    /// </summary>
    /// <param name="headerLines">The lines of the header, separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 SCHMA|2 TAG _X http://x|2 _Y a|3 _Z b", "1 SCHMA|2 TAG _X http://x|2 _Y a|3 _Z b")]
    [InlineData("1 SCHMA|2 _Y a", "1 SCHMA|2 _Y a")]
    [InlineData("1 SCHMA|2 TAG 30 FEB", "1 SCHMA|2 _TAG 30 FEB")]
    [InlineData("1 SCHMA|2 TAG _X", "1 SCHMA|2 _TAG _X")]
    [InlineData("1 SOUR A|2 DATA b|3 DATE 1 JAN 2000|4 TIME 1:02", "2 DATA b|3 DATE 1 JAN 2000|4 TIME 1:02")]
    [InlineData("1 SOUR A|2 DATA b|3 DATE 1 JAN 2000|4 _X c", "2 DATA b|3 DATE 1 JAN 2000|4 _X c")]
    public void Line_of_a_7_0_header_comes_back_where_it_was(string headerLines, string expected)
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.WithHeader(headerLines.Split('|'), ["0 @I1@ INDI"]));
        var database = GedcomRecordReader.CreateReader(path).Database;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, expected.Split('|')[0]));
    }

    /// <summary>
    /// 7.0 has one husband, one wife and one family of an adoption, so a pointer to nothing beside a real one is reported.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 HUSB @VOID@|1 HUSB @I1@|1 WIFE @I2@|0 @I1@ INDI|0 @I2@ INDI")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|1 HUSB @VOID@|0 @I1@ INDI")]
    [InlineData("0 @F1@ FAM|1 WIFE @VOID@|1 WIFE @VOID@")]
    public void Pointer_to_nothing_beside_another_is_reported(string recordLines)
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7(recordLines.Split('|')));

        var warnings = GedcomRecordReader.CreateReader(path).Warnings;

        Assert.Equal(GedcomReaderWarningCode.UnknownTagKept, warnings.Single().Code);
    }

    /// <summary>
    /// 5.5.1 has no pointer to nothing, so one in a record of a program's own is left out of it, with the lines under it.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    /// <param name="expected">The record in the 5.5.1 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @L1@ _LOC Paris|1 _LAT @VOID@|2 _Q a|1 NAME b", "0 @L1@ _LOC Paris|1 NAME b")]
    [InlineData("0 @L1@ _LOC @VOID@|1 NAME b", "0 @L1@ _LOC|1 NAME b")]
    [InlineData("0 @L1@ _PLACE @VOID@|1 _X a", "0 @L1@ _PLACE|1 _X a")]
    [InlineData("0 @U1@ SUBM|1 NAME @VOID@", "0 @U1@ SUBM|1 NAME Unknown")]
    public void Pointer_to_nothing_is_left_out_of_5_5_1(string recordLines, string expected)
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7(recordLines.Split('|')));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(written, expected.Split('|')[0]));
    }

    /// <summary>
    /// An empty piece of a 7.0 name doesn't take the place of the one that has text, and isn't a problem to report.
    /// </summary>
    [Fact]
    public void Empty_name_piece_is_no_second_one()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NAME A", "2 GIVN", "3 _X y", "2 GIVN Ann"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(("Ann", 0), (reader.Database.Individuals.Single().Names.Single().Given, reader.Warnings.Count));
    }

    /// <summary>
    /// A second line where 7.0 has one is left out of 5.5.1, as it would hold what only 7.0 has, such as BCE.
    /// </summary>
    [Fact]
    public void Second_line_of_a_7_0_file_is_not_written_to_5_5_1()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 BIRT", "2 DATE 1900", "2 DATE 10 BCE"));

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, GedcomRecordReader.CreateReader(path).Database);

        Assert.DoesNotContain(written, line => line.Contains("BCE", StringComparison.Ordinal));
    }

    /// <summary>
    /// A CROP has one of each part, so a second is reported and doesn't replace the first.
    /// </summary>
    /// <param name="tag">The part.</param>
    [Theory]
    [InlineData("TOP")]
    [InlineData("LEFT")]
    [InlineData("HEIGHT")]
    [InlineData("WIDTH")]
    public void Second_part_of_a_crop_does_not_replace_the_first(string tag)
    {
        var written = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 OBJE @M1@", "2 CROP", $"3 {tag} 5", $"3 {tag} 6", "0 @M1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg");

        Assert.Equal(["2 CROP", $"3 {tag} 5"], Gedcom7Output.Structure(written, "2 CROP"));
    }

    private string Written(string recordLines, string firstLine)
    {
        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));
        return string.Join('|', Gedcom7Output.Structure(written, firstLine));
    }
}
