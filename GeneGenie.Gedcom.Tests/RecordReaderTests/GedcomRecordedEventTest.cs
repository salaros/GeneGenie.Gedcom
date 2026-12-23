// <copyright file="GedcomRecordedEventTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the events a source record says it recorded, its DATA.EVEN, a list of event and attribute tags with commas
/// between them in both 5.5.1 (EVENTS_RECORDED) and 7.0 (DATA-EVEN, type-List#Enum).
/// </summary>
public sealed class GedcomRecordedEventTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// BIRT is the tag of GedcomEventType.Birth, whose name differs from the tag, and a source that recorded births
    /// must say so, as allged.ged's EVEN BIRT, CHR does.
    /// </summary>
    [Fact]
    public void Recorded_event_whose_type_is_named_otherwise_than_its_tag_is_read()
    {
        var source = ReadSource("0 @S1@ SOUR", "1 DATA", "2 EVEN BIRT, CHR");

        var types = source.EventsRecorded.Single().Types;

        Assert.Equal([GedcomEventType.Birth, GedcomEventType.CHR], types);
    }

    /// <summary>
    /// A source's recorded events read and saved as 5.5.1 must say what the file said, as allged.ged's does.
    /// </summary>
    [Fact]
    public void Recorded_events_are_written_to_gedcom551_as_read()
    {
        var source = ReadSource("0 @S1@ SOUR", "1 DATA", "2 EVEN BIRT, CHR");

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, source.Database);

        Assert.Contains("2 EVEN BIRT, CHR", lines);
    }

    /// <summary>
    /// Once calling code changes the types, the list as read no longer says what the source recorded, so the line is
    /// written from the types.
    /// </summary>
    [Fact]
    public void Recorded_events_changed_in_code_are_written_from_their_types()
    {
        var source = ReadSource("0 @S1@ SOUR", "1 DATA", "2 EVEN BIRT, CHR");
        source.EventsRecorded.Single().Types.Add(GedcomEventType.DEAT);

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, source.Database);

        Assert.Contains("2 EVEN BIRT,CHR,DEAT", lines);
    }

    /// <summary>
    /// A program's own line under the recorded events, with the lines under it, is kept with them and written back.
    /// </summary>
    [Fact]
    public void Extension_line_under_recorded_events_is_written_to_gedcom551()
    {
        var source = ReadSource("0 @S1@ SOUR", "1 DATA", "2 EVEN DEAT", "3 _CREATOR Jane", "4 _ROLE Clerk");

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, source.Database);

        Assert.Equal(["2 EVEN DEAT", "3 _CREATOR Jane", "4 _ROLE Clerk"], Gedcom7Output.Structure(lines, "2 EVEN DEAT"));
    }

    /// <summary>
    /// A value in the list that is neither an event tag nor an extension tag, such as a lower case birt, can't be
    /// read as an event type, so the reader says it dropped it.
    /// </summary>
    [Fact]
    public void Recorded_event_that_is_not_an_event_tag_is_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @S1@ SOUR", "1 DATA", "2 EVEN birt"));

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue);
    }

    private GedcomSourceRecord ReadSource(params string[] lines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", lines));
        return GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database.Sources.Single();
    }
}
