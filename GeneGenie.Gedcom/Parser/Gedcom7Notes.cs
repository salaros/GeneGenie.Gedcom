// <copyright file="Gedcom7Notes.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Puts inline notes back in place for GEDCOM 7.0. The library keeps every note as a record, and the 5.5.1 writer
/// writes each one as a NOTE record with a pointer to it. The migration guide (https://gedcom.io/migrate/) turns only
/// a 5.5.1 note record into a shared note record, so a note that was inline when read, or was made inline in code,
/// goes back where its pointer is, as NOTE with its text.
/// </summary>
internal static class Gedcom7Notes
{
    // What 7.0 allows under a NOTE (grammar.gedstruct, NOTE_STRUCTURE), with CONT for its line breaks.
    private static readonly HashSet<string> InlineSubstructures = new(StringComparer.Ordinal) { "CONT", "MIME", "LANG", "TRAN", "SOUR" };

    /// <summary>
    /// Replaces each pointer to an inline note with the note itself, and drops the note's record. A note stays a
    /// record when more or fewer than one structure points to it, since it can only be in one place, or when it has
    /// a substructure a NOTE can't hold, such as REFN, RIN or UID. Its change date is left out, since the change
    /// date of the structure that holds it already takes it.
    /// </summary>
    /// <param name="header">The header of the 5.5.1 rendering.</param>
    /// <param name="records">The other level 0 structures of the 5.5.1 rendering, before migration.</param>
    /// <param name="inlineNoteIds">The ids of the notes marked inline.</param>
    public static void PutInPlace(Gedcom7Node header, List<Gedcom7Node> records, IReadOnlySet<string> inlineNoteIds)
    {
        var notes = records
            .Where(record => record.Tag == "NOTE" && inlineNoteIds.Contains(record.Xref) && CanBeInline(record))
            .ToDictionary(record => record.Xref, StringComparer.Ordinal);

        var pointers = new List<Gedcom7Node>();

        foreach (var structure in records.Prepend(header))
        {
            CollectPointers(structure, notes, pointers);
        }

        foreach (var pointersToNote in pointers.GroupBy(pointer => pointer.Payload, StringComparer.Ordinal))
        {
            if (pointersToNote.Count() != 1)
            {
                continue;
            }

            var pointer = pointersToNote.Single();
            var note = notes[Id(pointer)];
            pointer.Payload = note.Payload;
            pointer.HoldsPointer = false;
            pointer.Children.AddRange(note.Children.Where(child => child.Tag != "CHAN"));
            records.Remove(note);
        }
    }

    private static bool CanBeInline(Gedcom7Node note)
    {
        return note.Children.All(child => child.Tag == "CHAN" || child.Tag.StartsWith('_') || InlineSubstructures.Contains(child.Tag));
    }

    private static void CollectPointers(Gedcom7Node node, Dictionary<string, Gedcom7Node> notes, List<Gedcom7Node> pointers)
    {
        foreach (var child in node.Children)
        {
            if (child.Tag == "NOTE" && child.HoldsPointer && notes.ContainsKey(Id(child)))
            {
                pointers.Add(child);
            }

            CollectPointers(child, notes, pointers);
        }
    }

    private static string Id(Gedcom7Node pointer)
    {
        return pointer.Payload[1..^1];
    }
}
