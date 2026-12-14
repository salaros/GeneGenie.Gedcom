// <copyright file="GedcomChildLinkageStatusTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests for the status of a child's link to a family, which GEDCOM 5.5.1 gives as a STAT line
/// (CHILD_LINKAGE_STATUS) under the individual's FAMC.
/// </summary>
public sealed class GedcomChildLinkageStatusTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The status of a child's link is written back under FAMC, so saving a file doesn't lose whether the
    /// link was challenged, disproven or proven.
    /// </summary>
    /// <param name="status">A CHILD_LINKAGE_STATUS value from the GEDCOM 5.5.1 specification.</param>
    [Theory]
    [InlineData("challenged")]
    [InlineData("disproven")]
    [InlineData("proven")]
    public void Child_linkage_status_is_written_under_the_family_link(string status)
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 FAMC @F1@", $"2 STAT {status}", "0 @F1@ FAM", "1 CHIL @I1@")));
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(reader.Database, output);

        Assert.Contains($"2 STAT {status}", File.ReadAllLines(output));
    }
}
