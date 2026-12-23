// <copyright file="Gedcom7ExtensionUnderValueTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads GEDCOM 7.0.18 extension structures under a structure the library holds as a property, such as a
/// <c>_X</c> under a source's TITL, and writes them again under it. 7.0: "Tagged extension structures may appear as
/// records or substructures of any other structure" (gedcom-1-hierarchical-container-format.md, Extensions). 5.5.1
/// allows them too: "It is legal to extend the context of the form, but only by using user-defined tags which must
/// begin with an underscore" (ged551.pdf, chapter 2).
/// </summary>
public sealed class Gedcom7ExtensionUnderValueTest : IDisposable
{
    private const string UnderSourceTitle = "0 @S1@ SOUR|1 TITL Census|2 _TX t";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 7.0 file read and written again keeps the extension structure under the structure it was read under.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="parentLine">The line the extension structure is under, as the 7.0 output writes it.</param>
    /// <param name="extensionLine">The extension structure's line.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _CX c|0 @I1@ INDI", "1 CHIL @I1@", "2 _CX c")]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|2 _HX h|0 @I1@ INDI", "1 HUSB @I1@", "2 _HX h")]
    [InlineData(UnderSourceTitle, "1 TITL Census", "2 _TX t")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 DATA|2 _DX d", "1 DATA", "2 _DX d")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 DATA|2 AGNC Office|3 _AX a", "2 AGNC Office", "3 _AX a")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 GIVN Ann|3 _GX g", "2 GIVN Ann", "3 _GX g")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 SURN Lee|3 _SX s", "2 SURN Lee", "3 _SX s")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE FRIEND|3 _RX r|0 @I2@ INDI", "2 ROLE FRIEND", "3 _RX r")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE BIRTH|3 _NX n", "2 TYPE BIRTH", "3 _NX n")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI BIRTH|3 _PX p|0 @F1@ FAM", "2 PEDI BIRTH", "3 _PX p")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT PROVEN|3 _SX s|0 @F1@ FAM", "2 STAT PROVEN", "3 _SX s")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 EVEN BIRT|4 _EX e|0 @S1@ SOUR|1 TITL Census", "3 EVEN BIRT", "4 _EX e")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 EVEN BIRT|4 ROLE CHIL|5 _RX r|0 @S1@ SOUR|1 TITL Census", "4 ROLE CHIL", "5 _RX r")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 _DX d", "2 DATE 1 JAN 1900", "3 _DX d")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC Leeds|3 MAP|4 LATI N53.8|4 LONG W1.5|4 _MX m", "3 MAP", "4 _MX m")]
    [InlineData("0 @I1@ INDI|1 RESI|2 ADDR Main St|3 _AX a", "2 ADDR Main St", "3 _AX a")]
    [InlineData("0 @I1@ INDI|1 RESI|2 ADDR Main St|3 CITY Leeds|4 _CX c", "3 CITY Leeds", "4 _CX c")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE 3y|3 _AX a", "2 AGE 3y", "3 _AX a")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE 30y|4 _AX a", "3 AGE 30y", "4 _AX a")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 PAGE 12|4 _PX p|0 @S1@ SOUR|1 TITL Census", "3 PAGE 12", "4 _PX p")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 1 JAN 2000|2 _CX c", "1 CHAN", "2 _CX c")]
    [InlineData("0 @I1@ INDI|1 CHAN|2 DATE 1 JAN 2000|3 _DX d", "2 DATE 1 JAN 2000", "3 _DX d")]
    [InlineData("0 @O1@ OBJE|1 FILE scan.jpg|2 FORM image/jpeg|2 _FX f", "1 FILE scan.jpg", "2 _FX f")]
    [InlineData("0 @O1@ OBJE|1 FILE scan.jpg|2 FORM image/jpeg|3 _FX f", "2 FORM image/jpeg", "3 _FX f")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _FREL Adopted|0 @I1@ INDI|1 FAMC @F1@", "1 CHIL @I1@", "2 _FREL Adopted")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _MREL Step|0 @I1@ INDI|1 FAMC @F1@", "1 CHIL @I1@", "2 _MREL Step")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _FREL Adopted|3 _SRC x|0 @I1@ INDI", "2 _FREL Adopted", "3 _SRC x")]
    [InlineData("0 @O1@ OBJE|1 FILE scan.jpg|2 FORM image/jpeg|2 _PRIM N", "1 FILE scan.jpg", "2 _PRIM N")]
    [InlineData("0 @O1@ OBJE|1 FILE scan.jpg|2 FORM image/jpeg|2 _PRIM Y|3 _WHY x", "2 _PRIM Y", "3 _WHY x")]
    public void Extension_structure_under_a_value_is_written_back_to_gedcom7(string recordLines, string parentLine, string extensionLine)
    {
        var database = Read(recordLines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(extensionLine, Gedcom7Output.Structure(written, parentLine));
    }

    /// <summary>
    /// A 7.0 file written as 5.5.1 keeps the extension structure under the structure it was read under, as 5.5.1
    /// allows user-defined tags there.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="parentLine">The line the extension structure is under, as the 5.5.1 output writes it.</param>
    /// <param name="extensionLine">The extension structure's line.</param>
    [Theory]
    [InlineData(UnderSourceTitle, "1 TITL Census", "2 _TX t")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 GIVN Ann|3 _GX g", "2 GIVN Ann", "3 _GX g")]
    [InlineData("0 @I1@ INDI|1 RESI|2 ADDR Main St|3 CITY Leeds|4 _CX c", "3 CITY Leeds", "4 _CX c")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1 JAN 1900|3 _DX d", "2 DATE 1 JAN 1900", "3 _DX d")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 PAGE 12|4 _PX p|0 @S1@ SOUR|1 TITL Census", "3 PAGE 12", "4 _PX p")]
    public void Extension_structure_under_a_value_is_written_to_gedcom551(string recordLines, string parentLine, string extensionLine)
    {
        var database = Read(recordLines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(extensionLine, Gedcom7Output.Structure(written, parentLine));
    }

    /// <summary>
    /// The extension structure describes the value it was read under, so it isn't written once the value is changed.
    /// </summary>
    [Fact]
    public void Extension_structure_under_a_changed_value_is_not_written()
    {
        var database = Read(UnderSourceTitle);
        ((GedcomSourceRecord)database["S1"]).Title = "Parish register";

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.DoesNotContain("2 _TX t", written);
    }

    private GedcomDatabase Read(string recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
    }
}
