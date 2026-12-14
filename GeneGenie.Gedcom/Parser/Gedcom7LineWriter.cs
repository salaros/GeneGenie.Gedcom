// <copyright file="Gedcom7LineWriter.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Writes lines that follow the line grammar of FamilySearch GEDCOM 7.0: <c>Level D [Xref D] Tag [D LineVal] EOL</c>,
/// in UTF-8, the only encoding 7.0 allows.
/// </summary>
internal sealed class Gedcom7LineWriter(Stream stream) : IDisposable
{
    private readonly StreamWriter writer = new(stream, new UTF8Encoding(false), bufferSize: -1, leaveOpen: true) { NewLine = "\n" };

    /// <summary>
    /// Writes one line with no payload.
    /// </summary>
    /// <param name="level">The line's level.</param>
    /// <param name="tag">The line's tag.</param>
    public void Line(int level, string tag)
    {
        writer.WriteLine($"{level} {tag}");
    }

    /// <summary>
    /// Writes one line with a text payload.
    /// </summary>
    /// <param name="level">The line's level.</param>
    /// <param name="tag">The line's tag.</param>
    /// <param name="payload">The payload.</param>
    public void Line(int level, string tag, string payload)
    {
        writer.WriteLine($"{level} {tag} {payload}");
    }

    /// <summary>
    /// Writes a structure and, below it, its substructures.
    /// </summary>
    /// <param name="level">The structure's level.</param>
    /// <param name="node">The structure.</param>
    public void Structure(int level, Gedcom7Node node)
    {
        var xref = node.Xref.Length > 0 ? $"@{node.Xref}@ " : string.Empty;
        var payload = node.Payload;

        if (payload.StartsWith('@') && !Gedcom7Node.IsPointer(payload))
        {
            payload = "@" + payload;
        }

        payload = payload.Length > 0 ? $" {payload}" : string.Empty;
        writer.WriteLine($"{level} {xref}{node.Tag}{payload}");

        foreach (var child in node.Children)
        {
            Structure(level + 1, child);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        writer.Dispose();
    }
}
