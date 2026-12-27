// <copyright file="Gedcom7ExtensionLinesTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Tests that the 7.0 writer leaves the lines under an extension structure as they are. Their tags mean what the
/// extension defines, so AGE or RELA there may not be the standard structure of that name.
/// </summary>
public sealed class Gedcom7ExtensionLinesTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// What is under an extension structure in a 7.0 file comes back unchanged.
    /// </summary>
    /// <param name="recordLines">The record, with a bar between lines.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 _FOO|2 AGE CHILD|2 RELA friend|2 QUAY 9|2 LANG English")]
    [InlineData("0 @I1@ INDI|1 _FOO|2 NAME A|3 GIVN B, C|2 SEX unknown|2 RESN private")]
    [InlineData("0 @I1@ INDI|1 _FOO|2 DATE about 1900|3 TIME noon|2 CHAN|3 DATE yesterday")]
    [InlineData("0 @I1@ INDI|1 _FOO|2 _BAR|3 FILE C:\\a.jpg|4 FORM jpg|2 EVEN x|2 ASSO y")]
    [InlineData("0 @I1@ INDI|1 _FOO|2 SNOTE @N1@|0 @N1@ SNOTE x")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 _FOO|3 HUSB|4 AGE 5|3 AFN 1|3 RIN 2")]
    public void Lines_under_an_extension_are_written_back(string recordLines)
    {
        var record = Gedcom7Files.Lines(recordLines).TakeWhile((line, index) => index == 0 || !line.StartsWith('0')).ToArray();

        var written = Gedcom7Output.FromGedcom7(files, [], Gedcom7Files.Lines(recordLines));

        Assert.Equal(record, Gedcom7Output.Structure(written, record[0]));
    }

    /// <summary>
    /// 5.5.1 output keeps them too, including a PHRASE, which 5.5.1 has only as an extension's own line.
    /// </summary>
    [Fact]
    public void Phrase_under_an_extension_of_a_kept_structure_is_written_to_gedcom_5_5_1()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 REFN 1", "1 REFN 2", "2 _FOO x", "3 PHRASE y"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 REFN 2", "2 _FOO x", "3 PHRASE y"], Gedcom7Output.Structure(written, "1 REFN 2"));
    }

    /// <summary>
    /// An extension record's lines mean what the extension defines too, so both writers write them as read, whatever was
    /// read before the record.
    /// </summary>
    /// <param name="isGedcom7Output">Whether the 7.0 writer or the 5.5.1 writer writes them.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Lines_of_an_extension_record_are_written_as_read(bool isGedcom7Output)
    {
        string[] record = ["0 @X1@ _REC", "1 ROLE GODP", "1 EXID 4", "1 BIRT", "2 AGE 25", "2 DATE summer", "2 PLAC x", "3 MAP", "4 LATI 5", "1 LANG Klingon"];
        var path = files.Write(Gedcom7Files.Gedcom7(["0 @I1@ INDI", "1 EXID 3", "2 TYPE http://example.com", .. record]));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = isGedcom7Output ? Gedcom7Output.FromDatabase(files, database) : Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(record, Gedcom7Output.Structure(written, record[0]));
    }

    /// <summary>
    /// A pointer to a shared note under a header's extension stays a pointer.
    /// </summary>
    [Fact]
    public void Shared_note_under_a_header_extension_is_written_back()
    {
        string[] extension = ["1 _H a", "2 SNOTE @N1@"];

        var written = Gedcom7Output.FromGedcom7(files, extension, "0 @N1@ SNOTE Shared");

        Assert.Equal(extension, Gedcom7Output.Structure(written, "1 _H a"));
    }
}
