// <copyright file="Gedcom7OfficialTables.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// GEDCOM 7.0.18's tables of which structures it has under which, how many, and what each holds, as FamilySearch publishes
/// them. A test can check a file written against them.
/// </summary>
public sealed class Gedcom7OfficialTables
{
    private const string TermPrefix = "https://gedcom.io/terms/v7/";

    private readonly Dictionary<(string Type, string Tag), string> substructures;
    private readonly Dictionary<(string Type, string Substructure), string> cardinalities;
    private readonly Dictionary<string, string> payloads;
    private readonly Dictionary<string, HashSet<string>> enumerations;

    /// <summary>
    /// Initializes a new instance of the <see cref="Gedcom7OfficialTables"/> class from the files in the test data.
    /// </summary>
    public Gedcom7OfficialTables()
    {
        substructures = Rows("substructures.tsv").ToDictionary(row => (row[0], row[1]), row => row[2]);
        cardinalities = Rows("cardinalities.tsv").ToDictionary(row => (row[0], row[1]), row => row[2]);
        payloads = Rows("payloads.tsv").ToDictionary(row => row[0], row => row[1], StringComparer.Ordinal);

        // A value's term is its tag, or ends in the value, such as enum-ADOP-HUSB for HUSB and INDI-TITL for TITL.
        var values = Rows("enumerationsets.tsv").ToLookup(row => row[0], row => row[1].Split('-')[^1]);
        enumerations = Rows("enumerations.tsv").ToDictionary(row => row[0], row => values[row[1]].ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets a line for each structure and substructure, as <see cref="Describe"/> gives it.
    /// </summary>
    public IEnumerable<string> Structures => substructures.Where(entry => entry.Key.Type.Length > 0)
        .Select(entry => Describe(entry.Key.Type, entry.Key.Tag, entry.Value, cardinalities[(entry.Key.Type, entry.Value)], PointerTarget(entry.Value), payloads[entry.Value].Length > 0));

    /// <summary>
    /// Describes a structure and one of its substructures.
    /// </summary>
    /// <param name="type">The structure's type.</param>
    /// <param name="tag">The substructure's tag.</param>
    /// <param name="substructure">The substructure's type.</param>
    /// <param name="cardinality">How many there may be, such as <c>{0:1}</c>.</param>
    /// <param name="target">The tag of the records it points to, or null if it doesn't hold a pointer.</param>
    /// <param name="hasPayload">Whether it holds anything.</param>
    /// <returns>The description.</returns>
    public static string Describe(string type, string tag, string substructure, string cardinality, string target, bool hasPayload)
    {
        return $"{type} {tag} {substructure} {cardinality} {target ?? (hasPayload ? "text" : "nothing")}";
    }

    /// <summary>
    /// Finds what 7.0 prohibits in a file: a line that breaks its grammar, a tag it doesn't have there, one too many or too
    /// few, a payload of another type, or a structure with nothing in it. The lines under an extension structure are left
    /// out, as the extension defines them.
    /// </summary>
    /// <param name="text">The text of a 7.0 file.</param>
    /// <returns>A description of each.</returns>
    public List<string> Violations(string text)
    {
        var tree = Gedcom7Tree.Parse(text);
        var extensions = Regex.Matches(text, @$"^2 TAG (_\S+) {Regex.Escape(TermPrefix)}record-(\S+)", RegexOptions.Multiline).ToLookup(match => match.Groups[1].Value, match => match.Groups[2].Value);
        var kinds = tree.Records.Where(record => record.Xref != null).DistinctBy(record => record.Xref)
            .ToDictionary(record => record.Xref, record => extensions[record.Tag].FirstOrDefault() ?? record.Tag, StringComparer.Ordinal);
        var characters = Regex.Matches(text, "[\\x00-\\x08\\x0B\\x0C\\x0E-\\x1F\\x7F-\\x9F\\uFFFE\\uFFFF]").Select(match => $"character U+{(int)match.Value[0]:X4}");
        var structures = tree.Records.Where(record => !record.Tag.StartsWith('_') && record.Tag != "TRLR")
            .SelectMany(record => Violations(record, substructures[(string.Empty, record.Tag)], kinds));

        return [.. tree.Errors, .. characters, .. structures];
    }

    private static IEnumerable<string[]> Rows(string table)
    {
        return File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "Gedcom70Tables", table))
            .Where(line => line.Length > 0)
            .Select(line => line.Replace(TermPrefix, string.Empty, StringComparison.Ordinal).Split('\t'));
    }

    // The payload types' productions (grammar.abnf). Null for text, which may be anything.
    private static string Pattern(string payloadType)
    {
        const string Date = "((GREGORIAN|JULIAN|FRENCH_R|HEBREW|_[A-Z0-9_]+) )?(([0-9]+ )?[A-Z_][A-Z0-9_]* )?[0-9]+( (BCE|_[A-Z0-9_]+))?";
        const string Period = $"TO {Date}|FROM {Date}( TO {Date})?";

        return payloadType.Split('/')[^1] switch
        {
            "" => string.Empty,
            "Y|<NULL>" => "Y?",
            "XMLSchema#nonNegativeInteger" => "[0-9]+",
            "XMLSchema#Language" => "[A-Za-z]{1,8}(-[A-Za-z0-9]{1,8})*",
            "XMLSchema#anyURI" or "type-FilePath" => @"\S+",
            "dcat#mediaType" => @"[^/\s]+/\S+",
            "type-Age" => "([<>] )?(?=[0-9])([0-9]+y ?)?([0-9]+m ?)?([0-9]+w ?)?([0-9]+d)?(?<! )|",
            "type-Date" => $"{Date}|{Period}|BET {Date} AND {Date}|(AFT|BEF|ABT|CAL|EST) {Date}|",
            "type-Date#exact" => "[0-9]+ [A-Z]{3} [0-9]+",
            "type-Date#period" => $"{Period}|",
            "type-Latitude" => @"[NS][0-9]+(\.[0-9]+)?",
            "type-Longitude" => @"[EW][0-9]+(\.[0-9]+)?",
            "type-Name" => @"[^/\t\n]*(/[^/\t\n]*/[^/\t\n]*)?",
            "type-TagDef" => @"_[A-Z0-9_]+ \S+",
            "type-Time" => @"([01]?[0-9]|2[0-3]):[0-5][0-9](:[0-5][0-9](\.[0-9]+)?)?Z?",
            _ => null,
        };
    }

    private IEnumerable<string> Violations(Gedcom7TreeNode node, string type, Dictionary<string, string> kinds)
    {
        var violations = new List<string>();
        var isRecord = type.StartsWith("record-", StringComparison.Ordinal);

        if (string.IsNullOrEmpty(node.Payload) && node.Children.Count == 0 && !isRecord)
        {
            violations.Add("nothing in it");
        }

        if (!IsPayloadValid(node, type, kinds))
        {
            violations.Add("payload");
        }

        foreach (var child in node.Children.Where(child => !child.Tag.StartsWith('_')))
        {
            if (!substructures.TryGetValue((type, child.Tag), out var childType))
            {
                violations.Add($"has {child.Tag}");
                continue;
            }

            violations.AddRange(Violations(child, childType, kinds));
        }

        foreach (var ((_, substructure), cardinality) in cardinalities.Where(entry => entry.Key.Type == type))
        {
            var count = node.Children.Count(child => substructures.GetValueOrDefault((type, child.Tag)) == substructure);

            if ((count == 0 && cardinality.StartsWith("{1", StringComparison.Ordinal)) || (count > 1 && cardinality.EndsWith(":1}", StringComparison.Ordinal)))
            {
                violations.Add($"{count} {substructure}");
            }
        }

        return violations.Select(violation => violation.StartsWith("line ", StringComparison.Ordinal) ? violation : $"line {node.LineNumber}, {type} {node.Payload}: {violation}");
    }

    private bool IsPayloadValid(Gedcom7TreeNode node, string type, Dictionary<string, string> kinds)
    {
        var payload = node.Payload ?? string.Empty;
        var payloadType = payloads[type];

        if (PointerTarget(type) is { } target)
        {
            return node.IsPointer && (payload == Gedcom7Tree.VoidPointer || kinds.GetValueOrDefault(payload) == target);
        }

        if (enumerations.TryGetValue(type, out var values))
        {
            var isList = payloadType.EndsWith("List#Enum", StringComparison.Ordinal);
            var items = isList ? payload.Split(',', StringSplitOptions.TrimEntries) : [payload];
            return items.All(item => values.Contains(item) || Regex.IsMatch(item, @"^_[A-Z0-9_]+\z"));
        }

        return !node.IsPointer && (Pattern(payloadType) is not { } pattern || Regex.IsMatch(payload, @$"^(?:{pattern})\z"));
    }

    // The tag of the records a structure points to, or null if it doesn't hold a pointer.
    private string PointerTarget(string type)
    {
        var match = Regex.Match(payloads[type], "^@<record-(?<tag>.+)>@$");
        return match.Success ? match.Groups["tag"].Value : null;
    }
}
