// <copyright file="GedcomSourceCitationTextTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests for writing the text from the source that a source citation quotes, which GEDCOM 5.5.1 gives as TEXT lines
/// under the citation's DATA.
/// </summary>
public sealed class GedcomSourceCitationTextTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 5.5.1 allows a citation's DATA any number of TEXT lines (TEXT_FROM_SOURCE {0:M} in SOURCE_CITATION),
    /// so each one read is written back as its own TEXT, not joined to the one before it.
    /// </summary>
    [Fact]
    public void Every_text_under_the_citation_data_is_written_back()
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SOUR @S1@", "2 DATA", "3 TEXT Text 1", "3 TEXT Text 2", "0 @S1@ SOUR", "1 TITL Book")));
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(reader.Database, output);

        Assert.Contains("3 TEXT Text 2", File.ReadAllLines(output));
    }

    /// <summary>
    /// 5.5.1 also allows any number of TEXT lines directly under a source described in place, which has no DATA.
    /// </summary>
    [Fact]
    public void Every_text_under_a_source_described_in_place_is_written_back()
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SOUR A letter", "2 TEXT Text 1", "2 TEXT Text 2", "3 CONT continued")));

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, reader.Database);

        Assert.Equal(["3 TEXT Text 1", "3 TEXT Text 2", "4 CONT continued"], written.SkipWhile(line => !line.StartsWith("3 TEXT")).Take(3));
    }
}
