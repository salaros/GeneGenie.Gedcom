// <copyright file="GedcomAssociationWriteTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests for writing an individual's association (ASSO) back out as GEDCOM 5.5.1.
/// </summary>
public sealed class GedcomAssociationWriteTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An association read without a relation (RELA) is still written back as an ASSO line pointing at the associated individual.
    /// </summary>
    [Fact]
    public void Association_without_a_relation_is_written_with_its_pointer()
    {
        var database = Read("0 @I1@ INDI", "1 ASSO @I2@", "0 @I2@ INDI");
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("1 ASSO @I2@", File.ReadAllLines(output));
    }

    /// <summary>
    /// An association read without a relation (RELA) is not given an empty RELA line when written back.
    /// </summary>
    [Fact]
    public void Association_without_a_relation_is_written_without_a_relation_line()
    {
        var database = Read("0 @I1@ INDI", "1 ASSO @I2@", "0 @I2@ INDI");
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.DoesNotContain(File.ReadAllLines(output), line => line.StartsWith("2 RELA", StringComparison.Ordinal));
    }

    private GedcomDatabase Read(params string[] lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", lines)), replaceXRefs: false).Database;
    }
}
