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

        var lost = LostLines(GedcomSampleLine.ReadFile(path), GedcomSampleLine.ReadFile(written), reader.Warnings);

        lost.ForEach(line => output.WriteLine($"{line.Number}: {line.Path} {line.Value}"));
        Assert.Empty(lost);
    }

    private static List<GedcomSampleLine> LostLines(List<GedcomSampleLine> read, List<GedcomSampleLine> written, IEnumerable<GedcomReaderWarning> warnings)
    {
        var unmatched = written.CountBy(line => (line.Tag, line.Value)).ToDictionary();
        var reported = warnings.Where(warning => warning.Code != GedcomReaderWarningCode.UnknownTagKept).Select(warning => warning.LineNumber).ToHashSet();
        var lost = new List<GedcomSampleLine>();
        string reportedPath = null;

        foreach (var line in read)
        {
            // A warning that a line was dropped covers the lines under it.
            if (reportedPath != null && !line.Path.StartsWith(reportedPath, StringComparison.Ordinal))
            {
                reportedPath = null;
            }

            if (reportedPath != null || line.Value.Length == 0 || IsLeftOutOnPurpose(line))
            {
                continue;
            }

            if (reported.Contains(line.Number))
            {
                reportedPath = $"{line.Path}.";
                continue;
            }

            // A source written in place becomes a source record, with its text as the title.
            var isSourceInPlace = line.Tag == "SOUR" && !line.Value.StartsWith('@');
            var key = (isSourceInPlace ? "TITL" : line.Tag, line.Value);

            if (unmatched.GetValueOrDefault(key) > 0)
            {
                unmatched[key]--;
            }
            else
            {
                lost.Add(line);
            }
        }

        return lost;
    }

    private static bool IsLeftOutOnPurpose(GedcomSampleLine line)
    {
        var parts = line.Path.Split('.');

        return parts switch
        {
            // A saved file names the program that saves it, when it is saved, and its own version and character set.
            ["HEAD", "SOUR" or "DATE" or "GEDC" or "CHAR", ..] => true,

            // A TYPE that repeats the tag it is under, such as BAPM's TYPE BAPM, says nothing more.
            [.., var parent, "TYPE"] when line.Value == parent => true,

            // Family Tree Maker's word for a child of both parents by birth, which is what CHIL says without it.
            ["FAM", "CHIL", "_FREL" or "_MREL"] => line.Value == "Natural",
            _ => false,
        };
    }
}
