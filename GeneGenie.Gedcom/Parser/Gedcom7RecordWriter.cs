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
public class Gedcom7RecordWriter : GedcomFileWriter
{
    // The header's substructures that are written from the 5.5.1 header, in the order the specification lists them.
    // 7.0 has no FILE or CHAR, and HEAD.SOUR names the product as the 5.5.1 writer does. The header's note is a NOTE
    // written in place or an SNOTE pointer to a shared note.
    private static readonly string[] HeaderTags = ["SOUR", "DEST", "DATE", "SUBM", "COPR", "LANG", "PLAC", "NOTE", "SNOTE"];

    // 7.0 recommends UTC for a time under an exact date and shows it with a Z (gedcom-2-data-types.md, Time).
    private const string TimeFormat = "HH:mm:ss'Z'";

    /// <summary>
    /// Writes the database to a file as <see cref="WriteGedcom(GedcomDatabase, string)"/> does, without creating a
    /// writer. Create one to name your program in the file.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="file">The path of the file to write.</param>
    public static void OutputGedcom(GedcomDatabase database, string file)
    {
        new Gedcom7RecordWriter().WriteGedcom(database, file);
    }

    /// <summary>
    /// Writes the database to a stream as <see cref="WriteGedcom(GedcomDatabase, Stream)"/> does, without creating a
    /// writer. Create one to name your program in the file.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="stream">The stream to write to.</param>
    public static void OutputGedcom(GedcomDatabase database, Stream stream)
    {
        new Gedcom7RecordWriter().WriteGedcom(database, stream);
    }

    /// <summary>
    /// Writes the database to a file, replacing anything already there. A database that can't be written leaves the
    /// file as it was.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="file">The path of the file to write.</param>
    public void WriteGedcom(GedcomDatabase database, string file)
    {
        ArgumentNullException.ThrowIfNull(database);

        // Opening the file empties it, so everything that can fail on the database is done first.
        using var content = new MemoryStream();
        WriteGedcom(database, content);

        using var stream = File.Create(file);
        content.WriteTo(stream);
    }

    /// <summary>
    /// Writes the database to a stream, which is left open.
    /// </summary>
    /// <param name="database">The database to write.</param>
    /// <param name="stream">The stream to write to.</param>
    public void WriteGedcom(GedcomDatabase database, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(stream);

        var savedHeader = (database.Header ?? new GedcomHeader()).ForSaving(database, this, Clock.GetUtcNow(), TimeFormat);

        // The program whose record numbers the RINs set in code are. The ones that were read are already EXIDs.
        var sourceSystem = savedHeader.ApplicationSystemId;
        var gedcom551 = Gedcom551Lines.Parse(RenderAsGedcom551(database, savedHeader));
        var header = gedcom551.Find(record => record.Tag == "HEAD") ?? new Gedcom7Node("HEAD", string.Empty);
        var records = gedcom551.Where(record => record.Tag is not ("HEAD" or "TRLR")).ToList();
        var inlineNoteIds = database.Notes.Where(note => note.IsInline).Select(note => note.XRefID).ToHashSet(StringComparer.Ordinal);
        Gedcom7Notes.PutInPlace(header, records, inlineNoteIds);
        Gedcom7Migration.MigrateHeader(header, sourceSystem, database.IsReadFromGedcom7);

        var recordIds = records.Select(record => record.Xref).ToHashSet(StringComparer.Ordinal);
        Gedcom7Migration.Migrate(records, sourceSystem, database.IsReadFromGedcom7);
        recordIds.ExceptWith(records.Select(record => record.Xref));

        Gedcom7Xrefs.VoidMissing([header, .. records], recordIds);
        Gedcom7Grammar.MakeValid(header, records);
        Gedcom7Xrefs.MakeValid([header, .. records]);

        using var writer = new Gedcom7LineWriter(stream);
        writer.ByteOrderMark();
        writer.Line(0, "HEAD");
        writer.Line(1, "GEDC");
        writer.Line(2, "VERS", "7.0");
        WriteHeader(writer, header);

        foreach (var record in records)
        {
            writer.Structure(0, record);
        }

        writer.Line(0, "TRLR");
    }

    private static void WriteHeader(Gedcom7LineWriter writer, Gedcom7Node header)
    {
        var schema = Schema(header);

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

        // Extension structures, which 7.0 allows in the header as anywhere else.
        foreach (var extension in header.Children.Where(child => child.Tag.StartsWith('_')))
        {
            writer.Structure(1, extension);
        }
    }

    // HEAD.SCHMA, with every tag definition read from a 7.0 file's SCHMA. 7.0 lets a schema define a tag the file
    // doesn't use, and a definition can matter to a reader even then, so none is left out. Nor is an extension structure.
    private static Gedcom7Node Schema(Gedcom7Node header)
    {
        var definitions = header.Children.Where(child => child.Tag == "SCHMA")
            .SelectMany(readSchema => readSchema.Children)
            .Where(definition => definition.Tag == "TAG" || definition.Tag.StartsWith('_'));

        var schema = new Gedcom7Node("SCHMA", string.Empty);
        schema.Children.AddRange(definitions);
        return schema;
    }

    private static string RenderAsGedcom551(GedcomDatabase database, GedcomHeader header)
    {
        using var buffer = new MemoryStream();
        GedcomRecordWriter.OutputGedcomForMigration(database, header, buffer);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
