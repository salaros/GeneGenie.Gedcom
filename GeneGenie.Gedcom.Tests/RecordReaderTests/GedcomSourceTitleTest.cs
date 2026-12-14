// <copyright file="GedcomSourceTitleTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests for source records that have no title. In GEDCOM 5.5.1 every substructure of SOUR_RECORD,
/// SOURCE_DESCRIPTIVE_TITLE (TITL) included, is optional, so a source without one is valid.
/// </summary>
public sealed class GedcomSourceTitleTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A source record without a title is saved without one, so a file that is read and saved again
    /// doesn't gain a made-up title that the user never entered.
    /// </summary>
    [Fact]
    public void Source_record_without_a_title_is_saved_without_a_title()
    {
        var input = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/", "1 SOUR @S1@", "0 @S1@ SOUR", "1 AUTH Parish clerk"));
        var database = GedcomRecordReader.CreateReader(input).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.DoesNotContain(File.ReadAllLines(output), line => line.StartsWith("1 TITL", StringComparison.Ordinal));
    }
}
