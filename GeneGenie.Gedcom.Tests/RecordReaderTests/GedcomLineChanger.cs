// <copyright file="GedcomLineChanger.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Makes short files, each with one record of a sample file in which one line is changed.
/// </summary>
public static class GedcomLineChanger
{
    private const int EventLineDepth = 2;
    private const string LineParts = @"^(?<level>\d+) (?:(?<xref>@[^@]+@) )?(?<tag>\S+)(?: (?<value>.*))?$";
    private const string PointerParts = "^@[^@#]+@$";

    /// <summary>
    /// Changes the first line of each kind, which is each path of tags from a record down, one at a time. The lines under
    /// all events are read the same way, so those under an event are one kind whatever the event.
    /// </summary>
    /// <param name="lines">The lines of the sample file.</param>
    /// <param name="change">What to do to a line.</param>
    /// <returns>For each changed line, its path and the lines of a file with its record and those it points to.</returns>
    public static IEnumerable<(string Path, string[] Lines)> ChangedFiles(string[] lines, GedcomLineChange change)
    {
        var records = Records([.. lines.Select(line => line.TrimStart()).Where(line => Regex.IsMatch(line, LineParts))]);
        var kinds = records.Select(record => Regex.Match(record[0], LineParts).Groups)
            .Where(groups => groups["xref"].Length > 0)
            .ToDictionary(groups => groups["xref"].Value, groups => groups["tag"].Value);
        var pathsDone = new HashSet<string>(StringComparer.Ordinal);

        foreach (var record in records)
        {
            var tags = new List<string>();

            for (var index = 0; index < record.Count; index++)
            {
                var parts = Regex.Match(record[index], LineParts).Groups;
                var level = int.Parse(parts["level"].Value, CultureInfo.InvariantCulture);
                tags.RemoveRange(level, tags.Count - level);
                tags.Add(parts["tag"].Value);
                var path = string.Join('.', tags);
                var kind = tags.Count > EventLineDepth && IsEvent(tags) ? string.Join('.', [tags[0], "event", .. tags[EventLineDepth..]]) : path;

                if (level > 0 && parts["tag"].Value is not ("CONC" or "CONT") && pathsDone.Add(kind))
                {
                    yield return (path, File(Changed(record, index, change, kinds), kinds));
                }
            }
        }
    }

    private static bool IsEvent(List<string> tags)
    {
        return tags[0] is "INDI" or "FAM" && !tags[1].StartsWith('_') && tags[1] is not ("ADOP" or "ASSO" or "CHAN" or "CHIL" or "FAMC" or "FAMS" or "NAME" or "NOTE" or "OBJE"
            or "REFN" or "SLGS" or "SOUR" or "BAPL" or "CONL" or "ENDL" or "SLGC");
    }

    private static List<List<string>> Records(List<string> lines)
    {
        var records = new List<List<string>>();

        foreach (var line in lines)
        {
            if (line.StartsWith('0'))
            {
                records.Add([]);
            }

            records[^1].Add(line);
        }

        return records;
    }

    private static List<string> Changed(List<string> record, int index, GedcomLineChange change, Dictionary<string, string> kinds)
    {
        var parts = Regex.Match(record[index], LineParts).Groups;
        var level = int.Parse(parts["level"].Value, CultureInfo.InvariantCulture);
        var start = $"{level} {parts["tag"].Value}";
        var end = index + 1 + record.Skip(index + 1).TakeWhile(line => line[0] - '0' > level).Count();
        var changed = record.ToList();

        switch (change)
        {
            case GedcomLineChange.Repeated:
                changed.Insert(end, $"{start} {OtherValue(parts["value"].Value, kinds)}".TrimEnd());
                break;
            case GedcomLineChange.RepeatedWithLines:
                changed.InsertRange(end, [$"{start} {OtherValue(parts["value"].Value, kinds)}".TrimEnd(), .. record[(index + 1)..end]]);
                break;
            case GedcomLineChange.GivenText:
                changed[index] = $"{start} Zz text";
                break;
            case GedcomLineChange.GivenPointer:
                changed[index] = $"{start} @{kinds.Keys.First().Trim('@')}@";
                break;
            case GedcomLineChange.Emptied:
                changed[index] = start;
                break;
            case GedcomLineChange.Continued:
                changed.Insert(index + 1, $"{level + 1} CONT Zz continued");
                break;
            case GedcomLineChange.GivenUnknownLine:
                changed.Insert(end, $"{level + 1} FOO Zz unknown");
                break;
            case GedcomLineChange.GivenCustomLine:
                changed.InsertRange(end, [$"{level + 1} _FOO Zz custom", $"{level + 2} DATE 1 JAN 1801"]);
                break;
            case GedcomLineChange.EmptiedAndGivenCustomLine:
                changed[index] = start;
                changed.Insert(end, $"{level + 1} _FOO Zz custom");
                break;
            case GedcomLineChange.GivenNote:
                changed.Insert(end, $"{level + 1} NOTE Zz note");
                break;
        }

        return changed;
    }

    // Another value of the same kind: a pointer to another record like it, or a date or number that differs.
    private static string OtherValue(string value, Dictionary<string, string> kinds)
    {
        if (Regex.IsMatch(value, PointerParts))
        {
            var kind = kinds.GetValueOrDefault(value);
            return kinds.FirstOrDefault(other => other.Value == kind && other.Key != value).Key ?? value;
        }

        if (value.Length == 0)
        {
            return value;
        }

        return Regex.IsMatch(value, @"\b1\d{3}\b") ? Regex.Replace(value, @"\b1\d{3}\b", "1777") : int.TryParse(value, out var number) ? $"{number + 1}" : $"Zz {value}";
    }

    // The records that this one points to have only their first lines.
    private static string[] File(List<string> record, Dictionary<string, string> kinds)
    {
        var ownXref = Regex.Match(record[0], LineParts).Groups["xref"].Value;
        var pointers = record.Select(line => Regex.Match(line, LineParts).Groups["value"].Value)
            .Where(value => value != ownXref && kinds.ContainsKey(value))
            .Distinct();
        var others = pointers.SelectMany(pointer => FirstLines(pointer, kinds[pointer]));
        string[] header = record[0].StartsWith("0 HEAD", StringComparison.Ordinal) ? [] : ["0 HEAD", "1 SOUR MyApp", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8"];

        return [.. header, .. record, .. others, "0 TRLR"];
    }

    private static string[] FirstLines(string xref, string tag)
    {
        return tag switch
        {
            "NOTE" => [$"0 {xref} NOTE Text of {xref.Trim('@')}"],
            "OBJE" => [$"0 {xref} OBJE", "1 FILE a.jpg", "2 FORM jpg"],
            "REPO" or "SUBM" => [$"0 {xref} {tag}", "1 NAME Someone"],
            _ => [$"0 {xref} {tag}"],
        };
    }
}
