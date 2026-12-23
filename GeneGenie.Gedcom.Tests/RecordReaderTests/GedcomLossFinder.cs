// <copyright file="GedcomLossFinder.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Finds the lines of a 5.5.1 file that are neither in the file written from it nor reported. A line counts as written when
/// the same record has it, with the same value, under the same lines.
/// </summary>
public sealed class GedcomLossFinder
{
    // The structures 5.5.1 also allows without a record of their own, which the reader gives one.
    private static readonly string[] InPlaceTags = ["NOTE", "OBJE", "REPO", "SOUR", "SUBM"];

    private readonly HashSet<string> idsRead;
    private readonly Dictionary<string, GedcomSampleLine> recordsWritten;
    private readonly ILookup<int, GedcomReaderWarning> warnings;

    private GedcomLossFinder(List<GedcomSampleLine> read, List<GedcomSampleLine> written, IEnumerable<GedcomReaderWarning> warnings)
    {
        idsRead = read.Select(record => record.Xref).Where(xref => xref.Length > 0).ToHashSet(StringComparer.Ordinal);
        recordsWritten = written.Where(record => record.Xref.Length > 0).DistinctBy(record => record.Xref).ToDictionary(record => record.Xref);
        this.warnings = warnings.ToLookup(warning => warning.LineNumber);
    }

    /// <summary>
    /// Compares a file with the one written from it.
    /// </summary>
    /// <param name="read">The records of the file read.</param>
    /// <param name="written">The records of the file written.</param>
    /// <param name="warnings">What the reader reported.</param>
    /// <returns>The path and value of each line that was lost, after its number.</returns>
    public static List<string> LostLines(List<GedcomSampleLine> read, List<GedcomSampleLine> written, IEnumerable<GedcomReaderWarning> warnings)
    {
        var finder = new GedcomLossFinder(read, written, warnings);
        return finder.Lost(string.Empty, read, written);
    }

    // The lines that say nothing which isn't there without them, or that the program that saves a file writes for itself.
    private static bool IsLeftOutOnPurpose(string path, GedcomSampleLine line)
    {
        return path.Split('.') switch
        {
            ["HEAD", "DATE" or "GEDC" or "CHAR"] or ["HEAD", "SOUR", "NAME" or "VERS" or "CORP"] => true,

            // A TYPE that repeats the tag it is under, such as BAPM's TYPE BAPM.
            [.., var parent, "TYPE"] when line.Value == parent => true,

            // Family Tree Maker's word for a child of a parent by birth, which is what CHIL says without it.
            ["FAM", "CHIL", "_FREL" or "_MREL"] => line.Value == "Natural",
            _ => false,
        };
    }

    private static bool HasSameValue(string tag, string read, string written)
    {
        // 5.5.1 lets a program write these words and numbers in more than one way.
        var isWord = tag is "ADOP" or "AGE" or "DATE" or "FORM" or "MEDI" or "ORDI" or "PEDI" or "RESN" or "SEX" or "TYPE";
        var comparison = isWord ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (tag == "AGE")
        {
            read = Regex.Replace(read, "(?<=[<>]) ", string.Empty);
            written = Regex.Replace(written, "(?<=[<>]) ", string.Empty);
        }

        return read.Trim().Equals(written.Trim(), comparison);
    }

    // The line the reader reads some programs' own tags for a person as.
    private static GedcomSampleLine AsRead(GedcomSampleLine line)
    {
        if (line.IsPointer)
        {
            return line;
        }

        var (tag, value, type) = line.Tag switch
        {
            "_MILT" => ("EVEN", "Military Service", line.Value),
            "_MDCL" => ("FACT", "Medical", line.Value),
            "_HEIG" => ("FACT", "Height", line.Value),
            "_WEIG" => ("FACT", "Weight", line.Value),
            _ => default,
        };

        // Family Tree Maker's ALIA is another name, not a pointer.
        if (line.Tag == "ALIA" && line.Value.Length > 0)
        {
            (tag, value, type) = ("NAME", line.Value, "aka");
        }

        if (tag == null)
        {
            return line;
        }

        var lineAsRead = new GedcomSampleLine(line.Number, string.Empty, tag, value);
        lineAsRead.Children.AddRange(line.Children);

        if (type.Length > 0)
        {
            lineAsRead.Children.Add(new GedcomSampleLine(line.Number, string.Empty, "TYPE", type));
        }

        return lineAsRead;
    }

    private static string FirstValue(GedcomSampleLine line, string tag)
    {
        return line.Children.Find(child => child.Tag == tag)?.Value ?? string.Empty;
    }

    // Puts what a record written in place holds where the pointer to it is, and gives a multimedia file's FORM and TITL one
    // place, as 5.5.1 has them beside FILE in place and under it in a record.
    private List<GedcomSampleLine> LinesUnder(string path, GedcomSampleLine line, bool isWritten)
    {
        var lines = isWritten ? line.Children.ToList() : line.Children.ConvertAll(AsRead);

        if (isWritten && Target(line) is { } record)
        {
            lines.AddRange(record.Children);
        }

        if (line.Tag == "OBJE")
        {
            lines.AddRange(lines.Where(child => child.Tag == "FILE").SelectMany(file => file.Children).ToList());
        }

        // A source with more than one TEXT has them written as one.
        if (!isWritten && line.Tag == "SOUR" && line.Xref.Length > 0 && lines.Where(child => child.Tag == "TEXT").ToList() is [_, _, ..] texts)
        {
            lines.RemoveAll(texts.Contains);
            lines.Add(new GedcomSampleLine(texts[0].Number, string.Empty, "TEXT", string.Join('\n', texts.Select(text => text.Value))));
        }

        // Some files have a citation's DATE and TEXT under a DATA each.
        if (line.Tag == "SOUR" && path != "HEAD.SOUR")
        {
            lines.AddRange(lines.Where(child => child.Tag == "DATA").SelectMany(data => data.Children).ToList());
            lines.RemoveAll(child => child.Tag == "DATA");
        }

        // Family Tree Maker's ADDR right under a person is written as a residence.
        if (isWritten && line.Tag == "INDI")
        {
            lines.AddRange(lines.Where(child => child.Tag == "RESI").SelectMany(residence => residence.Children).ToList());
        }

        return lines;
    }

    // The record a pointer in the file written points to, if the file read had no such record.
    private GedcomSampleLine Target(GedcomSampleLine line)
    {
        return line.IsPointer && InPlaceTags.Contains(line.Tag) && !idsRead.Contains(line.Value) ? recordsWritten.GetValueOrDefault(line.Value) : null;
    }

    private string WrittenValue(GedcomSampleLine line)
    {
        return Target(line) switch
        {
            null => line.Value,
            { Tag: "SOUR" } source => FirstValue(source, "TITL"),
            { Tag: "SUBM" or "REPO" } named => FirstValue(named, "NAME"),
            { Tag: "NOTE" } note => note.Value,
            _ => string.Empty,
        };
    }

    // The lines lost from one group of lines with the same parent. Each is matched with the written line that loses least.
    private List<string> Lost(string parentPath, List<GedcomSampleLine> read, List<GedcomSampleLine> written)
    {
        var lost = new List<string>();
        var unmatched = written.ToList();

        // The empty ones last, as they match any with their tag.
        foreach (var line in read.OrderBy(line => line.Value.Length == 0))
        {
            var path = parentPath.Length == 0 ? line.Tag : $"{parentPath}.{line.Tag}";

            if (IsLeftOutOnPurpose(path, line) || IsReportedAsDropped(line))
            {
                continue;
            }

            // HEAD.SOUR names the program that saves the file.
            var isValueReported = IsValueReported(line) || path == "HEAD.SOUR";
            var best = unmatched
                .Where(candidate => candidate.Tag == line.Tag && candidate.Xref == line.Xref
                    && (isValueReported || line.Value.Length == 0 || HasSameValue(line.Tag, ValueNotReported(line), WrittenValue(candidate))))
                .Select(candidate => (Line: candidate, Lost: Lost(path, LinesUnder(path, line, isWritten: false), LinesUnder(path, candidate, isWritten: true))))
                .OrderBy(candidate => candidate.Lost.Count)
                .FirstOrDefault();

            if (best.Line != null)
            {
                unmatched.Remove(best.Line);
                lost.AddRange(best.Lost);
            }
            else
            {
                var lostUnder = Lost(path, LinesUnder(path, line, isWritten: false), []);

                // An empty line says nothing without lines under it, or once those were reported, unless it is an event.
                var isEvent = parentPath is "FAM" or "INDI" && line.Tag != "NCHI" && GedcomEvent.TryTagToType(line.Tag, out _);
                var isEmpty = line.Value.Length == 0 && lostUnder.Count == 0 && !isEvent;

                if (!isValueReported && !isEmpty)
                {
                    lost.Add($"{line.Number}: {path} {line.Value}");
                }

                lost.AddRange(lostUnder);
            }
        }

        return lost;
    }

    // The value without the CONC and CONT lines that were reported.
    private string ValueNotReported(GedcomSampleLine line)
    {
        return line.ValueOnLine + string.Concat(line.Continuations.Where(continuation => !warnings.Contains(continuation.Number)).Select(continuation => continuation.Text));
    }

    // A warning that a line was dropped is about the lines under it too.
    private bool IsReportedAsDropped(GedcomSampleLine line)
    {
        return warnings[line.Number].Any(warning => warning.Code is GedcomReaderWarningCode.UnknownTag
            or GedcomReaderWarningCode.RecordWithoutXref or GedcomReaderWarningCode.EmptyNoteDropped);
    }

    // A warning about a value is about that line alone, and some say that the value was kept.
    private bool IsValueReported(GedcomSampleLine line)
    {
        return warnings[line.Number].Any(warning => warning.Code == GedcomReaderWarningCode.InvalidValue
            && !warning.Message.Contains("kept", StringComparison.Ordinal));
    }
}
