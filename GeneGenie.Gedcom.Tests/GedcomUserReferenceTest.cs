// <copyright file="GedcomUserReferenceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests for writing a record's user reference number (REFN) and its type, which GEDCOM 5.5.1 gives as a
/// TYPE line under REFN.
/// </summary>
public sealed class GedcomUserReferenceTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The type of a user reference number is written back as a TYPE line under REFN, as GEDCOM 5.5.1 defines it.
    /// </summary>
    [Fact]
    public void Reference_type_is_written_as_a_type_line_under_the_reference_number()
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 REFN 123", "2 TYPE user")));
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(reader.Database, output);

        Assert.Contains("2 TYPE user", File.ReadAllLines(output));
    }

    /// <summary>
    /// GEDCOM 5.5.1 allows a record any number of user reference numbers (REFN {0:M} in INDIVIDUAL_RECORD and the
    /// other records), so every one read is written back, not only the last.
    /// </summary>
    [Fact]
    public void Every_reference_number_is_written_back()
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 REFN 1", "2 TYPE user", "1 REFN 10", "2 TYPE user")));
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(reader.Database, output);

        Assert.Contains("1 REFN 1", File.ReadAllLines(output));
    }
}
