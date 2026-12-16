// <copyright file="Gedcom7FamilyFactTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads a FamilySearch GEDCOM 7.0.18 FACT on a family, an attribute of the couple with its required TYPE
/// (grammar.gedstruct, g7:FAM-FACT), and writes it again. 5.5.1 has no FACT on a family.
/// </summary>
public sealed class Gedcom7FamilyFactTest : IDisposable
{
    private const string LivedTogether = "0 @F1@ FAM|1 FACT Lived together|2 TYPE Relationship";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A family FACT is read as a family event, the way an individual's FACT is read: a generic fact named by the
    /// FACT text, with its TYPE as the classification.
    /// </summary>
    [Fact]
    public void Family_fact_is_read_as_a_family_event()
    {
        var database = Read(LivedTogether);

        var fact = database.Families.Single().Events.Single();

        Assert.Equal((GedcomEventType.GenericFact, "Lived together", "Relationship"), (fact.EventType, fact.EventName, fact.Classification));
    }

    /// <summary>
    /// A family FACT comes back, with the lines under it, when the file is written as 7.0.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="expected">The FACT as it must be written, with a bar between lines.</param>
    [Theory]
    [InlineData(LivedTogether, "1 FACT Lived together|2 TYPE Relationship")]
    [InlineData("0 @F1@ FAM|1 FACT Lived together|2 TYPE Relationship|2 DATE FROM 1900 TO 1910|2 PLAC Paris", "1 FACT Lived together|2 TYPE Relationship|2 DATE FROM 1900 TO 1910|2 PLAC Paris")]
    public void Family_fact_is_written_back_to_gedcom7(string lines, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(Gedcom7Files.Lines(expected), Gedcom7Output.Structure(written, "1 FACT Lived together"));
    }

    /// <summary>
    /// 5.5.1 has no FACT on a family, so writing the file as 5.5.1 leaves it out.
    /// </summary>
    [Fact]
    public void Family_fact_is_left_out_of_gedcom551()
    {
        var database = Read(LivedTogether);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Empty(Gedcom7Output.Structure(written, "1 FACT Lived together"));
    }

    /// <summary>
    /// A family FACT is read only from a file whose header says 7.0. A 5.5.1 file that uses it is read as before:
    /// the FACT is reported as a tag the reader doesn't know there.
    /// </summary>
    [Fact]
    public void Family_fact_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 FACT Lived together", "2 TYPE Relationship"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.UnknownTag);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
