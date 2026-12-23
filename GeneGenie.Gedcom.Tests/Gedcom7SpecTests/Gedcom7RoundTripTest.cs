// <copyright file="Gedcom7RoundTripTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads small FamilySearch GEDCOM 7.0.18 files and saves them with <see cref="GedcomRecordWriter"/>, which writes
/// GEDCOM 5.5.1. Whatever 5.5.1 can also express must survive the trip, and no valid 7.0 file may stop the save.
/// </summary>
public sealed class Gedcom7RoundTripTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// ASSO with ROLE, which replaced 5.5.1's RELA, is valid 7.0 and must not stop the file being saved.
    /// </summary>
    [Fact]
    public void Association_with_a_role_can_be_saved()
    {
        var database = Read("0 @I1@ INDI", "1 ASSO @I2@", "2 ROLE GODP", "0 @I2@ INDI");
        var output = files.NewPath();

        var exception = Record.Exception(() => GedcomRecordWriter.OutputGedcom(database, output));

        Assert.Null(exception);
    }

    /// <summary>
    /// A multi-line note, including the empty CONT line 7.0 allows for a blank line, keeps every line.
    /// </summary>
    [Fact]
    public void Multi_line_note_keeps_its_blank_line()
    {
        var database = Read("0 @I1@ INDI", "1 NOTE First", "2 CONT", "2 CONT Third");

        var reread = ReadBack(Save(database));

        Assert.Equal(["First", string.Empty, "Third"], reread.Notes.Single().Text.ReplaceLineEndings("\n").Split('\n'));
    }

    /// <summary>
    /// MAP.LATI and MAP.LONG exist in 5.5.1 too, so the coordinates survive.
    /// </summary>
    [Fact]
    public void Place_coordinates_are_kept()
    {
        var database = Read("0 @I1@ INDI", "1 BIRT", "2 PLAC Москва", "3 MAP", "4 LATI N55.7558", "4 LONG E37.6173");

        var lines = Save(database);

        Assert.Equal(["3 MAP", "4 LATI N55.7558", "4 LONG E37.6173"], lines.SkipWhile(line => line != "3 MAP").Take(3));
    }

    /// <summary>
    /// The time of a change exists in 5.5.1 too, so it survives.
    /// </summary>
    [Fact]
    public void Change_time_is_kept()
    {
        var database = Read("0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2000", "3 TIME 12:00:00");

        var lines = Save(database);

        Assert.Contains("3 TIME 12:00:00", lines);
    }

    /// <summary>
    /// A 7.0 upper case PEDI value is written as the lower case value 5.5.1 uses.
    /// </summary>
    [Fact]
    public void Upper_case_pedigree_is_saved_in_lower_case()
    {
        var database = Read("0 @I1@ INDI", "1 FAMC @F1@", "2 PEDI ADOPTED", "0 @F1@ FAM", "1 CHIL @I1@");

        var lines = Save(database);

        Assert.Contains("2 PEDI adopted", lines);
    }

    /// <summary>
    /// A 7.0 date's calendar keyword is written as the escape 5.5.1 uses.
    /// </summary>
    [Fact]
    public void Calendar_keyword_is_saved_as_an_escape()
    {
        var database = Read("0 @I1@ INDI", "1 BIRT", "2 DATE JULIAN 1 JAN 1700");

        var lines = Save(database);

        Assert.Contains("2 DATE @#DJULIAN@ 1 JAN 1700", lines);
    }

    /// <summary>
    /// FRENCH_R is the 7.0 keyword for the calendar 5.5.1 escapes as @#DFRENCH R@, with a space where 7.0 has an
    /// underscore.
    /// </summary>
    [Fact]
    public void French_republican_keyword_is_saved_as_an_escape()
    {
        var database = Read("0 @I1@ INDI", "1 BIRT", "2 DATE FRENCH_R 1 VEND 8");

        var lines = Save(database);

        Assert.Contains("2 DATE @#DFRENCH R@ 1 VEND 8", lines);
    }

    /// <summary>
    /// Each date of a 7.0 period may name its own calendar; 5.5.1 escapes each date's calendar in the same place.
    /// </summary>
    [Fact]
    public void Calendar_keyword_of_each_date_is_saved_as_an_escape()
    {
        var database = Read("0 @I1@ INDI", "1 BIRT", "2 DATE FROM JULIAN 1 JAN 1700 TO GREGORIAN 2 FEB 1750");

        var lines = Save(database);

        Assert.Contains("2 DATE FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750", lines);
    }

    /// <summary>
    /// 5.5.1 has no weeks, so an age in weeks is saved as days, seven to a week.
    /// </summary>
    [Fact]
    public void Age_in_weeks_is_saved_as_days()
    {
        var database = Read("0 @I1@ INDI", "1 DEAT", "2 AGE 8w 3d");

        var lines = Save(database);

        Assert.Contains("2 AGE 59d", lines);
    }

    /// <summary>
    /// The header's copyright statement exists in 5.5.1 too, as HEAD.COPR, so it survives.
    /// </summary>
    [Fact]
    public void Header_copyright_is_kept()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.WithHeader(["1 COPR copyright statement"], [])), replaceXRefs: false).Database;

        var lines = Save(database);

        Assert.Contains("1 COPR copyright statement", lines);
    }

    /// <summary>
    /// 5.5.1 has no SCHMA, so the extension schema of a 7.0 file is left out of a 5.5.1 file.
    /// </summary>
    [Fact]
    public void Extension_schema_is_left_out()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.WithHeader(["1 SCHMA", "2 TAG _SKYPEID http://xmlns.com/foaf/0.1/skypeID"], ["0 @I1@ INDI", "1 _SKYPEID example.person"])), replaceXRefs: false).Database;

        var lines = Save(database);

        Assert.DoesNotContain("1 SCHMA", lines);
    }

    /// <summary>
    /// 5.5.1 allows a submitter 3 LANG (LANGUAGE_PREFERENCE {0:3}), so a 7.0 submitter's first 3 languages are
    /// written to 5.5.1, by the names 5.5.1 has for them, and the rest are left out.
    /// </summary>
    [Fact]
    public void Submitter_keeps_its_first_three_languages()
    {
        var database = Read("0 @U1@ SUBM", "1 NAME Luther", "1 LANG en", "1 LANG ja", "1 LANG es", "1 LANG fr");

        var lines = Save(database);

        Assert.Equal(["1 LANG English", "1 LANG Japanese", "1 LANG Spanish"], lines.Where(line => line.StartsWith("1 LANG ", StringComparison.Ordinal)));
    }

    private GedcomDatabase Read(params string[] lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(lines)), replaceXRefs: false).Database;
    }

    private GedcomDatabase ReadBack(string[] savedLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(savedLines), replaceXRefs: false).Database;
    }

    private string[] Save(GedcomDatabase database)
    {
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(database, output);
        return File.ReadAllLines(output);
    }
}
