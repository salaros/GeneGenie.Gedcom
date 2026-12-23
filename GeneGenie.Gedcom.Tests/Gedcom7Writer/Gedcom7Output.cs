// <copyright file="Gedcom7Output.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Reads a GEDCOM 5.5.1 file and writes it again with <see cref="Gedcom7RecordWriter"/>, so a test can compare the
/// output with the 7.0 that the specification's migration guide gives for the same 5.5.1.
/// </summary>
public static class Gedcom7Output
{
    /// <summary>
    /// Converts 5.5.1 records to 7.0 lines.
    /// </summary>
    /// <param name="files">Where to keep the temporary files.</param>
    /// <param name="recordLines">5.5.1 records, without the header and trailer.</param>
    /// <returns>Every line of the 7.0 file.</returns>
    public static string[] FromGedcom551(TempGedcomFiles files, params string[] recordLines)
    {
        return FromGedcom551File(files, TempGedcomFiles.Gedcom("UTF-8", recordLines));
    }

    /// <summary>
    /// Converts a whole 5.5.1 file, header included, to 7.0 lines.
    /// </summary>
    /// <param name="files">Where to keep the temporary files.</param>
    /// <param name="fileLines">Every line of the 5.5.1 file.</param>
    /// <returns>Every line of the 7.0 file.</returns>
    public static string[] FromGedcom551File(TempGedcomFiles files, IEnumerable<string> fileLines)
    {
        var database = GedcomRecordReader.CreateReader(files.Write(fileLines), replaceXRefs: false).Database;
        return FromDatabase(files, database);
    }

    /// <summary>
    /// Reads a GEDCOM 7.0 file and writes it again with <see cref="Gedcom7RecordWriter"/>, so a test can check that
    /// what a 7.0 file holds comes back out.
    /// </summary>
    /// <param name="files">Where to keep the temporary files.</param>
    /// <param name="headerLines">Lines that follow 0 HEAD and the GEDC structure, at level 1 or below.</param>
    /// <param name="recordLines">The lines that follow the header.</param>
    /// <returns>Every line of the 7.0 file written.</returns>
    public static string[] FromGedcom7(TempGedcomFiles files, string[] headerLines, params string[] recordLines)
    {
        return FromGedcom551File(files, Gedcom7SpecTests.Gedcom7Files.WithHeader(headerLines, recordLines));
    }

    /// <summary>
    /// Writes a database as 7.0 lines.
    /// </summary>
    /// <param name="files">Where to keep the temporary files.</param>
    /// <param name="database">The database to write.</param>
    /// <returns>Every line of the 7.0 file.</returns>
    public static string[] FromDatabase(TempGedcomFiles files, GedcomDatabase database)
    {
        var output = files.NewPath();
        Gedcom7RecordWriter.OutputGedcom(database, output);
        return File.ReadAllLines(output);
    }

    /// <summary>
    /// Takes a structure and everything under it out of a file's lines.
    /// </summary>
    /// <param name="lines">The file's lines.</param>
    /// <param name="firstLine">The structure's first line, exactly as written.</param>
    /// <returns>That line and the lines under it, or nothing if the line isn't there.</returns>
    public static string[] Structure(string[] lines, string firstLine)
    {
        var start = Array.IndexOf(lines, firstLine);

        if (start < 0)
        {
            return [];
        }

        var level = Level(firstLine);
        var structure = lines.Skip(start + 1).TakeWhile(line => Level(line) > level);
        return [firstLine, .. structure];
    }

    private static int Level(string line)
    {
        return int.Parse(line.AsSpan(0, line.IndexOf(' ')), CultureInfo.InvariantCulture);
    }
}
