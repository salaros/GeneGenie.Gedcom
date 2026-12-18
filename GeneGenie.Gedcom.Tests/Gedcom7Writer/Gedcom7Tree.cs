// <copyright file="Gedcom7Tree.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// GEDCOM 7.0 text parsed into records and their substructures by the line grammar of GEDCOM 7.0.18 chapter 1 alone.
/// It is deliberately separate from the library's parser, so that a test comparing two files can't be fooled by a bug
/// the library's reader and writer share.
/// </summary>
public sealed class Gedcom7Tree
{
    /// <summary>
    /// The pointer that points to no record, which 7.0.18 1 Lines reserves: <c>@VOID@</c>.
    /// </summary>
    public const string VoidPointer = "@VOID@";

    private const char ByteOrderMark = '\uFEFF';
    private const string ContinuationTag = "CONT";
    private const char Delimiter = ' ';
    private const string DoubledAt = "@@";

    /// <summary>
    /// Gets the lines that break the 7.0 line grammar, each with its line number. They are left out of the tree,
    /// except a line whose only fault is a space after its tag with no line value: that one is kept, with no line
    /// value.
    /// </summary>
    public List<string> Errors { get; } = [];

    /// <summary>
    /// Gets the level 0 structures, the header and trailer included, in the order they were written.
    /// </summary>
    public List<Gedcom7TreeNode> Records { get; } = [];

    /// <summary>
    /// Parses GEDCOM 7.0 text.
    /// </summary>
    /// <param name="text">The whole text of a file.</param>
    /// <returns>The records, and any lines that couldn't be parsed.</returns>
    public static Gedcom7Tree Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tree = new Gedcom7Tree();
        var open = new List<Gedcom7TreeNode>();
        var lineNumber = 0;

        // 7.0.18 1 Characters: an initial U+FEFF "has no meaning within this specification".
        if (text.Length > 0 && text[0] == ByteOrderMark)
        {
            text = text[1..];
        }

        foreach (var line in SplitLines(text))
        {
            lineNumber++;
            tree.ParseLine(line, lineNumber, open);
        }

        return tree;
    }

    /// <summary>
    /// Splits text into lines at each line terminator, which 7.0.18's production EOL lets be CR LF, CR or LF. The
    /// terminator after the last line doesn't start another line.
    /// </summary>
    private static List<string> SplitLines(string text)
    {
        var lines = new List<string>();
        var start = 0;
        var index = 0;

        while (index < text.Length)
        {
            var character = text[index];

            if (character != '\r' && character != '\n')
            {
                index++;
                continue;
            }

            lines.Add(text[start..index]);
            var isCrLf = character == '\r' && index + 1 < text.Length && text[index + 1] == '\n';
            index += isCrLf ? 2 : 1;
            start = index;
        }

        if (start < text.Length)
        {
            lines.Add(text[start..]);
        }

        return lines;
    }

    /// <summary>
    /// Splits a line into the parts of production Line: Level D [Xref D] Tag [D LineVal].
    /// </summary>
    private static bool TrySplit(string line, out int level, out string xref, out string tag, out string lineValue)
    {
        level = 0;
        xref = null;
        tag = null;
        lineValue = null;

        var levelEnd = line.IndexOf(Delimiter, StringComparison.Ordinal);

        if (levelEnd < 1 || !IsLevel(line[..levelEnd]))
        {
            return false;
        }

        level = int.Parse(line.AsSpan(0, levelEnd), NumberStyles.None, CultureInfo.InvariantCulture);
        var rest = line[(levelEnd + 1)..];

        if (rest.StartsWith('@'))
        {
            var xrefEnd = rest.IndexOf('@', 1);

            if (xrefEnd < 0 || xrefEnd + 1 >= rest.Length || rest[xrefEnd + 1] != Delimiter || !IsXref(rest[..(xrefEnd + 1)]))
            {
                return false;
            }

            xref = rest[..(xrefEnd + 1)];
            rest = rest[(xrefEnd + 2)..];
        }

        var tagEnd = rest.IndexOf(Delimiter, StringComparison.Ordinal);
        tag = tagEnd < 0 ? rest : rest[..tagEnd];
        lineValue = tagEnd < 0 ? null : rest[(tagEnd + 1)..];

        return IsTag(tag);
    }

    /// <summary>
    /// Whether text matches production Level: "0" / nonzero *DIGIT, small enough to be an int.
    /// </summary>
    private static bool IsLevel(string text)
    {
        var isDigits = text.All(char.IsAsciiDigit);
        var hasLeadingZero = text.Length > 1 && text[0] == '0';

        return isDigits && !hasLeadingZero && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    /// Whether text matches production Xref, atsign 1*tagchar atsign, which also matches the void pointer @VOID@.
    /// </summary>
    private static bool IsXref(string text)
    {
        return text.Length > 2 && text[0] == '@' && text[^1] == '@' && text[1..^1].All(IsTagCharacter);
    }

    /// <summary>
    /// Whether text matches production Tag: ucletter *tagchar, or underscore 1*tagchar.
    /// </summary>
    private static bool IsTag(string text)
    {
        if (text.Length == 0 || !text.All(IsTagCharacter))
        {
            return false;
        }

        return char.IsAsciiLetterUpper(text[0]) || (text[0] == '_' && text.Length > 1);
    }

    private static bool IsTagCharacter(char character)
    {
        return char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character) || character == '_';
    }

    private void ParseLine(string line, int lineNumber, List<Gedcom7TreeNode> open)
    {
        if (!TrySplit(line, out var level, out var xref, out var tag, out var lineValue))
        {
            Errors.Add($"line {lineNumber} doesn't match the 7.0 line grammar: '{line}'");
            return;
        }

        if (level > open.Count)
        {
            Errors.Add($"line {lineNumber} is more than one level below the line before it: '{line}'");
            return;
        }

        if (xref == VoidPointer)
        {
            Errors.Add($"line {lineNumber} uses @VOID@, the null pointer, as a cross-reference identifier: '{line}'");
            return;
        }

        // grammar.abnf: a Line is Tag [D LineVal], and a LineVal has at least one character, so a space after the tag
        // must be followed by a value. 7.0.18 1 Structures makes "empty payloads and missing payloads" equivalent, so
        // the line keeps that meaning, no line value, and a CONT line still adds an empty line; the space is reported.
        if (lineValue != null && lineValue.Length == 0)
        {
            Errors.Add($"line {lineNumber} has a space after its tag but no line value: '{line}'");
            lineValue = null;
        }

        open.RemoveRange(level, open.Count - level);
        var parent = level == 0 ? null : open[level - 1];

        // 7.0.18 1 Lines: CONT lines "must appear immediately following the line whose payload they are encoding and
        // before any other line". A CONT anywhere else isn't a continuation, so it stays a structure and is compared.
        var isContinuation = tag == ContinuationTag && xref == null && parent != null && parent.Children.Count == 0;

        if (lineValue != null && lineValue.StartsWith('@') && !lineValue.StartsWith(DoubledAt, StringComparison.Ordinal) && (isContinuation || !IsXref(lineValue)))
        {
            Errors.Add($"line {lineNumber} has a line value that starts with a single @ but isn't a pointer: '{line}'");
        }

        if (isContinuation)
        {
            parent.Continue(Decode(lineValue ?? string.Empty));
            return;
        }

        var isPointer = lineValue != null && IsXref(lineValue);
        var node = new Gedcom7TreeNode(lineNumber, xref, tag, isPointer ? lineValue : Decode(lineValue), isPointer);

        if (parent == null)
        {
            Records.Add(node);
        }
        else
        {
            parent.Children.Add(node);
        }

        open.Add(node);
    }

    /// <summary>
    /// Decodes a line string: 7.0.18 1 Lines says a string whose first character is @ is written with that @
    /// doubled, and only that one.
    /// </summary>
    private static string Decode(string lineString)
    {
        if (lineString != null && lineString.StartsWith(DoubledAt, StringComparison.Ordinal))
        {
            return lineString[1..];
        }

        return lineString;
    }
}
