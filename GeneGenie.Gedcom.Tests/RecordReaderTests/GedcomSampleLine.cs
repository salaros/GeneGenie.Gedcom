// <copyright file="GedcomSampleLine.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// A line of a sample file that has a value, with the text of the CONC and CONT lines under it.
/// </summary>
/// <param name="number">The line's number in the file.</param>
/// <param name="tags">The tags from the record down to the line.</param>
/// <param name="value">The value on the line itself.</param>
public sealed class GedcomSampleLine(int number, string[] tags, string value)
{
    private readonly StringBuilder text = new(value);

    /// <summary>
    /// Gets the line's number in the file.
    /// </summary>
    public int Number { get; } = number;

    /// <summary>
    /// Gets the line's tag.
    /// </summary>
    public string Tag { get; } = tags[^1];

    /// <summary>
    /// Gets the tags from the record down to the line, with dots between them.
    /// </summary>
    public string Path { get; } = string.Join('.', tags);

    /// <summary>
    /// Gets the printable ASCII characters of the value. The sample files are in several character sets, which all have
    /// those in common, and files differ in where they break a line.
    /// </summary>
    public string Value => string.Concat(text.ToString().Replace("@@", "@").Where(character => character is > ' ' and <= '~'));

    /// <summary>
    /// Reads the lines of a file, with each CONC and CONT added to the line above it.
    /// </summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The lines, those without a value included.</returns>
    public static List<GedcomSampleLine> ReadFile(string path)
    {
        var lines = new List<GedcomSampleLine>();
        var tags = new List<string>();
        var number = 0;

        foreach (var fileLine in Regex.Split(File.ReadAllText(path, Encoding.Latin1), "\r\n|\n\r|\r|\n"))
        {
            number++;
            var match = Regex.Match(fileLine, @"^\D{0,3}\s*(?<level>\d+)\s+(?:@[^@\s]+@\s+)?(?<tag>\S+)(?: (?<value>.*))?$");

            if (!match.Success)
            {
                continue;
            }

            var tag = match.Groups["tag"].Value;
            var value = match.Groups["value"].Value;

            if (tag is "CONC" or "CONT" && lines.Count > 0)
            {
                lines[^1].text.Append(value);
                continue;
            }

            var level = Math.Min(int.Parse(match.Groups["level"].Value, CultureInfo.InvariantCulture), tags.Count);
            tags.RemoveRange(level, tags.Count - level);
            tags.Add(tag);
            lines.Add(new GedcomSampleLine(number, [.. tags], value));
        }

        return lines;
    }
}
