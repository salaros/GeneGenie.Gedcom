// <copyright file="Gedcom7OtherPedigreeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads the FamilySearch GEDCOM 7.0.18 pedigree OTHER, which says how a child is linked to a family when none of
/// the other values fits, usually with a PHRASE under it, and writes it again. 7.0's PEDI values are ADOPTED, BIRTH,
/// FOSTER, SEALING and OTHER (enumerations.tsv, enumset-PEDI); 5.5.1 has no OTHER.
/// </summary>
public sealed class Gedcom7OtherPedigreeTest : IDisposable
{
    private const string FosteredByAnAunt = "0 @I1@ INDI|1 FAMC @F1@|2 PEDI OTHER|3 PHRASE Raised by his aunt|0 @F1@ FAM|1 CHIL @I1@";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// PEDI OTHER comes back with its PHRASE when the file is written as 7.0.
    /// </summary>
    [Fact]
    public void Other_pedigree_is_written_back_to_gedcom7()
    {
        var database = Read(FosteredByAnAunt);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 FAMC @F1@", "2 PEDI OTHER", "3 PHRASE Raised by his aunt"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// 5.5.1 has no OTHER, and PEDI may be left out, so writing the file as 5.5.1 leaves out PEDI and its PHRASE.
    /// </summary>
    [Fact]
    public void Other_pedigree_is_left_out_of_gedcom551()
    {
        var database = Read(FosteredByAnAunt);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 FAMC @F1@"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// OTHER is read only from a file whose header says 7.0. A 5.5.1 file that uses it is read as before: the value
    /// is reported as one 5.5.1 doesn't allow.
    /// </summary>
    [Fact]
    public void Other_pedigree_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 FAMC @F1@", "2 PEDI other", "0 @F1@ FAM", "1 CHIL @I1@"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
