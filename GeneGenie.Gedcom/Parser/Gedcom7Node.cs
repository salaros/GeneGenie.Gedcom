// <copyright file="Gedcom7Node.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// One structure on its way to a GEDCOM 7.0 file: a tag, an optional payload, and its substructures. Levels
/// aren't stored, because they follow from where a node sits in the tree.
/// </summary>
/// <param name="tag">The structure's tag.</param>
/// <param name="payload">The payload, unescaped, with a line feed wherever the text breaks; empty for none.</param>
internal sealed class Gedcom7Node(string tag, string payload)
{
    /// <summary>
    /// Gets or sets the structure's tag.
    /// </summary>
    public string Tag { get; set; } = tag;

    /// <summary>
    /// Gets or sets the payload: text, or for a pointer the id it points to, between at signs.
    /// </summary>
    public string Payload { get; set; } = payload;

    /// <summary>
    /// Gets or sets the record's cross-reference identifier, without at signs, or an empty string.
    /// </summary>
    public string Xref { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the payload was written as a pointer in the GEDCOM 5.5.1 text,
    /// rather than as text that only looks like one.
    /// </summary>
    public bool HoldsPointer { get; set; }

    /// <summary>
    /// Gets the substructures, in order.
    /// </summary>
    public List<Gedcom7Node> Children { get; } = [];

    /// <summary>
    /// Keeps text in the PHRASE under the structure, in front of the text already there, as 7.0 allows one PHRASE.
    /// </summary>
    /// <param name="text">The text.</param>
    public void AddPhrase(string text)
    {
        var phrase = Children.Find(child => child.Tag == "PHRASE");

        if (phrase == null)
        {
            Children.Insert(0, new Gedcom7Node("PHRASE", text));
        }
        else
        {
            phrase.Payload = $"{text} ({phrase.Payload})";
        }
    }

    /// <summary>
    /// Makes a NOTE that says what the structure said, with the structures under it. A citation stays one, as a NOTE may have
    /// them, and the others become extension structures, which any structure may have.
    /// </summary>
    /// <param name="text">The NOTE's text.</param>
    /// <param name="tagsInText">The tags of the structures that the text says already. Those under them are kept.</param>
    /// <returns>The NOTE to put in the structure's place.</returns>
    public Gedcom7Node ToNote(string text, params string[] tagsInText)
    {
        var note = new Gedcom7Node("NOTE", text);

        foreach (var child in ChildrenWithout(tagsInText))
        {
            child.Tag = child.Tag == "SOUR" && child.HoldsPointer ? child.Tag : GedcomCustomTag.ExtensionTag(child.Tag);
            note.Children.Add(child);
        }

        return note;
    }

    /// <summary>
    /// Tells whether a payload is a pointer, such as <c>@I1@</c> or <c>@VOID@</c>, rather than text.
    /// </summary>
    /// <param name="payload">The payload, as written.</param>
    /// <returns><c>true</c> for a pointer.</returns>
    public static bool IsPointer(string payload)
    {
        return payload.Length > 2 && payload[0] == '@' && payload[^1] == '@' && payload.IndexOf('@', 1) == payload.Length - 1 && payload[1] != '#';
    }

    /// <summary>
    /// Tells whether a structure is a pointer to nothing, <c>@VOID@</c>.
    /// </summary>
    /// <param name="node">The structure.</param>
    /// <returns><c>true</c> if it is.</returns>
    public static bool IsVoid(Gedcom7Node node)
    {
        return node.HoldsPointer && node.Payload == $"@{GedcomParser.VoidXref}@";
    }

    private IEnumerable<Gedcom7Node> ChildrenWithout(string[] tags)
    {
        return Children.SelectMany(child => tags.Contains(child.Tag) ? child.ChildrenWithout(tags) : [child]);
    }
}
