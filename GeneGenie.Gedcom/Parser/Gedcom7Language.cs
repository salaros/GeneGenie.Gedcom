// <copyright file="Gedcom7Language.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Gives the BCP 47 language tag that GEDCOM 7.0 writes for a language the library holds, which is a tag when it
/// was read from a 7.0 file and a language name, such as English, when it was read from a 5.5.1 file; and the
/// 5.5.1 language name that 5.5.1 writes for a 7.0 file's tag.
/// </summary>
internal static partial class Gedcom7Language
{
    /// <summary>
    /// The BCP 47 tag for an undetermined language (RFC 5646 section 4.1), written for a language name that has no tag.
    /// </summary>
    public const string Undetermined = "und";

    // The tag for every language the 5.5.1 specification names (LANGUAGE_ID), as FamilySearch's official 7.0 test
    // file lang.ged gives them. 5.5.1 spells Mandarin Mandrin.
    private static readonly Dictionary<string, string> Gedcom551Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Afrikaans"] = "af",
        ["Albanian"] = "sq",
        ["Amharic"] = "am",
        ["Anglo-Saxon"] = "ang",
        ["Arabic"] = "ar",
        ["Armenian"] = "hy",
        ["Assamese"] = "as",
        ["Belorusian"] = "be",
        ["Bengali"] = "bn",
        ["Braj"] = "bra",
        ["Bulgarian"] = "bg",
        ["Burmese"] = "my",
        ["Cantonese"] = "yue",
        ["Catalan"] = "ca",
        ["Catalan_Spn"] = "ca-ES",
        ["Church-Slavic"] = "cu",
        ["Czech"] = "cs",
        ["Danish"] = "da",
        ["Dogri"] = "dgr",
        ["Dutch"] = "nl",
        ["English"] = "en",
        ["Esperanto"] = "eo",
        ["Estonian"] = "et",
        ["Faroese"] = "fo",
        ["Finnish"] = "fi",
        ["French"] = "fr",
        ["Georgian"] = "ka",
        ["German"] = "de",
        ["Greek"] = "el",
        ["Gujarati"] = "gu",
        ["Hawaiian"] = "haw",
        ["Hebrew"] = "he",
        ["Hindi"] = "hi",
        ["Hungarian"] = "hu",
        ["Icelandic"] = "is",
        ["Indonesian"] = "id",
        ["Italian"] = "it",
        ["Japanese"] = "ja",
        ["Kannada"] = "kn",
        ["Khmer"] = "km",
        ["Konkani"] = "kok",
        ["Korean"] = "ko",
        ["Lahnda"] = "lah",
        ["Lao"] = "lo",
        ["Latvian"] = "lv",
        ["Lithuanian"] = "lt",
        ["Macedonian"] = "mk",
        ["Maithili"] = "mai",
        ["Malayalam"] = "ml",
        ["Mandrin"] = "cmn",
        ["Manipuri"] = "mni",
        ["Marathi"] = "mr",
        ["Mewari"] = "mtr",
        ["Navaho"] = "nv",
        ["Nepali"] = "ne",
        ["Norwegian"] = "no",
        ["Oriya"] = "or",
        ["Pahari"] = "him",
        ["Pali"] = "pi",
        ["Panjabi"] = "pa",
        ["Persian"] = "fa",
        ["Polish"] = "pl",
        ["Portuguese"] = "pt",
        ["Prakrit"] = "pra",
        ["Pusto"] = "ps",
        ["Rajasthani"] = "raj",
        ["Romanian"] = "ro",
        ["Russian"] = "ru",
        ["Sanskrit"] = "sa",
        ["Serb"] = "sr",
        ["Serbo_Croa"] = "sh",
        ["Slovak"] = "sk",
        ["Slovene"] = "sl",
        ["Spanish"] = "es",
        ["Swedish"] = "sv",
        ["Tagalog"] = "tl",
        ["Tamil"] = "ta",
        ["Telugu"] = "te",
        ["Thai"] = "th",
        ["Tibetan"] = "bo",
        ["Turkish"] = "tr",
        ["Ukrainian"] = "uk",
        ["Urdu"] = "ur",
        ["Vietnamese"] = "vi",
        ["Wendic"] = "wen",
        ["Yiddish"] = "yi",
    };

    // The 5.5.1 language name for each tag in the table above.
    private static readonly Dictionary<string, string> Gedcom551LanguageNames =
        Gedcom551Languages.ToDictionary(language => language.Value, language => language.Key, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gives the language tag for a language.
    /// </summary>
    /// <param name="language">A language tag, such as en-US, or a GEDCOM 5.5.1 language name, such as English.</param>
    /// <returns>
    /// The language tag; <see cref="Undetermined"/> for a name that is neither a 5.5.1 language name nor a tag; or
    /// <c>null</c> when there is no language.
    /// </returns>
    public static string ToLanguageTag(string language)
    {
        var trimmed = language?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return null;
        }

        if (Gedcom551Languages.TryGetValue(trimmed, out var tag))
        {
            return tag;
        }

        return LanguageTag().IsMatch(trimmed) ? trimmed : Undetermined;
    }

    /// <summary>
    /// Gives the GEDCOM 5.5.1 language name (LANGUAGE_ID) for a language tag, for writing a GEDCOM 7.0 file's
    /// language to 5.5.1: the name for the whole tag, such as Catalan_Spn for ca-ES, or else for its language
    /// subtag, such as English for en-US.
    /// </summary>
    /// <param name="language">A language tag, such as en-US, or a 5.5.1 language name, which is given back.</param>
    /// <returns>The 5.5.1 language name, or <c>null</c> when 5.5.1 names no such language, as for und.</returns>
    public static string ToLanguageName(string language)
    {
        var trimmed = language?.Trim() ?? string.Empty;

        if (Gedcom551Languages.ContainsKey(trimmed))
        {
            return trimmed;
        }

        if (Gedcom551LanguageNames.TryGetValue(trimmed, out var name))
        {
            return name;
        }

        var languageSubtag = trimmed.Split('-')[0];

        return Gedcom551LanguageNames.GetValueOrDefault(languageSubtag);
    }

    // A BCP 47 Language-Tag (RFC 5646 section 2.1) in any case, since case carries no meaning (section 2.1.1): a
    // language subtag of two or three letters, then subtags of one to eight letters and digits; a private-use tag
    // (x-...); or an irregular grandfathered tag (i-...). A 4 letter language subtag is reserved and none of 5 to 8
    // letters has been registered, so a word such as Klingon isn't taken for a tag. A 5.5.1 language name is looked
    // up in the table first, so a short one such as Lao is written as its tag.
    [GeneratedRegex("^(?:[a-z]{2,3}(?:-[a-z0-9]{1,8})*|x(?:-[a-z0-9]{1,8})+|i-[a-z]{3,8})$", RegexOptions.IgnoreCase)]
    private static partial Regex LanguageTag();
}
