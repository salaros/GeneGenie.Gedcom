// <copyright file="Gedcom7RecordPairing.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Pairs each record that was read with the record written in its place, for <see cref="Gedcom7TreeComparer"/>.
/// <para>
/// Their order can't pair them. 7.0.18 1 Structures gives order a meaning only among substructures: "The collection of
/// substructures is partially ordered. Substructures with the same structure type are in a fixed order, but
/// substructures with different structure types may be reordered." Records aren't substructures, and the only rule
/// for their order is that "Every dataset must begin with a header pseudo-structure and end with a trailer
/// pseudo-structure" (1 The Header and Trailer), which the comparer checks for itself.
/// </para>
/// <para>
/// Their ids can't pair them either, because ids "are not retained between data streams" (1 Lines). So records are
/// paired by what they hold and by where they stand among the other records: the records they point to, and the
/// records that point to them and from where. The records of both files are sorted into classes of records alike in
/// all of that. When every class holds as many records read as written, the records pair within their classes, trying
/// each partner in turn where a class holds more than one, until every pointer points to the partner of the record it
/// pointed to. So when the two files hold the same records, the pairing reports no difference. The one exception is a
/// pointer to an id that no record has, which is told only from @VOID@, so records that differ only in which such id
/// they point to may pair either way.
/// </para>
/// <para>
/// Otherwise the records pair one at a time: those alone in a class with one partner first, then any two in one
/// class, then the two that differ the least, and the classes are sorted again around each new pair. The header and
/// the trailer, which the comparer compares however they differ, pair before all of them.
/// </para>
/// </summary>
public sealed class Gedcom7RecordPairing
{
    private const string Header = "HEAD";
    private const char PathSeparator = '/';
    private const string Trailer = "TRLR";

    // The records a file has one of, which pair before the others.
    private static readonly string[] OnlyRecordTags = [Header, Trailer];

    private readonly Dictionary<string, Gedcom7TreeNode> actualById = [];
    private readonly List<Gedcom7TreeNode> actualRecords;
    private readonly Dictionary<Gedcom7TreeNode, int> classOf = [];
    private readonly Dictionary<string, Gedcom7TreeNode> expectedById = [];
    private readonly List<Gedcom7TreeNode> expectedRecords;
    private readonly Dictionary<Gedcom7TreeNode, List<(Gedcom7TreeNode Referrer, string Path)>> incomingOf = [];
    private readonly Dictionary<Gedcom7TreeNode, Gedcom7TreeNode> partnerOf = [];
    private int pinCount;
    private readonly Dictionary<Gedcom7TreeNode, int> pinOf = [];
    private readonly List<(Gedcom7TreeNode Record, bool IsExpected)> records;
    private readonly HashSet<Gedcom7TreeNode> settled = [];

    private Gedcom7RecordPairing(List<Gedcom7TreeNode> expectedRecords, List<Gedcom7TreeNode> actualRecords)
    {
        this.actualRecords = actualRecords;
        this.expectedRecords = expectedRecords;
        records = expectedRecords.Select(record => (record, true)).Concat(actualRecords.Select(record => (record, false))).ToList();

        foreach (var record in expectedRecords.Where(record => record.Xref != null))
        {
            expectedById.TryAdd(record.Xref, record);
        }

        foreach (var record in actualRecords.Where(record => record.Xref != null))
        {
            actualById.TryAdd(record.Xref, record);
        }

        foreach (var (record, _) in records)
        {
            incomingOf[record] = [];
        }

        foreach (var (record, isExpected) in records)
        {
            AddIncoming(record, record, string.Empty, ById(isExpected));
        }
    }

    /// <summary>
    /// Pairs the records that were read with the records that were written.
    /// </summary>
    /// <param name="expectedRecords">The records that were read, the header and trailer included.</param>
    /// <param name="actualRecords">The records that were written.</param>
    /// <returns>For each record read that has a partner, the record written in its place. A record has at most one
    /// partner, and only one with its tag.</returns>
    public static Dictionary<Gedcom7TreeNode, Gedcom7TreeNode> Pair(List<Gedcom7TreeNode> expectedRecords, List<Gedcom7TreeNode> actualRecords)
    {
        ArgumentNullException.ThrowIfNull(expectedRecords);
        ArgumentNullException.ThrowIfNull(actualRecords);

        var pairing = new Gedcom7RecordPairing(expectedRecords, actualRecords);
        pairing.PinHeaderAndTrailer();
        var isPaired = pairing.TryPairExactly();

        while (!isPaired && pairing.TryPinNextPair())
        {
            isPaired = pairing.TryPairExactly();
        }

        return pairing.partnerOf;
    }

    /// <summary>
    /// Writes a structure as text that is the same for two structures exactly when they hold the same: substructures
    /// with different tags in any order, those with the same tag in theirs, and each pointer as the class of the record
    /// it points to.
    /// </summary>
    private void AppendSignature(StringBuilder signature, Gedcom7TreeNode node, Dictionary<string, Gedcom7TreeNode> byId)
    {
        signature.Append('(').Append(node.Tag).Append(' ');

        if (node.IsPointer && byId.TryGetValue(node.Payload, out var target))
        {
            signature.Append('R').Append(classOf[target]);
        }
        else if (node.IsPointer)
        {
            signature.Append(node.Payload == Gedcom7Tree.VoidPointer ? "V" : "N");
        }
        else if (node.Payload != null)
        {
            // The length keeps a payload from running into what follows it.
            signature.Append('T').Append(node.Payload.Length).Append(':').Append(node.Payload);
        }

        foreach (var child in node.Children.OrderBy(child => child.Tag, StringComparer.Ordinal))
        {
            AppendSignature(signature, child, byId);
        }

        signature.Append(')');
    }

    /// <summary>
    /// Writes the pointers to a record as text: the class of each record that points to it, and the place of the
    /// pointer in that record, in an order of their own.
    /// </summary>
    private void AppendIncomingSignature(StringBuilder signature, Gedcom7TreeNode record)
    {
        var pointers = incomingOf[record]
            .Select(incoming => $"{classOf[incoming.Referrer]}:{incoming.Path};")
            .Order(StringComparer.Ordinal);

        signature.Append('<').AppendJoin(string.Empty, pointers);
    }

    /// <summary>
    /// Notes each pointer in a structure, and under it, as pointing to its record from the record that holds it. The
    /// pointer's place is the tags down to it, each with its index among the substructures with that tag.
    /// </summary>
    private void AddIncoming(Gedcom7TreeNode referrer, Gedcom7TreeNode node, string path, Dictionary<string, Gedcom7TreeNode> byId)
    {
        if (node.IsPointer && byId.TryGetValue(node.Payload, out var target))
        {
            incomingOf[target].Add((referrer, path));
        }

        foreach (var group in node.Children.GroupBy(child => child.Tag, StringComparer.Ordinal))
        {
            foreach (var (index, child) in group.Index())
            {
                AddIncoming(referrer, child, $"{path}{PathSeparator}{child.Tag}#{index}", byId);
            }
        }
    }

    private Dictionary<string, Gedcom7TreeNode> ById(bool isExpected)
    {
        return isExpected ? expectedById : actualById;
    }

    /// <summary>
    /// Lists the classes, each with its records read and its records written, in the order of their first record.
    /// </summary>
    private List<(List<Gedcom7TreeNode> Expected, List<Gedcom7TreeNode> Actual)> Classes()
    {
        return records
            .GroupBy(entry => classOf[entry.Record])
            .Select(group => (
                group.Where(entry => entry.IsExpected).Select(entry => entry.Record).ToList(),
                group.Where(entry => !entry.IsExpected).Select(entry => entry.Record).ToList()))
            .ToList();
    }

    /// <summary>
    /// Counts the ways two structures differ, the way the comparer pairs their substructures: a payload that differs,
    /// and each structure one has and the other doesn't, with those under it.
    /// </summary>
    private int Distance(Gedcom7TreeNode expected, Gedcom7TreeNode actual)
    {
        var distance = IsSamePayload(expected, actual) ? 0 : 1;
        var tags = expected.Children.Concat(actual.Children).Select(child => child.Tag).Distinct(StringComparer.Ordinal);

        foreach (var tag in tags)
        {
            var expectedChildren = expected.Children.Where(child => child.Tag == tag).ToList();
            var actualChildren = actual.Children.Where(child => child.Tag == tag).ToList();

            for (var index = 0; index < Math.Max(expectedChildren.Count, actualChildren.Count); index++)
            {
                if (index >= expectedChildren.Count)
                {
                    distance += 1 + actualChildren[index].CountDescendants();
                }
                else if (index >= actualChildren.Count)
                {
                    distance += 1 + expectedChildren[index].CountDescendants();
                }
                else
                {
                    distance += Distance(expectedChildren[index], actualChildren[index]);
                }
            }
        }

        return distance;
    }

    private bool IsSamePayload(Gedcom7TreeNode expected, Gedcom7TreeNode actual)
    {
        if (expected.IsPointer && actual.IsPointer)
        {
            return IsSameTarget(expected.Payload, actual.Payload);
        }

        return expected.IsPointer == actual.IsPointer && string.Equals(expected.Payload, actual.Payload, StringComparison.Ordinal);
    }

    /// <summary>
    /// Whether two pointers point to the same record: to records in one class, which are partners or could still
    /// become partners, or both to no record, or both to @VOID@.
    /// </summary>
    private bool IsSameTarget(string expectedPointer, string actualPointer)
    {
        var hasExpectedTarget = expectedById.TryGetValue(expectedPointer, out var expectedTarget);
        var hasActualTarget = actualById.TryGetValue(actualPointer, out var actualTarget);

        if (hasExpectedTarget && hasActualTarget)
        {
            return classOf[expectedTarget] == classOf[actualTarget];
        }

        var isExpectedVoid = expectedPointer == Gedcom7Tree.VoidPointer;
        var isActualVoid = actualPointer == Gedcom7Tree.VoidPointer;

        return !hasExpectedTarget && !hasActualTarget && isExpectedVoid == isActualVoid;
    }

    /// <summary>
    /// Pairs two records, and gives them a class of their own.
    /// </summary>
    /// <param name="expected">The record read.</param>
    /// <param name="actual">The record written.</param>
    /// <param name="isSettled">True when the pair stands however the two differ; false when it is a trial, which
    /// still holds only while the two stay alike.</param>
    private void Pin(Gedcom7TreeNode expected, Gedcom7TreeNode actual, bool isSettled)
    {
        partnerOf[expected] = actual;
        pinOf[expected] = pinCount;
        pinOf[actual] = pinCount;
        pinCount++;

        if (isSettled)
        {
            settled.Add(expected);
            settled.Add(actual);
        }
    }

    /// <summary>
    /// Pairs the first header read with the first written, and the first trailer with the first trailer. A file has
    /// one of each, which the comparer compares itself, leaving out what a writer writes for itself.
    /// </summary>
    private void PinHeaderAndTrailer()
    {
        foreach (var tag in OnlyRecordTags)
        {
            var expected = expectedRecords.FirstOrDefault(record => record.Tag == tag);
            var actual = actualRecords.FirstOrDefault(record => record.Tag == tag);

            if (expected != null && actual != null)
            {
                Pin(expected, actual, isSettled: true);
            }
        }
    }

    /// <summary>
    /// Sorts the records of both sides into classes, starting from the pairs: each pair in a class of its own, and all
    /// other records in one class. Each round splits the classes by what their records hold, the classes of the
    /// records they point to and those of the records that point to them, until a round splits none. A settled pair
    /// is never split.
    /// </summary>
    private void Refine()
    {
        foreach (var (record, _) in records)
        {
            classOf[record] = pinOf.TryGetValue(record, out var pin) ? pin + 1 : 0;
        }

        var classCount = classOf.Values.Distinct().Count();

        while (true)
        {
            var classOfSignature = new Dictionary<string, int>(StringComparer.Ordinal);
            var nextClassOf = new Dictionary<Gedcom7TreeNode, int>();

            foreach (var (record, isExpected) in records)
            {
                // The record's class from the round before leads its signature, so a round can only split classes.
                var signature = new StringBuilder().Append(classOf[record]);

                if (!settled.Contains(record))
                {
                    AppendSignature(signature, record, ById(isExpected));
                    AppendIncomingSignature(signature, record);
                }

                var text = signature.ToString();
                classOfSignature.TryAdd(text, classOfSignature.Count);
                nextClassOf[record] = classOfSignature[text];
            }

            if (classOfSignature.Count == classCount)
            {
                return;
            }

            classCount = classOfSignature.Count;

            foreach (var (record, recordClass) in nextClassOf)
            {
                classOf[record] = recordClass;
            }
        }
    }

    /// <summary>
    /// Finds the unpaired records, one read and one written with the same tag, that differ the least; between pairs
    /// that differ as little, the earliest read, then the earliest written.
    /// </summary>
    private bool TryFindClosestPair(out Gedcom7TreeNode closestExpected, out Gedcom7TreeNode closestActual)
    {
        closestExpected = null;
        closestActual = null;
        var leastDistance = int.MaxValue;

        foreach (var expected in expectedRecords.Where(record => !pinOf.ContainsKey(record)))
        {
            foreach (var actual in actualRecords.Where(record => record.Tag == expected.Tag && !pinOf.ContainsKey(record)))
            {
                var distance = Distance(expected, actual);

                if (distance >= leastDistance)
                {
                    continue;
                }

                closestExpected = expected;
                closestActual = actual;
                leastDistance = distance;

                if (distance == 0)
                {
                    return true;
                }
            }
        }

        return closestExpected != null;
    }

    /// <summary>
    /// Pairs every record not yet paired with one alike in everything, so that every pointer points to the partner
    /// of the record it pointed to. Where a class holds more than one record from each side, its first record read is
    /// tried with each of the class's records written in turn.
    /// </summary>
    /// <returns>True when every record is paired; false, with no record paired, when no such pairing exists.</returns>
    private bool TryPairExactly()
    {
        Refine();
        var classes = Classes();

        if (classes.Any(recordClass => recordClass.Expected.Count != recordClass.Actual.Count))
        {
            return false;
        }

        var openIndex = classes.FindIndex(recordClass => recordClass.Expected.Count > 1);

        if (openIndex < 0)
        {
            foreach (var (expected, actual) in classes.Where(recordClass => !partnerOf.ContainsKey(recordClass.Expected[0])))
            {
                Pin(expected[0], actual[0], isSettled: false);
            }

            return true;
        }

        var (openExpected, openActual) = classes[openIndex];

        foreach (var actual in openActual)
        {
            Pin(openExpected[0], actual, isSettled: false);

            if (TryPairExactly())
            {
                return true;
            }

            Unpin(openExpected[0], actual);
        }

        return false;
    }

    /// <summary>
    /// Settles the next pairs when the records can't all pair exactly: every record alone in its class with one
    /// partner; else the first record read in a class that also holds a record written, with the first such record;
    /// else the closest pair.
    /// </summary>
    /// <returns>False when no record read and record written with the same tag are left to pair.</returns>
    private bool TryPinNextPair()
    {
        Refine();
        var classes = Classes().Where(recordClass => recordClass.Expected.Concat(recordClass.Actual).All(record => !pinOf.ContainsKey(record))).ToList();
        var onlyPairs = classes.Where(recordClass => recordClass.Expected.Count == 1 && recordClass.Actual.Count == 1).ToList();

        foreach (var (expected, actual) in onlyPairs)
        {
            Pin(expected[0], actual[0], isSettled: true);
        }

        if (onlyPairs.Count > 0)
        {
            return true;
        }

        var sharedIndex = classes.FindIndex(recordClass => recordClass.Expected.Count > 0 && recordClass.Actual.Count > 0);

        if (sharedIndex >= 0)
        {
            Pin(classes[sharedIndex].Expected[0], classes[sharedIndex].Actual[0], isSettled: true);
            return true;
        }

        if (!TryFindClosestPair(out var closestExpected, out var closestActual))
        {
            return false;
        }

        Pin(closestExpected, closestActual, isSettled: true);
        return true;
    }

    private void Unpin(Gedcom7TreeNode expected, Gedcom7TreeNode actual)
    {
        partnerOf.Remove(expected);
        pinOf.Remove(expected);
        pinOf.Remove(actual);
    }
}
