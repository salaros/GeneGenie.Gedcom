// <copyright file="Gedcom7LanguageTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes a language as the BCP 47 tag GEDCOM 7.0 requires, where 5.5.1
/// named it in English.
/// </summary>
public sealed class Gedcom7LanguageTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A submitter's LANG is a language tag in 7.0 (SUBM-LANG is xsd:Language). The names and tags are those of the
    /// official lang.ged, which gives the tag for every language the 5.5.1 specification names, in the same order.
    /// </summary>
    /// <param name="name">The 5.5.1 language name.</param>
    /// <param name="tag">The 7.0 language tag.</param>
    [Theory]
    [InlineData("Afrikaans", "af")]
    [InlineData("Albanian", "sq")]
    [InlineData("Amharic", "am")]
    [InlineData("Anglo-Saxon", "ang")]
    [InlineData("Arabic", "ar")]
    [InlineData("Armenian", "hy")]
    [InlineData("Assamese", "as")]
    [InlineData("Belorusian", "be")]
    [InlineData("Bengali", "bn")]
    [InlineData("Braj", "bra")]
    [InlineData("Bulgarian", "bg")]
    [InlineData("Burmese", "my")]
    [InlineData("Cantonese", "yue")]
    [InlineData("Catalan", "ca")]
    [InlineData("Catalan_Spn", "ca-ES")]
    [InlineData("Church-Slavic", "cu")]
    [InlineData("Czech", "cs")]
    [InlineData("Danish", "da")]
    [InlineData("Dogri", "dgr")]
    [InlineData("Dutch", "nl")]
    [InlineData("English", "en")]
    [InlineData("Esperanto", "eo")]
    [InlineData("Estonian", "et")]
    [InlineData("Faroese", "fo")]
    [InlineData("Finnish", "fi")]
    [InlineData("French", "fr")]
    [InlineData("Georgian", "ka")]
    [InlineData("German", "de")]
    [InlineData("Greek", "el")]
    [InlineData("Gujarati", "gu")]
    [InlineData("Hawaiian", "haw")]
    [InlineData("Hebrew", "he")]
    [InlineData("Hindi", "hi")]
    [InlineData("Hungarian", "hu")]
    [InlineData("Icelandic", "is")]
    [InlineData("Indonesian", "id")]
    [InlineData("Italian", "it")]
    [InlineData("Japanese", "ja")]
    [InlineData("Kannada", "kn")]
    [InlineData("Khmer", "km")]
    [InlineData("Konkani", "kok")]
    [InlineData("Korean", "ko")]
    [InlineData("Lahnda", "lah")]
    [InlineData("Lao", "lo")]
    [InlineData("Latvian", "lv")]
    [InlineData("Lithuanian", "lt")]
    [InlineData("Macedonian", "mk")]
    [InlineData("Maithili", "mai")]
    [InlineData("Malayalam", "ml")]
    [InlineData("Mandrin", "cmn")]
    [InlineData("Manipuri", "mni")]
    [InlineData("Marathi", "mr")]
    [InlineData("Mewari", "mtr")]
    [InlineData("Navaho", "nv")]
    [InlineData("Nepali", "ne")]
    [InlineData("Norwegian", "no")]
    [InlineData("Oriya", "or")]
    [InlineData("Pahari", "him")]
    [InlineData("Pali", "pi")]
    [InlineData("Panjabi", "pa")]
    [InlineData("Persian", "fa")]
    [InlineData("Polish", "pl")]
    [InlineData("Portuguese", "pt")]
    [InlineData("Prakrit", "pra")]
    [InlineData("Pusto", "ps")]
    [InlineData("Rajasthani", "raj")]
    [InlineData("Romanian", "ro")]
    [InlineData("Russian", "ru")]
    [InlineData("Sanskrit", "sa")]
    [InlineData("Serb", "sr")]
    [InlineData("Serbo_Croa", "sh")]
    [InlineData("Slovak", "sk")]
    [InlineData("Slovene", "sl")]
    [InlineData("Spanish", "es")]
    [InlineData("Swedish", "sv")]
    [InlineData("Tagalog", "tl")]
    [InlineData("Tamil", "ta")]
    [InlineData("Telugu", "te")]
    [InlineData("Thai", "th")]
    [InlineData("Tibetan", "bo")]
    [InlineData("Turkish", "tr")]
    [InlineData("Ukrainian", "uk")]
    [InlineData("Urdu", "ur")]
    [InlineData("Vietnamese", "vi")]
    [InlineData("Wendic", "wen")]
    [InlineData("Yiddish", "yi")]
    public void Submitter_language_name_is_written_as_its_tag(string name, string tag)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME Luther", $"1 LANG {name}");

        Assert.Contains($"1 LANG {tag}", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A file may spell a 5.5.1 language name in another case.
    /// </summary>
    [Fact]
    public void Language_name_in_another_case_is_written_as_its_tag()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME Luther", "1 LANG SPANISH");

        Assert.Contains("1 LANG es", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A name 5.5.1 doesn't have can't be written as a tag, so it is written as und, the BCP 47 tag for an
    /// undetermined language.
    /// </summary>
    [Fact]
    public void Submitter_language_name_not_in_the_list_is_written_as_undetermined()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME Luther", "1 LANG Klingon");

        Assert.Contains("1 LANG und", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// LANG has no PHRASE in 7.0, so a name that is written as und is kept in a NOTE under the submitter instead.
    /// </summary>
    [Fact]
    public void Submitter_language_name_not_in_the_list_is_kept_in_a_note()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @U1@ SUBM", "1 NAME Luther", "1 LANG Klingon");

        Assert.Contains("1 NOTE Language: Klingon", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A language tag read from a 7.0 file is already a tag, and is written back as it is.
    /// </summary>
    [Fact]
    public void Gedcom7_submitter_language_tag_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @U1@ SUBM", "1 NAME Luther", "1 LANG ja");

        Assert.Equal(["0 @U1@ SUBM", "1 NAME Luther", "1 LANG ja"], Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// 7.0 gives a submitter any number of LANG (SUBM-LANG is {0:M}), where 5.5.1 allowed 3, so a 7.0 file's fourth
    /// language, as in the official lang.ged, is written back.
    /// </summary>
    [Fact]
    public void Gedcom7_submitter_keeps_every_language()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @U1@ SUBM", "1 NAME Luther", "1 LANG en", "1 LANG ja", "1 LANG es", "1 LANG fr");

        Assert.Equal(["0 @U1@ SUBM", "1 NAME Luther", "1 LANG en", "1 LANG ja", "1 LANG es", "1 LANG fr"], Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }

    /// <summary>
    /// A 7.0 LANG is any BCP 47 Language-Tag (RFC 5646 section 2.1), whose case carries no meaning (section 2.1.1):
    /// a tag in upper case, with a script, region or variant, a private-use tag or a grandfathered tag is written
    /// back as it is, not as und.
    /// </summary>
    /// <param name="tag">The language tag in the 7.0 file.</param>
    [Theory]
    [InlineData("EN")]
    [InlineData("EN-GB")]
    [InlineData("zh-Hant-TW")]
    [InlineData("de-CH-1901")]
    [InlineData("x-klingon")]
    [InlineData("i-klingon")]
    [InlineData("sgn-BE-FR")]
    public void Gedcom7_submitter_language_tag_in_any_form_is_kept(string tag)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @U1@ SUBM", "1 NAME Luther", $"1 LANG {tag}");

        Assert.Contains($"1 LANG {tag}", Gedcom7Output.Structure(lines, "0 @U1@ SUBM"));
    }
}
