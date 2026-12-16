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
    // The extension tags and URIs of the official 7.0 test file extensions.ged.
    private const string SkypeIdDefinition = "2 TAG _SKYPEID http://xmlns.com/foaf/0.1/skypeID";
    private const string JabberIdDefinition = "2 TAG _JABBERID http://xmlns.com/foaf/0.1/jabberID";
    private const string CalendarDefinition = "2 TAG _CALENDAR http://example.com/calendar";
    private const string MonthDefinition = "2 TAG _MONTH http://example.com/month";
    private const string EpochDefinition = "2 TAG _EPOCH http://example.com/epoch";

    // U+FEFF, the byte-order mark, in UTF-8.
    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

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

    /// <summary>
    /// 7.0 says the first character of a file should be U+FEFF, the byte-order mark, to show other programs that
    /// the file is UTF-8.
    /// </summary>
    [Fact]
    public void File_starts_with_a_byte_order_mark()
    {
        var output = files.NewPath();

        Gedcom7RecordWriter.OutputGedcom(new GedcomDatabase(), output);

        Assert.Equal(ByteOrderMark, File.ReadAllBytes(output).Take(ByteOrderMark.Length));
    }

    /// <summary>
    /// The byte-order mark at the start of the file mustn't stop the library reading back what it wrote.
    /// </summary>
    [Fact]
    public void File_with_a_byte_order_mark_is_read_back()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/"))).Database;
        var output = files.NewPath();
        Gedcom7RecordWriter.OutputGedcom(database, output);

        var reader = GedcomRecordReader.CreateReader(output);

        Assert.Equal("Smith", reader.Database.Individuals.Single().Names.Single().Surname);
    }

    /// <summary>
    /// HEAD.SOUR names the product that wrote the file. A database made in code names this library, as the
    /// 5.5.1 writer does.
    /// </summary>
    [Fact]
    public void New_database_names_this_library_as_the_source()
    {
        var lines = Gedcom7Output.FromDatabase(files, new GedcomDatabase());

        Assert.Equal(["1 SOUR GeneGenie.Gedcom"], Gedcom7Output.Structure(lines, "1 SOUR GeneGenie.Gedcom"));
    }

    /// <summary>
    /// The product's name and version are kept under HEAD.SOUR, which has the same NAME and VERS in 7.0.
    /// </summary>
    [Fact]
    public void Source_keeps_its_name_and_version()
    {
        string[] file = ["0 HEAD", "1 SOUR MyApp", "2 VERS 1.2", "2 NAME My App", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(["1 SOUR MyApp", "2 NAME My App", "2 VERS 1.2"], Gedcom7Output.Structure(lines, "1 SOUR MyApp"));
    }

    /// <summary>
    /// The date of the source data is an exact date in 7.0 (HEAD-SOUR-DATA's DATE is DATE-exact), whose month is
    /// upper case.
    /// </summary>
    [Fact]
    public void Source_data_date_is_written_in_upper_case()
    {
        string[] file = ["0 HEAD", "1 SOUR MyApp", "2 DATA Census", "3 DATE 1 jan 1998", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(["2 DATA Census", "3 DATE 1 JAN 1998"], Gedcom7Output.Structure(lines, "2 DATA Census"));
    }

    /// <summary>
    /// An exact date has no PHRASE, so a source data date that isn't exact is left out, as a change date is.
    /// </summary>
    [Fact]
    public void Source_data_date_that_is_not_exact_is_left_out()
    {
        string[] file = ["0 HEAD", "1 SOUR MyApp", "2 DATA Census", "3 DATE ABT 1998", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(["2 DATA Census"], Gedcom7Output.Structure(lines, "2 DATA Census"));
    }

    /// <summary>
    /// HEAD.SUBM points to the submitter of the file.
    /// </summary>
    [Fact]
    public void Submitter_is_pointed_to()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SUBM @U1@"], "0 @U1@ SUBM", "1 NAME Luther");

        Assert.Contains("1 SUBM @U1@", lines);
    }

    /// <summary>
    /// HEAD.COPR is the copyright statement for the file as a whole.
    /// </summary>
    [Fact]
    public void Copyright_is_written()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 COPR copyright statement"]);

        Assert.Contains("1 COPR copyright statement", lines);
    }

    /// <summary>
    /// HEAD.LANG is the default language of the file's text, as a BCP 47 language tag.
    /// </summary>
    [Fact]
    public void Language_tag_is_written()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 LANG en-US"]);

        Assert.Contains("1 LANG en-US", lines);
    }

    /// <summary>
    /// Language tags aren't case-sensitive (RFC 5646 section 2.1.1), so a 7.0 header's LANG in upper case is a tag
    /// and is written back as it is.
    /// </summary>
    [Fact]
    public void Language_tag_in_upper_case_is_written()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 LANG EN"]);

        Assert.Contains("1 LANG EN", lines);
    }

    /// <summary>
    /// 5.5.1 names a language in English, which 7.0 writes as its BCP 47 language tag, as the official lang.ged gives
    /// it for each language 5.5.1 names.
    /// </summary>
    [Fact]
    public void Language_name_is_written_as_its_tag()
    {
        string[] file = ["0 HEAD", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 LANG English", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Contains("1 LANG en", lines);
    }

    /// <summary>
    /// A language name 5.5.1 doesn't have can't be written as a tag, so the file's language is written as und, the
    /// BCP 47 tag for an undetermined language. The header has no room for the name: its one NOTE describes the file.
    /// </summary>
    [Fact]
    public void Language_name_not_in_the_list_is_written_as_undetermined()
    {
        string[] file = ["0 HEAD", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 LANG Klingon", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Contains("1 LANG und", lines);
    }

    /// <summary>
    /// HEAD.NOTE describes the file, and keeps its line breaks.
    /// </summary>
    [Fact]
    public void Note_is_written_with_its_line_break()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 NOTE About this file", "2 CONT second line"]);

        Assert.Equal(["1 NOTE About this file", "2 CONT second line"], Gedcom7Output.Structure(lines, "1 NOTE About this file"));
    }

    /// <summary>
    /// A 7.0 file's SCHMA gives the URI that defines each extension tag, and the tag means nothing without it.
    /// </summary>
    [Fact]
    public void Schema_keeps_the_uri_of_an_extension_tag_in_the_output()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SCHMA", SkypeIdDefinition], "0 @I1@ INDI", "1 _SKYPEID example.person");

        Assert.Equal(["1 SCHMA", SkypeIdDefinition], Gedcom7Output.Structure(lines, "1 SCHMA"));
    }

    /// <summary>
    /// SCHMA documents the extension tags the file uses, so a definition for a tag that isn't written is left out.
    /// </summary>
    [Fact]
    public void Schema_leaves_out_a_tag_the_output_does_not_use()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SCHMA", SkypeIdDefinition, JabberIdDefinition], "0 @I1@ INDI", "1 _SKYPEID example.person");

        Assert.DoesNotContain(JabberIdDefinition, lines);
    }

    /// <summary>
    /// An extension tag can also be a calendar, month or epoch in a date, and its definition is kept for that too.
    /// </summary>
    [Fact]
    public void Schema_keeps_the_uri_of_an_extension_calendar_month_and_epoch()
    {
        string[] schema = ["1 SCHMA", CalendarDefinition, MonthDefinition, EpochDefinition];

        var lines = Gedcom7Output.FromGedcom7(files, schema, "0 @I1@ INDI", "1 DEAT", "2 DATE _CALENDAR 8 _MONTH 190 _EPOCH");

        Assert.Equal(schema, Gedcom7Output.Structure(lines, "1 SCHMA"));
    }

    /// <summary>
    /// 7.0 says SCHMA should come before any extension tag, so it is written in the header.
    /// </summary>
    [Fact]
    public void Schema_is_written_in_the_header()
    {
        var lines = Gedcom7Output.FromGedcom7(files, ["1 SCHMA", SkypeIdDefinition], "0 @I1@ INDI", "1 _SKYPEID example.person");

        Assert.Contains("1 SCHMA", Gedcom7Output.Structure(lines, "0 HEAD"));
    }
}
