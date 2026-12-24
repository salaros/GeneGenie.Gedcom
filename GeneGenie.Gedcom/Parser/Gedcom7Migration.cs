// <copyright file="Gedcom7Migration.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Changes GEDCOM 5.5.1 structures into their GEDCOM 7.0 form, following the specification's migration guide
/// (https://gedcom.io/migrate/).
/// </summary>
internal static partial class Gedcom7Migration
{
    private const string Terms = "https://gedcom.io/terms/v7/";

    // The GEDCOM 5.5.1 age words 7.0 removed, with the age the migration guide says each meant and a phrase
    // that keeps the word. For STILLBORN the guide asks for more: a BIRT with TYPE Stillborn and a DEAT.
    private static readonly Dictionary<string, (string Age, string Phrase)> AgeWords = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CHILD"] = ("< 8y", "Child"),
        ["INFANT"] = ("< 1y", "Infant"),
        ["STILLBORN"] = ("0y", "Stillborn"),
    };

    // The language tags the migration guide's full mapping gives the 5.5.1 FONE and ROMN types (ROMN, FONE).
    private static readonly Dictionary<string, string> PhoneticLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["hangul"] = "ko-hang",
        ["kana"] = "ja-hrkt",
    };

    private static readonly Dictionary<string, string> RomanisedLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["pinyin"] = "und-Latn-pinyin",
        ["romaji"] = "ja-Latn",
        ["wadegiles"] = "zh-Latn-wadegile",
    };

    private static readonly (string Escape, string Keyword)[] CalendarEscapes =
    [
        ("@#DGREGORIAN@", "GREGORIAN"),
        ("@#DJULIAN@", "JULIAN"),
        ("@#DHEBREW@", "HEBREW"),
        ("@#DFRENCH R@", "FRENCH_R"),
        ("@#DROMAN@", "_ROMAN"),
        ("@#DUNKNOWN@", "_UNKNOWN"),
    ];

    /// <summary>
    /// Gives the TYPE of the EXID a RIN becomes, which names the program whose number it is (migrate.md, AFN, RFN, RIN).
    /// </summary>
    /// <param name="systemId">The program, as its HEAD.SOUR names it, or a blank text if it isn't known.</param>
    /// <returns>The TYPE's URI.</returns>
    public static string RecordNumberType(string systemId)
    {
        return string.IsNullOrWhiteSpace(systemId) ? Terms + "RIN" : $"{Terms}RIN#{UriFragment(systemId)}";
    }

    /// <summary>
    /// Migrates the records in place.
    /// </summary>
    /// <param name="records">The level 0 structures, header and trailer left out.</param>
    /// <param name="sourceSystem">The program whose record ids RIN holds, as its HEAD.SOUR names it.</param>
    /// <param name="isReadFromGedcom7">
    /// Whether the records were read from a 7.0 file, whose BET dates keep their order and whose name pieces keep their
    /// commas.
    /// </param>
    public static void Migrate(List<Gedcom7Node> records, string sourceSystem, bool isReadFromGedcom7)
    {
        // A multimedia record needs a FILE {1:M} with a file path (cardinalities.tsv, payloads.tsv), which can't be made
        // up, so one without is left out, and the pointers to it become void as those to any missing record do.
        var recordTags = Gedcom7Grammar.RecordTags(records);

        foreach (var multimedia in records.Where(record => record.Tag == "OBJE"))
        {
            multimedia.Children.RemoveAll(child => child.Tag == "FILE" && string.IsNullOrWhiteSpace(child.Payload));
        }

        records.RemoveAll(record => record.Tag == "SUBN" || (record.Tag == "OBJE" && !record.Children.Exists(child => child.Tag == "FILE")));

        foreach (var record in records)
        {
            // What is under an extension record means what the extension defines, as under any extension structure.
            if (record.Tag.StartsWith('_'))
            {
                RemoveEmptyStructures(record);
                RenameSharedNotes(record);
                continue;
            }

            if (record.Tag == "NOTE")
            {
                record.Tag = "SNOTE";
            }

            if (record.Tag == "OBJE")
            {
                MoveTitleUnderFiles(record);
            }

            // "FamilySearch GEDCOM 7.0 replaces WAC with INIL" (migration guide, WAC). It is renamed before the
            // required structures are added, so an INIL gets what 7.0 requires under it.
            if (record.Tag == "INDI")
            {
                foreach (var initiatory in record.Children.Where(child => child.Tag == "WAC"))
                {
                    initiatory.Tag = "INIL";
                }
            }

            foreach (var substructure in record.Children)
            {
                RemoveChangeDates(substructure);
            }

            RemoveEmptyStructures(record);

            if (record.Tag == "FAM")
            {
                MigratePartners(record, recordTags);
            }

            Gedcom7Grammar.SetAsideMisfits(record, recordTags, isReadFromGedcom7);
            MigrateCivilMarriages(record);
            Gedcom7RequiredStructures.AddToRecord(record);
            MigrateSubstructures(record, sourceSystem, isReadFromGedcom7);

            // What couldn't be migrated, such as a TIME of noon, may have been all that a structure had.
            RemoveEmptyStructures(record);
        }
    }

    /// <summary>
    /// Migrates, in place, the header structures that need it: LANG, which is a language tag in 7.0, the DATE of
    /// the source data, which is an exact date and is left out when it can't be written as one, a pointer to a shared
    /// note, which is SNOTE in 7.0, and the citations under a NOTE.
    /// </summary>
    /// <param name="header">The 5.5.1 header.</param>
    /// <param name="sourceSystem">The program whose record ids RIN holds.</param>
    /// <param name="isReadFromGedcom7">Whether the header was read from a 7.0 file, whose dates are written as read.</param>
    public static void MigrateHeader(Gedcom7Node header, string sourceSystem, bool isReadFromGedcom7)
    {
        RemoveEmptyStructures(header);
        MigrateHeaderPlace(header);
        MigrateLanguages(header);
        RenameSharedNotes(header);

        foreach (var note in header.Children.Where(child => child.Tag == "NOTE"))
        {
            RemoveChangeDates(note);
            MigrateSubstructures(note, sourceSystem, isReadFromGedcom7);
        }

        var sourceData = header.Children.Where(child => child.Tag == "SOUR")
            .SelectMany(source => source.Children)
            .Where(child => child.Tag == "DATA");

        foreach (var data in sourceData)
        {
            data.Children.RemoveAll(child => child.Tag == "DATE" && !HasExactDate(data, isReadFromGedcom7));

            foreach (var date in data.Children.Where(child => child.Tag == "DATE"))
            {
                MigrateDate(date, isExact: true, isReadFromGedcom7);
            }
        }

        RemoveEmptyStructures(header);
    }

    // HEAD.PLAC has no payload in 7.0 but needs a FORM (payloads.tsv, cardinalities.tsv), so a value becomes the FORM when
    // there is none. Gedcom7Grammar makes what is left over an extension structure.
    private static void MigrateHeaderPlace(Gedcom7Node header)
    {
        foreach (var place in header.Children.Where(child => child.Tag == "PLAC"))
        {
            if (place.Payload.Trim().Length > 0 && !place.Children.Exists(child => child.Tag == "FORM"))
            {
                place.Children.Insert(0, new Gedcom7Node("FORM", place.Payload));
                place.Payload = string.Empty;
            }
        }
    }

    // 5.5.1 programs write two men or two women as two HUSB or two WIFE lines. FamilySearch's same-sex-marriage.ged has one
    // of each for two men, so the second takes the place that is free. The same person twice is no couple, and neither is a
    // person with nobody or with a record of another kind.
    private static void MigratePartners(Gedcom7Node family, IReadOnlyDictionary<string, string> recordTags)
    {
        foreach (var (tag, other) in new[] { ("HUSB", "WIFE"), ("WIFE", "HUSB") })
        {
            var partners = family.Children.Where(child => child.Tag == tag && IsPerson(child)).ToList();

            var second = partners.Find(partner => partner.Payload != partners[0].Payload);

            if (second != null && !family.Children.Exists(child => child.Tag == other && (IsPerson(child) || Gedcom7Node.IsVoid(child))))
            {
                second.Tag = other;
            }
        }

        bool IsPerson(Gedcom7Node partner)
        {
            return partner.HoldsPointer && recordTags.GetValueOrDefault(partner.Payload) == "INDI";
        }
    }

    // MRCI, a civil marriage, is MacFamilyTree's own tag, so it becomes a MARR whose TYPE, or else a note, says what kind
    // it was. It goes after the family's own MARRs, the first of which is the marriage that programs show.
    private static void MigrateCivilMarriages(Gedcom7Node record)
    {
        const string CivilMarriage = "Civil Marriage";

        if (record.Tag != "FAM")
        {
            return;
        }

        var civilMarriages = record.Children.Where(child => child.Tag == "MRCI").ToList();
        var lastMarriage = record.Children.FindLast(child => child.Tag == "MARR");

        foreach (var marriage in civilMarriages)
        {
            marriage.Tag = "MARR";
            var type = marriage.Children.Find(child => child.Tag == "TYPE");

            if (type == null)
            {
                marriage.Children.Insert(0, new Gedcom7Node("TYPE", CivilMarriage));
            }
            else if (!type.Payload.Trim().Equals(CivilMarriage, StringComparison.OrdinalIgnoreCase))
            {
                marriage.Children.Add(new Gedcom7Node("NOTE", CivilMarriage));
            }
        }

        if (lastMarriage != null)
        {
            record.Children.RemoveAll(civilMarriages.Contains);
            record.Children.InsertRange(record.Children.IndexOf(lastMarriage) + 1, civilMarriages);
        }
    }

    // CHAN is a substructure of a record only (substructures.tsv), but the library gives a substructure made or edited
    // in code, such as a name or an event, a change date of its own, which the 5.5.1 writer puts under it. That date is
    // left out, as 7.0 has nowhere under the substructure to put it. An extension structure's substructures mean what
    // the extension defines, so they are left as they are.
    private static void RemoveChangeDates(Gedcom7Node substructure)
    {
        if (substructure.Tag.StartsWith('_'))
        {
            return;
        }

        substructure.Children.RemoveAll(child => child.Tag == "CHAN");

        foreach (var child in substructure.Children)
        {
            RemoveChangeDates(child);
        }
    }

    // "A structure must have either a non-empty payload or at least 1 substructure" (gedcom-1-hierarchical-container-format.md),
    // so a substructure with neither is left out, and so is one left with neither once its own are left out. Such a
    // structure says nothing: an event with no DATE, PLAC or Y doesn't say it happened (FamilySearchGEDCOMv7.html,
    // Events), and 5.5.1 already let a program prune it. It runs before the placeholders for required structures are
    // added, so a placeholder doesn't keep an empty structure, such as an EVEN with nothing but TYPE Event, and a
    // required structure that was empty gets one. A record is kept, as its id is what points to it. CONT is a
    // pseudo-structure, whose payload may be empty, and so may the lines of a payload that has line feeds, except where
    // 7.0 has no text.
    private static void RemoveEmptyStructures(Gedcom7Node node)
    {
        foreach (var child in node.Children)
        {
            RemoveEmptyStructures(child);
        }

        node.Children.RemoveAll(child => child.Tag != "CONT" && child.Children.Count == 0
            && (child.Payload.Trim().Length == 0 || (child.Tag == "DATE" && EmptyDatePhrase().IsMatch(child.Payload)))
            && (!child.Payload.Contains('\n') || IsEvent(node, child) || IsOrdinance(node, child)));
    }

    private static bool IsEvent(Gedcom7Node parent, Gedcom7Node child)
    {
        return parent.Tag is "INDI" or "FAM" && Gedcom7Enumerations.IsEvent(child.Tag);
    }

    private static bool IsOrdinance(Gedcom7Node parent, Gedcom7Node child)
    {
        return (parent.Tag == "FAM" && child.Tag == "SLGS")
            || (parent.Tag == "INDI" && child.Tag is "BAPL" or "CONL" or "ENDL" or "INIL" or "SLGC");
    }

    private static void MigrateSubstructures(Gedcom7Node node, string sourceSystem, bool isReadFromGedcom7)
    {
        // A change date is an exact date (payloads.tsv: DATE-exact is type-Date#exact), which has no PHRASE, so a
        // change date that can't be written as one is left out.
        node.Children.RemoveAll(child => child.Tag == "CHAN" && !HasExactDate(child, isReadFromGedcom7));

        // CREA's date is an exact one too, but what it says can't be had from anywhere else.
        foreach (var creation in node.Children.Where(child => child.Tag == "CREA" && !HasExactDate(child, isReadFromGedcom7)))
        {
            creation.Tag = GedcomCustomTag.ExtensionTag(creation.Tag);
        }

        if (node.Tag == "NAME")
        {
            // A 7.0 file repeats a piece instead of separating its parts with commas, so a comma there is text.
            if (!isReadFromGedcom7)
            {
                SplitNamePieces(node);
            }

            node.Children.RemoveAll(child => IsNamePiece(child) && child.Payload.Trim().Length == 0 && child.Children.Count == 0);
        }

        if (node.Tag is "NAME" or "PLAC")
        {
            MigrateVariations(node);
        }

        // 7.0 replaces RELA with ROLE, an enumeration where RELA was free text (migration guide, RELA).
        foreach (var relation in node.Children.Where(child => child.Tag == "RELA"))
        {
            relation.Tag = "ROLE";
        }

        MoveQualityIntoNotes(node);

        if (node.Tag is "DATE" or "SDATE")
        {
            MigrateTimes(node);
        }

        Gedcom7Enumerations.Migrate(node);
        Gedcom7RequiredStructures.Add(node, isReadFromGedcom7);
        MigrateLanguages(node);

        foreach (var child in node.Children)
        {
            MigrateIdentifier(child, sourceSystem);

            if (child.Tag == "NOTE" && child.HoldsPointer)
            {
                child.Tag = "SNOTE";
            }

            if (child.Tag == "AGE")
            {
                MigrateAge(child);
            }

            if ((node.Tag, child.Tag) is ("INDI", "NAME") or ("NAME", "TRAN"))
            {
                // A name has no tab or line break in 7.0 (grammar.abnf, PersonalName).
                child.Payload = WithPairedSlashes(LineBreakOrTab().Replace(child.Payload, " "));
            }

            if (node.Tag is "INDI" or "FAM" && child.Tag is "NCHI" or "NMR")
            {
                MigrateCount(child);
            }

            if (IsEvent(node, child))
            {
                MigrateEventPayload(child);
            }

            // An LDS ordinance has no payload in 7.0 (payloads.tsv), but a 5.5.1 one may have text, as Spouse-sealing.ged's
            // SLGS, Sealing-test_2016-10-21.ged's SLGC and the torture tests' CONL Y have.
            if (IsOrdinance(node, child))
            {
                MovePayloadIntoNote(child);
            }

            if (node.Tag == "OBJE" && child.Tag == "FILE")
            {
                child.Payload = Gedcom7MultimediaFiles.Url(child.Payload);
            }

            // Only a FILE's TRAN has a FORM.
            if (node.Tag is "FILE" or "TRAN" && child.Tag == "FORM")
            {
                child.Payload = Gedcom7MultimediaFiles.MediaType(child.Payload);
            }

            if (child.Tag is "DATE" or "SDATE")
            {
                // The DATE of a change or creation date and of an ordinance's status is DATE-exact; FAMC.STAT has no DATE.
                MigrateDate(child, isExact: node.Tag is "CHAN" or "CREA" or "STAT", isReadFromGedcom7);
            }

            // An extension structure's substructures mean what the extension defines, so they are left as they are.
            if (child.Tag.StartsWith('_'))
            {
                RenameSharedNotes(child);
            }
            else
            {
                MigrateSubstructures(child, sourceSystem, isReadFromGedcom7);
            }
        }
    }

    // A pointer to a NOTE record is an SNOTE in 7.0, as the record is, under an extension structure too. The reader reads
    // a 7.0 file's SNOTE as NOTE.
    private static void RenameSharedNotes(Gedcom7Node node)
    {
        foreach (var child in node.Children)
        {
            if (child.Tag == "NOTE" && child.HoldsPointer)
            {
                child.Tag = "SNOTE";
            }

            RenameSharedNotes(child);
        }
    }

    // NCHI and NMR are whole numbers in 7.0 (payloads.tsv: xsd:nonNegativeInteger). Anything else, such as "three", is
    // kept as a FACT, whose payload is text, with the TYPE that FACT requires saying what it counts.
    private static void MigrateCount(Gedcom7Node count)
    {
        count.Payload = count.Payload.Trim();

        if (count.Payload.Length > 0 && count.Payload.All(char.IsAsciiDigit))
        {
            return;
        }

        var counted = count.Tag == "NCHI" ? "Number of children" : "Number of marriages";
        var type = count.Children.Find(child => child.Tag == "TYPE");
        count.Tag = "FACT";

        if (type == null)
        {
            count.Children.Insert(0, new Gedcom7Node("TYPE", counted));
        }
        else
        {
            type.Payload = $"{counted} ({type.Payload})";
        }
    }

    // A 7.0 time is on a 24-hour clock with two-digit minutes and seconds (grammar.abnf, Time). A TIME that isn't a
    // time, such as "noon", has nowhere to go, as TIME is a time and 7.0 has no PHRASE for it, so it is left out.
    private static void MigrateTimes(Gedcom7Node date)
    {
        foreach (var time in date.Children.Where(child => child.Tag == "TIME"))
        {
            time.Payload = Gedcom7Times.TryConvert(time.Payload, out var converted) ? converted : string.Empty;
        }

        date.Children.RemoveAll(child => child.Tag == "TIME" && child.Payload.Length == 0);
    }

    // QUAY is a substructure of a source citation only (substructures.tsv: SOUR QUAY), but 5.5.1 files often have one
    // under an event or attribute, which GedcomEvent reads and writes back. It is kept in a NOTE, under the name 5.5.1
    // gives QUAY, rather than moved into a citation, which the event may not have and which would then claim it. An
    // extension structure's substructures mean what the extension defines, so they are left as they are.
    private static void MoveQualityIntoNotes(Gedcom7Node node)
    {
        if (node.Tag == "SOUR" || node.Tag.StartsWith('_'))
        {
            return;
        }

        for (var i = 0; i < node.Children.Count; i++)
        {
            if (node.Children[i].Tag == "QUAY")
            {
                node.Children[i] = node.Children[i].ToNote($"Quality of data: {node.Children[i].Payload.Trim()}");
            }
        }
    }

    // An event's payload is Y or nothing in 7.0 (payloads.tsv: Y|<NULL>), as on an individual's BIRT, CHR and DEAT and
    // on every family event in 5.5.1. A y in lower case still says the event happened. Other text, which neither
    // version allows there, is kept in a NOTE under the event, which then has no payload.
    private static void MigrateEventPayload(Gedcom7Node occurrence)
    {
        var text = occurrence.Payload.Trim();

        if (text.Equals("Y", StringComparison.OrdinalIgnoreCase))
        {
            occurrence.Payload = "Y";
            return;
        }

        MovePayloadIntoNote(occurrence);
    }

    // Keeps the text of a structure that has no payload in 7.0 in a NOTE under it.
    private static void MovePayloadIntoNote(Gedcom7Node structure)
    {
        var text = structure.Payload.Trim();
        structure.Payload = string.Empty;

        if (text.Length > 0)
        {
            structure.Children.Insert(0, new Gedcom7Node("NOTE", text));
        }
    }

    // LANG is a BCP 47 language tag in 7.0 (payloads.tsv: xsd:Language), where 5.5.1 named the language in English, as
    // under a submitter and in the header. LANG has no PHRASE, so a name that has no tag is written as und, and a
    // submitter, which can have notes, keeps the name in a NOTE.
    private static void MigrateLanguages(Gedcom7Node node)
    {
        foreach (var language in node.Children.Where(child => child.Tag == "LANG").ToList())
        {
            var name = language.Payload.Trim();
            var tag = Gedcom7Language.ToLanguageTag(name);

            if (tag == null)
            {
                continue;
            }

            if (node.Tag == "SUBM" && tag == Gedcom7Language.Undetermined && !name.Equals(tag, StringComparison.OrdinalIgnoreCase))
            {
                node.Children.Add(new Gedcom7Node("NOTE", $"Language: {name}"));
            }

            language.Payload = tag;
        }
    }

    private static bool IsNamePiece(Gedcom7Node node)
    {
        return node.Tag is "NPFX" or "GIVN" or "NICK" or "SPFX" or "SURN" or "NSFX";
    }

    // A 7.0 name has two slashes, around the surname, or none (grammar.abnf, PersonalName). A surname with only the first
    // ends with the name, as the library reads it, and a slash after the second is written as a space.
    private static string WithPairedSlashes(string name)
    {
        var parts = name.Split('/');

        return parts switch
        {
            [_] or [_, _, _] => name,
            [_, _] => name + "/",
            _ => $"{parts[0]}/{parts[1]}/{string.Join(' ', parts[2..])}",
        };
    }

    // 5.5.1 separates the parts of a name piece with commas; 7.0 repeats the piece instead, so
    // SURN "Hernandez, Martinez" becomes SURN Hernandez and SURN Martinez (migration guide, Name Piece Values).
    // The guide's example algorithm that joins the parts back into one piece is not used: it would join the
    // Hernandez example itself, so SPFX "de, la" also becomes two pieces. The first has the lines under the piece.
    private static void SplitNamePieces(Gedcom7Node name)
    {
        for (var i = name.Children.Count - 1; i >= 0; i--)
        {
            var piece = name.Children[i];

            if (!IsNamePiece(piece) || !piece.Payload.Contains(','))
            {
                continue;
            }

            var parts = piece.Payload
                .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Select(part => new Gedcom7Node(piece.Tag, part))
                .DefaultIfEmpty(new Gedcom7Node(piece.Tag, string.Empty))
                .ToList();

            parts[0].Children.AddRange(piece.Children);
            name.Children.RemoveAt(i);
            name.Children.InsertRange(i, parts);
        }
    }

    // 7.0 replaces ROMN and FONE with TRAN, and their TYPE with the LANG that 7.0 requires under a name or place
    // translation (migration guide, ROMN, FONE). The translations go last, romanised before phonetic as in the
    // guide's example. The guide maps only five types; for any other type, or none, the language is BCP 47
    // undetermined: und-Latn for a romanised form, which is in Latin script, and und for a phonetic one. A TYPE the guide
    // doesn't map is then under the translation as an extension structure, as a TRAN has no NOTE or PHRASE.
    private static void MigrateVariations(Gedcom7Node node)
    {
        // A name has at least one character (grammar.abnf, PersonalName), so a variation without any isn't one. The library
        // keeps nothing under it but its TYPE.
        node.Children.RemoveAll(child => node.Tag == "NAME" && child.Tag is "ROMN" or "FONE" && child.Payload.Trim().Length == 0);

        var romanised = node.Children.FindAll(child => child.Tag == "ROMN");
        var phonetic = node.Children.FindAll(child => child.Tag == "FONE");

        if (romanised.Count + phonetic.Count == 0)
        {
            return;
        }

        node.Children.RemoveAll(child => child.Tag is "ROMN" or "FONE");

        node.Children.AddRange(romanised.Select(variation => Translation(variation, RomanisedLanguages, "und-Latn")));
        node.Children.AddRange(phonetic.Select(variation => Translation(variation, PhoneticLanguages, "und")));
    }

    private static Gedcom7Node Translation(Gedcom7Node variation, Dictionary<string, string> languages, string undetermined)
    {
        var typeNode = variation.Children.Find(child => child.Tag == "TYPE");
        var type = typeNode?.Payload.Trim() ?? string.Empty;
        var translation = new Gedcom7Node("TRAN", variation.Payload);
        translation.Children.Add(new Gedcom7Node("LANG", languages.GetValueOrDefault(type, undetermined)));

        if (typeNode != null && (!languages.ContainsKey(type) || typeNode.Children.Count > 0))
        {
            typeNode.Tag = GedcomCustomTag.ExtensionTag(typeNode.Tag);
            translation.Children.Add(typeNode);
        }

        translation.Children.AddRange(variation.Children.Where(child => child != typeNode));
        return translation;
    }

    private static void MigrateAge(Gedcom7Node age)
    {
        age.Payload = age.Payload.Trim();

        if (AgeWords.TryGetValue(age.Payload, out var word))
        {
            age.Payload = word.Age;
            age.AddPhrase(word.Phrase);
        }
        else if (!Age().IsMatch(age.Payload))
        {
            age.AddPhrase(age.Payload);
            age.Payload = string.Empty;
        }
    }

    private static void MoveTitleUnderFiles(Gedcom7Node record)
    {
        var title = record.Children.Find(child => child.Tag == "TITL");

        if (title == null)
        {
            return;
        }

        var files = record.Children.FindAll(child => child.Tag == "FILE" && !child.Children.Exists(sub => sub.Tag == "TITL"));

        // One that no file takes stays, for Gedcom7Grammar to make an extension structure.
        if (files.Count > 0)
        {
            record.Children.Remove(title);
            files.ForEach(file => file.Children.Add(Copy(title)));
        }
    }

    // A copy of a structure with everything under it, such as a title with an extension.
    private static Gedcom7Node Copy(Gedcom7Node node)
    {
        var copy = new Gedcom7Node(node.Tag, node.Payload) { Xref = node.Xref, HoldsPointer = node.HoldsPointer };
        copy.Children.AddRange(node.Children.Select(Copy));
        return copy;
    }

    private static void MigrateIdentifier(Gedcom7Node node, string sourceSystem)
    {
        var type = node.Tag switch
        {
            "AFN" => Terms + "AFN",
            "RIN" => RecordNumberType(sourceSystem),
            "RFN" => Terms + "RFN",
            _ => null,
        };

        if (type == null)
        {
            return;
        }

        var colon = node.Payload.IndexOf(':');

        if (node.Tag == "RFN" && colon > 0)
        {
            type += "#" + UriFragment(node.Payload[..colon]);
            node.Payload = node.Payload[(colon + 1)..];
        }

        node.Tag = "EXID";
        node.Children.Insert(0, new Gedcom7Node("TYPE", type));
    }

    // EXID's TYPE is a URI (RFC 3986 URI-reference), so a character a fragment can't hold as it is (section 3.5) is
    // percent-encoded, byte by byte in UTF-8 (sections 2.1 and 2.5), and a character it can hold is kept, because
    // encoding it would give a different URI (section 6.2.2.2).
    private static string UriFragment(string text)
    {
        const string FragmentSymbols = "-._~!$&'()*+,;=:@/?";
        var fragment = new StringBuilder();

        foreach (var octet in Encoding.UTF8.GetBytes(text))
        {
            var character = (char)octet;

            if (char.IsAsciiLetterOrDigit(character) || FragmentSymbols.Contains(character))
            {
                fragment.Append(character);
            }
            else
            {
                fragment.Append(CultureInfo.InvariantCulture, $"%{octet:X2}");
            }
        }

        return fragment.ToString();
    }

    // GEDCOM 7.0 moved a date phrase, written in brackets in 5.5.1, to a PHRASE line under the date, and has no INT:
    // INT 1 JAN 1900 (New year's day) is 1 JAN 1900 with a phrase, and (Unknown) an empty date. A date that isn't
    // written as 7.0 writes it, such as CIRCA 1910 or 30 JAN 1648/9, keeps its 5.5.1 text in a PHRASE under what 7.0
    // can express of it, which is an empty date when it isn't a date at all (migration guide, Dual Dating). An exact
    // date can't have a PHRASE. A BET date read from a 7.0 file keeps its order, which 7.0.18 doesn't constrain.
    private static void MigrateDate(Gedcom7Node date, bool isExact, bool isReadFromGedcom7)
    {
        var written = date.Payload.Trim();
        var interpreted = InterpretedDate().Match(written);
        var phrase = interpreted.Success ? interpreted.Groups["phrase"].Value : null;
        var text = interpreted.Success ? interpreted.Groups["calendar"].Value + interpreted.Groups["date"].Value : written;

        var isDate = Gedcom7Dates.TryConvert(CalendarKeywords(LaterOfDualYears(text)), out var converted, out var isReworded, isReadFromGedcom7);

        if (isDate && isExact)
        {
            converted = Gedcom7Dates.WithoutGregorianCalendar(converted);
        }

        if (isDate && !isReadFromGedcom7)
        {
            converted = EarliestFirst(converted);
        }

        date.Payload = isDate ? converted : string.Empty;

        // A 7.0 PHRASE that 5.5.1 can't hold beside the date or, over several lines, at all is kept as read. The same phrase
        // in the date is then left to it.
        var keptPhrase = date.Children.Find(child => child.Tag == "PHRASE");

        if (keptPhrase != null && phrase == Util.OnOneLine(keptPhrase.Payload))
        {
            phrase = null;
            written = text;
        }

        if (!isDate || ((isReworded || DualYear().IsMatch(text)) && string.IsNullOrEmpty(phrase)))
        {
            phrase = written;
        }
        else if (isReworded || DualYear().IsMatch(text))
        {
            phrase = $"{text} ({phrase})";
        }

        if (!isExact && !string.IsNullOrEmpty(phrase))
        {
            date.AddPhrase(phrase);
        }
        else if (isExact && (interpreted.Success || DualYear().IsMatch(text)) && !string.IsNullOrEmpty(phrase))
        {
            // 7.0 has no PHRASE here, but what the exact date doesn't say can't be had from anywhere else.
            date.Children.Add(new Gedcom7Node(GedcomCustomTag.ExtensionTag("PHRASE"), phrase));
        }
    }

    /// <summary>
    /// Gets a structure's DATE, as it was read, as an exact date (DATE-exact).
    /// </summary>
    /// <param name="node">The structure, such as a change date or an LDS ordinance.</param>
    /// <param name="isReadFromGedcom7">Whether the date is from a 7.0 file, which keeps a day its month doesn't have.</param>
    /// <returns>The day, month and year in the Gregorian calendar, or null when the structure has no such DATE.</returns>
    internal static string ExactDate(Gedcom7Node node, bool isReadFromGedcom7)
    {
        var text = node.Children.Find(child => child.Tag == "DATE")?.Payload.Trim() ?? string.Empty;
        var interpreted = InterpretedDate().Match(text);
        text = interpreted.Success ? interpreted.Groups["calendar"].Value + interpreted.Groups["date"].Value : text;

        return Gedcom7Dates.TryConvert(CalendarKeywords(LaterOfDualYears(text)), out var converted, out _, isReadFromGedcom7) && Gedcom7Dates.IsExact(converted)
            ? Gedcom7Dates.WithoutGregorianCalendar(converted)
            : null;
    }

    private static bool HasExactDate(Gedcom7Node node, bool isReadFromGedcom7)
    {
        return ExactDate(node, isReadFromGedcom7) != null;
    }

    // A 5.5.1 BET date is written earliest first, as migrate.md (Date Ranges) says 7.0 needs.
    private static string EarliestFirst(string date)
    {
        const string Between = "BET ";
        const string And = " AND ";

        if (!date.StartsWith(Between, StringComparison.Ordinal) || date[Between.Length..].Split(And) is not [var first, var second])
        {
            return date;
        }

        return Gedcom7Dates.IsLater(first, second) ? $"{Between}{second}{And}{first}" : date;
    }

    // The later of a date's dual years, such as 1649 for 1648/9. Years before the common era count down, so there the
    // later year is the first one: 1700 for 1700/01 B.C.
    private static string LaterOfDualYears(string date)
    {
        var isBeforeCommonEra = BeforeCommonEra().IsMatch(date);

        return DualYear().Replace(date, match =>
        {
            if (isBeforeCommonEra)
            {
                return match.Groups[1].Value;
            }

            var year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            var digits = match.Groups[2].Value;
            var scale = (int)Math.Pow(10, digits.Length);
            var later = year - (year % scale) + int.Parse(digits, CultureInfo.InvariantCulture);
            return (later < year ? later + scale : later).ToString(CultureInfo.InvariantCulture);
        });
    }

    // A 7.0 age (grammar.abnf, Age), which may be empty.
    [GeneratedRegex("^(?:[<>] )?(?=[0-9])(?:[0-9]+y(?: (?=[0-9])|$))?(?:[0-9]+m(?: (?=[0-9])|$))?(?:[0-9]+w(?: (?=[0-9])|$))?(?:[0-9]+d)?$|^$")]
    private static partial Regex Age();

    [GeneratedRegex(@"\b(\d{3,4})/(\d{1,2})\b")]
    private static partial Regex DualYear();

    [GeneratedRegex(@"\s(?:B\.C\.|BCE)\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex BeforeCommonEra();

    [GeneratedRegex(@"^(?:(?<calendar>@#D[^@]+@ )?INT (?<date>.+?) )?\((?<phrase>.*)\)$", RegexOptions.IgnoreCase)]
    private static partial Regex InterpretedDate();

    [GeneratedRegex(@"^\s*\(\s*\)\s*$")]
    private static partial Regex EmptyDatePhrase();

    [GeneratedRegex(@"\r?\n|\t")]
    private static partial Regex LineBreakOrTab();

    private static string CalendarKeywords(string date)
    {
        foreach (var (escape, keyword) in CalendarEscapes)
        {
            date = date.Replace(escape, keyword, StringComparison.Ordinal);
        }

        return date;
    }
}
