// <copyright file="Gedcom7NameTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the names <see cref="Gedcom7RecordWriter"/> writes, against the migration guide's examples.
/// </summary>
public sealed class Gedcom7NameTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// ROMN and FONE are replaced by TRAN, with the 5.5.1 type mapped to a language tag.
    /// </summary>
    [Fact]
    public void Romanised_and_phonetic_names_are_written_as_translations()
    {
        var lines = Gedcom7Output.FromGedcom551(
            files,
            "0 @I1@ INDI",
            "1 NAME /橘/ 逸勢",
            "2 ROMN /Tachibana/ no Hayanari",
            "3 TYPE romaji",
            "2 FONE /たちばな/ の はやなり",
            "3 TYPE kana");

        Assert.Equal(
            ["1 NAME /橘/ 逸勢", "2 TRAN /Tachibana/ no Hayanari", "3 LANG ja-Latn", "2 TRAN /たちばな/ の はやなり", "3 LANG ja-hrkt"],
            Gedcom7Output.Structure(lines, "1 NAME /橘/ 逸勢"));
    }

    /// <summary>
    /// 7.0 doubles only an at sign that starts a value, so a 5.5.1 name's doubled at signs are written as single ones
    /// after the first character, and a name that looks like a pointer isn't written as one.
    /// </summary>
    /// <param name="nameLines">The 5.5.1 name, lines separated by a bar.</param>
    /// <param name="expected">The 7.0 line.</param>
    [Theory]
    [InlineData("1 NAME @@N@@", "1 NAME @@N@")]
    [InlineData("1 NAME @@N@@ /Smith/", "1 NAME @@N@ /Smith/")]
    [InlineData("1 NAME a@@@@b /Smith/", "1 NAME a@@b /Smith/")]
    [InlineData("1 NAME Ann /Lee/|2 ROMN @@N@@", "2 TRAN @@N@")]
    public void At_signs_in_a_name_are_written_as_text(string nameLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, ["0 @I1@ INDI", .. nameLines.Split('|')]);

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// Each 5.5.1 ROMN or FONE type becomes the language tag the migration guide's full mapping gives it, whatever
    /// the case of the type.
    /// </summary>
    /// <param name="variation">The 5.5.1 lines of the variation, separated by |.</param>
    /// <param name="language">The LANG line expected under the TRAN.</param>
    [Theory]
    [InlineData("2 FONE Jon /Smit/|3 TYPE hangul", "3 LANG ko-hang")]
    [InlineData("2 FONE Jon /Smit/|3 TYPE kana", "3 LANG ja-hrkt")]
    [InlineData("2 ROMN Jon /Smit/|3 TYPE pinyin", "3 LANG und-Latn-pinyin")]
    [InlineData("2 ROMN Jon /Smit/|3 TYPE romaji", "3 LANG ja-Latn")]
    [InlineData("2 ROMN Jon /Smit/|3 TYPE wadegiles", "3 LANG zh-Latn-wadegile")]
    [InlineData("2 FONE Jon /Smit/|3 TYPE KANA", "3 LANG ja-hrkt")]
    [InlineData("2 ROMN Jon /Smit/|3 TYPE Romaji", "3 LANG ja-Latn")]
    public void Variation_type_is_written_as_the_language_of_the_translation(string variation, string language)
    {
        var lines = Gedcom7Output.FromGedcom551(files, ["0 @I1@ INDI", "1 NAME John /Smith/", .. variation.Split('|')]);

        Assert.Equal(["1 NAME John /Smith/", "2 TRAN Jon /Smit/", language], Gedcom7Output.Structure(lines, "1 NAME John /Smith/"));
    }

    /// <summary>
    /// GEDCOM 7.0 needs a LANG under a name translation, but the migration guide maps only its five 5.5.1 types. A
    /// variation with a user-defined type or none gets the BCP 47 undetermined language: und-Latn for ROMN, since a
    /// romanised name is in Latin script (as the guide's own pinyin mapping, und-Latn-pinyin, says), and plain und for
    /// FONE, whose script 5.5.1 doesn't say. The type is kept in an extension structure, as LANG can't say it.
    /// </summary>
    /// <param name="variation">The 5.5.1 lines of the variation, separated by |.</param>
    /// <param name="expected">The lines expected under the TRAN, separated by |.</param>
    [Theory]
    [InlineData("2 ROMN Jon /Smit/|3 TYPE ala-lc", "3 LANG und-Latn|3 _TYPE ala-lc")]
    [InlineData("2 FONE Jon /Smit/|3 TYPE ipa", "3 LANG und|3 _TYPE ipa")]
    [InlineData("2 ROMN Jon /Smit/", "3 LANG und-Latn")]
    [InlineData("2 FONE Jon /Smit/", "3 LANG und")]
    public void Variation_without_a_mapped_type_is_written_with_an_undetermined_language(string variation, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, ["0 @I1@ INDI", "1 NAME John /Smith/", .. variation.Split('|')]);

        Assert.Equal(["1 NAME John /Smith/", "2 TRAN Jon /Smit/", .. expected.Split('|')], Gedcom7Output.Structure(lines, "1 NAME John /Smith/"));
    }

    /// <summary>
    /// GEDCOM 7.0 name pieces aren't comma separated, so each part of a 5.5.1 piece is written on its own.
    /// </summary>
    [Fact]
    public void Comma_separated_name_piece_is_written_as_one_piece_per_part()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Juan /Hernandez Martinez/", "2 GIVN Juan", "2 SURN Hernandez, Martinez");

        Assert.Equal(
            ["1 NAME Juan /Hernandez Martinez/", "2 GIVN Juan", "2 SURN Hernandez", "2 SURN Martinez"],
            Gedcom7Output.Structure(lines, "1 NAME Juan /Hernandez Martinez/"));
    }

    /// <summary>
    /// The reader splits the NAME value into pieces, but a 5.5.1 file without piece lines has none to migrate,
    /// so the 7.0 NAME structure has no piece lines either.
    /// </summary>
    [Fact]
    public void Name_without_piece_lines_is_written_without_pieces()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME John /Smith/ Jr.");

        Assert.Equal(["1 NAME John /Smith/ Jr."], Gedcom7Output.Structure(lines, "1 NAME John /Smith/ Jr."));
    }

    /// <summary>
    /// A piece line that the 5.5.1 file has is migrated, while the pieces the reader takes from the NAME value are not.
    /// </summary>
    [Fact]
    public void Name_piece_in_the_file_is_written_on_its_own()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME John /Smith/", "2 SURN Smith");

        Assert.Equal(["1 NAME John /Smith/", "2 SURN Smith"], Gedcom7Output.Structure(lines, "1 NAME John /Smith/"));
    }

    /// <summary>
    /// The reader keeps the prefix it takes from the NAME value over the NPFX line, but the file has the NPFX piece,
    /// so it is migrated.
    /// </summary>
    [Fact]
    public void Name_prefix_in_the_file_is_written_when_the_name_value_has_it_too()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Prof. John /Smith/", "2 NPFX Prof.");

        Assert.Equal(["1 NAME Prof. John /Smith/", "2 NPFX Prof."], Gedcom7Output.Structure(lines, "1 NAME Prof. John /Smith/"));
    }

    /// <summary>
    /// A piece that calling code sets is written, even when it matches the piece the reader took from the NAME value.
    /// </summary>
    [Fact]
    public void Name_piece_set_in_code_is_written()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/")), replaceXRefs: false).Database;
        database.Individuals.Single().Names.Single().Given = "John";

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NAME John /Smith/", "2 GIVN John"], Gedcom7Output.Structure(lines, "1 NAME John /Smith/"));
    }

    /// <summary>
    /// A GEDCOM 7.0 name piece needs a payload, so an empty piece is left out. Here the reader empties the surname
    /// prefix it split from the NAME value, because the SURN line gives the whole surname (issue #103).
    /// </summary>
    [Fact]
    public void Empty_name_pieces_are_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Hendrik /van Veen/", "2 SURN van Veen");

        Assert.Equal(["1 NAME Hendrik /van Veen/", "2 SURN van Veen"], Gedcom7Output.Structure(lines, "1 NAME Hendrik /van Veen/"));
    }

    /// <summary>
    /// A 7.0 NAME value is free text with an optional surname between slashes (7.0.18 2 Personal Name), so the
    /// value is written back as it was read: a name with no surname gains no slashes, and text the pieces don't
    /// hold, such as a nickname in quotes, is kept. The names are maximal70.ged's.
    /// </summary>
    /// <param name="nameLine">The NAME line, read and expected back.</param>
    [Theory]
    [InlineData("1 NAME Aka")]
    [InlineData("1 NAME Lt. Cmndr. Joseph \"John\" /de Allen/ jr.")]
    public void Name_value_is_written_back_as_read(string nameLine)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", nameLine);

        Assert.Equal([nameLine], Gedcom7Output.Structure(lines, nameLine));
    }

    /// <summary>
    /// The pieces under a NAME don't replace its value, so the value keeps the nickname in quotes that NICK also
    /// gives, as maximal70.ged's first NAME does.
    /// </summary>
    [Fact]
    public void Name_value_with_pieces_is_written_back_as_read()
    {
        var lines = Gedcom7Output.FromGedcom7(
            files,
            [],
            "0 @I1@ INDI",
            "1 NAME Lt. Cmndr. Joseph \"John\" /de Allen/ jr.",
            "2 NPFX Lt. Cmndr.",
            "2 GIVN Joseph",
            "2 NICK John",
            "2 SPFX de",
            "2 SURN Allen",
            "2 NSFX jr.");

        Assert.Equal(
            ["1 NAME Lt. Cmndr. Joseph \"John\" /de Allen/ jr.", "2 NPFX Lt. Cmndr.", "2 GIVN Joseph", "2 NICK John", "2 SPFX de", "2 SURN Allen", "2 NSFX jr."],
            Gedcom7Output.Structure(lines, "1 NAME Lt. Cmndr. Joseph \"John\" /de Allen/ jr."));
    }

    /// <summary>
    /// The library gives a name made in code its own change date, which 5.5.1's writer puts in a CHAN under the NAME.
    /// 7.0 allows CHAN only under a record (substructures.tsv), so the name is written without it.
    /// </summary>
    [Fact]
    public void Change_date_of_a_name_is_left_out()
    {
        var database = new GedcomDatabase();
        _ = new GedcomIndividualRecord(database, "Smith");

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 NAME unknown /Smith/"], Gedcom7Output.Structure(lines, "1 NAME unknown /Smith/"));
    }

    /// <summary>
    /// A 7.0 name has two slashes, around the surname, or none (grammar.abnf, PersonalName). A single one gets its
    /// pair, and any after the second becomes a space.
    /// </summary>
    /// <param name="name">The 5.5.1 NAME lines, with a bar between lines.</param>
    /// <param name="expected">The 7.0 line.</param>
    [Theory]
    [InlineData("1 NAME Ann/Lee", "1 NAME Ann/Lee/")]
    [InlineData("1 NAME Ann /Lee/ a/k/a Annie", "1 NAME Ann /Lee/ a k a Annie")]
    [InlineData("1 NAME Ann /Lee/|2 ROMN Ann /Li", "2 TRAN Ann /Li/")]
    public void Name_with_an_unpaired_slash_is_written_with_a_pair(string name, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, ["0 @I1@ INDI", .. name.Split('|')]);

        Assert.Contains(expected, lines);
    }
}
