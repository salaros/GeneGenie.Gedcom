// <copyright file="Gedcom7HeaderTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the header and trailer that <see cref="Gedcom7RecordWriter"/> writes, against the HEADER structure of
/// FamilySearch GEDCOM 7.0.18.
/// </summary>
public sealed class Gedcom7HeaderTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Every 7.0 file starts with HEAD and the GEDC.VERS that tells a reader which version to apply.
    /// </summary>
    [Fact]
    public void File_starts_with_the_version()
    {
        var output = files.NewPath();

        Gedcom7RecordWriter.OutputGedcom(new GedcomDatabase(), output);

        Assert.Equal(["0 HEAD", "1 GEDC", "2 VERS 7.0"], File.ReadLines(output).Take(3));
    }
}
