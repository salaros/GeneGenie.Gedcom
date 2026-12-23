// <copyright file="Gedcom7EventPayloadTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads the payload of an event or attribute and writes it again. In FamilySearch GEDCOM 7.0.18 every event's
/// payload is Y or nothing (payloads.tsv: Y|&lt;NULL&gt;), where Y says the event happened though its date and place
/// aren't known, and a family's RESI holds text (payloads.tsv: FAM-RESI is a string). GEDCOM 5.5.1 gives Y to BIRT,
/// CHR, DEAT and MARR.
/// </summary>
public sealed class Gedcom7EventPayloadTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A family event's payload is read as the event's name, the way an EVEN's text is, so Y isn't lost.
    /// </summary>
    /// <param name="tag">The family event's tag.</param>
    /// <param name="payload">Its payload.</param>
    [Theory]
    [InlineData("ANUL", "Y")]
    [InlineData("CENS", "Y")]
    [InlineData("DIV", "Y")]
    [InlineData("DIVF", "Y")]
    [InlineData("ENGA", "Y")]
    [InlineData("MARB", "Y")]
    [InlineData("MARC", "Y")]
    [InlineData("MARL", "Y")]
    [InlineData("MARR", "Y")]
    [InlineData("MARS", "Y")]
    [InlineData("RESI", "Residence")]
    public void Family_event_payload_is_read(string tag, string payload)
    {
        var database = Read($"0 @F1@ FAM|1 {tag} {payload}");

        var familyEvent = database.Families.Single().Events.Single();

        Assert.Equal(payload, familyEvent.EventName);
    }

    /// <summary>
    /// An individual event's Y is read as the event's name, the way an EVEN's text is.
    /// </summary>
    /// <param name="tag">The individual event's tag.</param>
    [Theory]
    [InlineData("ADOP")]
    [InlineData("BAPM")]
    [InlineData("BARM")]
    [InlineData("BASM")]
    [InlineData("BIRT")]
    [InlineData("BLES")]
    [InlineData("BURI")]
    [InlineData("CENS")]
    [InlineData("CHR")]
    [InlineData("CHRA")]
    [InlineData("CONF")]
    [InlineData("CREM")]
    [InlineData("DEAT")]
    [InlineData("EMIG")]
    [InlineData("FCOM")]
    [InlineData("GRAD")]
    [InlineData("IMMI")]
    [InlineData("NATU")]
    [InlineData("ORDN")]
    [InlineData("PROB")]
    [InlineData("RETI")]
    [InlineData("WILL")]
    public void Individual_event_y_is_read(string tag)
    {
        var database = Read($"0 @I1@ INDI|1 {tag} Y");

        var individualEvent = database.Individuals.Single().Events.Single();

        Assert.Equal("Y", individualEvent.EventName);
    }

    /// <summary>
    /// An event's payload comes back when the file is written as 7.0, so an event known only to have happened
    /// still says so.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="expected">The event's line as it must be written.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 MARR Y", "1 MARR Y")]
    [InlineData("0 @F1@ FAM|1 RESI Residence|2 TYPE Type of residence", "1 RESI Residence")]
    [InlineData("0 @I1@ INDI|1 BAPM Y", "1 BAPM Y")]
    public void Event_payload_is_written_back_to_gedcom7(string lines, string expected)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// A 5.5.1 file's Y on an event comes back when the file is written as 5.5.1, since 5.5.1 needs it to say that
    /// an event with no date or place happened.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="expected">The event's line as it must be written.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 MARR Y", "1 MARR Y")]
    [InlineData("0 @I1@ INDI|1 DEAT Y", "1 DEAT Y")]
    public void Event_y_in_a_gedcom551_file_is_written_back_to_gedcom551(string lines, string expected)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(expected, written);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
