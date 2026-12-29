// <copyright file="Gedcom7Xrefs.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Gives every cross-reference identifier a name GEDCOM 7.0 allows. A 7.0 id has only upper-case letters, digits and
/// underscores, and isn't <c>VOID</c>, which 7.0 keeps for the pointer to nothing (grammar.abnf, Xref and tagchar).
/// 5.5.1 allows more, so an id read with <c>replaceXRefs: false</c>, such as <c>I-1</c> or <c>f.1</c>, may need a
/// new name.
/// </summary>
internal static class Gedcom7Xrefs
{
    // The number added to the second id that would take a name, then counted up until the name is free.
    private const int FirstNumber = 2;

    /// <summary>
    /// Renames, in place, a 5.5.1 record with the id <c>VOID</c>, and changes every pointer to it to match. This comes before
    /// the migration, so every <c>@VOID@</c> made from then on points to nothing, and not to this record.
    /// </summary>
    /// <param name="structures">The level 0 structures of the 5.5.1 rendering, header included.</param>
    public static void RenameVoidRecord(List<Gedcom7Node> structures)
    {
        var voidRecords = structures.Where(structure => structure.Xref == GedcomParser.VoidXref).ToList();

        if (voidRecords.Count == 0)
        {
            return;
        }

        // An id that only a pointer has is taken too, or a pointer to a missing record would find this one.
        var pointers = structures.SelectMany(Gedcom551Pointers).ToList();
        var taken = structures.Select(structure => structure.Xref)
            .Concat(pointers.Select(pointer => pointer.Payload[1..^1]))
            .ToHashSet(StringComparer.Ordinal);

        var newId = NewId(GedcomParser.VoidXref, taken);
        voidRecords.ForEach(record => record.Xref = newId);

        foreach (var pointer in pointers.Where(Gedcom7Node.IsVoid))
        {
            pointer.Payload = $"@{newId}@";
        }
    }

    /// <summary>
    /// Renames, in place, every id that 7.0 doesn't allow, and changes every pointer to it to match. An id 7.0
    /// allows keeps its name. A new name is the old one in upper case with each other character not allowed
    /// replaced by an underscore, and an underscore and a number added when that name is taken or is VOID. A record
    /// with the id VOID has its new name already, from <see cref="RenameVoidRecord"/>.
    /// </summary>
    /// <param name="structures">The level 0 structures, header included.</param>
    public static void MakeValid(List<Gedcom7Node> structures)
    {
        var ids = new List<string>();

        foreach (var structure in structures)
        {
            AddIds(structure, string.Empty, ids);
        }

        // A pointer to VOID points to nothing.
        ids = ids.Distinct(StringComparer.Ordinal)
            .Where(id => id != GedcomParser.VoidXref)
            .ToList();

        var taken = ids.Where(IsValid).Append(GedcomParser.VoidXref).ToHashSet(StringComparer.Ordinal);
        var newIds = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var id in ids.Where(id => !IsValid(id)))
        {
            newIds[id] = NewId(id, taken);
        }

        if (newIds.Count == 0)
        {
            return;
        }

        foreach (var structure in structures)
        {
            Rename(structure, string.Empty, newIds);
        }
    }

    /// <summary>
    /// Replaces, in place, every pointer to a record the file doesn't have with <c>@VOID@</c>, the pointer to
    /// nothing, keeping the lines under it. 7.0 requires a pointer's id to be the id of a structure in the file, and
    /// says pointers to a removed structure should become void pointers (gedcom-1-hierarchical-container-format.md).
    /// Such a pointer comes from a 5.5.1 file that points to a record it doesn't have, or from a pointer kept as read
    /// to a record deleted in code since. An extension structure's pointer is written as read, because what it points
    /// to is up to the extension: the official extensions.ged has <c>1 _IN @B1@</c>, a pointer to a relocated record
    /// the file doesn't have. One to a record the migration left out is void, as it pointed to something until then.
    /// </summary>
    /// <param name="structures">The level 0 structures, header included.</param>
    /// <param name="removedIds">The ids of the records the migration left out.</param>
    public static void VoidMissing(List<Gedcom7Node> structures, HashSet<string> removedIds)
    {
        var recordIds = structures.Select(structure => structure.Xref).Where(id => id.Length > 0).ToHashSet(StringComparer.Ordinal);

        foreach (var structure in structures)
        {
            VoidMissing(structure, string.Empty, recordIds, removedIds);
        }
    }

    private static void VoidMissing(Gedcom7Node node, string parentTag, HashSet<string> recordIds, HashSet<string> removedIds)
    {
        if (PointerId(node, parentTag) is { } pointer && pointer != GedcomParser.VoidXref && !recordIds.Contains(pointer)
            && (!Gedcom7LineWriter.TagForChildren(parentTag, node.Tag).StartsWith('_') || removedIds.Contains(pointer)))
        {
            node.Payload = $"@{GedcomParser.VoidXref}@";
        }

        foreach (var child in node.Children)
        {
            VoidMissing(child, Gedcom7LineWriter.TagForChildren(parentTag, node.Tag), recordIds, removedIds);
        }
    }

    /// <summary>
    /// Checks whether 7.0 allows a character in an id or a tag (grammar.abnf, tagchar).
    /// </summary>
    /// <param name="character">The character.</param>
    /// <returns>True for an upper-case letter, a digit or an underscore.</returns>
    internal static bool IsTagChar(char character)
    {
        return char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '_';
    }

    private static bool IsValid(string id)
    {
        return id.All(IsTagChar);
    }

    private static string NewId(string id, HashSet<string> taken)
    {
        var name = string.Concat(id.Select(character => IsTagChar(char.ToUpperInvariant(character)) ? char.ToUpperInvariant(character) : '_'));
        var newId = name;

        for (var number = FirstNumber; taken.Contains(newId); number++)
        {
            newId = $"{name}_{number.ToString(CultureInfo.InvariantCulture)}";
        }

        taken.Add(newId);
        return newId;
    }

    // The pointers in a structure of the 5.5.1 rendering, whatever their tags: one where 7.0 has no pointer, such as a
    // person's FAM, becomes an extension structure later, and one in a text, such as a title, names the record by its new
    // id. Text that only looks like a pointer has two @ in front in 5.5.1, so it isn't one.
    private static IEnumerable<Gedcom7Node> Gedcom551Pointers(Gedcom7Node node)
    {
        var pointersUnder = node.Children.SelectMany(Gedcom551Pointers);

        return node.HoldsPointer ? pointersUnder.Prepend(node) : pointersUnder;
    }

    // The id a pointer payload points to, or null for text. Only a structure whose payload may be a pointer holds one. A
    // pointer the file had where 7.0 has text, such as a NAME of @x-1@, is written as text, with the id as read.
    private static string PointerId(Gedcom7Node node, string parentTag)
    {
        var holdsPointer = node.HoldsPointer && Gedcom7Node.IsPointer(node.Payload) && Gedcom7LineWriter.IsPointerStructure(parentTag, node.Tag);
        return holdsPointer ? node.Payload[1..^1] : null;
    }

    // The ids of the node and those under it, records' ids and pointers alike, in the order they are written.
    private static void AddIds(Gedcom7Node node, string parentTag, List<string> ids)
    {
        if (node.Xref.Length > 0)
        {
            ids.Add(node.Xref);
        }

        if (PointerId(node, parentTag) is { } pointer)
        {
            ids.Add(pointer);
        }

        foreach (var child in node.Children)
        {
            AddIds(child, Gedcom7LineWriter.TagForChildren(parentTag, node.Tag), ids);
        }
    }

    private static void Rename(Gedcom7Node node, string parentTag, Dictionary<string, string> newIds)
    {
        if (newIds.TryGetValue(node.Xref, out var newXref))
        {
            node.Xref = newXref;
        }

        if (PointerId(node, parentTag) is { } pointer && newIds.TryGetValue(pointer, out var newPointer))
        {
            node.Payload = $"@{newPointer}@";
        }

        foreach (var child in node.Children)
        {
            Rename(child, Gedcom7LineWriter.TagForChildren(parentTag, node.Tag), newIds);
        }
    }
}
