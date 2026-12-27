// <copyright file="GedcomSampleLossTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Reads each 5.5.1 sample file in Data, writes it back with <see cref="GedcomRecordWriter"/>, and expects every value in it
/// to be in the new file or to have a warning. A value that vanishes without one is data a user loses by opening and saving
/// a file, and can't know about.
/// </summary>
/// <param name="output">Where the values that were lost are listed.</param>
public sealed class GedcomSampleLossTest(ITestOutputHelper output) : IDisposable
{
    private static readonly string SampleFolder = Path.Combine(AppContext.BaseDirectory, "Data");

    private readonly TempGedcomFiles files = new();

    /// <summary>
    /// Gets each sample file that isn't one of the official 7.0 files, by its path in Data.
    /// </summary>
    public static TheoryData<string> SampleFiles =>
        [.. Directory.EnumerateFiles(SampleFolder, "*.ged", new EnumerationOptions { RecurseSubdirectories = true, MatchCasing = MatchCasing.CaseInsensitive })
            .Select(path => Path.GetRelativePath(SampleFolder, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("Gedcom70/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)];

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Every value is written back or reported.
    /// </summary>
    /// <param name="sampleFile">The file's path in Data.</param>
    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void No_value_in_a_sample_file_is_lost_without_a_warning(string sampleFile)
    {
        var path = Path.Combine(SampleFolder, sampleFile);
        var written = files.NewPath();
        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);
        GedcomRecordWriter.OutputGedcom(reader.Database, written);

        var (linesRead, linesWritten) = GedcomSampleLine.ReadBoth(path, written);
        var lost = GedcomLossFinder.LostLines(linesRead, linesWritten, reader.Warnings);

        lost.ForEach(output.WriteLine);
        Assert.Empty(lost);
    }
}
