// <copyright file="Gedcom7SampleTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Writes each sample file in Data as 7.0 and checks it against FamilySearch's own tables, so a change to the writer that
/// makes a real file invalid is found without anyone looking at the output.
/// </summary>
/// <param name="output">Lists every line that 7.0 prohibits.</param>
public sealed class Gedcom7SampleTest(ITestOutputHelper output)
{
    /// <summary>
    /// Gets each sample file, by its path in Data.
    /// </summary>
    public static TheoryData<string> SampleFiles => RecordReaderTests.GedcomSampleLossTest.SampleFiles;

    /// <summary>
    /// A sample file has only what 7.0 allows, and all that it requires, once it is written as 7.0.
    /// </summary>
    /// <param name="sampleFile">The file's path in Data.</param>
    [Theory]
    [MemberData(nameof(SampleFiles))]
    public void Sample_file_is_written_as_valid_7_0(string sampleFile)
    {
        var database = GedcomRecordReader.CreateReader(Path.Combine(AppContext.BaseDirectory, "Data", sampleFile), replaceXRefs: false).Database;
        using var written = new MemoryStream();
        Gedcom7RecordWriter.OutputGedcom(database, written);

        var violations = new Gedcom7OfficialTables().Violations(Encoding.UTF8.GetString(written.ToArray()));

        violations.ForEach(output.WriteLine);
        Assert.Empty(violations);
    }
}
