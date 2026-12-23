// <copyright file="GedcomPayloadTextTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests that <see cref="GedcomRecordWriter"/> writes text so that reading it again gives the same text: every at
/// sign doubled, as 5.5.1 requires, and a line break as a CONT line, never a line of its own.
/// </summary>
public sealed class GedcomPayloadTextTest : IDisposable
{
    private const string TwoLines = "Line one\nline two";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 5.5.1 doubles every at sign in text (ged551.pdf, any_char), so text read with its at signs doubled is written
    /// with them doubled again, and text that looks like a pointer isn't written as one.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The line as the 5.5.1 file should have it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU a@@@@b", "1 OCCU a@@@@b")]
    [InlineData("0 @I1@ INDI|1 EDUC @@x-1@@", "1 EDUC @@x-1@@")]
    [InlineData("0 @I1@ INDI|1 EVEN|2 TYPE a@@@@b", "2 TYPE a@@@@b")]
    [InlineData("0 @I1@ INDI|1 NAME @@N@@ /Smith/", "1 NAME @@N@@ /Smith/")]
    [InlineData("0 @I1@ INDI|1 NAME a@@@@b /Smith/", "1 NAME a@@@@b /Smith/")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 ROMN @@N@@ /Li/", "2 ROMN @@N@@ /Li/")]
    public void At_signs_in_text_are_doubled(string recordLines, string expected)
    {
        var database = Read(Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// A name with at signs, saved as 5.5.1 and read again, is the same name, even where it looks like a pointer or
    /// the start of a calendar escape.
    /// </summary>
    /// <param name="name">The name, as text.</param>
    [Theory]
    [InlineData("@N@ /Smith/")]
    [InlineData("@N@")]
    [InlineData("@home /Smith/")]
    [InlineData("@#x /Smith/")]
    [InlineData("@@ /Smith/")]
    public void Name_with_at_signs_is_the_same_when_saved_and_read_again(string name)
    {
        var database = new GedcomDatabase();
        var individual = new GedcomIndividualRecord(database);
        individual.Names.Single().Name = name;
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(database, output);

        var reader = GedcomRecordReader.CreateReader(output);

        Assert.Equal(name, reader.Database.Individuals.Single().Names.Single().WrittenName);
    }

    /// <summary>
    /// A line break set in code in a text property is written as a CONT line, so the file stays readable and the
    /// break isn't lost, though 5.5.1 gives these structures no CONT.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="structure">Which property gets the text.</param>
    /// <param name="expected">The structure's first two lines as the 5.5.1 file should have them, separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU x", "OCCU", "1 OCCU Line one|2 CONT line two")]
    [InlineData("0 @I1@ INDI|1 EVEN x|2 TYPE x", "TYPE", "2 TYPE Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 CAUS x", "CAUS", "2 CAUS Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGNC x", "AGNC", "2 AGNC Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 RELI x", "RELI", "2 RELI Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 PLAC x", "PLAC", "2 PLAC Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE x|0 @S1@ SOUR|1 TITL t", "PAGE", "2 PAGE Line one|3 CONT line two")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 RELA x|0 @I2@ INDI", "RELA", "2 RELA Line one|3 CONT line two")]
    public void Line_break_set_in_code_is_written_as_cont(string recordLines, string structure, string expected)
    {
        var database = Read(Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));
        SetText(database.Individuals.Single(individual => individual.XRefID == "I1"), structure, TwoLines);

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected.Split('|'), lines.SkipWhile(line => line != expected.Split('|')[0]).Take(2));
    }

    /// <summary>
    /// The CONT lines the writer gives these structures are read back as part of their text, so saving the file
    /// again keeps them where they were.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The structure as the 5.5.1 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 OCCU farmer|2 CONT and miller", "1 OCCU farmer|2 CONT and miller")]
    [InlineData("0 @I1@ INDI|1 DSCR tall|2 CONT and dark", "1 DSCR tall|2 CONT and dark")]
    [InlineData("0 @I1@ INDI|1 EVEN x|2 TYPE t1|3 CONT t2", "2 TYPE t1|3 CONT t2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 CAUS c1|3 CONT c2", "2 CAUS c1|3 CONT c2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGNC a1|3 CONT a2", "2 AGNC a1|3 CONT a2")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 RELI r1|3 CONT r2", "2 RELI r1|3 CONT r2")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 RELA r1|3 CONT r2|0 @I2@ INDI", "2 RELA r1|3 CONT r2")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE p1|3 CONT p2|0 @S1@ SOUR|1 TITL t", "2 PAGE p1|3 CONT p2")]
    public void Continued_text_is_written_back_under_its_structure(string recordLines, string expected)
    {
        var database = Read(Gedcom7SpecTests.Gedcom7Files.Lines(recordLines));

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }

    /// <summary>
    /// A source's ABBR longer than the 60 characters 5.5.1 allows is split over a CONC line, and reading the file
    /// again must give back every character, the space at the split included.
    /// </summary>
    [Fact]
    public void Long_source_abbreviation_keeps_every_character_when_saved_and_read_again()
    {
        var abbreviation = "Parish register of the church of Saint Mary in the town of Exampleton, county of Somewhere";
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(Read(["0 @S1@ SOUR", $"1 ABBR {abbreviation}"]), output);

        var reread = GedcomRecordReader.CreateReader(output).Database;

        Assert.Equal(abbreviation, reread.Sources.Single().FiledBy);
    }

    /// <summary>
    /// An association's RELA longer than the 25 characters 5.5.1 allows is split over another line, and reading the
    /// file again must give back every character, with no line break where it was split.
    /// </summary>
    [Fact]
    public void Long_relation_keeps_every_character_when_saved_and_read_again()
    {
        var relation = "Godparent of the bride at the christening";
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(Read(["0 @I1@ INDI", "1 ASSO @I2@", $"2 RELA {relation}", "0 @I2@ INDI"]), output);

        var reread = GedcomRecordReader.CreateReader(output, replaceXRefs: false).Database;

        Assert.Equal(relation, reread.Individuals.Single(individual => individual.XRefID == "I1").Associations.Single().Description);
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

    private GedcomDatabase Read(string[] recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines)), replaceXRefs: false).Database;
    }
}
