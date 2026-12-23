// <copyright file="Gedcom7ChangedLineTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Changes the lines of 5.5.1 files one at a time, as <see cref="RecordReaderTests.GedcomChangedLineLossTest"/> does, and
/// checks that each is written as a 7.0 file with only the structures 7.0 has, where and as often as it has them.
/// </summary>
/// <param name="output">Lists every line that 7.0 prohibits.</param>
public sealed class Gedcom7ChangedLineTest(ITestOutputHelper output) : IDisposable
{
    private readonly TempGedcomFiles files = new();
    private readonly Gedcom7OfficialTables tables = new();

    /// <summary>
    /// Gets each way to change a line.
    /// </summary>
    public static TheoryData<RecordReaderTests.GedcomLineChange> Changes => [.. Enum.GetValues<RecordReaderTests.GedcomLineChange>()];

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// One line of each kind is changed at a time.
    /// </summary>
    /// <param name="change">What is done to the line.</param>
    [Theory]
    [MemberData(nameof(Changes))]
    public void Changed_line_gives_no_line_that_7_0_prohibits(RecordReaderTests.GedcomLineChange change)
    {
        var cases = RecordReaderTests.GedcomLineChanger.ChangedFiles(RecordReaderTests.GedcomChangedLineLossTest.OtherLines, change);

        using var paths = new ThreadLocal<string>(NewPath);

        var violations = cases.AsParallel().AsOrdered().SelectMany(file => Violations(file.Path, file.Lines, paths.Value)).ToList();

        violations.ForEach(output.WriteLine);
        Assert.Empty(violations);
    }

    private string NewPath()
    {
        lock (files)
        {
            return files.NewPath();
        }
    }

    private IEnumerable<string> Violations(string path, string[] lines, string file)
    {
        File.WriteAllLines(file, lines);
        var database = GedcomRecordReader.CreateReader(file, replaceXRefs: false).Database;
        using var written = new MemoryStream();
        Gedcom7RecordWriter.OutputGedcom(database, written);

        var linesWritten = Encoding.UTF8.GetString(written.ToArray()).Split('\n', StringSplitOptions.RemoveEmptyEntries);
        return tables.Violations(linesWritten).Select(violation => $"{path}: {violation}");
    }
}
