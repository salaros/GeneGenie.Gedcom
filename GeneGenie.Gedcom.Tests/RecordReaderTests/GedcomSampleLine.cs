// <copyright file="GedcomSampleLine.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// A line of a GEDCOM file with the lines under it. It is read without the library's parser, so that a test comparing two
/// files can't be fooled by a fault that the library's reader and writer share.
/// </summary>
/// <param name="number">The line's number in the file.</param>
/// <param name="xref">The id with its at signs, or an empty string for a line without one.</param>
/// <param name="tag">The line's tag.</param>
/// <param name="value">The value on the line itself.</param>
public sealed class GedcomSampleLine(int number, string xref, string tag, string value)
{
    // Stands for the accents on a letter, or for a letter outside ASCII, in an ANSEL file.
    private const string AnselCharacter = "\u00A4";

    private const int WindowsLatin1 = 1252;
    private const int IbmPc = 437;
    private const int Macintosh = 10000;

    /// <summary>
    /// Gets the lines under this one, without its CONC and CONT lines.
    /// </summary>
    public List<GedcomSampleLine> Children { get; } = [];

    /// <summary>
    /// Gets the CONC and CONT lines under this one, each with its number in the file. The text of a CONT starts with a line
    /// feed.
    /// </summary>
    public List<(int Number, string Text)> Continuations { get; } = [];

    /// <summary>
    /// Gets a value indicating whether the value is a pointer, such as <c>@I1@</c>.
    /// </summary>
    public bool IsPointer => Regex.IsMatch(ValueOnLine, "^@[^@#]+@$");

    /// <summary>
    /// Gets the line's number in the file.
    /// </summary>
    public int Number { get; } = number;

    /// <summary>
    /// Gets the line's tag.
    /// </summary>
    public string Tag { get; } = tag;

    /// <summary>
    /// Gets the value with the text of the CONC and CONT lines under it.
    /// </summary>
    public string Value => ValueOnLine + string.Concat(Continuations.Select(continuation => continuation.Text));

    /// <summary>
    /// Gets the value on the line itself.
    /// </summary>
    public string ValueOnLine { get; } = value;

    /// <summary>
    /// Gets the id with its at signs, or an empty string for a line without one.
    /// </summary>
    public string Xref { get; } = xref;

    /// <summary>
    /// Splits a file into its lines, which the samples end in several ways.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The lines, and whether they are in ANSEL, which .NET can't read, so that each byte is a character.</returns>
    public static (string[] Lines, bool IsAnsel) RawLines(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var text = Encoding.Latin1.GetString(bytes);
        var isAnsel = text.Contains("1 CHAR ANSEL", StringComparison.Ordinal);

        if (bytes is [0xFF, 0xFE, ..])
        {
            text = Encoding.Unicode.GetString(bytes);
        }
        else if (Utf8.IsValid(bytes))
        {
            text = Encoding.UTF8.GetString(bytes);
            isAnsel = false;
        }
        else if (!isAnsel)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var codePage = Regex.Match(text, "1 CHAR (IBMPC|MACINTOSH)").Groups[1].Value switch
            {
                "IBMPC" => IbmPc,
                "MACINTOSH" => Macintosh,
                _ => WindowsLatin1,
            };
            text = Encoding.GetEncoding(codePage).GetString(bytes);
        }

        return (Regex.Split(text, "\r\n|\n\r|\r|\n"), isAnsel);
    }

    /// <summary>
    /// Reads a file and the one written from it.
    /// </summary>
    /// <param name="path">The path of the file read.</param>
    /// <param name="writtenPath">The path of the file written.</param>
    /// <returns>The records of each: the lines at level 0, with the others under them.</returns>
    public static (List<GedcomSampleLine> Read, List<GedcomSampleLine> Written) ReadBoth(string path, string writtenPath)
    {
        var (lines, isAnsel) = RawLines(path);
        var writtenLines = RawLines(writtenPath).Lines;
        return (Records(lines, value => isAnsel ? AnselText(value) : value.Normalize()), Records(writtenLines, value => isAnsel ? WithoutAccents(value) : value.Normalize()));
    }

    private static List<GedcomSampleLine> Records(string[] lines, Func<string, string> readValue)
    {
        var records = new List<GedcomSampleLine>();
        var open = new List<GedcomSampleLine>();

        foreach (var (index, fileLine) in lines.Index())
        {
            var match = Regex.Match(fileLine, @"^\D{0,3}\s*(?<level>\d+)\s+(?:(?<xref>@[^@\s]+@)\s+)?(?<tag>\S+)(?: (?<value>.*))?$");

            if (!match.Success)
            {
                continue;
            }

            var tag = match.Groups["tag"].Value;
            var value = readValue(match.Groups["value"].Value.Replace("@@", "@"));

            if (tag is "CONC" or "CONT" && open.Count > 0)
            {
                open[^1].Continuations.Add((index + 1, tag == "CONT" ? $"\n{value}" : value));
                continue;
            }

            var level = Math.Min(int.Parse(match.Groups["level"].Value, CultureInfo.InvariantCulture), open.Count);
            var line = new GedcomSampleLine(index + 1, match.Groups["xref"].Value, tag, value);
            (level == 0 ? records : open[level - 1].Children).Add(line);
            open.RemoveRange(level, open.Count - level);
            open.Add(line);
        }

        return records;
    }

    // ANSEL writes the accents before their letter, as bytes from E0 up. A test can see from this that they are there, and
    // on which letter, but not that they are the right ones. CD and CE are GEDCOM's own, an e and an o in the middle of a line.
    private static string AnselText(string value)
    {
        var withMidlineLetters = value.Replace('\xCD', 'e').Replace('\xCE', 'o');
        var withAccentsAfter = Regex.Replace(withMidlineLetters, "([\xE0-\xFF]+)(.?)", $"$2{AnselCharacter}");
        return Regex.Replace(withAccentsAfter, "[\xA1-\xDF]+", AnselCharacter);
    }

    // ANSEL has letters of their own for an o and a u with a horn, which Unicode takes apart.
    private static string WithoutAccents(string value)
    {
        var withoutHorns = Regex.Replace(value, "[\u01A0\u01A1\u01AF\u01B0]", AnselCharacter);
        return Regex.Replace(withoutHorns.Normalize(NormalizationForm.FormD), "[^\x00-\x7F]+", AnselCharacter);
    }
}
