// <copyright file="Gedcom551Lines.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Turns the GEDCOM 5.5.1 text that <see cref="GedcomRecordWriter"/> writes into a tree of
/// <see cref="Gedcom7Node"/>, ready to convert to 7.0.
/// </summary>
internal static class Gedcom551Lines
{
    /// <summary>
    /// Parses the lines into records.
    /// </summary>
    /// <param name="text">GEDCOM 5.5.1 text.</param>
    /// <returns>The level 0 structures, in order.</returns>
    public static List<Gedcom7Node> Parse(string text)
    {
        var records = new List<Gedcom7Node>();
        var open = new List<Gedcom7Node>();

        foreach (var line in text.Split(Util.NewLineArray, StringSplitOptions.None))
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var (levelWritten, node) = ParseLine(line);

            // A line that skips a level is under the line before it.
            var level = Math.Min(levelWritten, open.Count);

            if (node.Tag == "CONC")
            {
                // A CONC continues the line before it: a CONT at its own level when there is one, else its parent.
                var continued = open.Count > level && open[level].Tag == "CONT" ? open[level] : open[level - 1];
                continued.Payload += node.Payload;
                continued.HoldsPointer &= node.Payload.Length == 0;

                // 5.5.1 has nothing under a CONC, so a line there goes under the line it continues.
                open.RemoveRange(level, open.Count - level);
                open.Add(continued);
                continue;
            }

            if (level == 0)
            {
                records.Add(node);
            }
            else
            {
                open[level - 1].Children.Add(node);
            }

            open.RemoveRange(level, open.Count - level);
            open.Add(node);
        }

        records.ForEach(record => JoinContinuedPayload(record, parentTag: string.Empty));
        return records;
    }

    // CONT is part of the line it is under, so its text goes into that line's payload, after a line feed. A value over
    // several lines that starts with what could be a pointer is text, except where 5.5.1 has a pointer.
    private static void JoinContinuedPayload(Gedcom7Node node, string parentTag)
    {
        // 5.5.1 has nothing under a CONT, so what is there is under the line it continues.
        for (var i = 0; i < node.Children.Count; i++)
        {
            if (node.Children[i].Tag == "CONT")
            {
                node.Children.InsertRange(i + 1, node.Children[i].Children);
                node.Children[i].Children.Clear();
            }
        }

        var continuations = node.Children.Where(child => child.Tag == "CONT").ToList();
        var isPointer = node.HoldsPointer && !node.Tag.StartsWith('_') && (node.Tag == "NOTE" || Gedcom7LineWriter.IsPointerStructure(parentTag.TrimStart('_'), node.Tag));

        if (continuations.Count > 0 && !isPointer)
        {
            node.HoldsPointer = false;
            node.Payload = string.Join('\n', continuations.Select(continuation => continuation.Payload).Prepend(node.Payload));
            node.Children.RemoveAll(continuations.Contains);
        }

        node.Children.ForEach(child => JoinContinuedPayload(child, node.Tag));
    }

    private static (int Level, Gedcom7Node Node) ParseLine(string line)
    {
        var parts = line.TrimStart().Split(' ', 2);
        var level = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var rest = parts.Length > 1 ? parts[1] : string.Empty;
        var xref = string.Empty;

        if (rest.StartsWith('@'))
        {
            var end = rest.IndexOf('@', 1);
            xref = rest[1..end];
            rest = rest[(end + 1)..].TrimStart(' ');
        }

        var tagAndPayload = rest.Split(' ', 2);
        var payload = tagAndPayload.Length > 1 ? tagAndPayload[1] : string.Empty;
        var holdsPointer = Gedcom7Node.IsPointer(payload.TrimEnd(' '));

        if (holdsPointer)
        {
            payload = payload.TrimEnd(' ');
        }
        else
        {
            payload = payload.Replace("@@", "@", StringComparison.Ordinal);
        }

        return (level, new Gedcom7Node(tagAndPayload[0], payload) { Xref = xref, HoldsPointer = holdsPointer });
    }
}
