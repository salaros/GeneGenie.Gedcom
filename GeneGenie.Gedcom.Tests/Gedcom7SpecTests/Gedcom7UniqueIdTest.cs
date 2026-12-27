// <copyright file="Gedcom7UniqueIdTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads FamilySearch GEDCOM 7.0.18 UID lines on each kind of record and writes them again. 7.0 allows any number
/// of UIDs on every record (cardinalities.tsv: record-FAM, record-INDI, record-OBJE, record-REPO, record-SNOTE,
/// record-SOUR and record-SUBM, each UID {0:M}); 5.5.1 has no UID, and programs write _UID instead.
/// </summary>
public sealed class Gedcom7UniqueIdTest : IDisposable
{
    private const string Id = "8a2fb8a4-bf7b-4b7e-8f3b-5d6e3fbb1d3f";
    private const string SecondId = "af0b0a68-b97a-4bd5-b390-3717bdf61182";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A UID on a record is read onto the record.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="xref">The id of the record that has the UID.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 UID " + Id, "I1")]
    [InlineData("0 @F1@ FAM|1 UID " + Id, "F1")]
    [InlineData("0 @O1@ OBJE|1 FILE photo.jpg|2 FORM image/jpeg|1 UID " + Id, "O1")]
    [InlineData("0 @R1@ REPO|1 NAME Library|1 UID " + Id, "R1")]
    [InlineData("0 @N1@ SNOTE Shared text|1 UID " + Id, "N1")]
    [InlineData("0 @S1@ SOUR|1 TITL Letter|1 UID " + Id, "S1")]
    [InlineData("0 @U1@ SUBM|1 NAME John Smith|1 UID " + Id, "U1")]
    public void Unique_id_is_read_onto_the_record(string lines, string xref)
    {
        var path = Write(lines);

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Equal([Id], reader.Database[xref].UniqueIds);
    }

    /// <summary>
    /// Every UID on a record is kept, in the order read.
    /// </summary>
    [Fact]
    public void Every_unique_id_on_a_record_is_kept()
    {
        var path = Write($"0 @F1@ FAM|1 UID {Id}|1 UID {SecondId}");

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        Assert.Equal([Id, SecondId], reader.Database["F1"].UniqueIds);
    }

    /// <summary>
    /// A UID comes back as UID under its record when the file is written as 7.0.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The record's first line, as 7.0 writes it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 UID " + Id, "0 @I1@ INDI")]
    [InlineData("0 @F1@ FAM|1 UID " + Id, "0 @F1@ FAM")]
    [InlineData("0 @O1@ OBJE|1 FILE photo.jpg|2 FORM image/jpeg|1 UID " + Id, "0 @O1@ OBJE")]
    [InlineData("0 @R1@ REPO|1 NAME Library|1 UID " + Id, "0 @R1@ REPO")]
    [InlineData("0 @N1@ SNOTE Shared text|1 UID " + Id, "0 @N1@ SNOTE Shared text")]
    [InlineData("0 @S1@ SOUR|1 TITL Letter|1 UID " + Id, "0 @S1@ SOUR")]
    [InlineData("0 @U1@ SUBM|1 NAME John Smith|1 UID " + Id, "0 @U1@ SUBM")]
    public void Unique_id_is_written_back_to_gedcom7(string lines, string firstLine)
    {
        var database = Read(lines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 UID " + Id, Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// A person's _UID in a 5.5.1 file is written to 7.0 as UID, which 7.0 has for it.
    /// </summary>
    [Fact]
    public void Underscore_uid_from_gedcom551_is_written_to_gedcom7_as_uid()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 _UID " + Id));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 UID " + Id, Gedcom7Output.Structure(written, "0 @I1@ INDI"));
    }

    /// <summary>
    /// 5.5.1 has no UID, so a UID is written to 5.5.1 as _UID, which most 5.5.1 programs read, as the library
    /// already did for a person.
    /// </summary>
    /// <param name="lines">Records, with a bar between lines.</param>
    /// <param name="firstLine">The record's first line, as 5.5.1 writes it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 UID " + Id, "0 @I1@ INDI")]
    [InlineData("0 @F1@ FAM|1 UID " + Id, "0 @F1@ FAM")]
    [InlineData("0 @O1@ OBJE|1 FILE photo.jpg|2 FORM image/jpeg|1 UID " + Id, "0 @O1@ OBJE")]
    [InlineData("0 @R1@ REPO|1 NAME Library|1 UID " + Id, "0 @R1@ REPO")]
    [InlineData("0 @N1@ SNOTE Shared text|1 UID " + Id, "0 @N1@ NOTE Shared text")]
    [InlineData("0 @S1@ SOUR|1 TITL Letter|1 UID " + Id, "0 @S1@ SOUR")]
    [InlineData("0 @U1@ SUBM|1 NAME John Smith|1 UID " + Id, "0 @U1@ SUBM")]
    public void Unique_id_is_written_to_gedcom551_as_underscore_uid(string lines, string firstLine)
    {
        var database = Read(lines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 _UID " + Id, Gedcom7Output.Structure(written, firstLine));
    }

    /// <summary>
    /// UID is read on records other than a person only from a file whose header says 7.0. A 5.5.1 file that uses
    /// it there keeps it as a tag the reader doesn't know there, and reports it.
    /// </summary>
    [Fact]
    public void Unique_id_on_a_family_in_a_gedcom551_file_is_still_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 UID " + Id));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.UnknownTagKept);
    }

    private string Write(string lines)
    {
        return files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines)));
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(Write(lines), replaceXRefs: false).Database;
    }
}
