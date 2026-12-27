// <copyright file="Gedcom7KeptStructureTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads small FamilySearch GEDCOM 7.0.18 files with structures the library has no property for, such as EXID,
/// NO and PHRASE, and writes them again. Each structure is kept with all its lines, so the GEDCOM 7.0 writer puts
/// it back under the same parent at the same level, and the GEDCOM 5.5.1 writer leaves out what 5.5.1 can't hold.
/// The structures and where they may appear are from the specification's substructures.tsv.
/// </summary>
public sealed class Gedcom7KeptStructureTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A structure read from a 7.0 file comes back, with every line under it, when the file is written as 7.0.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The first line of the structure that holds the kept lines.</param>
    /// <param name="expected">That structure as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 EXID 123456789|2 TYPE https://gedcom.io/terms/v7/AFN", "1 EXID 123456789", "1 EXID 123456789|2 TYPE https://gedcom.io/terms/v7/AFN")]
    [InlineData("0 @F1@ FAM|1 EXID 42|2 TYPE http://example.com/families", "1 EXID 42", "1 EXID 42|2 TYPE http://example.com/families")]
    [InlineData("0 @R1@ REPO|1 NAME Library|1 EXID 7|2 TYPE http://example.com/repositories", "1 EXID 7", "1 EXID 7|2 TYPE http://example.com/repositories")]
    [InlineData("0 @I1@ INDI|1 NO NATU|2 DATE TO 1900", "1 NO NATU", "1 NO NATU|2 DATE TO 1900")]
    [InlineData("0 @F1@ FAM|1 NO DIV", "1 NO DIV", "1 NO DIV")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1 JAN 2000|3 TIME 12:00:00Z", "1 CREA", "1 CREA|2 DATE 1 JAN 2000|3 TIME 12:00:00Z")]
    [InlineData("0 @S1@ SOUR|1 TITL Letter|1 CREA|2 DATE 1 JAN 2000", "1 CREA", "1 CREA|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000|3 TIME 10:00|2 TEMP SLAKE|2 STAT COMPLETED|3 DATE 2 JAN 2000", "1 BAPL", "1 BAPL|2 DATE 1 JAN 2000|3 TIME 10:00|2 TEMP SLAKE|2 STAT COMPLETED|3 DATE 2 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 CONL|2 DATE 1 JAN 2000", "1 CONL", "1 CONL|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 DATE 1 JAN 2000", "1 ENDL", "1 ENDL|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 INIL|2 DATE 1 JAN 2000", "1 INIL", "1 INIL|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 FAMC @F1@")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE 27 MAR 2022|3 TIME 15:47", "1 SLGS", "1 SLGS|2 DATE 27 MAR 2022|3 TIME 15:47")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE 27 MAR 2022|3 PHRASE Afternoon", "1 SLGS", "1 SLGS|2 DATE 27 MAR 2022|3 PHRASE Afternoon")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 PHRASE New year's day", "1 BIRT", "1 BIRT|2 DATE 1 JAN 1900|3 PHRASE New year's day")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE BEF 1900|3 PHRASE Before the war", "1 BIRT", "1 BIRT|2 DATE BEF 1900|3 PHRASE Before the war")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE|3 PHRASE Either 2020 or 2021", "1 BIRT", "1 BIRT|2 DATE|3 PHRASE Either 2020 or 2021")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 DATE FROM 1700 TO 1800|4 PHRASE 18th century", "3 DATE FROM 1700 TO 1800", "3 DATE FROM 1700 TO 1800|4 PHRASE 18th century")]
    [InlineData("0 @S1@ SOUR|1 REPO @R1@|2 CALN 123|3 MEDI BOOK|4 PHRASE Booklet|0 @R1@ REPO|1 NAME Library", "1 REPO @R1@", "1 REPO @R1@|2 CALN 123|3 MEDI BOOK|4 PHRASE Booklet")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|2 PHRASE Husband|0 @I1@ INDI|1 FAMS @F1@", "1 HUSB @I1@", "1 HUSB @I1@|2 PHRASE Husband")]
    [InlineData("0 @F1@ FAM|1 WIFE @I1@|2 PHRASE Wife|0 @I1@ INDI|1 FAMS @F1@", "1 WIFE @I1@", "1 WIFE @I1@|2 PHRASE Wife")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI FOSTER|3 PHRASE Raised by his aunt|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@", "1 FAMC @F1@|2 PEDI FOSTER|3 PHRASE Raised by his aunt")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT CHALLENGED|3 PHRASE Disputed|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@", "1 FAMC @F1@|2 STAT CHALLENGED|3 PHRASE Disputed")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE < 1y|3 PHRASE Infant", "1 DEAT", "1 DEAT|2 AGE < 1y|3 PHRASE Infant")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE|3 PHRASE Infant", "1 DEAT", "1 DEAT|2 AGE|3 PHRASE Infant")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE 25y|4 PHRASE Twenty-five", "1 MARR", "1 MARR|2 HUSB|3 AGE 25y|4 PHRASE Twenty-five")]
    [InlineData("0 @F1@ FAM|1 MARR|2 WIFE|3 AGE 23y|4 PHRASE Twenty-three", "1 MARR", "1 MARR|2 WIFE|3 AGE 23y|4 PHRASE Twenty-three")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 HUSB|3 AGE 25y|2 WIFE|3 AGE 23y", "1 NCHI 2", "1 NCHI 2|2 HUSB|3 AGE 25y|2 WIFE|3 AGE 23y")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 TYPE Type of children", "1 NCHI 2", "1 NCHI 2|2 TYPE Type of children")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 TYPE Type of children|2 DATE 1 JAN 2000|3 TIME 10:00|2 NOTE Counted", "1 NCHI 2", "1 NCHI 2|2 TYPE Type of children|2 DATE 1 JAN 2000|3 TIME 10:00|2 NOTE Counted")]
    [InlineData("0 @F1@ FAM|1 MARR|2 WIFE|3 AGE|4 PHRASE Young", "1 MARR", "1 MARR|2 WIFE|3 AGE|4 PHRASE Young")]
    [InlineData("0 @F1@ FAM|1 RESI|2 HUSB|3 AGE|4 PHRASE Old", "1 RESI", "1 RESI|2 HUSB|3 AGE|4 PHRASE Old")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE 25y|2 WIFE|3 AGE|4 PHRASE Young", "1 MARR", "1 MARR|2 HUSB|3 AGE 25y|2 WIFE|3 AGE|4 PHRASE Young")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 PHRASE Eldest|0 @I1@ INDI|1 FAMC @F1@", "1 CHIL @I1@", "1 CHIL @I1@|2 PHRASE Eldest")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 TIME 10:00", "1 BIRT", "1 BIRT|2 DATE 1 JAN 1900|3 TIME 10:00")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 NOTE Hello|3 TRAN Bonjour|4 LANG fr|3 MIME text/plain", "1 BAPL", "1 BAPL|2 NOTE Hello|3 TRAN Bonjour|4 LANG fr|3 MIME text/plain")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT PRE_1970|3 DATE 1 JAN 2000", "1 BAPL", "1 BAPL|2 STAT PRE_1970|3 DATE 1 JAN 2000")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT DNS_CAN|3 DATE 1 JAN 2000", "2 STAT DNS_CAN", "2 STAT DNS_CAN|3 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 NAME John /Doe/|2 TRAN npfx John /spfx Doe/ nsfx|3 LANG en-GB|3 NPFX npfx|3 GIVN John|3 NICK John|3 SPFX spfx|3 SURN Doe|3 NSFX nsfx", "1 NAME John /Doe/", "1 NAME John /Doe/|2 TRAN npfx John /spfx Doe/ nsfx|3 LANG en-GB|3 NPFX npfx|3 GIVN John|3 NICK John|3 SPFX spfx|3 SURN Doe|3 NSFX nsfx")]
    [InlineData("0 @I1@ INDI|1 NAME John /Doe/|2 TYPE OTHER|3 PHRASE Name type phrase", "1 NAME John /Doe/", "1 NAME John /Doe/|2 TYPE OTHER|3 PHRASE Name type phrase")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|1 RESN PRIVACY", "1 RESN PRIVACY", "1 RESN PRIVACY")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|3 MEDI OTHER|4 PHRASE Scrapbook", "1 FILE a.jpg", "1 FILE a.jpg|2 FORM image/jpeg|3 MEDI OTHER|4 PHRASE Scrapbook")]
    [InlineData("0 @O1@ OBJE|1 FILE a.mp3|2 FORM audio/mpeg|2 TRAN a.ogg|3 FORM audio/ogg", "1 FILE a.mp3", "1 FILE a.mp3|2 FORM audio/mpeg|2 TRAN a.ogg|3 FORM audio/ogg")]
    [InlineData("0 @I1@ INDI|1 REFN 1|2 TYPE User-generated identifier|1 REFN 10|2 TYPE User-generated identifier", "1 REFN 1", "1 REFN 1|2 TYPE User-generated identifier")]
    [InlineData("0 @U1@ SUBM|1 NAME Someone|1 REFN 1|2 TYPE User-generated identifier", "1 REFN 1", "1 REFN 1|2 TYPE User-generated identifier")]
    [InlineData("0 @I1@ INDI|1 RESN CONFIDENTIAL, LOCKED", "1 RESN CONFIDENTIAL, LOCKED", "1 RESN CONFIDENTIAL, LOCKED")]
    [InlineData("0 @F1@ FAM|1 RESN LOCKED, PRIVACY", "1 RESN LOCKED, PRIVACY", "1 RESN LOCKED, PRIVACY")]
    [InlineData("0 @I1@ INDI|1 DEAT Y|2 RESN CONFIDENTIAL, LOCKED", "1 DEAT Y", "1 DEAT Y|2 RESN CONFIDENTIAL, LOCKED")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|1 RESN CONFIDENTIAL, LOCKED", "1 RESN CONFIDENTIAL, LOCKED", "1 RESN CONFIDENTIAL, LOCKED")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 27 MAR 2022|3 TIME 16:02|3 PHRASE Afternoon", "1 BIRT", "1 BIRT|2 DATE 27 MAR 2022|3 PHRASE Afternoon|3 TIME 16:02")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 SDATE 28 MAR 2022|3 TIME 16:47|3 PHRASE sdate phrase", "1 DEAT", "1 DEAT|2 SDATE 28 MAR 2022|3 TIME 16:47|3 PHRASE sdate phrase")]
    [InlineData("0 @F1@ FAM|1 MARR|2 SDATE 27 MAR 2022", "1 MARR", "1 MARR|2 SDATE 27 MAR 2022")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 UID bbcc0025-34cb-4542-8cfb-45ba201c9c2c|2 UID 9ead4205-5bad-4c05-91c1-0aecd3f5127d", "1 DEAT", "1 DEAT|2 UID bbcc0025-34cb-4542-8cfb-45ba201c9c2c|2 UID 9ead4205-5bad-4c05-91c1-0aecd3f5127d")]
    [InlineData("0 @F1@ FAM|1 MARR|2 UID bbcc0025-34cb-4542-8cfb-45ba201c9c2c", "1 MARR", "1 MARR|2 UID bbcc0025-34cb-4542-8cfb-45ba201c9c2c")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 ASSO @I2@|3 ROLE CHIL|2 ASSO @VOID@|3 ROLE PARENT|0 @I2@ INDI", "1 DEAT", "1 DEAT|2 ASSO @I2@|3 ROLE CHIL|2 ASSO @VOID@|3 ROLE PARENT")]
    [InlineData("0 @I1@ INDI|1 ALIA @I2@|2 PHRASE Alias|0 @I2@ INDI", "1 ALIA @I2@", "1 ALIA @I2@|2 PHRASE Alias")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 PHRASE Event phrase|3 ROLE OTHER|4 PHRASE Role phrase|0 @S1@ SOUR|1 TITL Book", "1 SOUR @S1@", "1 SOUR @S1@|2 EVEN BIRT|3 PHRASE Event phrase|3 ROLE OTHER|4 PHRASE Role phrase")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC Moskva|3 LANG ru-Latn|3 TRAN Moscow|4 LANG en", "2 PLAC Moskva", "2 PLAC Moskva|3 LANG ru-Latn|3 TRAN Moscow|4 LANG en")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 PLAC Somewhere|4 LANG en-US|4 TRAN Elsewhere|5 LANG en-GB", "3 PLAC Somewhere", "3 PLAC Somewhere|4 LANG en-US|4 TRAN Elsewhere|5 LANG en-GB")]
    [InlineData("0 @S1@ SOUR|1 TEXT Source text|2 MIME text/plain|2 LANG en-US", "1 TEXT Source text", "1 TEXT Source text|2 MIME text/plain|2 LANG en-US")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 DATA|3 TEXT Text 1|4 MIME text/plain|4 LANG en-US|3 TEXT Text 2|4 MIME text/plain|4 LANG en-US|0 @S1@ SOUR|1 TITL Book", "2 DATA", "2 DATA|3 TEXT Text 1|4 MIME text/plain|4 LANG en-US|3 TEXT Text 2|4 MIME text/plain|4 LANG en-US")]
    public void Structure_is_written_back_to_gedcom7(string lines, string firstLine, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// A note's translation stays under its note, which the 7.0 writer writes in place, as it was read.
    /// </summary>
    [Fact]
    public void Note_translation_is_written_back_under_its_note()
    {
        var database = Read("0 @I1@ INDI|1 NOTE American English|2 TRAN British English|3 LANG en-GB");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NOTE American English", "2 TRAN British English", "3 LANG en-GB"], Gedcom7Output.Structure(written, "1 NOTE American English"));
    }

    /// <summary>
    /// GEDCOM 5.5.1 has no form for these structures, so writing a 7.0 file as 5.5.1 leaves them out rather than
    /// writing lines a 5.5.1 reader would reject.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="tag">The tag that only 7.0 has there.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 EXID 123456789|2 TYPE https://gedcom.io/terms/v7/AFN", "EXID")]
    [InlineData("0 @I1@ INDI|1 NO NATU", "NO")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1 JAN 2000", "CREA")]
    [InlineData("0 @I1@ INDI|1 INIL|2 DATE 1 JAN 2000", "INIL")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000|3 TIME 10:00", "TIME")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000|3 PHRASE Morning", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 NOTE American English|2 TRAN British English|3 LANG en-GB", "TRAN")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE 27 MAR 2022|3 TIME 15:47", "TIME")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 DATE FROM 1700 TO 1800|4 PHRASE 18th century", "PHRASE")]
    [InlineData("0 @S1@ SOUR|1 REPO @R1@|2 CALN 123|3 MEDI BOOK|4 PHRASE Booklet|0 @R1@ REPO|1 NAME Library", "PHRASE")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|2 PHRASE Husband|0 @I1@ INDI|1 FAMS @F1@", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI FOSTER|3 PHRASE Raised by his aunt|0 @F1@ FAM|1 CHIL @I1@", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT CHALLENGED|3 PHRASE Disputed|0 @F1@ FAM|1 CHIL @I1@", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE < 1y|3 PHRASE Infant", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE|3 PHRASE Infant", "AGE")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE 25y|4 PHRASE Twenty-five", "PHRASE")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 HUSB|3 AGE 25y", "HUSB")]
    [InlineData("0 @F1@ FAM|1 NCHI 2|2 TYPE Type of children", "TYPE")]
    [InlineData("0 @F1@ FAM|1 MARR|2 WIFE|3 AGE|4 PHRASE Young", "WIFE")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 PHRASE Eldest|0 @I1@ INDI|1 FAMC @F1@", "PHRASE")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 TIME 10:00", "TIME")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 NOTE Hello|3 TRAN Bonjour|4 LANG fr", "TRAN")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 NOTE Hello|3 MIME text/plain", "MIME")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @VOID@|2 DATE 1 JAN 2000", "SLGC")]
    [InlineData("0 @N1@ SNOTE Shared text|1 MIME text/plain", "MIME")]
    [InlineData("0 @N1@ SNOTE Shared text|1 LANG en-GB", "LANG")]
    [InlineData("0 @N1@ SNOTE Shared text|1 EXID 9|2 TYPE http://example.com/notes", "EXID")]
    [InlineData("0 @N1@ SNOTE Shared text|1 CREA|2 DATE 1 JAN 2000", "CREA")]
    [InlineData("0 @I1@ INDI|1 NAME John /Doe/|2 TRAN Jon /Do/|3 LANG en-GB", "TRAN")]
    [InlineData("0 @I1@ INDI|1 NAME John /Doe/|2 TYPE OTHER|3 PHRASE Name type phrase", "PHRASE")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|1 RESN PRIVACY", "RESN")]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|3 MEDI OTHER|4 PHRASE Scrapbook", "PHRASE")]
    [InlineData("0 @O1@ OBJE|1 FILE a.mp3|2 FORM audio/mpeg|2 TRAN a.ogg|3 FORM audio/ogg", "TRAN")]
    [InlineData("0 @U1@ SUBM|1 NAME Someone|1 REFN 1|2 TYPE User-generated identifier", "REFN")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 SDATE 28 MAR 2022|3 TIME 16:47", "SDATE")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 ASSO @I2@|3 ROLE CHIL|0 @I2@ INDI", "ASSO")]
    public void Gedcom7_only_structure_is_left_out_of_gedcom551(string lines, string tag)
    {
        var database = Read(lines);

        // Without the header, whose TIME is that of saving the file.
        var records = Gedcom7Files.WriteGedcom551(files, database).Skip(1).SkipWhile(line => !line.StartsWith('0'));

        Assert.DoesNotContain(records, line => line.Split(' ')[1] == tag);
    }

    /// <summary>
    /// The individual LDS ordinances exist in GEDCOM 5.5.1 too, so writing a 7.0 file as 5.5.1 keeps them, in the
    /// form 5.5.1 gives them: its STAT values PRE-1970 and DNS/CAN are 7.0's PRE_1970 and DNS_CAN (migrate.md), and
    /// the date of a status is a DATE directly under STAT in both versions.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The first line of the structure.</param>
    /// <param name="expected">The structure as 5.5.1 writes it, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000|2 TEMP SLAKE|2 STAT COMPLETED|3 DATE 2 JAN 2000", "1 BAPL", "1 BAPL|2 DATE 1 JAN 2000|2 TEMP SLAKE|2 STAT COMPLETED|3 DATE 2 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 2000|3 TIME 10:00|2 TEMP SLAKE", "1 BAPL", "1 BAPL|2 DATE 1 JAN 2000|2 TEMP SLAKE")]
    [InlineData("0 @I1@ INDI|1 CONL|2 DATE 1 JAN 2000", "1 CONL", "1 CONL|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 DATE 1 JAN 2000", "1 ENDL", "1 ENDL|2 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 SLGC|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT PRE_1970|3 DATE 1 JAN 2000", "1 BAPL", "1 BAPL|2 STAT PRE-1970|3 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 STAT DNS_CAN|3 DATE 1 JAN 2000", "1 ENDL", "1 ENDL|2 STAT DNS/CAN|3 DATE 1 JAN 2000")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT DNS_CAN|3 DATE 1 JAN 2000", "1 SLGS", "1 SLGS|2 STAT DNS/CAN|3 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 NOTE Hello|3 TRAN Bonjour|4 LANG fr|3 MIME text/plain", "1 BAPL", "1 BAPL|2 NOTE Hello")]
    public void Ordinance_is_written_to_gedcom551(string lines, string firstLine, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// 5.5.1's header has a DEST, a PLAC.FORM and extension structures too, so a 7.0 file's are written to 5.5.1.
    /// </summary>
    /// <param name="headerLines">Lines in the header, with a bar between lines.</param>
    /// <param name="firstLine">The first line of the structure.</param>
    [Theory]
    [InlineData("1 DEST https://gedcom.io/", "1 DEST https://gedcom.io/")]
    [InlineData("1 PLAC|2 FORM City, County, State, Country", "1 PLAC")]
    [InlineData("1 _HME Home|2 _KIND page", "1 _HME Home")]
    public void Header_structure_is_written_to_gedcom551(string headerLines, string firstLine)
    {
        var path = files.Write(Gedcom7Files.WithHeader(Gedcom7Files.Lines(headerLines), []));
        var database = GedcomRecordReader.CreateReader(path).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7Files.Lines(headerLines), Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// NCHI gives a count, which both versions write as a number, not as a pointer such as @2@.
    /// </summary>
    [Fact]
    public void Number_of_children_is_written_to_gedcom551_as_a_number()
    {
        var database = Read("0 @F1@ FAM|1 NCHI 2");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 NCHI 2", written);
    }

    /// <summary>
    /// 5.5.1's RESN holds one value (RESTRICTION_NOTICE), so a 7.0 list is written to it as its first restriction.
    /// </summary>
    [Fact]
    public void Restriction_list_is_written_to_gedcom551_as_its_first_restriction()
    {
        var database = Read("0 @I1@ INDI|1 RESN CONFIDENTIAL, LOCKED");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 RESN confidential", written);
    }

    /// <summary>
    /// The structures are known only in a file whose header says 7.0. A 5.5.1 file that uses a 7.0 tag keeps it
    /// as a tag the reader doesn't know there, and reports it.
    /// </summary>
    [Fact]
    public void Gedcom7_structure_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 EXID 123456789"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.UnknownTagKept);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }

    /// <summary>
    /// An ordinance is written to 5.5.1 as it was read, but without what only 7.0 has under its place and its citations.
    /// </summary>
    /// <param name="ordinance">The 7.0 ordinance, with a bar between lines.</param>
    /// <param name="expected">The 5.5.1 ordinance, with a bar between lines.</param>
    [Theory]
    [InlineData("1 BAPL|2 PLAC Logan|3 LANG en|3 TRAN Logan UT|4 LANG en-US|3 MAP|4 LATI N41.7|4 LONG W111.8|3 EXID 1|4 TYPE http://example.com|3 _FOO x", "1 BAPL|2 PLAC Logan|3 _FOO x")]
    [InlineData("1 CONL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE GODP|3 OBJE @O1@|4 TITL Page|4 CROP|5 TOP 1|3 PAGE 2", "1 CONL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE (Godparent)|3 OBJE @O1@|3 PAGE 2")]
    [InlineData("1 CONL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE OTHER|5 PHRASE Midwife", "1 CONL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE (Midwife)")]
    [InlineData("1 ENDL|2 PLAC Logan|3 CONT Utah", "1 ENDL|2 PLAC Logan|3 CONT Utah")]
    [InlineData("1 ENDL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE CHIL", "1 ENDL|2 SOUR @S1@|3 EVEN BIRT|4 ROLE CHIL")]
    public void Ordinance_is_written_to_gedcom551_without_what_only_7_0_has_under_it(string ordinance, string expected)
    {
        var database = Read($"0 @I1@ INDI|{ordinance}|0 @S1@ SOUR|1 TITL Book|0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, Gedcom7Files.Lines(expected)[0]));
    }
}
