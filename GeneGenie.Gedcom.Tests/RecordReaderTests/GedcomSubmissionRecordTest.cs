// <copyright file="GedcomSubmissionRecordTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests that a 5.5.1 submission record (SUBMISSION_RECORD in 5.5.1) is written back as it was read. 7.0 has none.
/// </summary>
public sealed class GedcomSubmissionRecordTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Every line of the record is written back.
    /// </summary>
    /// <param name="recordLines">The lines under SUBN, separated by a bar.</param>
    [Theory]
    [InlineData("1 SUBM @U1@|1 FAMF Family file|1 TEMP SLAKE|1 ANCE 3|1 DESC 2|1 ORDI yes")]
    [InlineData("1 ANCE 0|1 DESC 0|1 ORDI no")]
    [InlineData("1 FAMF a@@b")]
    public void Submission_record_is_written_back(string recordLines)
    {
        string[] expected = ["0 @N1@ SUBN", .. recordLines.Split('|')];
        var database = Read(expected).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(lines, "0 @N1@ SUBN"));
    }

    /// <summary>
    /// A number of generations that isn't a number, or an ordinance flag that isn't yes or no, isn't kept, so it is reported.
    /// </summary>
    /// <param name="line">The line under SUBN.</param>
    [Theory]
    [InlineData("1 ANCE many")]
    [InlineData("1 DESC many")]
    [InlineData("1 ORDI maybe")]
    public void Value_the_record_cannot_hold_is_reported(string line)
    {
        var reader = Read("0 @N1@ SUBN", line);

        var codes = reader.Warnings.Select(warning => warning.Code);

        Assert.Equal([GedcomReaderWarningCode.InvalidValue], codes);
    }

    /// <summary>
    /// A submitter written in the record, where 5.5.1 has a pointer, becomes a record of its own, which the pointer that
    /// is written finds.
    /// </summary>
    [Fact]
    public void Submitter_written_in_the_record_becomes_a_submitter_record()
    {
        var database = Read("0 @N1@ SUBN", "1 SUBM", "2 NAME Ann").Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        var pointer = lines.Single(line => line.StartsWith("1 SUBM ", StringComparison.Ordinal))["1 SUBM ".Length..];
        Assert.Equal([$"0 {pointer} SUBM", "1 NAME Ann"], Gedcom7Output.Structure(lines, $"0 {pointer} SUBM"));
    }

    private GedcomRecordReader Read(params string[] recordLines)
    {
        string[] file =
        [
            "0 HEAD", "1 SOUR MyApp", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "0 @U1@ SUBM", "1 NAME Bob",
            .. recordLines, "0 TRLR",
        ];

        return GedcomRecordReader.CreateReader(files.Write(file), replaceXRefs: false);
    }
}
