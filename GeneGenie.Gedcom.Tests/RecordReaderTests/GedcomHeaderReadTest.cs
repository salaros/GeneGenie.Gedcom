// <copyright file="GedcomHeaderReadTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Reads a GEDCOM 5.5.1 file's header (HEADER in 5.5.1) and writes it back with <see cref="GedcomRecordWriter"/>.
/// </summary>
public sealed class GedcomHeaderReadTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A citation under the header's NOTE belongs to the note. Written at the header's own level, it would be read
    /// back as a second HEAD.SOUR, the product that wrote the file.
    /// </summary>
    [Fact]
    public void Header_note_citation_is_written_under_the_note()
    {
        var database = ReadHeader("1 NOTE About this file", "2 SOUR @S1@", "3 PAGE 1");

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 NOTE About this file", "2 SOUR @S1@", "3 PAGE 1"], Gedcom7Output.Structure(lines, "1 NOTE About this file"));
    }

    /// <summary>
    /// 5.5.1's header NOTE is text, but some files point it to a note record. The record stays, so a record that
    /// points to it too isn't left pointing to nothing.
    /// </summary>
    [Fact]
    public void Note_record_the_header_points_to_is_written_back()
    {
        string[] file =
        [
            "0 HEAD", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 NOTE @N1@",
            "0 @I1@ INDI", "1 NOTE @N1@", "0 @N1@ NOTE Shared text", "0 TRLR",
        ];
        var database = GedcomRecordReader.CreateReader(files.Write(file), replaceXRefs: false).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("0 @N1@ NOTE Shared text", lines);
    }

    /// <summary>
    /// The TIME under HEAD.DATE (TIME_VALUE under TRANSMISSION_DATE in 5.5.1) is the time of day the file was made.
    /// </summary>
    [Fact]
    public void Header_date_time_is_read()
    {
        var database = ReadHeader("1 DATE 10 JUN 2022", "2 TIME 15:43:20");

        var time = database.Header.TransmissionDate.Time;

        Assert.Equal("15:43:20", time);
    }

    /// <summary>
    /// The 5.5.1 writer writes the header's date as read, so it writes the time read with it too.
    /// </summary>
    [Fact]
    public void Header_date_time_is_written_back()
    {
        var database = ReadHeader("1 DATE 10 JUN 2022", "2 TIME 15:43:20");

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 DATE 10 JUN 2022", "2 TIME 15:43:20"], Gedcom7Output.Structure(lines, "1 DATE 10 JUN 2022"));
    }

    private GedcomDatabase ReadHeader(params string[] headerLines)
    {
        string[] file =
        [
            "0 HEAD", "1 SOUR MyApp", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", .. headerLines,
            "0 @S1@ SOUR", "1 TITL Title", "0 TRLR",
        ];

        return GedcomRecordReader.CreateReader(files.Write(file), replaceXRefs: false).Database;
    }
}
