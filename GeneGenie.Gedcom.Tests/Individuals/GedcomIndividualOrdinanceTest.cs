// <copyright file="GedcomIndividualOrdinanceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests that the 5.5.1 writer writes back a 5.5.1 file's individual LDS ordinances (ged551.pdf,
/// LDS_INDIVIDUAL_ORDINANCE), which the reader used to drop with the lines under them.
/// </summary>
public sealed class GedcomIndividualOrdinanceTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// BAPL, CONL, ENDL and SLGC are 5.5.1 structures, so a 5.5.1 file saved again keeps them with what was under
    /// them. WAC isn't 5.5.1, but some 5.5.1 files still give it (migrate.md, WAC), so it is kept as read.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="firstLine">The ordinance's first line.</param>
    /// <param name="expected">The ordinance as the 5.5.1 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE 1 JAN 1990|2 TEMP SLAKE|2 STAT PRE-1970|3 DATE 2 JAN 1990", "1 BAPL", "1 BAPL|2 DATE 1 JAN 1990|2 TEMP SLAKE|2 STAT PRE-1970|3 DATE 2 JAN 1990")]
    [InlineData("0 @I1@ INDI|1 CONL|2 PLAC Salt Lake City|2 SOUR @S1@|3 PAGE 12|0 @S1@ SOUR|1 TITL Records", "1 CONL", "1 CONL|2 PLAC Salt Lake City|2 SOUR @S1@|3 PAGE 12")]
    [InlineData("0 @I1@ INDI|1 ENDL|2 NOTE Endowment|3 CONT note", "1 ENDL", "1 ENDL|2 NOTE Endowment|3 CONT note")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 SLGC|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 FAMC @F1@")]
    [InlineData("0 @I1@ INDI|1 WAC|2 DATE 1 JAN 1990|2 TEMP SLAKE", "1 WAC", "1 WAC|2 DATE 1 JAN 1990|2 TEMP SLAKE")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 DATE @#DJULIAN@ 1700", "1 BAPL", "1 BAPL|2 DATE @#DJULIAN@ 1700")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|1 SLGC|2 DATE BEF @#DHEBREW@ 5500|2 FAMC @F1@|0 @F1@ FAM|1 CHIL @I1@", "1 SLGC", "1 SLGC|2 DATE BEF @#DHEBREW@ 5500|2 FAMC @F1@")]
    public void Ordinance_is_written_back_to_gedcom551(string recordLines, string firstLine, string expected)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", Gedcom7SpecTests.Gedcom7Files.Lines(recordLines)));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(Gedcom7SpecTests.Gedcom7Files.Lines(expected), Gedcom7Writer.Gedcom7Output.Structure(written, firstLine));
    }
}
