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
        var sourceSystem = gedcom551.Where(record => record.Tag == "HEAD")
            .SelectMany(header => header.Children)
            .FirstOrDefault(child => child.Tag == "SOUR")?.Payload ?? string.Empty;
        var records = gedcom551.Where(record => record.Tag is not ("HEAD" or "TRLR")).ToList();
        Gedcom7Migration.Migrate(records, sourceSystem);

        using var writer = new Gedcom7LineWriter(stream);
        writer.Line(0, "HEAD");
        writer.Line(1, "GEDC");
        writer.Line(2, "VERS", "7.0");

        foreach (var record in records)
        {
            writer.Structure(0, record);
        }

        writer.Line(0, "TRLR");
    }

    private static string RenderAsGedcom551(GedcomDatabase database)
    {
        using var buffer = new MemoryStream();
        GedcomRecordWriter.OutputGedcomForMigration(database, buffer);
        return Encoding.UTF8.GetString(buffer.ToArray());
    }
}
