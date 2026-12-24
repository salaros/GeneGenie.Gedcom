// <copyright file="Gedcom7Enumerations.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Writes the payload of every GEDCOM 7.0 structure whose payload is an enumeration (enumerations.tsv) as a value
/// of its enumeration set (enumerationsets.tsv), where 5.5.1 had free text or other spellings.
/// </summary>
internal static partial class Gedcom7Enumerations
{
    private const string GenericEvent = "EVEN";
    private const string Other = "OTHER";

    // The names the migration guide maps to ROLE values (RELA: Witness becomes WITN).
    private static readonly Dictionary<string, string> RoleNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Child"] = "CHIL",
        ["Father"] = "FATH",
        ["Godparent"] = "GODP",
        ["Husband"] = "HUSB",
        ["Mother"] = "MOTH",
        ["Neighbor"] = "NGHBR",
        ["Neighbour"] = "NGHBR",
        ["Spouse"] = "SPOU",
        ["Witness"] = "WITN",
    };

    // Each GEDCOM 7.0 role in words, which 5.5.1 writes as free text (ASSOCIATION_STRUCTURE's RELA) or a bracketed
    // descriptor (ROLE_IN_EVENT), and which the 7.0 writer reads back as the same role, by its name or by RoleNames.
    private static readonly Dictionary<string, string> RoleWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CHIL"] = "Child",
        ["CLERGY"] = "Clergy",
        ["FATH"] = "Father",
        ["FRIEND"] = "Friend",
        ["GODP"] = "Godparent",
        ["HUSB"] = "Husband",
        ["MOTH"] = "Mother",
        ["MULTIPLE"] = "Multiple",
        ["NGHBR"] = "Neighbor",
        ["OFFICIATOR"] = "Officiator",
        ["PARENT"] = "Parent",
        ["SPOU"] = "Spouse",
        ["WIFE"] = "Wife",
        ["WITN"] = "Witness",
        [Other] = "Other",
    };

    // The two ordinance statuses 7.0 renamed (migration guide, Ordinance Status Values).
    private static readonly Dictionary<string, string> OrdinanceStatusNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DNS/CAN"] = "DNS_CAN",
        ["PRE-1970"] = "PRE_1970",
    };

    // MacFamilyTree's tag for a civil marriage, which a family has as a MARR in 7.0.
    private static readonly Dictionary<string, string> EventNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["MRCI"] = "MARR",
    };

    private static readonly string[] Events =
    [
        "ADOP", "BAPM", "BARM", "BASM", "BIRT", "BLES", "BURI", "CENS", "CHR", "CHRA", "CONF", "CREM", "DEAT", "EMIG",
        "FCOM", "GRAD", "IMMI", "NATU", "ORDN", "PROB", "RETI", "WILL", "ANUL", "DIV", "DIVF", "ENGA", "MARB", "MARC",
        "MARL", "MARR", "MARS",
    ];

    private static readonly string[] EventsAndAttributes =
    [
        .. Events, "NCHI", "RESI", "FACT", "EVEN", "CAST", "DSCR", "EDUC", "IDNO", "NATI", "NMR", "OCCU", "PROP", "RELI",
        "SSN", "TITL",
    ];

    // The sets, from enumerationsets.tsv. A set with OTHER writes a value it doesn't have as OTHER with a PHRASE.
    // ADOP and the event a citation is cited from have no OTHER, but have a PHRASE, so they write BOTH and
    // EVEN, a generic event. A citation's EVEN holds one event type, so a
    // 5.5.1 list there is written as its first event type. SEX follows the migration guide (SEX
    // Values), and the events a source recorded have EVEN for one 7.0 doesn't have, with no PHRASE under either, so a
    // NOTE beside them has the text. The other sets without OTHER have no PHRASE either, so their structure is replaced by
    // a NOTE.
    private static readonly Enumeration Adoptions = new(["HUSB", "WIFE", "BOTH"], "BOTH");
    private static readonly Enumeration CitedEvents = new(EventsAndAttributes, GenericEvent) { Renames = EventNames, TakesFirstOfList = true };
    private static readonly Enumeration ChildStatuses = new(["CHALLENGED", "DISPROVEN", "PROVEN"], Unlisted: null);
    private static readonly Enumeration EventsNotHappened = new(Events, Unlisted: null);
    private static readonly Enumeration Media = new(
        ["AUDIO", "BOOK", "CARD", "ELECTRONIC", "FICHE", "FILM", "MAGAZINE", "MANUSCRIPT", "MAP", "NEWSPAPER", "PHOTO", "TOMBSTONE", "VIDEO", Other],
        Other);

    private static readonly Enumeration NameTypes = new(["AKA", "BIRTH", "IMMIGRANT", "MAIDEN", "MARRIED", "PROFESSIONAL", Other], Other);
    private static readonly Enumeration OrdinanceStatuses = new(
        ["BIC", "CANCELED", "CHILD", "COMPLETED", "EXCLUDED", "DNS", "DNS_CAN", "INFANT", "PRE_1970", "STILLBORN", "SUBMITTED", "UNCLEARED"],
        Unlisted: null)
    {
        Renames = OrdinanceStatusNames,
        NoteLabel = "Status",
    };

    private static readonly Enumeration Pedigrees = new(["ADOPTED", "BIRTH", "FOSTER", "SEALING", Other], Other);
    private static readonly Enumeration Qualities = new(["0", "1", "2", "3"], Unlisted: null);
    private static readonly Enumeration RecordedEvents = new(EventsAndAttributes, GenericEvent)
    {
        IsList = true,
        IsNotedBeside = true,
        NoteLabel = "Events",
        Renames = EventNames,
    };

    private static readonly Enumeration Restrictions = new(["CONFIDENTIAL", "LOCKED", "PRIVACY"], Unlisted: null) { IsList = true };
    private static readonly Enumeration Roles = new(
        ["CHIL", "CLERGY", "FATH", "FRIEND", "GODP", "HUSB", "MOTH", "MULTIPLE", "NGHBR", "OFFICIATOR", "PARENT", "SPOU", "WIFE", "WITN", Other],
        Other)
    {
        Renames = RoleNames,
    };

    private static readonly Enumeration Sexes = new(["M", "F", "X", "U"], "U") { ByFirstLetter = true, IsNotedBeside = true, NoteLabel = "Sex" };

    /// <summary>
    /// Gives a GEDCOM 7.0 role in words, such as Witness for WITN, for writing it to GEDCOM 5.5.1, which has no
    /// such code.
    /// </summary>
    /// <param name="role">The role, such as WITN.</param>
    /// <returns>The role in words, or null if it isn't a 7.0 role.</returns>
    public static string RoleInWords(string role)
    {
        return RoleWords.GetValueOrDefault(role?.Trim() ?? string.Empty);
    }

    /// <summary>
    /// Tells whether a tag is one of the events of an individual or a family, whose payload is Y or nothing in 7.0
    /// (payloads.tsv: Y|&lt;NULL&gt;).
    /// </summary>
    /// <param name="tag">The tag of a substructure of an individual or a family.</param>
    /// <returns>True if the tag is an event's.</returns>
    public static bool IsEvent(string tag)
    {
        return Events.Contains(tag);
    }

    /// <summary>
    /// Tells whether an enumeration value is an extension tag, such as <c>_STEP</c>, which 7.0 allows in every
    /// enumeration: "Payload values that match production <c>extTag</c> are always permitted" (gedcom-2-data-types.md,
    /// Enumeration).
    /// </summary>
    /// <param name="value">The value, without spaces around it.</param>
    /// <returns>True if the value is an extension tag.</returns>
    public static bool IsExtensionValue(string value)
    {
        return value != null && ExtensionTag().IsMatch(value);
    }

    /// <summary>
    /// Writes the enumeration payloads of a structure's substructures as 7.0 values.
    /// </summary>
    /// <param name="parent">The structure, whose substructures are changed or replaced in place.</param>
    public static void Migrate(Gedcom7Node parent)
    {
        for (var i = 0; i < parent.Children.Count; i++)
        {
            var set = SetOf(parent.Tag, parent.Children[i].Tag);

            if (set != null)
            {
                var text = parent.Children[i].Payload;
                parent.Children[i] = set.Migrate(parent.Children[i]);
                var note = set.NoteBeside(text);

                if (note != null)
                {
                    i++;
                    parent.Children.Insert(i, note);
                }
            }
        }
    }

    // The set a structure's payload is from (enumerations.tsv), by the structure's tag and the tag it is under.
    private static Enumeration SetOf(string parentTag, string tag)
    {
        return (parentTag, tag) switch
        {
            ("FAMC", "ADOP") => Adoptions,
            ("FAMC", "STAT") => ChildStatuses,
            ("BAPL" or "CONL" or "ENDL" or "INIL" or "SLGC" or "SLGS", "STAT") => OrdinanceStatuses,
            ("INDI" or "FAM", "NO") => EventsNotHappened,
            ("INDI", "SEX") => Sexes,
            ("NAME", "TYPE") => NameTypes,
            ("SOUR", "EVEN") => CitedEvents,
            ("DATA", "EVEN") => RecordedEvents,
            (_, "MEDI") => Media,
            (_, "PEDI") => Pedigrees,
            (_, "QUAY") => Qualities,
            (_, "RESN") => Restrictions,
            (_, "ROLE") => Roles,
            _ => null,
        };
    }

    // An extension tag is a valid value of any set (gedcom-2-data-types.md, Enumeration).
    [GeneratedRegex("^_[A-Z0-9_]+$")]
    private static partial Regex ExtensionTag();

    /// <summary>
    /// An enumeration set, and what is written for a value it doesn't have.
    /// </summary>
    /// <param name="Values">The set's values.</param>
    /// <param name="Unlisted">
    /// The value written, with the 5.5.1 text in a PHRASE, for a value the set doesn't have; <c>null</c> to replace
    /// the structure with a NOTE holding the text.
    /// </param>
    private sealed record Enumeration(string[] Values, string Unlisted)
    {
        /// <summary>
        /// Gets the 5.5.1 names of values, which the migration guide maps to the 7.0 values.
        /// </summary>
        public Dictionary<string, string> Renames { get; init; } = [];

        /// <summary>
        /// Gets a value indicating whether the payload is a list of values with commas between them (type-List#Enum).
        /// </summary>
        public bool IsList { get; init; }

        /// <summary>
        /// Gets a value indicating whether a 5.5.1 list of values, where 7.0 has one value (type-Enum), is written as
        /// the first value in the list that the set has, with the whole list in a PHRASE.
        /// </summary>
        public bool TakesFirstOfList { get; init; }

        /// <summary>
        /// Gets a value indicating whether a value the set doesn't have is written as its first letter when the set
        /// has that letter, and with no PHRASE, as the migration guide says for SEX.
        /// </summary>
        public bool ByFirstLetter { get; init; }

        /// <summary>
        /// Gets a value indicating whether the values the set doesn't have go in a NOTE beside the structure, which keeps
        /// the others and what is under it, as it may have no PHRASE.
        /// </summary>
        public bool IsNotedBeside { get; init; }

        /// <summary>
        /// Gets what the NOTE that replaces the structure, or is beside it, says the text is, such as Status for <c>NOTE Status:
        /// Cleared</c>, so the text keeps its meaning; <c>null</c> to write the text alone.
        /// </summary>
        public string NoteLabel { get; init; }

        /// <summary>
        /// Writes a structure's payload as a value of the set.
        /// </summary>
        /// <param name="structure">The structure.</param>
        /// <returns>The structure, or the NOTE that replaces it.</returns>
        public Gedcom7Node Migrate(Gedcom7Node structure)
        {
            var text = structure.Payload.Trim();
            var values = IsList ? Items(text) : [text];

            // An enumeration has no empty value (grammar.abnf, Enum), and one can't be made up for the lines under the structure,
            // such as DATA.EVEN's DATE, except for EVEN, an event of any kind.
            if (values.All(value => value.Length == 0))
            {
                structure.Payload = Unlisted == GenericEvent ? GenericEvent : string.Empty;
                structure.Tag = Unlisted == GenericEvent ? structure.Tag : GedcomCustomTag.ExtensionTag(structure.Tag);
                return structure;
            }

            var migrated = values.Select(Value).ToList();

            if (!migrated.Contains(null))
            {
                structure.Payload = string.Join(", ", migrated.Distinct(StringComparer.Ordinal));
                return structure;
            }

            if (IsNotedBeside)
            {
                structure.Payload = string.Join(", ", migrated.Where(value => value != null).DefaultIfEmpty(Unlisted).Distinct(StringComparer.Ordinal));
                return structure;
            }

            var description = Description(text);
            var firstOfList = TakesFirstOfList ? Items(text).Select(Value).FirstOrDefault(value => value != null) : null;

            if (firstOfList == null && Unlisted == null)
            {
                return structure.ToNote(NoteLabel == null ? description : $"{NoteLabel}: {description}");
            }

            structure.Payload = firstOfList ?? Unlisted;
            structure.AddPhrase(description);
            return structure;
        }

        /// <summary>
        /// Gives the NOTE to put beside a structure, with the values that the set doesn't have.
        /// </summary>
        /// <param name="payload">The structure's payload as it was read.</param>
        /// <returns>The NOTE, or null when the set has every value or its structure has no NOTE beside it.</returns>
        public Gedcom7Node NoteBeside(string payload)
        {
            var values = IsList ? Items(payload) : [payload.Trim()];
            var unlisted = values.Where(value => value.Length > 0 && Value(value) == null).ToList();
            return IsNotedBeside && unlisted.Count > 0 ? new Gedcom7Node("NOTE", $"{NoteLabel}: {string.Join(", ", unlisted)}") : null;
        }

        private static string[] Items(string list)
        {
            return list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        }

        // 5.5.1 writes a role that isn't one of its own as a descriptor in brackets (ROLE_IN_EVENT). The brackets
        // are its syntax, not part of the text.
        private static string Description(string text)
        {
            return text.Length > 2 && text[0] == '(' && text[^1] == ')' ? text[1..^1].Trim() : text;
        }

        private string Value(string text)
        {
            if (IsExtensionValue(text))
            {
                return text;
            }

            var description = Description(text);
            var folded = description.ToUpperInvariant();

            if (Values.Contains(folded))
            {
                return folded;
            }

            if (Renames.TryGetValue(description, out var renamed))
            {
                return renamed;
            }

            return ByFirstLetter && folded.Length > 0 && Values.Contains(folded[..1]) ? folded[..1] : null;
        }
    }
}
