// <copyright file="GedcomMultimediaFileReadTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the parts of a multimedia record the reader used to drop: the medium each file is on, under FILE.FORM
/// (5.5.1 TYPE, 7.0 MEDI), and the record's restriction notice (7.0 RESN).
/// </summary>
public sealed class GedcomMultimediaFileReadTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 7.0 gives a file's medium as FILE.FORM.MEDI, as the official obje-1.ged does.
    /// </summary>
    [Fact]
    public void Gedcom7_file_medium_is_read()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @O1@ OBJE", "1 FILE example.jpg", "2 FORM image/jpeg", "3 MEDI PHOTO"));

        var media = GedcomRecordReader.CreateReader(path).Database.Media.Single();

        Assert.Equal("PHOTO", media.Files.Single().SourceMediaType);
    }

    /// <summary>
    /// 5.5.1's MULTIMEDIA_RECORD gives a file's medium as FILE.FORM.TYPE.
    /// </summary>
    [Fact]
    public void Gedcom551_file_medium_is_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE scan.jpg", "2 FORM jpg", "3 TYPE photo"));

        var media = GedcomRecordReader.CreateReader(path).Database.Media.Single();

        Assert.Equal("photo", media.Files.Single().SourceMediaType);
    }

    /// <summary>
    /// The 5.5.1 writer writes a file's medium where 5.5.1 has it, as FILE.FORM.TYPE, so the file it saves reads back
    /// with the medium.
    /// </summary>
    [Fact]
    public void File_medium_is_written_to_gedcom551_under_the_format()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE scan.jpg", "2 FORM jpg", "3 TYPE photo"));
        var database = GedcomRecordReader.CreateReader(path).Database;

        var lines = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 FILE scan.jpg", "2 FORM jpg", "3 TYPE photo"], Gedcom7Output.Structure(lines, "1 FILE scan.jpg"));
    }

    /// <summary>
    /// 7.0 gives a multimedia record a RESN (MULTIMEDIA_RECORD), as the official maximal70.ged does.
    /// </summary>
    [Fact]
    public void Gedcom7_restriction_notice_is_read()
    {
        var path = files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @O1@ OBJE", "1 FILE example.jpg", "2 FORM image/jpeg", "1 RESN PRIVACY"));

        var media = GedcomRecordReader.CreateReader(path).Database.Media.Single();

        Assert.Equal(GedcomRestrictionNotice.Privacy, media.RestrictionNotice);
    }
}
