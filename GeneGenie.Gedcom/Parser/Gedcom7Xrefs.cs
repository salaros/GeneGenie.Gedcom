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
    /// Renames, in place, every id that 7.0 doesn't allow, and changes every pointer to it to match. An id 7.0
    /// allows keeps its name. A new name is the old one in upper case with each other character not allowed
    /// replaced by an underscore, and an underscore and a number added when that name is taken or is VOID.
    /// </summary>
    /// <param name="structures">The level 0 structures, header included.</param>
    public static void MakeValid(List<Gedcom7Node> structures)
    {
        var recordIds = structures.Select(structure => structure.Xref).Where(id => id.Length > 0).ToHashSet(StringComparer.Ordinal);
        var ids = new List<string>();

        foreach (var structure in structures)
        {
            AddIds(structure, ids);
        }

        // A pointer to VOID points to nothing unless a 5.5.1 record has that id.
        ids = ids.Distinct(StringComparer.Ordinal)
            .Where(id => id != GedcomParser.VoidXref || recordIds.Contains(id))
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
            Rename(structure, newIds);
        }
    }

    private static bool IsValid(string id)
    {
        return id != GedcomParser.VoidXref && id.All(IsTagChar);
    }

    private static bool IsTagChar(char character)
    {
        return char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '_';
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

    // The id a pointer payload points to, or null for text.
    private static string PointerId(Gedcom7Node node)
    {
        return node.HoldsPointer && Gedcom7Node.IsPointer(node.Payload) ? node.Payload[1..^1] : null;
    }

    // The ids of the node and those under it, records' ids and pointers alike, in the order they are written.
    private static void AddIds(Gedcom7Node node, List<string> ids)
    {
        if (node.Xref.Length > 0)
        {
            ids.Add(node.Xref);
        }

        if (PointerId(node) is { } pointer)
        {
            ids.Add(pointer);
        }

        foreach (var child in node.Children)
        {
            AddIds(child, ids);
        }
    }

    private static void Rename(Gedcom7Node node, Dictionary<string, string> newIds)
    {
        if (newIds.TryGetValue(node.Xref, out var newXref))
        {
            node.Xref = newXref;
        }

        if (PointerId(node) is { } pointer && newIds.TryGetValue(pointer, out var newPointer))
        {
            node.Payload = $"@{newPointer}@";
        }

        foreach (var child in node.Children)
        {
            Rename(child, newIds);
        }
    }
}
