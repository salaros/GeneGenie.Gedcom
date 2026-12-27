// <copyright file="Gedcom7PayloadTextTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> keeps every character of a text payload: "All characters in a payload
/// must be preserved in the corresponding line value" (gedcom-1-hierarchical-container-format.md, Lines). That
/// includes at signs, which 7.0 doubles only at the start of a payload, and line breaks, which it writes as CONT.
/// </summary>
public sealed class Gedcom7PayloadTextTest : IDisposable
{
    private const string TwoLines = "Line one\nline two";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 5.5.1 doubles every at sign in text, so <c>a@@@@b</c> is the text <c>a@@b</c>, and 7.0, which doubles only a
    /// leading one, writes it as it is. Text that looks like a pointer, such as <c>@x-1@</c>, stays text: only its
    /// leading at sign is doubled, and it isn't renamed like an id.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The line as the 7.0 file should have it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU a@@@@b", "1 OCCU a@@b")]
    [InlineData("0 @I1@ INDI|1 EDUC @@x-1@@", "1 EDUC @@x-1@")]
    [InlineData("0 @I1@ INDI|1 EVEN|2 TYPE a@@@@b", "2 TYPE a@@b")]
    public void At_signs_in_event_text_are_kept(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// Only a structure whose payload is a pointer holds an id, so text that looks like a pointer in a NAME, which
    /// the 5.5.1 rendering doesn't escape, isn't renamed as if it were one.
    /// </summary>
    [Fact]
    public void Name_that_looks_like_a_pointer_is_not_renamed()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME @@x-1@@");

        Assert.Contains("1 NAME @@x-1@", lines);
    }

    /// <summary>
    /// A line break set in code in a text property is written as a CONT line, as 7.0 writes every line break in a
    /// payload, rather than stopping the file being written.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="structure">Which property gets the text.</param>
    /// <param name="expected">The structure's first two lines as the 7.0 file should have them, separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU x", "OCCU", "1 OCCU Line one|2 CONT line two")]
    [InlineData("0 @I1@ INDI|1 EVEN x|2 TYPE x", "TYPE", "2 TYPE Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 CAUS x", "CAUS", "2 CAUS Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGNC x", "AGNC", "2 AGNC Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 RELI x", "RELI", "2 RELI Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 PLAC x", "PLAC", "2 PLAC Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE x|0 @S1@ SOUR|1 TITL t", "PAGE", "2 PAGE Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 RELA x|0 @I2@ INDI", "RELA", "3 PHRASE Line one|4 CONT line two")]
    public void Line_break_set_in_code_is_written_as_cont(string recordLines, string structure, string expected)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", Gedcom7SpecTests.Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
        SetText(database.Individuals.Single(individual => individual.XRefID == "I1"), structure, TwoLines);

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(expected.Split('|'), lines.SkipWhile(line => line != expected.Split('|')[0]).Take(2));
    }

    /// <summary>
    /// A 7.0 file's CONT lines are part of the payload above them, so reading the file and writing it again keeps
    /// them under that payload.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="expected">The structure as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU farmer|2 CONT and miller", "1 OCCU farmer|2 CONT and miller")]
    [InlineData("0 @I1@ INDI|1 DSCR tall|2 CONT and dark", "1 DSCR tall|2 CONT and dark")]
    [InlineData("0 @I1@ INDI|1 EVEN x|2 TYPE t1|3 CONT t2", "2 TYPE t1|3 CONT t2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 CAUS c1|3 CONT c2", "2 CAUS c1|3 CONT c2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGNC a1|3 CONT a2", "2 AGNC a1|3 CONT a2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 RELI r1|3 CONT r2", "2 RELI r1|3 CONT r2")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE OTHER|3 PHRASE r1|4 CONT r2|0 @I2@ INDI", "3 PHRASE r1|4 CONT r2")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE p1|3 CONT p2|0 @S1@ SOUR|1 TITL t", "2 PAGE p1|3 CONT p2")]
    public void Continued_payload_is_written_back_under_its_structure(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }

    /// <summary>
    /// A source's ABBR longer than a 5.5.1 line is split over CONC for the 5.5.1 rendering, and the split must keep
    /// every character, so the 7.0 payload has the whole abbreviation.
    /// </summary>
    [Fact]
    public void Long_source_abbreviation_keeps_every_character()
    {
        var abbreviation = "Parish register of the church of Saint Mary in the town of Exampleton, county of Somewhere";

        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", $"1 ABBR {abbreviation}");

        Assert.Contains($"1 ABBR {abbreviation}", lines);
    }

    private static void SetText(GedcomIndividualRecord individual, string structure, string text)
    {
        switch (structure)
        {
            case "OCCU":
                individual.Attributes.Single().EventName = text;
                break;
            case "TYPE":
                individual.Events.Single().Classification = text;
                break;
            case "CAUS":
                individual.Events.Single().Cause = text;
                break;
            case "AGNC":
                individual.Events.Single().ResponsibleAgency = text;
                break;
            case "RELI":
                individual.Events.Single().ReligiousAffiliation = text;
                break;
            case "PLAC":
                individual.Events.Single().Place.Name = text;
                break;
            case "PAGE":
                individual.Sources.Single().Page = text;
                break;
            case "RELA":
                individual.Associations.Single().Description = text;
                break;
        }
    }
}
