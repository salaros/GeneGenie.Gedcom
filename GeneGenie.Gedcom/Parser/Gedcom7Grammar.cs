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
internal static class Gedcom7Grammar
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

    // The structure types whose payload is a pointer.
    private static readonly HashSet<string> PointerTypes =
    [
        "ADOP-FAMC", "ALIA", "ANCI", "ASSO", "CHIL", "DESI", "FAM-HUSB", "FAM-WIFE", "FAMC", "FAMS", "INDI-FAMC", "OBJE", "REPO", "SNOTE", "SOUR", "SUBM",
    ];

    private static readonly Dictionary<string, Dictionary<string, (string Type, bool IsRepeatable)>> SubstructuresByType = Groups
        .SelectMany(group => group.Types.Split(' ').Select(type => (Type: type, Substructures: group.Substructures.Split(' ').ToDictionary(Tag, TypeAndCardinality))))
        .ToDictionary(type => type.Type, type => type.Substructures, StringComparer.Ordinal);

    /// <summary>
    /// Gives, in place, each structure that 7.0 doesn't have where it is an extension tag, such as <c>_FOO</c> for FOO.
    /// What is under an extension structure is left alone, as the extension defines it.
    /// </summary>
    /// <param name="header">The header.</param>
    /// <param name="records">The records.</param>
    public static void MakeValid(Gedcom7Node header, List<Gedcom7Node> records)
    {
        // The writer leaves out the header lines that only 5.5.1 has, such as CHAR.
        MakeValid(header, "HEAD", isLeavingUnknown: true);

        foreach (var record in records.Where(record => !record.Tag.StartsWith('_')))
        {
            var type = $"record-{record.Tag}";

            if (SubstructuresByType.ContainsKey(type))
            {
                MakeValid(record, type, isLeavingUnknown: false);
            }
            else
            {
                record.Tag = GedcomCustomTag.ExtensionTag(record.Tag);
            }
        }
    }

    /// <summary>
    /// Makes each second structure that 7.0 allows only one of an extension structure, in place, before the record's lines
    /// are written as 7.0 has them. It then keeps its text as read, as an extension structure's isn't changed.
    /// </summary>
    /// <param name="record">The record.</param>
    public static void SetAsideRepeats(Gedcom7Node record)
    {
        SetAsideRepeats(record, $"record-{record.Tag}");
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
    /// Checks whether a structure type's payload is a pointer.
    /// </summary>
    /// <param name="type">The type, as the end of its URI, such as <c>FAM-HUSB</c>.</param>
    /// <returns>True for a pointer.</returns>
    internal static bool IsPointer(string type)
    {
        return PointerTypes.Contains(type);
    }

    private static void SetAsideRepeats(Gedcom7Node node, string type)
    {
        var substructures = SubstructuresOf(type);
        var tagsSeen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var child in node.Children)
        {
            if (!substructures.TryGetValue(child.Tag, out var substructure))
            {
                continue;
            }

            if (!tagsSeen.Add(child.Tag) && !substructure.IsRepeatable)
            {
                child.Tag = GedcomCustomTag.ExtensionTag(child.Tag);
            }
            else
            {
                SetAsideRepeats(child, substructure.Type);
            }
        }
    }

    private static void MakeValid(Gedcom7Node node, string type, bool isLeavingUnknown)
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

            var isOneTooMany = !tagsSeen.Add(child.Tag) && !substructure.IsRepeatable;
            var isTextForPointer = IsPointer(substructure.Type) && !Gedcom7Node.IsPointer(child.Payload);

            if (isOneTooMany || isTextForPointer)
            {
                child.Tag = GedcomCustomTag.ExtensionTag(child.Tag);
            }
            else
            {
                MakeValid(child, substructure.Type, isLeavingUnknown: false);
            }
        }
    }

    private static string Tag(string substructure)
    {
        return substructure.TrimEnd('*').Split('=')[0];
    }

    private static (string Type, bool IsRepeatable) TypeAndCardinality(string substructure)
    {
        return (substructure.TrimEnd('*').Split('=')[^1], substructure.EndsWith('*'));
    }
}
