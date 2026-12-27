// <copyright file="GedcomNameVariationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests for the phonetic (FONE) and romanised (ROMN) variations of a name, which GEDCOM 5.5.1 gives under
/// NAME in the PERSONAL_NAME_STRUCTURE.
/// </summary>
public sealed class GedcomNameVariationTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A variation is written on a line of its own, one level below NAME, so saving a file keeps it and doesn't
    /// corrupt the line written before it.
    /// </summary>
    /// <param name="variation">A FONE or ROMN line under NAME, as GEDCOM 5.5.1 writes it.</param>
    [Theory]
    [InlineData("2 FONE /たちばな/ の はやなり")]
    [InlineData("2 ROMN /Tachibana/ no Hayanari")]
    public void Name_variation_is_written_on_its_own_line(string variation)
    {
        var reader = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME /橘/ 逸勢", variation)));
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(reader.Database, output);

        Assert.Contains(variation, File.ReadAllLines(output));
    }
}
