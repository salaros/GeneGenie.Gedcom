// <copyright file="Gedcom7RecordWriter.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Writes a <see cref="GedcomDatabase"/> as a FamilySearch GEDCOM 7.0 file. Use it in place of
/// <see cref="GedcomRecordWriter"/>, which writes GEDCOM 5.5.1, when the program reading the file understands 7.0.
/// The database holds what a 5.5.1 file can hold, so on the way out the writer converts it the way the
/// specification's guide to migrating from 5.5.1 (https://gedcom.io/migrate/) recommends.
/// </summary>
public static class Gedcom7RecordWriter
{
    // The header's substructures that are written from the 5.5.1 header, in the order the specification lists them.
    // 7.0 has no FILE or CHAR, and HEAD.SOUR names the product as the 5.5.1 writer does.
    private static readonly string[] HeaderTags = ["SOUR", "SUBM", "COPR", "LANG", "NOTE"];

    private static readonly char[] PayloadWordSeparators = [' ', ','];

    /// <summary>
    /// Writes the database to a file, replacing anything already there.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="file">The path of the file to write.</param>
    public static void OutputGedcom(GedcomDatabase database, string file)
    {
        ArgumentNullException.ThrowIfNull(database);

        using var stream = File.Create(file);
        OutputGedcom(database, stream);
    }

    /// <summary>
    /// Writes the database to a stream, which is left open.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="stream">The stream to write to.</param>
    public static void OutputGedcom(GedcomDatabase database, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(stream);

        var gedcom551 = Gedcom551Lines.Parse(RenderAsGedcom551(database));
        var header = gedcom551.Find(record => record.Tag == "HEAD") ?? new Gedcom7Node("HEAD", string.Empty);
        var sourceSystem = header.Children.Find(child => child.Tag == "SOUR")?.Payload ?? string.Empty;
        var records = gedcom551.Where(record => record.Tag is not ("HEAD" or "TRLR")).ToList();
        var inlineNoteIds = database.Notes.Where(note => note.IsInline).Select(note => note.XRefID).ToHashSet(StringComparer.Ordinal);
        Gedcom7Notes.PutInPlace(header, records, inlineNoteIds);
        Gedcom7Migration.MigrateHeader(header);
        Gedcom7Migration.Migrate(records, sourceSystem);
        Gedcom7Xrefs.MakeValid([header, .. records]);

        using var writer = new Gedcom7LineWriter(stream);
        writer.ByteOrderMark();
        writer.Line(0, "HEAD");
        writer.Line(1, "GEDC");
        writer.Line(2, "VERS", "7.0");
        WriteHeader(writer, header, records);

        foreach (var record in records)
        {
            writer.Structure(0, record);
        }

        writer.Line(0, "TRLR");
    }

    private static void WriteHeader(Gedcom7LineWriter writer, Gedcom7Node header, List<Gedcom7Node> records)
    {
        var schema = Schema(header, records);

        if (schema.Children.Count > 0)
        {
            writer.Structure(1, schema);
        }

        foreach (var tag in HeaderTags)
        {
            var structure = header.Children.Find(child => child.Tag == tag);

            if (structure == null)
            {
                continue;
            }

            if (tag == "LANG" && structure.Payload.Trim().Length == 0)
            {
                continue;
            }

            writer.Structure(1, structure);
        }
    }

    // HEAD.SCHMA, with the tag definitions read from a 7.0 file's SCHMA for the extension tags the output uses. An
    // extension tag can be a line's tag, or a calendar, month, epoch or enumeration value in its payload, so every
    // word of a payload is looked at. A word of free text that looks like a tag only keeps a definition that does no
    // harm.
    private static Gedcom7Node Schema(Gedcom7Node header, List<Gedcom7Node> records)
    {
        var usedTags = new HashSet<string>(StringComparer.Ordinal);

        foreach (var record in records)
        {
            AddExtensionTags(record, usedTags);
        }

        var definitions = header.Children.Where(child => child.Tag == "SCHMA")
            .SelectMany(readSchema => readSchema.Children)
            .Where(definition => definition.Tag == "TAG" && usedTags.Contains(definition.Payload.Split(' ')[0]));

        var schema = new Gedcom7Node("SCHMA", string.Empty);
        schema.Children.AddRange(definitions);
        return schema;
    }

    private static void AddExtensionTags(Gedcom7Node node, HashSet<string> usedTags)
    {
        var words = node.Payload.Split(PayloadWordSeparators, StringSplitOptions.RemoveEmptyEntries);

        foreach (var word in words.Prepend(node.Tag).Where(word => word.StartsWith('_')))
        {
            usedTags.Add(word);
        }

        foreach (var child in node.Children)
        {
            AddExtensionTags(child, usedTags);
        }
    }

    private static string RenderAsGedcom551(GedcomDatabase database)
    {
        using var buffer = new MemoryStream();
        GedcomRecordWriter.OutputGedcomForMigration(database, buffer);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
