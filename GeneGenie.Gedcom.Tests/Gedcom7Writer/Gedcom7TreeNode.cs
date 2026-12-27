// <copyright file="Gedcom7TreeNode.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// One GEDCOM 7.0 structure as <see cref="Gedcom7Tree"/> parsed it: its tag, its id, its payload with any CONT lines
/// folded in, and its substructures in the order they were written.
/// </summary>
public sealed class Gedcom7TreeNode
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Gedcom7TreeNode"/> class.
    /// </summary>
    /// <param name="lineNumber">The number of the structure's line in its text, counted from 1.</param>
    /// <param name="xref">The cross-reference identifier with its at signs, or null when the line has none.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="payload">The payload, already decoded, or null when the line has no line value.</param>
    /// <param name="isPointer">Whether the line value is a pointer rather than a line string.</param>
    public Gedcom7TreeNode(int lineNumber, string xref, string tag, string payload, bool isPointer)
    {
        IsPointer = isPointer;
        LineNumber = lineNumber;
        Payload = payload;
        Tag = tag;
        Xref = xref;
    }

    /// <summary>
    /// Gets the substructures, in the order they were written. CONT lines are not among them.
    /// </summary>
    public List<Gedcom7TreeNode> Children { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the payload is a pointer, such as <c>@I1@</c> or <c>@VOID@</c>.
    /// </summary>
    public bool IsPointer { get; private set; }

    /// <summary>
    /// Gets the number of the structure's line in its text, counted from 1.
    /// </summary>
    public int LineNumber { get; }

    /// <summary>
    /// Gets the payload: the line value with a leading <c>@@</c> decoded to <c>@</c>, and each CONT line's value
    /// added after a line feed. Null when the structure has no line value and no CONT lines.
    /// </summary>
    public string Payload { get; private set; }

    /// <summary>
    /// Gets the tag.
    /// </summary>
    public string Tag { get; }

    /// <summary>
    /// Gets the cross-reference identifier with its at signs, or null when the line has none.
    /// </summary>
    public string Xref { get; }

    /// <summary>
    /// Adds the value of a CONT line to the payload, after a line feed. A payload with a line break is text, so it
    /// is no longer taken for a pointer.
    /// </summary>
    /// <param name="line">The CONT line's value, already decoded; empty for a CONT line with no line value.</param>
    public void Continue(string line)
    {
        Payload = $"{Payload}\n{line}";
        IsPointer = false;
    }

    /// <summary>
    /// Counts the structures under this one, at every level.
    /// </summary>
    /// <returns>The number of substructures, their substructures and so on.</returns>
    public int CountDescendants()
    {
        return Children.Sum(child => 1 + child.CountDescendants());
    }
}
