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
    public void Line_of_a_7_0_file_comes_back_where_it_was(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom7(files, [], recordLines.Split('|'));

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
