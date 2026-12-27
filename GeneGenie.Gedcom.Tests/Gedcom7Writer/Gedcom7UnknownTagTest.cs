// <copyright file="Gedcom7UnknownTagTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests a tag the reader doesn't know but keeps, written to 7.0. 7.0 prohibits "a record or substructure of a standard
/// structure using a tag matching production stdTag that is not defined in this document"
/// (gedcom-1-hierarchical-container-format.md, Extensions), so the tag gets the underscore of an extension tag.
/// </summary>
public sealed class Gedcom7UnknownTagTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A tag 7.0 doesn't have where it is becomes an extension tag, also when 7.0 has the tag somewhere else. The lines
    /// under it are left as they are, as an extension defines what is under it.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEED Farm|2 DATE 1900|2 DEED Barn", "1 _DEED Farm|2 DATE 1900|2 DEED Barn")]
    [InlineData("0 @S1@ SOUR|1 DATE 1900", "1 _DATE 1900")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 FOO Bar", "2 _FOO Bar")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 PLAC Leeds|3 FOO Bar", "3 _FOO Bar")]
    [InlineData("0 @F1@ FAM|1 MARR Y|2 AGE 42", "2 _AGE 42")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Smith/|2 FACT Bar", "2 _FACT Bar")]
    public void Tag_7_0_does_not_have_there_becomes_an_extension_tag(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// A tag 5.5.1 doesn't have but 7.0 has there, which a program may write in a file it calls 5.5.1, is written as it is.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The line in the 7.0 file.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 EXID 7|2 TYPE http://example.com", "1 EXID 7")]
    [InlineData("0 @I1@ INDI|1 NO MARR", "1 NO MARR")]
    [InlineData("0 @I1@ INDI|1 CREA|2 DATE 1 JAN 2020", "1 CREA")]
    [InlineData("0 @I1@ INDI|1 INIL|2 DATE 1 JAN 2020", "1 INIL")]
    [InlineData("0 @F1@ FAM|1 FACT Lived together|2 TYPE Relationship", "1 FACT Lived together")]
    [InlineData("0 @F1@ FAM|1 UID 9d6bbbd9-1f9b-4b6e-8a1c-000000000001", "1 UID 9d6bbbd9-1f9b-4b6e-8a1c-000000000001")]
    [InlineData("0 @U1@ SUBM|1 NAME Ann|1 REFN 7", "1 REFN 7")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 SDATE 1900", "2 SDATE 1900")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 PLAC Leeds|3 LANG en", "3 LANG en")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Smith/|2 TRAN Anna /Smith/|3 LANG pl", "2 TRAN Anna /Smith/")]
    [InlineData("0 @N1@ NOTE Text|1 MIME text/plain", "1 MIME text/plain")]
    [InlineData("0 @I1@ INDI|1 ASSO @I1@|2 ROLE FRIEND", "2 ROLE FRIEND")]
    public void Tag_7_0_has_there_is_written_as_it_is(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// A source's RFN, which 5.5.1 gives only a person, becomes the external id that any record's RFN does (migration
    /// guide, AFN, RFN, RIN).
    /// </summary>
    [Fact]
    public void Permanent_record_number_on_a_source_becomes_an_external_id()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 RFN 7");

        Assert.Equal(["1 EXID 7", "2 TYPE https://gedcom.io/terms/v7/RFN"], Gedcom7Output.Structure(written, "1 EXID 7"));
    }

    /// <summary>
    /// A record 7.0 doesn't have becomes an extension record.
    /// </summary>
    [Fact]
    public void Record_7_0_does_not_have_becomes_an_extension_record()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @L1@ LABL", "1 TITL Brick wall");

        Assert.Equal(["0 @L1@ _LABL", "1 TITL Brick wall"], Gedcom7Output.Structure(written, "0 @L1@ _LABL"));
    }

    /// <summary>
    /// 7.0's shared note record in a file that calls itself 5.5.1 is written as the record it is.
    /// </summary>
    [Fact]
    public void Shared_note_in_a_gedcom551_file_stays_a_shared_note()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @N1@ SNOTE Shared text");

        Assert.Contains("0 @N1@ SNOTE Shared text", written);
    }

    /// <summary>
    /// The tag is written to 5.5.1 as it was read.
    /// </summary>
    [Fact]
    public void Unknown_tag_is_written_to_gedcom551_as_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 DEED Farm"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 DEED Farm", written);
    }

    /// <summary>
    /// MacFamilyTree's MRCI is a marriage, so it becomes a MARR, which any program can read, with the kind of marriage in its
    /// TYPE. When it has a TYPE of its own, a note says it was a civil marriage.
    /// </summary>
    /// <param name="eventLines">The event, lines separated by a bar.</param>
    /// <param name="expected">The event in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 MRCI Y", "1 MARR Y|2 TYPE Civil Marriage")]
    [InlineData("1 MRCI|2 DATE 1901", "1 MARR|2 TYPE Civil Marriage|2 DATE 1901")]
    [InlineData("1 MRCI|2 TYPE Town hall|2 DATE 1901", "1 MARR|2 TYPE Town hall|2 DATE 1901|2 NOTE Civil Marriage")]
    public void Civil_marriage_becomes_a_marriage(string eventLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, ["0 @F1@ FAM", .. eventLines.Split('|')]);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// A family's first MARR is its marriage, so a civil marriage goes after them and doesn't take that place.
    /// </summary>
    [Fact]
    public void Civil_marriage_follows_the_familys_other_marriages()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", "1 MRCI", "2 DATE 1901", "1 MARR", "2 DATE 1902", "1 DIV Y");

        Assert.Equal(["2 DATE 1902", "2 DATE 1901"], written.Where(line => line.StartsWith("2 DATE 190", StringComparison.Ordinal)));
    }
}
