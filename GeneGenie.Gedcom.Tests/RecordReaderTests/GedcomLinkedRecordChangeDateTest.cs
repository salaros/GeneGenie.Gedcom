// <copyright file="GedcomLinkedRecordChangeDateTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests that a record's change date is its own. A shared note and a multimedia object are records with a CHAN of
/// their own, so a later change to one isn't a change to the records that point to it.
/// </summary>
public sealed class GedcomLinkedRecordChangeDateTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A person last changed in 2020 keeps that date in both versions when what the person points to changed later.
    /// </summary>
    /// <param name="linkedLines">The link under the person and the record it points to, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 NOTE @N1@|0 @N1@ NOTE Shared|1 CHAN|2 DATE 5 MAY 2024")]
    [InlineData("1 SUBM @U1@|0 @U1@ SUBM|1 NAME Jan|1 CHAN|2 DATE 5 MAY 2024")]
    [InlineData("1 OBJE @O1@|0 @O1@ OBJE|1 FILE a.jpg|2 FORM jpg|1 CHAN|2 DATE 5 MAY 2024")]
    public void Later_change_to_a_linked_record_does_not_change_the_records_own_date(string linkedLines)
    {
        string[] person = ["0 @I1@ INDI", "1 CHAN", "2 DATE 1 JAN 2020"];
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", [.. person, .. linkedLines.Split('|')]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("1 JAN 2020", reader.Database.Individuals.Single().ChangeDate.Date1);
    }

    /// <summary>
    /// A shared note may cite a source and have a note on that citation, which may point back to the shared note. The
    /// loop mustn't stop the file from being read and saved.
    /// </summary>
    [Fact]
    public void Shared_note_that_its_own_citation_points_back_to_has_a_change_date()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @N1@ NOTE Shared", "1 SOUR @S1@", "2 NOTE @N1@", "1 CHAN", "2 DATE 5 MAY 2024", "0 @S1@ SOUR"));
        var reader = GedcomRecordReader.CreateReader(path);

        var changeDate = reader.Database.Notes.Single().ChangeDate;

        Assert.Equal("5 MAY 2024", changeDate.Date1);
    }

    /// <summary>
    /// A family's change date is its own too, not its submitter's.
    /// </summary>
    [Fact]
    public void Later_change_to_a_submitter_does_not_change_a_familys_own_date()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @F1@ FAM", "1 SUBM @U1@", "1 CHAN", "2 DATE 1 JAN 2020", "0 @U1@ SUBM", "1 NAME Jan", "1 CHAN", "2 DATE 5 MAY 2024"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("1 JAN 2020", reader.Database.Families.Single().ChangeDate.Date1);
    }
}
