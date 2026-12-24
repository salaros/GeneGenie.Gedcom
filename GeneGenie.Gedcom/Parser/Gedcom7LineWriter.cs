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
    // The substructures whose payload is a pointer (payloads.tsv); a family's HUSB and WIFE point to individuals,
    // but the HUSB and WIFE under a family event have no payload.
    private static readonly HashSet<string> PointerTags = ["ALIA", "ANCI", "ASSO", "CHIL", "DESI", "FAMC", "FAMS", "OBJE", "REPO", "SNOTE", "SOUR", "SUBM"];

    // The characters 7.0 bans (grammar.abnf, banned), except a line feed, which is where a payload has a new line, and
    // surrogates that aren't in pairs, which the encoding replaces.
    private static readonly SearchValues<char> BannedCharacters = SearchValues.Create(
        [.. Enumerable.Range(0, 0xA0).Where(code => code is < 0x20 or >= 0x7F && (char)code is not ('\t' or '\n')).Select(code => (char)code), '\uFFFE', '\uFFFF']);

    private static readonly Encoding Windows1252 = CodePagesEncodingProvider.Instance.GetEncoding(1252);

    private readonly StreamWriter writer = new(stream, new UTF8Encoding(false), bufferSize: -1, leaveOpen: true) { NewLine = "\n" };

    /// <summary>
    /// Writes U+FEFF, the byte-order mark, which 7.0 says should be the first character of a file, to show other
    /// programs that it is UTF-8.
    /// </summary>
    public void ByteOrderMark()
    {
        writer.Write('\uFEFF');
    }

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
        Structure(level, node, parentTag: string.Empty);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        writer.Dispose();
    }

    /// <summary>
    /// Tells whether a structure's payload may be a pointer, so that text that only looks like one, such as a
    /// NAME of <c>@x-1@</c>, is written and kept as text. An extension's payload type isn't known, so for an
    /// extension the 5.5.1 text decides.
    /// </summary>
    /// <param name="parentTag">The tag of the structure above, or an empty string for a record.</param>
    /// <param name="tag">The structure's tag.</param>
    /// <returns><c>true</c> when the payload may be a pointer.</returns>
    public static bool IsPointerStructure(string parentTag, string tag)
    {
        return tag.StartsWith('_') || parentTag.StartsWith('_') || PointerTags.Contains(tag) || (parentTag == "FAM" && tag is "HUSB" or "WIFE");
    }

    /// <summary>
    /// Gives the parent tag that <see cref="IsPointerStructure"/> needs for the substructures of a structure. However deep
    /// they are, those under an extension structure are the extension's, whatever their tags.
    /// </summary>
    /// <param name="parentTag">The parent tag the structure itself has.</param>
    /// <param name="tag">The structure's tag.</param>
    /// <returns>The structure's tag, or that of the extension it is under.</returns>
    public static string TagForChildren(string parentTag, string tag)
    {
        return parentTag.StartsWith('_') ? parentTag : tag;
    }

    // The control characters from U+0080 to U+009F are mostly from a program that took Windows-1252 text for Latin-1, so
    // they are written as the letters they were, such as an apostrophe for U+0092.
    private static string WithoutBannedCharacters(string text)
    {
        const char FirstOfWindows1252 = '\u0080';
        const char LastOfWindows1252 = '\u009F';
        const char Replacement = '\uFFFD';

        if (!text.AsSpan().ContainsAny(BannedCharacters))
        {
            return text;
        }

        return string.Concat(text.Select(character =>
        {
            var letter = character is >= FirstOfWindows1252 and <= LastOfWindows1252 ? Windows1252.GetString([(byte)character])[0] : character;
            return BannedCharacters.Contains(letter) ? Replacement : letter;
        }));
    }

    private void Structure(int level, Gedcom7Node node, string parentTag)
    {
        var xref = node.Xref.Length > 0 ? $"@{node.Xref}@ " : string.Empty;
        var payload = WithoutBannedCharacters(node.Payload);
        var isPointer = (level > 0 || node.Tag.StartsWith('_')) && node.HoldsPointer && IsPointerStructure(parentTag, node.Tag);

        if (payload.StartsWith('@') && !isPointer)
        {
            payload = "@" + payload;
        }

        // A line feed in the payload is written as a CONT, which comes before any substructure.
        var lines = payload.Split('\n');
        payload = lines[0].Length > 0 ? $" {lines[0]}" : string.Empty;
        writer.WriteLine($"{level} {xref}{node.Tag}{payload}");

        foreach (var line in lines[1..])
        {
            Structure(level + 1, new Gedcom7Node("CONT", line), node.Tag);
        }

        foreach (var child in node.Children)
        {
            Structure(level + 1, child, TagForChildren(parentTag, node.Tag));
        }
    }
}
