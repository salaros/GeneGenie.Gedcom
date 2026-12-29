// <copyright file="GedcomFtmFactTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Reads the tags Family Tree Maker writes for a person's height, weight, medical facts and military service. They become
/// a FACT or an EVEN, whose own text is the value, such as 180, and whose TYPE says what kind of fact it is, such as
/// Height: 5.5.1's example is <c>1 FACT Woodworking</c> with <c>2 TYPE Skills</c> (ged551.pdf, ATTRIBUTE_DESCRIPTOR and
/// EVENT_OR_FACT_CLASSIFICATION).
/// </summary>
public sealed class GedcomFtmFactTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The value is the fact's text, where code looks for it.
    /// </summary>
    [Fact]
    public void Value_is_the_facts_text()
    {
        var database = Read("1 _HEIG 180");

        Assert.Equal("180", database.Individuals.Single().Attributes.Single().EventName);
    }

    /// <summary>
    /// The kind of fact is its classification.
    /// </summary>
    [Fact]
    public void Kind_of_fact_is_its_classification()
    {
        var database = Read("1 _HEIG 180");

        Assert.Equal("Height", database.Individuals.Single().Attributes.Single().Classification);
    }

    /// <summary>
    /// The person's Height finds the fact, whether it was read from Family Tree Maker's tag, from the FACT it is saved as,
    /// or from the FACT that earlier versions of the library saved, which had the text and the TYPE the other way round.
    /// </summary>
    /// <param name="recordLines">The lines under the person, separated by a bar.</param>
    [Theory]
    [InlineData("1 _HEIG 180")]
    [InlineData("1 FACT 180|2 TYPE Height")]
    [InlineData("1 FACT Height|2 TYPE 180")]
    [InlineData("1 FACT Woodworking|2 TYPE Skills|1 _HEIG 180")]
    public void Height_finds_the_fact(string recordLines)
    {
        var individual = Read(recordLines).Individuals.Single();

        var height = individual.Height;

        Assert.Same(individual.Attributes[^1], height);
    }

    /// <summary>
    /// The person's Weight finds the fact.
    /// </summary>
    [Fact]
    public void Weight_finds_the_fact()
    {
        var individual = Read("1 _WEIG 80").Individuals.Single();

        var weight = individual.Weight;

        Assert.Same(individual.Attributes.Single(), weight);
    }

    /// <summary>
    /// The person's Medical finds the fact.
    /// </summary>
    [Fact]
    public void Medical_finds_the_fact()
    {
        var individual = Read("1 _MDCL Flu").Individuals.Single();

        var medical = individual.Medical;

        Assert.Same(individual.Attributes.Single(), medical);
    }

    /// <summary>
    /// Both versions have FACT and EVEN with the same meaning, so each tag is written the same in 5.5.1 and 7.0.
    /// </summary>
    /// <param name="recordLines">The lines under the person, separated by a bar.</param>
    /// <param name="expected">The structure in the file written, lines separated by a bar.</param>
    [Theory]
    [MemberData(nameof(Facts))]
    public void Fact_is_written_to_gedcom551(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');
        var database = Read(recordLines);

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expectedLines, Gedcom7Writer.Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// 7.0 requires a TYPE under a FACT and an EVEN, which the kind of fact is.
    /// </summary>
    /// <param name="recordLines">The lines under the person, separated by a bar.</param>
    /// <param name="expected">The structure in the file written, lines separated by a bar.</param>
    [Theory]
    [MemberData(nameof(Facts))]
    public void Fact_is_written_to_gedcom7(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');
        var database = Read(recordLines);

        var written = Gedcom7Writer.Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(expectedLines, Gedcom7Writer.Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// The lines under a person, and what they become.
    /// </summary>
    /// <returns>The lines read and the structure expected.</returns>
    public static TheoryData<string, string> Facts()
    {
        return new TheoryData<string, string>
        {
            { "1 _HEIG 180", "1 FACT 180|2 TYPE Height" },
            { "1 _WEIG 80|2 DATE 1900", "1 FACT 80|2 TYPE Weight|2 DATE 1900" },
            { "1 _MDCL Flu|2 CONT and a cough", "1 FACT Flu|2 CONT and a cough|2 TYPE Medical" },
            { "1 _MILT Navy|2 DATE 1940", "1 EVEN Navy|2 TYPE Military Service|2 DATE 1940" },
            { "1 _MILT|2 DATE 1940", "1 EVEN|2 TYPE Military Service|2 DATE 1940" },
        };
    }

    private GedcomDatabase Read(string recordLines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", ["0 @I1@ INDI", .. recordLines.Split('|')]));

        return GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
    }
}
