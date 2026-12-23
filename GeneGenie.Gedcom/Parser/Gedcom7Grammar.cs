// <copyright file="Gedcom7Grammar.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Which structures GEDCOM 7.0.18 has under which, and how many (its substructures.tsv, cardinalities.tsv and payloads.tsv).
/// The library keeps lines from a 5.5.1 file that 7.0 has no place for, and 7.0 prohibits "a record or substructure of a
/// standard structure using a tag matching production stdTag that is not defined in this document" and "any substructure with
/// cardinality {0:1} appearing more than once" (gedcom-1-hierarchical-container-format.md, Extensions), so those become
/// extension structures.
/// </summary>
internal static partial class Gedcom7Grammar
{
    // Each group of structure types with the same substructures, and those: the tag, the type if its name isn't the tag, and
    // a star where there may be more than one.
    private static readonly (string Types, string Substructures)[] Groups =
    [
        ("ADDR",
            "ADR1 ADR2 ADR3 CITY CTRY POST STAE"),
        ("ADOP",
            "ADDR AGE AGNC ASSO* CAUS DATE EMAIL* FAMC=ADOP-FAMC FAX* NOTE* OBJE* PHON* PLAC RELI RESN SDATE SNOTE* "
            + "SOUR* TYPE UID* WWW*"),
        ("ADOP-FAMC",
            "ADOP=FAMC-ADOP"),
        ("AGE ALIA CHIL DATA-EVEN-DATE FAM-HUSB FAM-WIFE FAMC-ADOP FAMC-STAT MEDI NAME-TYPE NO-DATE PEDI ROLE",
            "PHRASE"),
        ("ANUL DIV DIVF ENGA FAM-CENS FAM-EVEN FAM-FACT FAM-NCHI FAM-RESI MARB MARC MARL MARR MARS",
            "ADDR AGNC ASSO* CAUS DATE EMAIL* FAX* HUSB NOTE* OBJE* PHON* PLAC RELI RESN SDATE SNOTE* SOUR* TYPE UID* "
            + "WIFE WWW*"),
        ("ASSO",
            "NOTE* PHRASE ROLE SNOTE* SOUR*"),
        ("BAPL CONL ENDL INIL SLGS",
            "DATE NOTE* PLAC SNOTE* SOUR* STAT=ord-STAT TEMP"),
        ("BAPM BARM BASM BLES BURI CAST CHRA CONF CREM DEAT DSCR EDUC EMIG FCOM GRAD IDNO IMMI INDI-CENS INDI-EVEN "
            + "INDI-FACT INDI-NCHI INDI-RELI INDI-RESI INDI-TITL NATI NATU NMR OCCU ORDN PROB PROP RETI SSN WILL",
            "ADDR AGE AGNC ASSO* CAUS DATE EMAIL* FAX* NOTE* OBJE* PHON* PLAC RELI RESN SDATE SNOTE* SOUR* TYPE UID* "
            + "WWW*"),
        ("BIRT CHR",
            "ADDR AGE AGNC ASSO* CAUS DATE EMAIL* FAMC FAX* NOTE* OBJE* PHON* PLAC RELI RESN SDATE SNOTE* SOUR* TYPE "
            + "UID* WWW*"),
        ("CALN FORM",
            "MEDI"),
        ("CHAN",
            "DATE=DATE-exact NOTE* SNOTE*"),
        ("CORP",
            "ADDR EMAIL* FAX* PHON* WWW*"),
        ("CREA ord-STAT",
            "DATE=DATE-exact"),
        ("CROP",
            "HEIGHT LEFT TOP WIDTH"),
        ("DATA",
            "AGNC EVEN=DATA-EVEN* NOTE* SNOTE*"),
        ("DATA-EVEN",
            "DATE=DATA-EVEN-DATE PLAC"),
        ("DATE SDATE",
            "PHRASE TIME"),
        ("DATE-exact HEAD-DATE",
            "TIME"),
        ("EXID",
            "TYPE=EXID-TYPE"),
        ("FAMS",
            "NOTE* SNOTE*"),
        ("FILE",
            "FORM TITL TRAN=FILE-TRAN*"),
        ("FILE-TRAN",
            "FORM"),
        ("GEDC",
            "VERS=GEDC-VERS"),
        ("HEAD",
            "COPR DATE=HEAD-DATE DEST GEDC LANG=HEAD-LANG NOTE PLAC=HEAD-PLAC SCHMA SNOTE SOUR=HEAD-SOUR SUBM"),
        ("HEAD-PLAC",
            "FORM=HEAD-PLAC-FORM"),
        ("HEAD-SOUR",
            "CORP DATA=HEAD-SOUR-DATA NAME VERS"),
        ("HEAD-SOUR-DATA",
            "COPR DATE=DATE-exact"),
        ("HUSB WIFE",
            "AGE"),
        ("INDI-FAMC",
            "NOTE* PEDI SNOTE* STAT=FAMC-STAT"),
        ("INDI-NAME",
            "GIVN* NICK* NOTE* NPFX* NSFX* SNOTE* SOUR* SPFX* SURN* TRAN=NAME-TRAN* TYPE=NAME-TYPE"),
        ("MAP",
            "LATI LONG"),
        ("NAME-TRAN",
            "GIVN* LANG NICK* NPFX* NSFX* SPFX* SURN*"),
        ("NO",
            "DATE=NO-DATE NOTE* SNOTE* SOUR*"),
        ("NOTE",
            "LANG MIME SOUR* TRAN=NOTE-TRAN*"),
        ("NOTE-TRAN TEXT",
            "LANG MIME"),
        ("OBJE",
            "CROP TITL"),
        ("PLAC",
            "EXID* FORM=PLAC-FORM LANG MAP NOTE* SNOTE* TRAN=PLAC-TRAN*"),
        ("PLAC-TRAN",
            "LANG"),
        ("REFN",
            "TYPE"),
        ("REPO",
            "CALN* NOTE* SNOTE*"),
        ("SCHMA",
            "TAG*"),
        ("SLGC",
            "DATE FAMC NOTE* PLAC SNOTE* SOUR* STAT=ord-STAT TEMP"),
        ("SOUR",
            "DATA=SOUR-DATA EVEN=SOUR-EVEN NOTE* OBJE* PAGE QUAY SNOTE*"),
        ("SOUR-DATA",
            "DATE TEXT*"),
        ("SOUR-EVEN",
            "PHRASE ROLE"),
        ("record-FAM",
            "ANUL* ASSO* CENS=FAM-CENS* CHAN CHIL* CREA DIV* DIVF* ENGA* EVEN=FAM-EVEN* EXID* FACT=FAM-FACT* "
            + "HUSB=FAM-HUSB MARB* MARC* MARL* MARR* MARS* NCHI=FAM-NCHI* NO* NOTE* OBJE* REFN* RESI=FAM-RESI* RESN "
            + "SLGS* SNOTE* SOUR* SUBM* UID* WIFE=FAM-WIFE"),
        ("record-INDI",
            "ADOP* ALIA* ANCI* ASSO* BAPL* BAPM* BARM* BASM* BIRT* BLES* BURI* CAST* CENS=INDI-CENS* CHAN CHR* CHRA* "
            + "CONF* CONL* CREA CREM* DEAT* DESI* DSCR* EDUC* EMIG* ENDL* EVEN=INDI-EVEN* EXID* FACT=INDI-FACT* "
            + "FAMC=INDI-FAMC* FAMS* FCOM* GRAD* IDNO* IMMI* INIL* NAME=INDI-NAME* NATI* NATU* NCHI=INDI-NCHI* NMR* NO* "
            + "NOTE* OBJE* OCCU* ORDN* PROB* PROP* REFN* RELI=INDI-RELI* RESI=INDI-RESI* RESN RETI* SEX SLGC* SNOTE* "
            + "SOUR* SSN* SUBM* TITL=INDI-TITL* UID* WILL*"),
        ("record-OBJE",
            "CHAN CREA EXID* FILE* NOTE* REFN* RESN SNOTE* SOUR* UID*"),
        ("record-REPO",
            "ADDR CHAN CREA EMAIL* EXID* FAX* NAME NOTE* PHON* REFN* SNOTE* UID* WWW*"),
        ("record-SNOTE",
            "CHAN CREA EXID* LANG MIME REFN* SOUR* TRAN=NOTE-TRAN* UID*"),
        ("record-SOUR",
            "ABBR AUTH CHAN CREA DATA EXID* NOTE* OBJE* PUBL REFN* REPO* SNOTE* TEXT TITL UID*"),
        ("record-SUBM",
            "ADDR CHAN CREA EMAIL* EXID* FAX* LANG=SUBM-LANG* NAME NOTE* OBJE* PHON* REFN* SNOTE* UID* WWW*"),
    ];

    private const string RecordTypes = "https://gedcom.io/terms/v7/record-";

    // The substructures that 7.0 requires (cardinalities.tsv), after the type of the structure they are under.
    private static readonly HashSet<string> RequiredSubstructures =
    [
        "ASSO ROLE", "CHAN DATE", "CREA DATE", "FAM-EVEN TYPE", "FAM-FACT TYPE", "FILE FORM", "FILE-TRAN FORM", "GEDC VERS", "HEAD GEDC", "HEAD-PLAC FORM",
        "HUSB AGE", "IDNO TYPE", "INDI-EVEN TYPE", "INDI-FACT TYPE", "MAP LATI", "MAP LONG", "NAME-TRAN LANG", "PLAC-TRAN LANG", "SLGC FAMC", "WIFE AGE",
        "ord-STAT DATE", "record-OBJE FILE", "record-REPO NAME", "record-SUBM NAME",
    ];

    // The tags 7.0 doesn't have, or not in every place 5.5.1 programs write them, that Gedcom7Migration writes another way.
    private static readonly HashSet<string> MigratedTags = ["AFN", "FONE", "MRCI", "NMR", "PHRASE", "QUAY", "RELA", "RFN", "RIN", "ROMN"];

    // The structure types whose payload is a pointer, with the tag of the records they point to (payloads.tsv).
    private static readonly Dictionary<string, string> PointerTargets = new(StringComparer.Ordinal)
    {
        ["ADOP-FAMC"] = "FAM",
        ["ALIA"] = "INDI",
        ["ANCI"] = "SUBM",
        ["ASSO"] = "INDI",
        ["CHIL"] = "INDI",
        ["DESI"] = "SUBM",
        ["FAM-HUSB"] = "INDI",
        ["FAM-WIFE"] = "INDI",
        ["FAMC"] = "FAM",
        ["FAMS"] = "FAM",
        ["INDI-FAMC"] = "FAM",
        ["OBJE"] = "OBJE",
        ["REPO"] = "REPO",
        ["SNOTE"] = "SNOTE",
        ["SOUR"] = "SOUR",
        ["SUBM"] = "SUBM",
    };

    // The structure types that have no payload (payloads.tsv).
    private static readonly HashSet<string> TypesWithoutPayload =
    [
        "BAPL", "CHAN", "CONL", "CREA", "CROP", "DATA", "ENDL", "GEDC", "HEAD-PLAC", "HUSB", "INIL", "MAP", "SCHMA", "SLGC", "SLGS", "SOUR-DATA", "WIFE",
    ];

    private static readonly Dictionary<string, Dictionary<string, (string Type, bool IsRepeatable)>> SubstructuresByType = Groups
        .SelectMany(group => group.Types.Split(' ').Select(type => (Type: type, Substructures: group.Substructures.Split(' ').ToDictionary(Tag, TypeAndCardinality))))
        .ToDictionary(type => type.Type, type => type.Substructures, StringComparer.Ordinal);

    /// <summary>
    /// Gives, in place, each structure that 7.0 doesn't have where it is an extension tag, such as <c>_FOO</c> for FOO.
    /// So is one that points to another kind of record than 7.0 has there, and one without what 7.0 requires under it, such
    /// as a MAP with no coordinates. What is under an extension structure is left alone, as the extension defines it, but
    /// for the characters of its tags.
    /// </summary>
    /// <param name="header">The header.</param>
    /// <param name="records">The records.</param>
    public static void MakeValid(Gedcom7Node header, List<Gedcom7Node> records)
    {
        // A file may write a standard record under a tag of its own, which its SCHMA gives the record type of
        // (gedcom-1-hierarchical-container-format.md, Extensions).
        var standardTags = header.Children.Where(child => child.Tag == "SCHMA")
            .SelectMany(schema => schema.Children)
            .Select(definition => definition.Payload.Split(' ', 2))
            .Where(definition => definition.Length > 1 && definition[1].StartsWith(RecordTypes, StringComparison.Ordinal))
            .DistinctBy(definition => definition[0])
            .ToDictionary(definition => definition[0], definition => definition[1][RecordTypes.Length..], StringComparer.Ordinal);

        var tags = RecordTags(records).ToDictionary(record => record.Key, record => standardTags.GetValueOrDefault(record.Value, record.Value), StringComparer.Ordinal);

        // The writer leaves out the header lines that only 5.5.1 has, such as CHAR.
        MakeValid(header, "HEAD", tags, isLeavingUnknown: true);

        foreach (var record in records.Where(record => !record.Tag.StartsWith('_')))
        {
            var type = $"record-{record.Tag}";

            if (SubstructuresByType.ContainsKey(type))
            {
                MakeValid(record, type, tags, isLeavingUnknown: false);
            }
            else
            {
                record.Tag = GedcomCustomTag.ExtensionTag(record.Tag);
            }
        }

        foreach (var structure in records.Prepend(header))
        {
            MakeTagsValid(structure);
        }
    }

    /// <summary>
    /// Gives the 7.0 tag of each record that has an id.
    /// </summary>
    /// <param name="records">The records.</param>
    /// <returns>The tags, by the pointer to the record.</returns>
    public static Dictionary<string, string> RecordTags(List<Gedcom7Node> records)
    {
        return records.Where(record => record.Xref.Length > 0)
            .DistinctBy(record => record.Xref)
            .ToDictionary(record => $"@{record.Xref}@", record => record.Tag == "NOTE" ? "SNOTE" : record.Tag, StringComparer.Ordinal);
    }

    /// <summary>
    /// Makes each structure that 7.0 doesn't have where it is an extension structure, in place, before the record's lines
    /// are written as 7.0 has them: one with a tag 7.0 doesn't have there, a second where it has one, and one with text
    /// where it has a pointer. It then keeps its text and lines as read, as an extension structure's aren't changed.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="recordTags">The tag of each record, by the pointer to it.</param>
    /// <param name="isReadFromGedcom7">Whether the record is from a 7.0 file, whose dates are written as read.</param>
    public static void SetAsideMisfits(Gedcom7Node record, IReadOnlyDictionary<string, string> recordTags, bool isReadFromGedcom7)
    {
        SetAsideMisfits(record, $"record-{record.Tag}", recordTags, isReadFromGedcom7);
    }

    /// <summary>
    /// Gives the substructures of a structure type.
    /// </summary>
    /// <param name="type">The type, as the end of its URI, such as <c>record-INDI</c>.</param>
    /// <returns>The type of the substructure with each tag, and whether there may be more than one.</returns>
    internal static IReadOnlyDictionary<string, (string Type, bool IsRepeatable)> SubstructuresOf(string type)
    {
        return SubstructuresByType.GetValueOrDefault(type) ?? [];
    }

    /// <summary>
    /// Checks whether 7.0 requires a substructure.
    /// </summary>
    /// <param name="type">The type of the structure, as the end of its URI, such as <c>MAP</c>.</param>
    /// <param name="tag">The substructure's tag.</param>
    /// <returns>True if there must be one.</returns>
    internal static bool IsRequired(string type, string tag)
    {
        return RequiredSubstructures.Contains($"{type} {tag}");
    }

    /// <summary>
    /// Gives the tag of the records a structure type points to.
    /// </summary>
    /// <param name="type">The type, as the end of its URI, such as <c>FAM-HUSB</c>.</param>
    /// <returns>The tag, such as INDI, or null if the type's payload isn't a pointer.</returns>
    internal static string PointerTarget(string type)
    {
        return PointerTargets.GetValueOrDefault(type);
    }

    /// <summary>
    /// Checks whether a structure type has a payload.
    /// </summary>
    /// <param name="type">The type, as the end of its URI, such as <c>MAP</c>.</param>
    /// <returns>False if it only has substructures.</returns>
    internal static bool HasPayload(string type)
    {
        return !TypesWithoutPayload.Contains(type);
    }

    private static void SetAsideMisfits(Gedcom7Node node, string type, IReadOnlyDictionary<string, string> recordTags, bool isReadFromGedcom7)
    {
        var substructures = SubstructuresOf(type);

        // Where 7.0 has one, the first that it can hold stays, one that points to nothing only if there is no other.
        var onlyOnes = node.Children
            .Where(child => substructures.TryGetValue(child.Tag, out var substructure) && !substructure.IsRepeatable && !IsTextForPointer(child, substructure.Type))
            .GroupBy(child => child.Tag)
            .Select(sameTag => sameTag
                .OrderBy(child => CanStay(child, substructures[child.Tag].Type, recordTags, isReadFromGedcom7) ? 0 : 2)
                .ThenBy(child => Gedcom7Node.IsVoid(child) ? 1 : 0)
                .First())
            .ToHashSet();

        foreach (var child in node.Children)
        {
            if (!substructures.TryGetValue(child.Tag, out var substructure))
            {
                child.Tag = IsMigrated(child, type) ? child.Tag : GedcomCustomTag.ExtensionTag(child.Tag);
                continue;
            }

            if (IsTextForPointer(child, substructure.Type) || !(substructure.IsRepeatable || onlyOnes.Contains(child)))
            {
                child.Tag = GedcomCustomTag.ExtensionTag(child.Tag);
            }
            else
            {
                SetAsideMisfits(child, substructure.Type, recordTags, isReadFromGedcom7);
            }
        }
    }

    // A number in the place of a record's own becomes an EXID, which has its text, and anywhere else no program is known to
    // have given it.
    private static bool IsMigrated(Gedcom7Node node, string parentType)
    {
        return node.Tag is "AFN" or "RFN" or "RIN"
            ? SubstructuresOf(parentType).ContainsKey("EXID") && parentType.StartsWith("record-", StringComparison.Ordinal) && node.Payload.Trim().Length > 0
            : MigratedTags.Contains(node.Tag);
    }

    private static bool IsTextForPointer(Gedcom7Node node, string type)
    {
        return PointerTarget(type) != null && !node.HoldsPointer;
    }

    // Whether 7.0 can hold a structure, as far as what it points to and what is under it goes.
    private static bool CanStay(Gedcom7Node node, string type, IReadOnlyDictionary<string, string> recordTags, bool isReadFromGedcom7)
    {
        if (PointerTarget(type) is { } target)
        {
            // A file's SCHMA may say that a record with a tag of its own is a standard one.
            return IsPointerTo(target, node, recordTags) || recordTags.GetValueOrDefault(node.Payload)?.StartsWith('_') == true;
        }

        return type switch
        {
            "MAP" => node.Children.Exists(child => child.Tag == "LATI") && node.Children.Exists(child => child.Tag == "LONG"),
            "CHAN" or "CREA" => Gedcom7Migration.ExactDate(node, isReadFromGedcom7) != null,
            "ord-STAT" => node.Payload.Trim().Length > 0,
            _ => true,
        };
    }

    private static void MakeValid(Gedcom7Node node, string type, Dictionary<string, string> recordTags, bool isLeavingUnknown)
    {
        var substructures = SubstructuresOf(type);
        var tagsSeen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var child in node.Children.Where(child => !child.Tag.StartsWith('_')))
        {
            if (!substructures.TryGetValue(child.Tag, out var substructure))
            {
                child.Tag = isLeavingUnknown ? child.Tag : GedcomCustomTag.ExtensionTag(child.Tag);
                continue;
            }

            var target = PointerTarget(substructure.Type);
            var isMisdirected = target != null && !IsPointerTo(target, child, recordTags);

            if (!isMisdirected)
            {
                MakePayloadValid(child, substructure.Type);
                MakeValid(child, substructure.Type, recordTags, isLeavingUnknown: false);
            }

            var isIncomplete = SubstructuresOf(substructure.Type).Keys.Any(tag => IsRequired(substructure.Type, tag) && !child.Children.Exists(under => under.Tag == tag));

            if (isMisdirected || isIncomplete || !IsPayloadAllowed(child, substructure.Type) || (!tagsSeen.Add(child.Tag) && !substructure.IsRepeatable))
            {
                child.Tag = GedcomCustomTag.ExtensionTag(child.Tag);
            }
        }

        // SLGC FAMC {1:1}. Which family the child was sealed to isn't known, so it is the pointer to nothing.
        if (type == "SLGC" && !node.Children.Exists(child => child.Tag == "FAMC"))
        {
            node.Children.Add(new Gedcom7Node("FAMC", $"@{GedcomParser.VoidXref}@") { HoldsPointer = true });
        }
    }

    private static bool IsPointerTo(string tag, Gedcom7Node node, IReadOnlyDictionary<string, string> recordTags)
    {
        return Gedcom7Node.IsPointer(node.Payload)
            && (node.Payload == $"@{GedcomParser.VoidXref}@" || recordTags.GetValueOrDefault(node.Payload) == tag);
    }

    // Whether a payload that nothing else checks is one of the type that payloads.tsv gives. Without the location of a file or
    // the definition of a tag, the structure says nothing in 7.0's terms.
    private static bool IsPayloadAllowed(Gedcom7Node node, string type)
    {
        return type switch
        {
            "FILE-TRAN" => node.Payload.Trim().Length > 0,
            "MIME" => Gedcom7MultimediaFiles.IsMediaType(node.Payload.Trim()),
            "TAG" => TagDefinition().IsMatch(node.Payload),
            _ => true,
        };
    }

    // Text where 7.0 has none goes under the structure, as an extension structure. A date where 7.0 has only a date period
    // (type-Date#period), such as FROM 1900 TO 1910, goes in the PHRASE it may have.
    private static void MakePayloadValid(Gedcom7Node node, string type)
    {
        var hasPayload = node.Payload.Trim().Length > 0;

        if (!HasPayload(type))
        {
            if (hasPayload)
            {
                node.Children.Insert(0, new Gedcom7Node(GedcomCustomTag.ExtensionTag(node.Tag), node.Payload) { HoldsPointer = node.HoldsPointer });
            }

            node.Payload = string.Empty;
            node.HoldsPointer = false;
        }
        else if (type is "DATA-EVEN-DATE" or "NO-DATE" && hasPayload && node.Payload.Split(' ')[0] is not ("FROM" or "TO"))
        {
            node.AddPhrase(node.Payload);
            node.Payload = string.Empty;
        }
    }

    // A tag has only upper-case letters, digits and underscores, and starts with a letter, or with an underscore that isn't
    // all of it (grammar.abnf, Tag). 5.5.1 lets a program write its own tags in lower case.
    private static void MakeTagsValid(Gedcom7Node node)
    {
        var tag = string.Concat(node.Tag.ToUpperInvariant().Select(character => Gedcom7Xrefs.IsTagChar(character) ? character : '_'));
        node.Tag = char.IsAsciiDigit(tag[0]) || tag == "_" ? $"_{tag}" : tag;
        node.Children.ForEach(MakeTagsValid);
    }

    private static string Tag(string substructure)
    {
        return substructure.TrimEnd('*').Split('=')[0];
    }

    private static (string Type, bool IsRepeatable) TypeAndCardinality(string substructure)
    {
        return (substructure.TrimEnd('*').Split('=')[^1], substructure.EndsWith('*'));
    }

    // grammar.abnf, TagDef: an extension tag and a URI-reference, which has only the characters of RFC 3986.
    [GeneratedRegex(@"^_[A-Z0-9_]+ [A-Za-z0-9._~:/?#\[\]@!$&'()*+,;=%-]+\z")]
    private static partial Regex TagDefinition();
}
