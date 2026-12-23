// <copyright file="GedcomChangeDate.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom;

/// <summary>
/// The date on which a GEDCOM record was changed.
/// </summary>
public class GedcomChangeDate : GedcomDate
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomChangeDate"/> class.
    /// </summary>
    /// <param name="database">The GEDCOM database to associate this date with.</param>
    public GedcomChangeDate(GedcomDatabase database)
        : base(database)
    {
    }

    /// <summary>
    /// Gets the level of a change date's notes. They belong to CHAN, beside its DATE (CHANGE_DATE in 5.5.1 and 7.0),
    /// and the change date's level is the level of its DATE line.
    /// </summary>
    private protected override int NoteLevel => Level;

    /// <inheritdoc/>
    private protected override void MoveToNoteLevel(GedcomSourceCitation citation)
    {
        const int DataDateDepth = 2;

        // A note or multimedia object written in place is read below the line it is under and becomes a record of its own.
        citation.Level = NoteLevel;

        if (citation.Date != null)
        {
            citation.Date.Level = NoteLevel + DataDateDepth;
        }
    }

    /// <inheritdoc/>
    protected override void Changed()
    {
    }
}
