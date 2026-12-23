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
            GedcomHeader => path is "COPR" or "FILE" or "LANG" or "NOTE" or "SUBM",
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
            GedcomMultimediaLink => path is "CROP" or "TITL",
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

    private static bool IsSingleInRecord(string path)
    {
        return path is "AFN" or "CHAN" or "REFN.TYPE" or "RESN" or "RFN" or "RIN";
    }

    private static bool IsSingleInAddress(string path)
    {
        return path is "ADDR.ADR1" or "ADDR.ADR2" or "ADDR.ADR3" or "ADDR.CITY" or "ADDR.CTRY" or "ADDR.POST" or "ADDR.STAE";
    }
}
