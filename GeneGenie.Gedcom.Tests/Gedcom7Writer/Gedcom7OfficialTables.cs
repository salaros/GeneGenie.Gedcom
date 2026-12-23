// <copyright file="Gedcom7OfficialTables.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// GEDCOM 7.0.18's tables of which structures it has under which, how many, and which hold a pointer, as FamilySearch
/// publishes them. A test can check a file written against them.
/// </summary>
public sealed class Gedcom7OfficialTables
{
    private const string TermPrefix = "https://gedcom.io/terms/v7/";

    private readonly Dictionary<(string Type, string Tag), string> substructures;
    private readonly HashSet<(string Type, string Substructure)> repeatable;
    private readonly HashSet<string> pointers;

    /// <summary>
    /// Initializes a new instance of the <see cref="Gedcom7OfficialTables"/> class from the files in the test data.
    /// </summary>
    public Gedcom7OfficialTables()
    {
        substructures = Rows("substructures.tsv").ToDictionary(row => (row[0], row[1]), row => row[2]);
        repeatable = Rows("cardinalities.tsv").Where(row => row[2].EndsWith(":M}", StringComparison.Ordinal)).Select(row => (row[0], row[1])).ToHashSet();
        pointers = Rows("payloads.tsv").Where(row => row[1].StartsWith("@<", StringComparison.Ordinal)).Select(row => row[0]).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// Gets a line for each structure and substructure, with the type of the substructure, a star if there may be more than
    /// one, and an at sign if it holds a pointer.
    /// </summary>
    public IEnumerable<string> Structures => substructures.Where(entry => entry.Key.Type.Length > 0)
        .Select(entry => Describe(entry.Key.Type, entry.Key.Tag, entry.Value, repeatable.Contains((entry.Key.Type, entry.Value)), pointers.Contains(entry.Value)));

    /// <summary>
    /// Describes a structure and one of its substructures.
    /// </summary>
    /// <param name="type">The structure's type.</param>
    /// <param name="tag">The substructure's tag.</param>
    /// <param name="substructure">The substructure's type.</param>
    /// <param name="isRepeatable">Whether there may be more than one.</param>
    /// <param name="isPointer">Whether it holds a pointer.</param>
    /// <returns>The description.</returns>
    public static string Describe(string type, string tag, string substructure, bool isRepeatable, bool isPointer)
    {
        return $"{type} {tag} {substructure}{(isRepeatable ? "*" : string.Empty)}{(isPointer ? "@" : string.Empty)}";
    }

    /// <summary>
    /// Finds the lines that 7.0 prohibits: a tag it doesn't have there, one too many, or a pointer and text in each other's
    /// place. The lines under an extension structure are left out, as the extension defines them.
    /// </summary>
    /// <param name="lines">Every line of a 7.0 file.</param>
    /// <returns>Each such line, after the type of the structure it is under.</returns>
    public IEnumerable<string> Violations(string[] lines)
    {
        var open = new List<(string Type, HashSet<string> Tags)>();

        foreach (var line in lines)
        {
            var parts = Regex.Match(line.TrimStart('\uFEFF'), "^(?<level>[0-9]+) (@[^@]+@ )?(?<tag>[A-Za-z0-9_]+)( (?<payload>.*))?$").Groups;
            var level = int.Parse(parts["level"].Value, CultureInfo.InvariantCulture);
            var tag = parts["tag"].Value;

            if (tag is "CONT" or "TRLR")
            {
                continue;
            }

            open.RemoveRange(level, open.Count - level);
            var parent = level == 0 ? (Type: string.Empty, Tags: []) : open[^1];
            var type = tag.StartsWith('_') || parent.Type == null ? null : TypeOf(parent.Type, tag);

            if (type == string.Empty)
            {
                yield return $"{parent.Type}: {line}";
                type = null;
            }
            else if (type != null && level > 0)
            {
                var isOneTooMany = !parent.Tags.Add(tag) && !repeatable.Contains((parent.Type, type));
                var isPointer = Regex.IsMatch(parts["payload"].Value, "^@[^@]+@$");

                if (isOneTooMany || isPointer != pointers.Contains(type))
                {
                    yield return $"{parent.Type}: {line}";
                }
            }

            open.Add((type, new HashSet<string>(StringComparer.Ordinal)));
        }
    }

    private static IEnumerable<string[]> Rows(string table)
    {
        return File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Data", "Gedcom70Tables", table))
            .Where(line => line.Length > 0)
            .Select(line => line.Replace(TermPrefix, string.Empty, StringComparison.Ordinal).Split('\t'));
    }

    // Empty where 7.0 doesn't have the tag.
    private string TypeOf(string parentType, string tag)
    {
        return substructures.GetValueOrDefault((parentType, tag)) ?? string.Empty;
    }
}
