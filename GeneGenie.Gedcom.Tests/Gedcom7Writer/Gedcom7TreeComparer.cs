// <copyright file="Gedcom7TreeComparer.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Compares two GEDCOM 7.0 texts as GEDCOM 7.0.18 says they mean the same, and lists every way they differ. It decides
/// whether a file written by <see cref="Gedcom7RecordWriter"/> is the file that was read, so it lets through only what
/// the specification makes equal:
/// <list type="bullet">
/// <item>An initial byte-order mark, the choice of line terminator, CONT lines against a payload with line breaks,
/// and a leading <c>@@</c> against <c>@</c> (all done by <see cref="Gedcom7Tree"/>).</item>
/// <item>The order of substructures with different tags; the order of those with the same tag is kept (7.0.18 1
/// Structures: "Substructures with the same structure type are in a fixed order, but substructures with different
/// structure types may be reordered").</item>
/// <item>The order of records, which aren't substructures, so 7.0.18 gives it no meaning, except that "Every dataset
/// must begin with a header pseudo-structure and end with a trailer pseudo-structure" (1 The Header and Trailer),
/// which is checked.</item>
/// <item>Cross-reference identifiers, which "are not retained between data streams" (7.0.18 1 Lines): records are
/// paired by what they hold (<see cref="Gedcom7RecordPairing"/>), and every pointer must point to the record paired
/// with the one it pointed to. A record with no id may be paired with one whose id nothing points to. A pointer to an
/// id that no record has may point to another such id, as long as each one read stays one written.</item>
/// <item>What a writer has to write for itself: HEAD.SOUR and HEAD.DATE with everything under them, and
/// HEAD.GEDC.VERS when the input's is 7.0 or 7.0.x and the output's is 7.0.x.</item>
/// </list>
/// Everything else is compared exactly, with no case folding or trimming.
/// </summary>
public sealed class Gedcom7TreeComparer
{
    private const string Header = "HEAD";
    private const string PathSeparator = " > ";
    private const string Trailer = "TRLR";
    private const string Version70 = "7.0";
    private const string Version70PatchPrefix = "7.0.";

    // The tags from the header down to the version of GEDCOM the file follows.
    private static readonly string[] VersionTags = [Header, "GEDC", "VERS"];

    // HEAD's substructures that say which program wrote the file and when, so a writer must write its own.
    private static readonly string[] WriterOwnedHeaderTags = ["SOUR", "DATE"];

    private readonly HashSet<string> actualIds = [];
    private readonly List<string> differences = [];
    private readonly HashSet<string> expectedIds = [];
    private readonly Dictionary<string, string> writtenDanglingIdOf = [];
    private readonly Dictionary<string, string> writtenIdOf = [];

    /// <summary>
    /// Lists every way the actual text differs from the expected one.
    /// </summary>
    /// <param name="expected">The GEDCOM 7.0 text that was read.</param>
    /// <param name="actual">The GEDCOM 7.0 text that was written.</param>
    /// <returns>Each difference, with the path to it, such as
    /// <c>INDI @I1@ &gt; BIRT &gt; DATE: expected '1 JAN 1900', got '1 JAN 1900 '</c>; empty when the texts mean the
    /// same.</returns>
    public static IReadOnlyList<string> Compare(string expected, string actual)
    {
        var comparer = new Gedcom7TreeComparer();
        comparer.CompareTrees(Gedcom7Tree.Parse(expected), Gedcom7Tree.Parse(actual));
        return comparer.differences;
    }

    private static string Describe(Gedcom7TreeNode node)
    {
        if (node.Payload == null)
        {
            return "no payload";
        }

        if (node.IsPointer)
        {
            return $"pointer {node.Payload}";
        }

        return $"'{node.Payload.Replace("\n", "\\n", StringComparison.Ordinal)}'";
    }

    private static string Summarise(Gedcom7TreeNode node)
    {
        var id = node.Xref == null ? string.Empty : $"{node.Xref} ";
        var payload = node.Payload == null ? string.Empty : $" {Describe(node)}";
        var descendants = node.CountDescendants();
        var under = descendants == 0 ? string.Empty : $" with {descendants} structure(s) under it";

        return $"{id}{node.Tag}{payload}{under} (line {node.LineNumber})";
    }

    private static bool IsVersion70(string version)
    {
        return version == Version70 || IsVersion70Patch(version);
    }

    private static bool IsVersion70Patch(string version)
    {
        return version != null
            && version.StartsWith(Version70PatchPrefix, StringComparison.Ordinal)
            && version.Length > Version70PatchPrefix.Length
            && version[Version70PatchPrefix.Length..].All(char.IsAsciiDigit);
    }

    private static List<string> TagsInOrder(List<Gedcom7TreeNode> expected, List<Gedcom7TreeNode> actual)
    {
        return expected.Concat(actual).Select(node => node.Tag).Distinct(StringComparer.Ordinal).ToList();
    }

    private static List<Gedcom7TreeNode> WithTag(List<Gedcom7TreeNode> nodes, string tag)
    {
        return nodes.Where(node => node.Tag == tag).ToList();
    }

    private static string Place(Gedcom7TreeNode record)
    {
        return record == null ? "missing" : $"{record.Tag} (line {record.LineNumber})";
    }

    private static string RecordPath(Gedcom7TreeNode record, int index, int count)
    {
        if (record.Xref != null)
        {
            return $"{record.Tag} {record.Xref}";
        }

        return count > 1 ? $"{record.Tag}[{index}]" : record.Tag;
    }

    private void CompareTrees(Gedcom7Tree expected, Gedcom7Tree actual)
    {
        differences.AddRange(expected.Errors.Select(error => $"input {error}"));
        differences.AddRange(actual.Errors.Select(error => $"output {error}"));
        ReportHeaderAndTrailerPlaces("input", expected.Records);
        ReportHeaderAndTrailerPlaces("output", actual.Records);
        ReportDuplicateIds("input", expected.Records);
        ReportDuplicateIds("output", actual.Records);
        actualIds.UnionWith(actual.Records.Where(record => record.Xref != null).Select(record => record.Xref));

        var partnerOf = Gedcom7RecordPairing.Pair(expected.Records, actual.Records);
        var pairedActualRecords = partnerOf.Values.ToHashSet();
        var pairs = new List<(string Path, Gedcom7TreeNode Expected, Gedcom7TreeNode Actual)>();

        foreach (var tag in TagsInOrder(expected.Records, actual.Records))
        {
            var expectedRecords = WithTag(expected.Records, tag);
            var actualRecords = WithTag(actual.Records, tag);
            var count = Math.Max(expectedRecords.Count, actualRecords.Count);

            for (var index = 0; index < expectedRecords.Count; index++)
            {
                var expectedRecord = expectedRecords[index];
                var path = RecordPath(expectedRecord, index, count);

                if (expectedRecord.Xref != null)
                {
                    expectedIds.Add(expectedRecord.Xref);
                }

                if (!partnerOf.TryGetValue(expectedRecord, out var actualRecord))
                {
                    differences.Add($"{path}: missing; expected {Summarise(expectedRecord)}");
                    continue;
                }

                if (expectedRecord.Xref != null && actualRecord.Xref != null)
                {
                    writtenIdOf[expectedRecord.Xref] = actualRecord.Xref;
                }

                pairs.Add((path, expectedRecord, actualRecord));
            }

            for (var index = 0; index < actualRecords.Count; index++)
            {
                if (!pairedActualRecords.Contains(actualRecords[index]))
                {
                    differences.Add($"{RecordPath(actualRecords[index], index, count)}: not expected; got {Summarise(actualRecords[index])}");
                }
            }
        }

        foreach (var (path, expectedRecord, actualRecord) in pairs)
        {
            CompareNode(path, [expectedRecord.Tag], expectedRecord, actualRecord, comparePayload: true);
        }
    }

    /// <summary>
    /// Reports a file that doesn't begin with the header or end with the trailer. 7.0.18 1 The Header and Trailer:
    /// "Every dataset must begin with a header pseudo-structure and end with a trailer pseudo-structure." It is the
    /// only rule for the order of records, so it isn't caught when the records are paired.
    /// </summary>
    private void ReportHeaderAndTrailerPlaces(string side, List<Gedcom7TreeNode> records)
    {
        var first = records.FirstOrDefault();
        var last = records.LastOrDefault();

        if (first?.Tag != Header)
        {
            differences.Add($"{side}'s first record is {Place(first)}, not {Header}");
        }

        if (last?.Tag != Trailer)
        {
            differences.Add($"{side}'s last record is {Place(last)}, not {Trailer}");
        }
    }

    private void ReportDuplicateIds(string side, List<Gedcom7TreeNode> records)
    {
        var duplicates = records
            .Where(record => record.Xref != null)
            .GroupBy(record => record.Xref, StringComparer.Ordinal)
            .Where(group => group.Count() > 1);

        foreach (var duplicate in duplicates)
        {
            differences.Add($"{side} id {duplicate.Key} is on more than one record");
        }
    }

    /// <summary>
    /// Compares two paired structures and everything under them.
    /// </summary>
    /// <param name="path">Where the structure is, for the messages.</param>
    /// <param name="tags">The tags from the record down to this structure, such as HEAD, GEDC.</param>
    /// <param name="expected">The structure that was read.</param>
    /// <param name="actual">The structure that was written in its place.</param>
    /// <param name="comparePayload">False to leave the payload alone, for a version the writer writes itself.</param>
    private void CompareNode(string path, string[] tags, Gedcom7TreeNode expected, Gedcom7TreeNode actual, bool comparePayload)
    {
        if (comparePayload)
        {
            ComparePayload(path, expected, actual);
        }

        // 7.0.18 1 Lines: "A substructure or pseudo-structure must not have a cross-reference identifier." Record
        // ids are compared through the pointers to them instead.
        var isRecord = tags.Length == 1;

        if (!isRecord && expected.Xref != actual.Xref)
        {
            differences.Add($"{path}: expected id {expected.Xref ?? "none"}, got {actual.Xref ?? "none"}");
        }

        var isHeader = isRecord && tags[0] == Header;

        foreach (var tag in TagsInOrder(expected.Children, actual.Children))
        {
            if (isHeader && WriterOwnedHeaderTags.Contains(tag))
            {
                continue;
            }

            CompareGroup(path, [.. tags, tag], WithTag(expected.Children, tag), WithTag(actual.Children, tag));
        }
    }

    /// <summary>
    /// Compares the substructures with one tag, pairing them in order.
    /// </summary>
    /// <param name="parentPath">Where their superstructure is, for the messages.</param>
    /// <param name="tags">The tags from the record down to these structures, ending with their own tag.</param>
    /// <param name="expected">The structures with this tag that were read.</param>
    /// <param name="actual">The structures with this tag that were written.</param>
    private void CompareGroup(string parentPath, string[] tags, List<Gedcom7TreeNode> expected, List<Gedcom7TreeNode> actual)
    {
        var count = Math.Max(expected.Count, actual.Count);
        var tag = tags[^1];
        var isVersion = tags.SequenceEqual(VersionTags);

        for (var index = 0; index < count; index++)
        {
            var path = parentPath + PathSeparator + (count > 1 ? $"{tag}[{index}]" : tag);

            if (index >= actual.Count)
            {
                differences.Add($"{path}: missing; expected {Summarise(expected[index])}");
                continue;
            }

            if (index >= expected.Count)
            {
                differences.Add($"{path}: not expected; got {Summarise(actual[index])}");
                continue;
            }

            var isWrittenVersion = isVersion && IsVersion70(expected[index].Payload) && IsVersion70Patch(actual[index].Payload);
            CompareNode(path, tags, expected[index], actual[index], comparePayload: !isWrittenVersion);
        }
    }

    private void ComparePayload(string path, Gedcom7TreeNode expected, Gedcom7TreeNode actual)
    {
        var pointsToRecord = expected.IsPointer && expected.Payload != Gedcom7Tree.VoidPointer && expectedIds.Contains(expected.Payload);

        if (pointsToRecord)
        {
            var writtenId = writtenIdOf.GetValueOrDefault(expected.Payload);

            if (!actual.IsPointer || actual.Payload != writtenId)
            {
                var target = writtenId == null ? "a record the output doesn't have with an id" : $"the record written as {writtenId}";
                differences.Add($"{path}: expected pointer {expected.Payload}, to {target}, got {Describe(actual)}");
            }

            return;
        }

        if (expected.IsPointer && expected.Payload != Gedcom7Tree.VoidPointer)
        {
            ComparePointerToNoRecord(path, expected, actual);
            return;
        }

        // 7.0.18 1 Structures makes an empty payload and a missing one equivalent. Gedcom7Tree reads a line with a
        // space after its tag and nothing after it as having no payload, and reports the space as a grammar error.
        if (expected.IsPointer != actual.IsPointer || !string.Equals(expected.Payload, actual.Payload, StringComparison.Ordinal))
        {
            differences.Add($"{path}: expected {Describe(expected)}, got {Describe(actual)}");
        }
    }

    // A pointer to an id that no record has, which 7.0 doesn't allow but a file can hold. The writer may rename that
    // id too, so the output must point to an id that no record has either, the same one wherever the input's id is.
    private void ComparePointerToNoRecord(string path, Gedcom7TreeNode expected, Gedcom7TreeNode actual)
    {
        var isPointerToNoRecord = actual.IsPointer && actual.Payload != Gedcom7Tree.VoidPointer && !actualIds.Contains(actual.Payload);
        var writtenId = writtenDanglingIdOf.GetValueOrDefault(expected.Payload);
        var isTakenByAnother = writtenDanglingIdOf.Any(pair => pair.Key != expected.Payload && pair.Value == actual.Payload);

        if (isPointerToNoRecord && writtenId == null && !isTakenByAnother)
        {
            writtenDanglingIdOf[expected.Payload] = actual.Payload;
            return;
        }

        if (!isPointerToNoRecord || isTakenByAnother || writtenId != actual.Payload)
        {
            differences.Add($"{path}: expected pointer {expected.Payload}, to no record, got {Describe(actual)}");
        }
    }
}
