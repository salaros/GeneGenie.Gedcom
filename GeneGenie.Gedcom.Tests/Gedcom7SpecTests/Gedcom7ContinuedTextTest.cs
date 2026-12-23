// <copyright file="Gedcom7ContinuedTextTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Tests that text over several lines is read whole wherever GEDCOM 7.0 allows it. CONT is a pseudo-structure that may
/// be under any structure with a text payload (gedcom-1-hierarchical-container-format.md, Lines), not only under a NOTE.
/// </summary>
public sealed class Gedcom7ContinuedTextTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Text over two lines comes back out of the 7.0 writer as it went in.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @U1@ SUBM|1 NAME Jan|2 CONT Roe")]
    [InlineData("0 @U1@ SUBM|1 NAME Jan|1 ADDR Home|2 ADR1 1 High St|3 CONT Flat 2|2 CITY Wells|3 CONT Somerset|1 PHON 123|2 CONT ext. 4")]
    [InlineData("0 @U1@ SUBM|1 NAME Jan|1 FAX 1|2 CONT 2|1 EMAIL a@example.com|2 CONT b@example.com|1 WWW example.com|2 CONT example.org")]
    [InlineData("0 @U1@ SUBM|1 NAME Jan|1 UID 1|2 CONT 2")]
    [InlineData("0 @R1@ REPO|1 REFN 12|2 CONT 34|2 TYPE Shelf|3 CONT mark|1 NAME County|2 CONT Library")]
    [InlineData("0 @I1@ INDI|1 NAME Jan /Roe/|2 GIVN Jan|3 CONT Piet|2 SURN Roe")]
    [InlineData("0 @I1@ INDI|1 NAME Jan /Roe/|2 NICK J|3 CONT K|2 NICK L|3 CONT M")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1900|3 PHRASE The year|4 CONT of the flood")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 PLAC Paris|3 CONT Texas|3 FORM City|4 CONT State")]
    [InlineData("0 @I1@ INDI|1 OBJE @O1@|2 TITL Jan|3 CONT aged 3")]
    [InlineData("0 @I1@ INDI|1 EXID 1|2 CONT 2|2 TYPE http://example.com")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 AGNC Parish|3 CONT Council|1 REPO @R1@|2 CALN 1|3 CONT 2")]
    [InlineData("0 @N1@ SNOTE|1 CONT The first line is empty")]
    [InlineData("0 @I1@ INDI|1 UID 1|2 CONT 2")]
    public void Text_over_two_lines_is_written_back(string recordLines)
    {
        var expected = recordLines.Split('|');

        var written = Gedcom7Output.FromGedcom7(files, [], [.. expected, "0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM image/jpeg", "0 @R1@ REPO", "1 NAME Library"]);

        Assert.Equal(expected, Gedcom7Output.Structure(written, expected[0]));
    }

    /// <summary>
    /// The property holds the whole text, with the line break.
    /// </summary>
    [Fact]
    public void Text_over_two_lines_is_read_whole()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @R1@ REPO", "1 NAME County", "2 CONT @@Library"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal($"County{Environment.NewLine}@Library", reader.Database.Repositories.Single().Name);
    }

    /// <summary>
    /// A warning after a continued line names its own line in the file.
    /// </summary>
    [Fact]
    public void Warning_after_continued_text_has_the_right_line_number()
    {
        string[] lines = [.. Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NOTE One", "2 CONT Two", "2 CONT Three", "1 RESN Secret")];

        var reader = GedcomRecordReader.CreateReader(files.Write(lines));

        Assert.Equal("1 RESN Secret", lines[reader.Warnings.Single().LineNumber - 1]);
    }

    /// <summary>
    /// A kept structure, such as an EXID, still has its continuation lines as lines of their own.
    /// </summary>
    [Fact]
    public void Continuation_of_a_kept_structure_stays_under_it()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 EXID 1", "2 CONT 2", "2 TYPE http://example.com"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(["CONT", "TYPE"], reader.Database.Individuals.Single().CustomTags.Single().Children.Select(child => child.Tag));
    }

    /// <summary>
    /// 5.5.1 output keeps the text too, on CONT lines, as it does for an event's text.
    /// </summary>
    [Fact]
    public void Text_over_two_lines_is_written_to_gedcom_5_5_1()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @R1@ REPO", "1 NAME County", "2 CONT Library", "1 PHON 123", "2 CONT ext. 4"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["0 @R1@ REPO", "1 NAME County", "2 CONT Library", "1 ADDR", "1 PHON 123", "2 CONT ext. 4"], Gedcom7Output.Structure(written, "0 @R1@ REPO"));
    }

    /// <summary>
    /// A custom tag's value set in code with a line break is written on CONT lines, so the file has no broken line.
    /// </summary>
    [Fact]
    public void Custom_tag_value_set_in_code_with_a_line_break_is_written_with_cont()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 SEX F")), replaceXRefs: false).Database;
        database.Individuals.Single().CustomTags.Add(new GedcomCustomTag { Tag = "_ADDED", Value = $"One{Environment.NewLine}@Two" });

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["1 _ADDED One", "2 CONT @@Two"], Gedcom7Output.Structure(written, "1 _ADDED One"));
    }

    /// <summary>
    /// The version of the program that made the file is read whole too, though a file saved again names the program that
    /// saves it.
    /// </summary>
    [Fact]
    public void Program_version_over_two_lines_is_read_whole()
    {
        var path = files.Write(Gedcom7Files.WithHeader(["1 SOUR ABC", "2 VERS 1", "3 CONT 2"], []));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal($"1{Environment.NewLine}2", reader.Database.Header.ApplicationVersion);
    }

    /// <summary>
    /// The header's text over two lines is written back too.
    /// </summary>
    /// <param name="headerLines">The header's lines, separated by a bar.</param>
    [Theory]
    [InlineData("1 SOUR GeneGenie.Gedcom|2 DATA Database|3 CONT two|3 COPR Copyright|4 CONT two")]
    [InlineData("1 COPR Copyright|2 CONT two")]
    public void Header_text_over_two_lines_is_written_back(string headerLines)
    {
        var expected = headerLines.Split('|');

        var written = Gedcom7Output.FromGedcom7(files, expected, "0 @I1@ INDI", "1 SEX F");

        Assert.Equal(expected, written.Where(expected.Contains));
    }

    /// <summary>
    /// A line under a custom tag is kept as read, with its continuation lines, even when its tag is one whose text is
    /// read whole elsewhere.
    /// </summary>
    /// <param name="record">The record's first line, which a tag of its own ends the custom tag's lines.</param>
    [Theory]
    [InlineData("0 @X@ INDI")]
    [InlineData("0 @X@ FAM")]
    [InlineData("0 @X@ REPO")]
    [InlineData("0 @X@ SOUR")]
    public void Text_under_a_custom_tag_keeps_its_continuation_lines(string record)
    {
        string[] customTag = ["1 _X a", "2 TITL b", "3 CONT c", "2 TYPE d", "3 CONC e", "2 _Z f", "3 NAME g", "4 CONT h"];
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", [record, .. customTag]));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(customTag, Gedcom7Output.Structure(written, customTag[0]));
    }

    /// <summary>
    /// A media format is a word, not text, so a line that continues it is ignored rather than put in it.
    /// </summary>
    /// <param name="recordLines">The 5.5.1 record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM jpg|3 CONT more")]
    [InlineData("0 @O1@ OBJE|1 FORM jpg|2 CONT more|1 FILE a.jpg")]
    public void Continued_media_format_is_written_without_the_continuation(string recordLines)
    {
        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal("2 FORM image/jpeg", written.Single(line => line.StartsWith("2 FORM image", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A format set in code with a line break is written on CONT lines, so the file has no broken line.
    /// </summary>
    [Fact]
    public void Media_format_set_in_code_with_a_line_break_is_written_with_cont()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM jpg"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        database.Media.Single().Files.Single().Format = $"jpg{Environment.NewLine}more";

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["2 FORM jpg", "3 CONT more"], Gedcom7Output.Structure(written, "2 FORM jpg"));
    }

    /// <summary>
    /// A location record keeps every line as read, continuation lines too.
    /// </summary>
    [Fact]
    public void Location_record_keeps_its_continuation_lines()
    {
        string[] location = ["0 @L1@ _LOC", "1 NAME Long pla", "2 CONC ce", "2 CONT line two", "1 TYPE Town", "2 CONT Parish"];
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", location));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(location, Gedcom7Output.Structure(written, location[0]));
    }

    /// <summary>
    /// Empty lines, which the parser skips, don't end the text, and nor does the rest of a text line after one.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The text.</param>
    [Theory]
    [InlineData("1 ABBR one||2 CONT two|||2 CONC three", "one|twothree")]
    [InlineData("1 ABBR one|2 CONT two||more words|1 PUBL text", "one|twomore words")]
    public void Text_with_empty_lines_in_it_is_read_whole(string recordLines, string expected)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", ["0 @S1@ SOUR", .. recordLines.Split('|')]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(expected.Replace("|", Environment.NewLine), reader.Database.Sources.Single().FiledBy);
    }

    /// <summary>
    /// Empty lines are counted, so a warning after one names its own line in the file.
    /// </summary>
    [Fact]
    public void Warning_after_empty_lines_has_the_right_line_number()
    {
        string[] lines = [.. TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", string.Empty, "1 OCCU a", "2 TYPE b", string.Empty, "3 CONT c", string.Empty, "1 RESN Secret")];

        var reader = GedcomRecordReader.CreateReader(files.Write(lines));

        Assert.Equal("1 RESN Secret", lines[reader.Warnings.Single().LineNumber - 1]);
    }

    /// <summary>
    /// CONT and CONC come right after the line they continue, so one after another line under it isn't read, with a
    /// warning, rather than taken for something else, such as the text a citation quotes.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE 1|3 _X y|3 CONC late")]
    [InlineData("0 @S1@ SOUR|1 ABBR a|2 _X b|2 CONT late")]
    public void Continuation_line_out_of_place_is_reported(string recordLines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue && warning.Message.Contains("late"));
    }

    /// <summary>
    /// A line out of place under a citation's page isn't taken for the text the citation quotes.
    /// </summary>
    [Fact]
    public void Continuation_line_out_of_place_under_a_page_is_not_cited_text()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SOUR @S1@", "2 PAGE 1", "3 _X y", "3 CONC late", "0 @S1@ SOUR"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.True(string.IsNullOrEmpty(reader.Database.Individuals.Single().Sources.Single().Text));
    }

    /// <summary>
    /// 5.5.1 has a date's wording on one line, so wording over several is written there with spaces.
    /// </summary>
    /// <param name="dateLines">The 7.0 date, lines separated by a bar.</param>
    /// <param name="expected">The 5.5.1 date.</param>
    [Theory]
    [InlineData("2 DATE 1900|3 PHRASE The year|4 CONT of the flood", "2 DATE INT 1900 (The year of the flood)")]
    [InlineData("2 DATE|3 PHRASE long|4 CONT ago", "2 DATE (long ago)")]
    public void Date_phrase_over_two_lines_is_written_to_gedcom551_on_one(string dateLines, string expected)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(["0 @I1@ INDI", "1 BIRT", .. dateLines.Split('|')]));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, written.Single(line => line.StartsWith("2 DATE", StringComparison.Ordinal)));
    }

    /// <summary>
    /// Identifiers and header text set in code with a line break are written on CONT lines too.
    /// </summary>
    /// <param name="property">The property set.</param>
    [Theory]
    [InlineData("RFN")]
    [InlineData("AFN")]
    [InlineData("RIN")]
    [InlineData("COPR")]
    [InlineData("VERS")]
    public void Other_text_set_in_code_with_a_line_break_is_written_with_cont(string property)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SEX F")), replaceXRefs: false).Database;
        var text = $"One{Environment.NewLine}Two";
        var person = database.Individuals.Single();
        Action set = property switch
        {
            "RFN" => () => person.PermanentRecordFileNumber = text,
            "AFN" => () => person.AncestralFileNumber = text,
            "RIN" => () => person.AutomatedRecordId = text,
            "COPR" => () => database.Header.SourceCopyright = text,
            _ => () =>
            {
                database.Header.ApplicationSystemId = "ABC";
                database.Header.ApplicationVersion = text;
            },
        };
        set();

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Single(written, line => line.EndsWith(" CONT Two", StringComparison.Ordinal));
    }

    /// <summary>
    /// A medium is a word too, so it is written without the line that continues it.
    /// </summary>
    [Fact]
    public void Continued_medium_is_written_without_the_continuation()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @O1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "3 TYPE photo", "4 CONT more");

        Assert.Equal(["2 FORM image/jpeg", "3 MEDI PHOTO"], Gedcom7Output.Structure(written, "2 FORM image/jpeg"));
    }

    /// <summary>
    /// A source's title and an attribute's own text take a later line that continues them, as other text of theirs does.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure written, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @X1@ SOUR|1 TITL a|2 _X z|2 CONT b", "1 TITL a|2 CONT b")]
    [InlineData("0 @X1@ INDI|1 TITL Lord|2 DATE 1900|2 CONT more", "1 TITL Lord|2 CONT more|2 DATE 1900")]
    [InlineData("0 @X1@ INDI|1 RELI Lord|2 DATE 1900|2 CONC more", "1 RELI Lordmore|2 DATE 1900")]
    public void Later_continuation_of_a_title_or_attribute_is_read(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]).Where(line => !line.Contains("_X")));
    }

    /// <summary>
    /// Text that 5.5.1 splits over several lines is written back whole.
    /// </summary>
    /// <param name="recordLines">The 5.5.1 record, lines separated by a bar.</param>
    /// <param name="expected">The structure written, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @X1@ INDI|1 RFN a|2 CONT b", "1 RFN a|2 CONT b")]
    [InlineData("0 @X1@ INDI|1 AFN a|2 CONC b", "1 AFN ab")]
    [InlineData("0 @X1@ SOUR|1 RIN a|2 CONT b", "1 RIN a|2 CONT b")]
    [InlineData("0 @X1@ INDI|1 RESI|2 ADDR one|3 CONC two|3 CONT three", "2 ADDR onetwo|3 CONT three")]
    [InlineData("0 @X1@ REPO|1 NAME a|1 ADDR one|2 CONC two", "1 ADDR onetwo")]
    [InlineData("0 @X1@ SUBM|1 NAME a|1 ADDR one|2 CONC two", "1 ADDR onetwo")]
    [InlineData("0 @X1@ OBJE|1 FILE a|2 CONC b.jpg|2 FORM jpg", "1 FILE ab.jpg|2 FORM jpg")]
    [InlineData("0 @X1@ INDI|1 SOUR @S1@|2 EVEN Census|3 CONT x|3 ROLE (God|4 CONC father)", "1 SOUR @S1@|2 EVEN Census|3 CONT x|3 ROLE (Godfather)")]
    public void Split_text_is_written_to_gedcom551_whole(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", [.. recordLines.Split('|'), "0 @S1@ SOUR", "1 TITL Book"]));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// Only the lines under a citation's text continue it, so one under its QUAY isn't taken for a quotation.
    /// </summary>
    [Fact]
    public void Continuation_line_under_a_citations_quality_is_not_cited_text()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SOUR @S1@", "2 QUAY 1", "3 CONT x", "0 @S1@ SOUR"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.True(string.IsNullOrEmpty(reader.Database.Individuals.Single().Sources.Single().Text));
    }

    /// <summary>
    /// A line ends with CR, LF or both (grammar.abnf, EOL), so another character Unicode has for a line break is text.
    /// </summary>
    /// <param name="lineBreak">The character.</param>
    [Theory]
    [InlineData('\u2028')]
    [InlineData('\u2029')]
    [InlineData('\u0085')]
    public void Unicode_line_break_is_written_back_as_text(char lineBreak)
    {
        var note = $"1 NOTE one{lineBreak}2 TYPE two";

        var written = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", note);

        Assert.Contains(note, written);
    }

    /// <summary>
    /// A second name piece keeps its second line in the list 5.5.1 has for the pieces.
    /// </summary>
    [Fact]
    public void Repeated_name_pieces_over_two_lines_are_all_written_to_gedcom551()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 NAME Jan /Roe/", "2 GIVN Jan", "3 CONT K", "2 GIVN Piet", "3 CONT L"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["2 GIVN Jan", "3 CONT K, Piet", "3 CONT L"], Gedcom7Output.Structure(written, "2 GIVN Jan"));
    }
}
