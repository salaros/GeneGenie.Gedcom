// <copyright file="Gedcom7EnumerationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes enumeration values as GEDCOM 7.0 spells them.
/// </summary>
public sealed class Gedcom7EnumerationTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 enumeration values are upper case, where 5.5.1 had some in lower case.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The line the 7.0 file should have.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI adopted|0 @F1@ FAM|1 CHIL @I1@", "2 PEDI ADOPTED")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI foster|0 @F1@ FAM|1 CHIL @I1@", "2 PEDI FOSTER")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT challenged|0 @F1@ FAM|1 CHIL @I1@", "2 STAT CHALLENGED")]
    [InlineData("0 @I1@ INDI|1 RESN confidential", "1 RESN CONFIDENTIAL")]
    [InlineData("0 @I1@ INDI|1 RESN privacy", "1 RESN PRIVACY")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE married", "2 TYPE MARRIED")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE aka", "2 TYPE AKA")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 REPO @R1@|2 CALN 12|3 MEDI book|0 @R1@ REPO|1 NAME Archive", "3 MEDI BOOK")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN birt|0 @S1@ SOUR|1 TITL Census", "2 EVEN BIRT")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 ROLE chil|0 @S1@ SOUR|1 TITL Census", "3 ROLE CHIL")]
    public void Enumeration_value_is_upper_case(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// A 5.5.1 value that isn't in the 7.0 enumeration, even after case-folding, is written as OTHER with the
    /// 5.5.1 text in a PHRASE (migration guide, RELA, for ROLE; enumerationsets.tsv for the sets that have OTHER).
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The structure the 7.0 file should have, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE nickname", "2 TYPE OTHER|3 PHRASE nickname")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 REPO @R1@|2 CALN 12|3 MEDI Microfilm|0 @R1@ REPO|1 NAME Archive", "3 MEDI OTHER|4 PHRASE Microfilm")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 REPO @R1@|2 CALN 12|3 MEDI Parish register|0 @R1@ REPO|1 NAME Archive", "3 MEDI OTHER|4 PHRASE Parish register")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 ROLE Godfather|0 @S1@ SOUR|1 TITL Census", "3 ROLE OTHER|4 PHRASE Godfather")]
    public void Value_not_in_the_enumeration_is_written_as_other_with_a_phrase(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }

    /// <summary>
    /// A value that is in the 7.0 enumeration gets no PHRASE.
    /// </summary>
    [Fact]
    public void Value_in_the_enumeration_gets_no_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Ann /Lee/", "2 TYPE birth");

        Assert.Equal(["2 TYPE BIRTH"], Gedcom7Output.Structure(lines, "2 TYPE BIRTH"));
    }

    /// <summary>
    /// An extension tag is a valid enumeration value in 7.0 (gedcom-2-data-types.md, Enumeration), so it is kept.
    /// </summary>
    [Fact]
    public void Extension_value_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Ann /Lee/", "2 TYPE _PSEUDONYM");

        Assert.Equal(["2 TYPE _PSEUDONYM"], Gedcom7Output.Structure(lines, "2 TYPE _PSEUDONYM"));
    }

    /// <summary>
    /// 5.5.1 writes a role that isn't one of its roles as a descriptor in brackets (ROLE_IN_EVENT). The brackets
    /// are 5.5.1 syntax, so the PHRASE holds the text inside them.
    /// </summary>
    [Fact]
    public void Role_descriptor_in_brackets_is_written_as_other_with_its_text_in_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SOUR @S1@", "2 EVEN BIRT", "3 ROLE (Godfather)", "0 @S1@ SOUR", "1 TITL Census");

        Assert.Equal(["3 ROLE OTHER", "4 PHRASE Godfather"], Gedcom7Output.Structure(lines, "3 ROLE OTHER"));
    }

    /// <summary>
    /// A role descriptor that names a 7.0 role is written as that role, as the migration guide does for RELA
    /// Witness.
    /// </summary>
    [Fact]
    public void Role_descriptor_that_names_a_role_is_written_as_the_role()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SOUR @S1@", "2 EVEN BIRT", "3 ROLE (Witness)", "0 @S1@ SOUR", "1 TITL Census");

        Assert.Equal(["3 ROLE WITN"], Gedcom7Output.Structure(lines, "3 ROLE WITN"));
    }

    /// <summary>
    /// The event type a citation is cited from has no OTHER in 7.0, but it has EVEN, a generic event, and a PHRASE,
    /// so an event type 7.0 doesn't have is written as EVEN with the 5.5.1 text in the PHRASE.
    /// </summary>
    [Fact]
    public void Cited_event_type_not_in_the_enumeration_is_written_as_a_generic_event_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SOUR @S1@", "2 EVEN Census 1900", "3 ROLE HUSB", "0 @S1@ SOUR", "1 TITL Census");

        Assert.Equal(["2 EVEN EVEN", "3 PHRASE Census 1900", "3 ROLE HUSB"], Gedcom7Output.Structure(lines, "2 EVEN EVEN"));
    }

    /// <summary>
    /// A citation's EVEN holds one event type in 7.0 (SOUR-EVEN is type-Enum, not a list), so a 5.5.1 list of event
    /// types is written as its first event type, with the whole list kept in the PHRASE.
    /// </summary>
    [Fact]
    public void Cited_list_of_event_types_is_written_as_its_first_event_type_with_the_list_in_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SOUR @S1@", "2 EVEN BIRT, DEAT", "3 ROLE HUSB", "0 @S1@ SOUR", "1 TITL Register");

        Assert.Equal(["2 EVEN BIRT", "3 PHRASE BIRT, DEAT", "3 ROLE HUSB"], Gedcom7Output.Structure(lines, "2 EVEN BIRT"));
    }

    /// <summary>
    /// When the first item of a cited list isn't a 7.0 event type, the first item that is one is written.
    /// </summary>
    [Fact]
    public void Cited_list_starting_with_text_is_written_as_its_first_event_type()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 SOUR @S1@", "2 EVEN Census, DEAT", "0 @S1@ SOUR", "1 TITL Register");

        Assert.Equal(["2 EVEN DEAT", "3 PHRASE Census, DEAT"], Gedcom7Output.Structure(lines, "2 EVEN DEAT"));
    }

    /// <summary>
    /// A source record's DATA.EVEN is a list in 7.0 (DATA-EVEN is type-List#Enum), so a 5.5.1 list stays a list,
    /// written with a comma and a space as maximal70.ged writes it.
    /// </summary>
    [Fact]
    public void Recorded_list_of_event_types_is_written_as_a_list()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @S1@ SOUR", "1 DATA", "2 EVEN DEAT, BURI");

        Assert.Contains("2 EVEN DEAT, BURI", lines);
    }

    /// <summary>
    /// 7.0 has only M, F, X and U, and the migration guide says to write any other 5.5.1 value that doesn't start
    /// with M, F or X as U (SEX Values).
    /// </summary>
    /// <param name="sex">The 5.5.1 SEX line.</param>
    [Theory]
    [InlineData("1 SEX N")]
    [InlineData("1 SEX B")]
    public void Sex_that_gedcom7_does_not_have_is_written_as_unknown(string sex)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", sex);

        Assert.Contains("1 SEX U", lines);
    }

    /// <summary>
    /// A 7.0 list of enumeration values is written back with its values, a comma and a space between them, as
    /// the official maximal70.ged writes it.
    /// </summary>
    [Fact]
    public void Gedcom7_list_of_recorded_events_is_written_back()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @S1@ SOUR", "1 DATA", "2 EVEN DEAT, BURI");

        Assert.Contains("2 EVEN DEAT, BURI", lines);
    }

    /// <summary>
    /// A 7.0 file's value that its set doesn't have joins the PHRASE the structure has, as 7.0 allows one.
    /// </summary>
    /// <param name="recordLines">The record read, lines separated by a bar.</param>
    /// <param name="expected">The structure written, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @O1@ OBJE|1 FILE a.jpg|2 FORM image/jpeg|3 MEDI foo|4 PHRASE bar", "3 MEDI OTHER|4 PHRASE foo (bar)")]
    [InlineData("0 @I1@ INDI|1 NAME A|2 TYPE foo|3 PHRASE bar", "2 TYPE OTHER|3 PHRASE foo (bar)")]
    [InlineData("0 @I1@ INDI|1 ASSO @I1@|2 ROLE foo|3 PHRASE bar", "2 ROLE OTHER|3 PHRASE foo (bar)")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN foo|3 PHRASE bar", "2 EVEN EVEN|3 PHRASE foo (bar)")]
    public void Unknown_value_joins_the_phrase_under_it(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom7(files, [], [.. recordLines.Split('|'), "0 @S1@ SOUR", "1 TITL Book"]);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }
}
