// <copyright file="Gedcom7RecordedEventTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes back a 7.0 source record's DATA.EVEN, the list of event and
/// attribute types the source recorded (DATA-EVEN, type-List#Enum), with what 7.0 allows in and under it.
/// </summary>
public sealed class Gedcom7RecordedEventTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An extension tag is a valid value of any enumeration set (gedcom-2-data-types.md, Enumeration), so a list with
    /// one, as the official extensions.ged's DEAT, _CHILD, is written back whole.
    /// </summary>
    /// <param name="recordedEvents">The DATA.EVEN line, as the official files have it.</param>
    [Theory]
    [InlineData("2 EVEN DEAT, _CHILD")]
    [InlineData("2 EVEN BIRT, DEAT")]
    public void Gedcom7_recorded_events_are_written_back(string recordedEvents)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @S1@ SOUR", "1 DATA", recordedEvents);

        Assert.Equal(["1 DATA", recordedEvents], Gedcom7Output.Structure(lines, "1 DATA"));
    }

    /// <summary>
    /// A documented extension structure under DATA.EVEN, as the official extensions.ged's _CREATOR pointer to a
    /// submitter, is written back under it.
    /// </summary>
    [Fact]
    public void Gedcom7_extension_structure_under_recorded_events_is_written_back()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @U2@ SUBM", "1 NAME Non-aliased record", "0 @S1@ SOUR", "1 DATA", "2 EVEN DEAT", "3 _CREATOR @U2@");

        Assert.Equal(["1 DATA", "2 EVEN DEAT", "3 _CREATOR @U2@"], Gedcom7Output.Structure(lines, "1 DATA"));
    }

    /// <summary>
    /// MacFamilyTree's MRCI, a civil marriage, is a MARR in 7.0, also in the events a source recorded or is cited for. The
    /// list keeps its other events and the lines under it.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN MARR, MRCI, BIRT|3 DATE FROM 1900 TO 1901|3 PLAC Rome", "2 EVEN MARR, BIRT|3 DATE FROM 1900 TO 1901|3 PLAC Rome")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN MRCI|3 ROLE HUSB|0 @S1@ SOUR", "2 EVEN MARR|3 ROLE HUSB")]
    public void Civil_marriage_among_the_events_becomes_a_marriage(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }
}
