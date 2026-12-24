// <copyright file="GedcomLineRules.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// What the library can hold of a line it reads: how many with the same tag, and which kind of value. The reader keeps or
/// reports a line that breaks one of these rules, instead of losing it or an earlier one.
/// </summary>
internal static class GedcomLineRules
{
    // The tags of 5.5.1 (appendix A) and of 7.0 (substructures.tsv).
    private static readonly HashSet<string> StandardTags = new(StringComparer.Ordinal)
    {
        "ABBR", "ADDR", "ADOP", "ADR1", "ADR2", "ADR3", "AFN", "AGE", "AGNC", "ALIA", "ANCE", "ANCI", "ANUL", "ASSO", "AUTH", "BAPL",
        "BAPM", "BARM", "BASM", "BIRT", "BLES", "BURI", "CALN", "CAST", "CAUS", "CENS", "CHAN", "CHAR", "CHIL", "CHR", "CHRA", "CITY",
        "CONC", "CONF", "CONL", "CONT", "COPR", "CORP", "CREA", "CREM", "CROP", "CTRY", "DATA", "DATE", "DEAT", "DESC", "DESI", "DEST",
        "DIV", "DIVF", "DSCR", "EDUC", "EMAIL", "EMIG", "ENDL", "ENGA", "EVEN", "EXID", "FACT", "FAM", "FAMC", "FAMF", "FAMS", "FAX",
        "FCOM", "FILE", "FONE", "FORM", "GEDC", "GIVN", "GRAD", "HEAD", "HEIGHT", "HUSB", "IDNO", "IMMI", "INDI", "INIL", "LANG", "LATI",
        "LEFT", "LONG", "MAP", "MARB", "MARC", "MARL", "MARR", "MARS", "MEDI", "MIME", "NAME", "NATI", "NATU", "NCHI", "NICK", "NMR",
        "NO", "NOTE", "NPFX", "NSFX", "OBJE", "OCCU", "ORDI", "ORDN", "PAGE", "PEDI", "PHON", "PHRASE", "PLAC", "POST", "PROB", "PROP",
        "PUBL", "QUAY", "REFN", "RELA", "RELI", "REPO", "RESI", "RESN", "RETI", "RFN", "RIN", "ROLE", "ROMN", "SCHMA", "SDATE", "SEX",
        "SLGC", "SLGS", "SNOTE", "SOUR", "SPFX", "SSN", "STAE", "STAT", "SUBM", "SUBN", "SURN", "TAG", "TEMP", "TEXT", "TIME", "TITL",
        "TOP", "TRAN", "TRLR", "TYPE", "UID", "VERS", "WIDTH", "WIFE", "WILL", "WWW",
    };

    /// <summary>
    /// Checks whether the library has a property for only one line of this kind, so another would replace the first.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="path">The tags from the line under the record down to this one, such as <c>FILE.FORM</c>.</param>
    /// <returns>True if the library holds one.</returns>
    public static bool IsSingle(GedcomRecord owner, string path)
    {
        return owner switch
        {
            GedcomHeader => path is "COPR" or "FILE" or "LANG" or "NOTE" or "SOUR.DATA" or "SOUR.DATA.COPR" or "SOUR.DATA.DATE" or "SUBM",
            GedcomFamilyRecord => IsSingleInRecord(path) || path is "HUSB" or "WIFE" or "_MSTAT" or "CHIL._FREL" or "CHIL._MREL",
            GedcomIndividualRecord => IsSingleInRecord(path) || IsSingleInAddress(path) || path == "SEX",
            GedcomMultimediaRecord => IsSingleInRecord(path) || path is "FORM" or "TITL" or "FILE.FORM" or "FILE.FORM.MEDI" or "FILE.FORM.TYPE" or "FILE.TITL" or "FILE._PRIM",
            GedcomNoteRecord => IsSingleInRecord(path),
            GedcomRepositoryRecord => IsSingleInRecord(path) || IsSingleInAddress(path) || path is "ADDR" or "NAME",
            GedcomSourceRecord => IsSingleInRecord(path) || path is "ABBR" or "AUTH" or "PUBL" or "TITL" or "DATA.AGNC" or "DATA.EVEN.DATE" or "DATA.EVEN.PLAC",
            GedcomSubmitterRecord => IsSingleInRecord(path) || IsSingleInAddress(path) || path is "ADDR" or "NAME",
            GedcomSubmissionRecord => path is "ANCE" or "DESC" or "FAMF" or "ORDI" or "RIN" or "SUBM" or "TEMP",
            GedcomEvent => IsSingleInAddress(path) || path is "ADDR" or "AGE" or "AGNC" or "CAUS" or "DATE" or "FAMC" or "FAMC.ADOP"
                or "HUSB" or "HUSB.AGE" or "PLAC" or "QUAY" or "RELI" or "RESN" or "TYPE" or "WIFE" or "WIFE.AGE",
            GedcomPlace => path is "FORM" or "MAP" or "MAP.LATI" or "MAP.LONG" or "FONE.TYPE" or "ROMN.TYPE" or "_LOC",
            GedcomName => GedcomName.IsPieceTag(path) || path is "TYPE" or "FONE.TYPE" or "ROMN.TYPE",
            GedcomSourceCitation => path is "DATA.DATE" or "EVEN" or "EVEN.ROLE" or "PAGE" or "QUAY",
            GedcomRepositoryCitation => path == "CALN.MEDI",
            GedcomSpouseSealingRecord => path is "DATE" or "PLAC" or "STAT" or "STAT.DATE" or "TEMP",
            GedcomFamilyLink => path is "PEDI" or "STAT",
            GedcomAssociation => path is "RELA" or "ROLE",
            GedcomMultimediaLink => path is "CROP" or "CROP.HEIGHT" or "CROP.LEFT" or "CROP.TOP" or "CROP.WIDTH" or "TITL",
            GedcomDate => path is "DATE" or "DATE.TIME" or "TIME",
            _ => false,
        };
    }

    /// <summary>
    /// Checks whether the library reads only a pointer here, so any text would be lost.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="path">The tags from the line under the record down to this one.</param>
    /// <returns>True if the value has to be a pointer.</returns>
    public static bool IsPointerOnly(GedcomRecord owner, string path)
    {
        return owner switch
        {
            GedcomFamilyRecord => path is "CHIL" or "HUSB" or "WIFE",
            GedcomIndividualRecord => path is "ANCI" or "ASSO" or "DESI" or "FAMC" or "FAMS",
            GedcomEvent => path == "FAMC",
            GedcomSourceRecord => path == "REPO",
            _ => false,
        };
    }

    /// <summary>
    /// Checks whether the library holds the lines under this one only with its value, so without one they would be lost.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="path">The tags from the line under the record down to this one.</param>
    /// <returns>True if the line has to have a value.</returns>
    public static bool NeedsValue(GedcomRecord owner, string path)
    {
        return IsPointerOnly(owner, path) ? path != "REPO" : (owner, path) switch
        {
            (GedcomSourceCitation, "EVEN") => true,
            (GedcomSpouseSealingRecord, "STAT") => true,
            (GedcomFamilyRecord or GedcomIndividualRecord or GedcomMultimediaRecord or GedcomNoteRecord or GedcomRepositoryRecord or GedcomSourceRecord, "REFN") => true,
            _ => false,
        };
    }

    /// <summary>
    /// Checks whether the writer leaves this line out when it has no value, so an extension under it would be lost.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="path">The tags from the line under the record down to this one.</param>
    /// <returns>True if an empty line isn't written back.</returns>
    public static bool IsLeftOutWithoutValue(GedcomRecord owner, string path)
    {
        return IsSingleInAddress(path) || (owner, path) switch
        {
            (GedcomAssociation, "ROLE") => true,
            (GedcomFamilyLink, "PEDI" or "STAT") => true,
            (GedcomIndividualEvent, "FAMC.ADOP") => true,
            (GedcomName, "TYPE") => true,
            (GedcomSourceCitation, "EVEN.ROLE" or "PAGE") => true,
            (GedcomSourceRecord, "DATA.AGNC" or "TITL") => true,
            _ => false,
        };
    }

    /// <summary>
    /// Checks whether 5.5.1 writes a value of this kind in another form than 7.0, such as M for married, or not at all, so a
    /// line kept as read from a 7.0 file is wrong in a 5.5.1 one.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="tag">The line's tag.</param>
    /// <returns>True if only 7.0 can have the line as read.</returns>
    public static bool HasOtherFormInGedcom7(GedcomRecord owner, string tag)
    {
        return owner is GedcomMultimediaLink
            || tag is "AGE" or "CROP" or "DATE" or "FORM" or "LANG" or "MEDI" or "PEDI" or "RESN" or "ROLE" or "SEX" or "STAT";
    }

    /// <summary>
    /// Gets the value a record holds for a tag directly under it, to tell whether it has changed since a line was read beside
    /// it.
    /// </summary>
    /// <param name="owner">The record.</param>
    /// <param name="tag">The tag, such as SEX.</param>
    /// <returns>The value, or null if there is none or the record may hold several.</returns>
    public static object ValueOf(GedcomRecord owner, string tag)
    {
        return (owner, tag) switch
        {
            (GedcomHeader header, "COPR") => header.Copyright,
            (GedcomHeader header, "FILE") => header.Filename,
            (GedcomHeader header, "LANG") => header.Language,
            (GedcomHeader header, "NOTE") => header.ContentDescription?.Text,
            (GedcomHeader header, "SUBM") => header.SubmitterXRefID,
            (GedcomSubmissionRecord submission, _) => ValueOf(submission, tag),
            (GedcomSpouseSealingRecord sealing, _) => ValueOf(sealing, tag),
            (_, "REFN") => owner.UserReferenceNumber,
            (_, "RESN") => owner.RestrictionNotice,
            (_, "RIN") => owner.AutomatedRecordId,
            (GedcomEvent recordedEvent, _) => ValueOf(recordedEvent, tag),
            (GedcomFamilyRecord family, "HUSB") => family.Husband,
            (GedcomFamilyRecord family, "WIFE") => family.Wife,
            (GedcomFamilyRecord family, "_MSTAT") => family.StartStatus,
            (GedcomIndividualRecord individual, "AFN") => individual.AncestralFileNumber,
            (GedcomIndividualRecord individual, "RFN") => individual.PermanentRecordFileNumber,
            (GedcomIndividualRecord individual, "SEX") => individual.Sex,
            (GedcomMultimediaRecord media, "TITL") => media.Title,
            (GedcomRepositoryRecord repository, "ADDR") => repository.Address?.AddressLine,
            (GedcomRepositoryRecord repository, "NAME") => repository.Name,
            (GedcomSourceRecord source, "ABBR") => source.FiledBy,
            (GedcomSourceRecord source, "AUTH") => source.Originator,
            (GedcomSourceRecord source, "PUBL") => source.PublicationFacts,
            (GedcomSourceRecord source, "TITL") => source.Title,
            (GedcomSubmitterRecord submitter, "ADDR") => submitter.Address?.AddressLine,
            (GedcomSubmitterRecord submitter, "NAME") => submitter.Name,
            (GedcomSubmitterRecord submitter, "RFN") => submitter.RegisteredRFN,
            (GedcomAssociation association, "RELA" or "ROLE") => association.Description,
            (GedcomFamilyLink link, "PEDI") => link.Pedigree,
            (GedcomFamilyLink link, "STAT") => link.Status,
            (GedcomMultimediaLink link, "CROP") => (link.Crop?.Top, link.Crop?.Left, link.Crop?.Height, link.Crop?.Width),
            (GedcomMultimediaLink link, "TITL") => link.Title,
            (GedcomName name, "TYPE") => name.Type,
            (GedcomName name, _) => name.PieceValue(tag),
            (GedcomPlace place, "FORM") => place.Form,
            (GedcomPlace place, "MAP") => (place.Latitude, place.Longitude),
            (GedcomSourceCitation citation, "EVEN") => citation.EventType,
            (GedcomSourceCitation citation, "PAGE") => citation.Page,
            (GedcomSourceCitation citation, "QUAY") => citation.Certainty,
            _ => null,
        };
    }

    /// <summary>
    /// Checks whether GEDCOM 5.5.1 or 7.0 has a tag, wherever it belongs.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <returns>True if one of them defines it.</returns>
    public static bool IsKnownTag(string tag)
    {
        return StandardTags.Contains(tag);
    }

    /// <summary>
    /// Checks whether the library reads a line only for those under it, so any value on it would be lost.
    /// </summary>
    /// <param name="owner">The record the line belongs to.</param>
    /// <param name="path">The tags from the line under the record down to this one.</param>
    /// <returns>True if the line has no value of its own.</returns>
    public static bool HasNoValue(GedcomRecord owner, string path)
    {
        return (owner, path) switch
        {
            (GedcomSourceRecord or GedcomSourceCitation, "DATA") => true,
            (GedcomFamilyEvent, "HUSB" or "WIFE") => true,
            (GedcomPlace, "MAP") => true,
            (GedcomMultimediaLink, "CROP") => true,
            (not GedcomDate and not GedcomEvent, "CHAN") => true,
            _ => false,
        };
    }

    /// <summary>
    /// Checks whether a line with this tag may have a pointer for its value.
    /// </summary>
    /// <param name="tag">The line's tag.</param>
    /// <returns>True if the library or the program that wrote the file may read a pointer there.</returns>
    public static bool AllowsPointer(string tag)
    {
        return tag.StartsWith('_') || tag is "ALIA" or "ANCI" or "ASSO" or "CHIL" or "DESI" or "FAMC" or "FAMS" or "HUSB" or "NOTE" or "OBJE"
            or "REPO" or "SNOTE" or "SOUR" or "SUBM" or "SUBN" or "WIFE";
    }

    private static object ValueOf(GedcomEvent recordedEvent, string tag)
    {
        return tag switch
        {
            "ADDR" => recordedEvent.Address?.AddressLine,
            "AGE" => (recordedEvent as GedcomIndividualEvent)?.Age,
            "AGNC" => recordedEvent.ResponsibleAgency,
            "CAUS" => recordedEvent.Cause,
            "DATE" => TextOf(recordedEvent.Date),
            "FAMC" => (recordedEvent as GedcomIndividualEvent)?.Famc,
            "HUSB" => (recordedEvent as GedcomFamilyEvent)?.HusbandAge,
            "PLAC" => recordedEvent.Place?.Name,
            "QUAY" => recordedEvent.Certainty,
            "RELI" => recordedEvent.ReligiousAffiliation,
            "TYPE" => recordedEvent.Classification,
            "WIFE" => (recordedEvent as GedcomFamilyEvent)?.WifeAge,
            _ => null,
        };
    }

    private static object ValueOf(GedcomSpouseSealingRecord sealing, string tag)
    {
        return tag switch
        {
            "DATE" => TextOf(sealing.Date),
            "PLAC" => sealing.Place?.Name,
            "STAT" => sealing.Status,
            "TEMP" => sealing.TempleCode,
            _ => null,
        };
    }

    private static object ValueOf(GedcomSubmissionRecord submission, string tag)
    {
        return tag switch
        {
            "ANCE" => submission.GenerationsOfAncestors,
            "DESC" => submission.GenerationsOfDecendants,
            "FAMF" => submission.FamilyFile,
            "ORDI" => submission.OrdinanceProcessFlag,
            "RIN" => submission.AutomatedRecordId,
            "SUBM" => submission.Submitter,
            "TEMP" => submission.TempleCode,
            _ => null,
        };
    }

    private static object TextOf(GedcomDate date)
    {
        return date == null ? null : (date.DateType, date.Period);
    }

    private static bool IsSingleInRecord(string path)
    {
        return path is "AFN" or "CHAN" or "REFN.TYPE" or "RESN" or "RFN" or "RIN";
    }

    private static bool IsSingleInAddress(string path)
    {
        return path is "ADDR.ADR1" or "ADDR.ADR2" or "ADDR.ADR3" or "ADDR.CITY" or "ADDR.CTRY" or "ADDR.POST" or "ADDR.STAE";
    }
}
