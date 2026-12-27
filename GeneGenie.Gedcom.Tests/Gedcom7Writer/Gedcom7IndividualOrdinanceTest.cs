// <copyright file="Gedcom7IndividualOrdinanceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> migrates a 5.5.1 file's individual LDS ordinances to 7.0, as the
/// migration guide (migrate.md) says: BAPL, CONL, ENDL and SLGC keep their tag, WAC becomes INIL, and the
/// ordinance statuses PRE-1970 and DNS/CAN become PRE_1970 and DNS_CAN.
/// </summary>
public sealed class Gedcom7IndividualOrdinanceTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 7.0 has the same individual ordinances as 5.5.1 (cardinalities.tsv: record-INDI BAPL, CONL, ENDL and SLGC
    /// {0:M}), with the same DATE, TEMP, PLAC, STAT and NOTE under them, so a 5.5.1 ordinance is written to 7.0 with
    /// what was under it.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="firstLine">The ordinance's first line.</param>
    /// <param name="expected">The ordinance as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 1990|2 TEMP SLAKE", "1 BAPL", "1 BAPL|2 DATE 1 JAN 1990|2 TEMP SLAKE")]
    [InlineData("0 @I1@ INDI|1 CONL|2 DATE 2 JAN 1990|2 PLAC Salt Lake City", "1 CONL", "1 CONL|2 DATE 2 JAN 1990|2 PLAC Salt Lake City")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 TEMP LOGAN|2 NOTE Endowment note", "1 ENDL", "1 ENDL|2 TEMP LOGAN|2 NOTE Endowment note")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 SLGC|2 FAMC @F1@|2 STAT COMPLETED|3 DATE 3 JAN 1990|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 FAMC @F1@|2 STAT COMPLETED|3 DATE 3 JAN 1990")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT PRE-1970|3 DATE 1 JAN 2000", "1 BAPL", "1 BAPL|2 STAT PRE_1970|3 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE @#DJULIAN@ 1700", "1 BAPL", "1 BAPL|2 DATE JULIAN 1700")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 SLGC|2 DATE BEF @#DHEBREW@ 5500|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 DATE BEF HEBREW 5500|2 FAMC @F1@")]
    public void Gedcom551_ordinance_is_written_to_gedcom7(string recordLines, string firstLine, string expected)
    {
        var recordLinesRead = Gedcom7SpecTests.Gedcom7Files.Lines(recordLines);

        var lines = Gedcom7Output.FromGedcom551(files, recordLinesRead);

        Assert.Equal(Gedcom7SpecTests.Gedcom7Files.Lines(expected), Gedcom7Output.Structure(lines, firstLine));
    }

    /// <summary>
    /// 7.0's individual ordinances have no payload (payloads.tsv), but Sealing-test_2016-10-21.ged gives an SLGC
    /// text and the torture tests give `CONL Y`, which the library keeps and writes back. The text is kept in a NOTE
    /// under the ordinance, as a family sealing's text is.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="firstLine">The ordinance's first line in the 7.0 file.</param>
    /// <param name="expected">The ordinance as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 SLGC Sealed to parents description|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 NOTE Sealed to parents description|2 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 CONL Y", "1 CONL", "1 CONL|2 NOTE Y")]
    public void Ordinance_text_is_written_in_a_note(string recordLines, string firstLine, string expected)
    {
        var recordLinesRead = Gedcom7SpecTests.Gedcom7Files.Lines(recordLines);

        var lines = Gedcom7Output.FromGedcom551(files, recordLinesRead);

        Assert.Equal(Gedcom7SpecTests.Gedcom7Files.Lines(expected), Gedcom7Output.Structure(lines, firstLine));
    }

    /// <summary>
    /// A 5.5.1 status that 7.0's ord-STAT set doesn't have, such as the torture tests' Cleared, can't be a 7.0 STAT
    /// (enumerationsets.tsv), so it is kept in a NOTE that says it is the status, with its date.
    /// </summary>
    [Fact]
    public void Status_that_gedcom7_does_not_have_is_written_in_a_note_as_the_status()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BAPL", "2 DATE 1 JAN 1990", "2 STAT Cleared", "3 DATE 2 JAN 1990");

        Assert.Equal(["1 BAPL", "2 DATE 1 JAN 1990", "2 NOTE Status: Cleared", "3 _DATE 2 JAN 1990"], Gedcom7Output.Structure(lines, "1 BAPL"));
    }

    /// <summary>
    /// 7.0 requires an SLGC to point to the family the child was sealed to (cardinalities.tsv: SLGC FAMC {1:1}), but
    /// Sealing-test_2016-10-21.ged has an SLGC with no FAMC. Which family it was isn't known, so the FAMC points to
    /// @VOID@, as the official maximal70-lds.ged's does.
    /// </summary>
    [Fact]
    public void Child_sealing_without_a_family_points_to_void()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SLGC", "2 DATE 2 FEB 2010");

        Assert.Equal(["1 SLGC", "2 DATE 2 FEB 2010", "2 FAMC @VOID@"], Gedcom7Output.Structure(lines, "1 SLGC"));
    }

    /// <summary>
    /// "FamilySearch GEDCOM 7.0 replaces WAC with INIL" (migrate.md, WAC), so the initiatory that some 5.5.1 files
    /// still give as WAC is written as INIL, with what was under it.
    /// </summary>
    [Fact]
    public void Wac_is_written_to_gedcom7_as_inil()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 WAC", "2 DATE 1 JAN 1990", "2 TEMP SLAKE");

        Assert.Equal(["1 INIL", "2 DATE 1 JAN 1990", "2 TEMP SLAKE"], Gedcom7Output.Structure(lines, "1 INIL"));
    }

    /// <summary>
    /// A status's DATE is an exact date, which can't be empty or have a PHRASE (payloads.tsv, DATE-exact), so a status
    /// with another date is written as a NOTE that gives both.
    /// </summary>
    /// <param name="date">The 5.5.1 date.</param>
    [Theory]
    [InlineData("31 FEB 1900")]
    [InlineData("ABT 1900")]
    public void Status_with_a_date_that_is_not_exact_is_written_as_a_note(string date)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BAPL", "2 TEMP LOGAN", "2 STAT COMPLETED", $"3 DATE {date}");

        Assert.Equal(["1 BAPL", "2 TEMP LOGAN", $"2 NOTE Status: COMPLETED, {date}"], Gedcom7Output.Structure(lines, "1 BAPL"));
    }

    /// <summary>
    /// A 7.0 file's status with a DATE that isn't a date is written as a NOTE too, so the text isn't lost.
    /// </summary>
    [Fact]
    public void Gedcom7_status_with_text_for_a_date_is_written_as_a_note()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BAPL", "2 STAT COMPLETED", "3 DATE summer");

        Assert.Equal(["1 BAPL", "2 NOTE Status: COMPLETED, summer"], Gedcom7Output.Structure(lines, "1 BAPL"));
    }

    /// <summary>
    /// An extension structure under a status 7.0 doesn't have goes with it under the NOTE that replaces it.
    /// </summary>
    [Fact]
    public void Extension_under_an_unknown_status_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BAPL", "2 STAT Cleared", "3 _X y", "4 _Z w");

        Assert.Equal(["1 BAPL", "2 NOTE Status: Cleared", "3 _X y", "4 _Z w"], Gedcom7Output.Structure(lines, "1 BAPL"));
    }

    /// <summary>
    /// The NOTE that replaces a status says what the status's date and the structures under it said, and has their
    /// extension structures.
    /// </summary>
    /// <param name="statusLines">The lines under STAT, separated by a bar.</param>
    /// <param name="expected">The NOTE, lines separated by a bar.</param>
    [Theory]
    [InlineData("3 DATE summer|4 TIME 10:00|4 _Q z|3 _X y", "2 NOTE Status: COMPLETED, summer 10:00|3 _Q z|3 _X y")]
    [InlineData("3 DATE summer|4 TIME 10:00|5 _T t|4 PHRASE ph|5 _P p", "2 NOTE Status: COMPLETED, summer 10:00 (ph)|3 _T t|3 _P p")]
    [InlineData("3 DATE ABT 1900|4 PHRASE a|5 CONT b", "2 NOTE Status: COMPLETED, ABT 1900 (a|3 CONT b)")]
    [InlineData("3 DATE|4 PHRASE ph", "2 NOTE Status: COMPLETED, ph")]
    [InlineData("3 DATE ABT 1900|4 PHRASE|5 _P p", "2 NOTE Status: COMPLETED, ABT 1900|3 _P p")]
    [InlineData("3 DATE ABT 1900|4 PHRASE   |5 _P p", "2 NOTE Status: COMPLETED, ABT 1900|3 _P p")]
    [InlineData("3 DATE|4 TIME 10:00", "2 NOTE Status: COMPLETED, 10:00")]
    public void Status_written_as_a_note_keeps_what_is_under_its_date(string statusLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", "1 BAPL", "2 STAT COMPLETED", .. statusLines.Split('|')]);

        Assert.Equal(["1 BAPL", .. expected.Split('|')], Gedcom7Output.Structure(written, "1 BAPL"));
    }
}
