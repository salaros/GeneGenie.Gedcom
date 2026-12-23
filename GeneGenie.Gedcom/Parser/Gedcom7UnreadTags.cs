// <copyright file="Gedcom7UnreadTags.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// The tags GEDCOM 7.0 has where the reader keeps an unknown tag from a file that says it is 5.5.1. Any other tag kept
/// there needs an underscore in 7.0, which prohibits a tag without one that it doesn't define (substructures.tsv).
/// </summary>
internal static class Gedcom7UnreadTags
{
    /// <summary>
    /// Checks whether 7.0 has a tag that the reader doesn't know, or can turn it into one that it has.
    /// </summary>
    /// <param name="owner">The record the tag is directly under.</param>
    /// <param name="tag">The tag as read.</param>
    /// <returns>True if the tag can be written to 7.0 as it is.</returns>
    public static bool IsValidUnder(GedcomRecord owner, string tag)
    {
        return IsForRecord(owner, tag) || (owner, tag) switch
        {
            (GedcomMultimediaLink, _) => false,
            (GedcomNoteRecord, "LANG" or "MIME" or "TRAN") => true,
            (GedcomNoteRecord { IsInline: true }, _) => false,
            (GedcomFamilyRecord, "ASSO" or "FACT" or "NO") => true,
            (GedcomIndividualRecord, "INIL" or "NO") => true,
            (GedcomSubmitterRecord, "REFN") => true,
            (GedcomEvent, "ASSO" or "SDATE" or "UID") => true,
            (GedcomName, "TRAN") => true,
            (GedcomPlace, "EXID" or "LANG" or "TRAN") => true,
            (GedcomAssociation, "PHRASE" or "ROLE") => true,
            (_, "SNOTE") => true,
            _ => false,
        };
    }

    // The tags every record has. AFN and RFN become the EXID that 7.0 has instead (migration guide, AFN, RFN, RIN).
    private static bool IsForRecord(GedcomRecord owner, string tag)
    {
        return tag is "AFN" or "CREA" or "EXID" or "RFN" or "UID"
            && owner is GedcomFamilyRecord or GedcomIndividualRecord or GedcomMultimediaRecord or GedcomNoteRecord { IsInline: false }
                or GedcomRepositoryRecord or GedcomSourceRecord or GedcomSubmitterRecord;
    }
}
