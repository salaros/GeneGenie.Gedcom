// <copyright file="Gedcom7Files.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Builds the lines of a FamilySearch GEDCOM 7.0 file, for writing with <see cref="TempGedcomFiles"/>.
/// </summary>
public static class Gedcom7Files
{
    /// <summary>
    /// Wraps records in the smallest header 7.0 allows and the trailer. 7.0 has no CHAR line, because UTF-8 is
    /// the only encoding it permits.
    /// </summary>
    /// <param name="recordLines">The lines that follow the header.</param>
    /// <returns>Every line of the file.</returns>
    public static IEnumerable<string> Gedcom7(params string[] recordLines)
    {
        return WithHeader([], recordLines);
    }

    /// <summary>
    /// As <see cref="Gedcom7(string[])"/>, with extra lines inside the header.
    /// </summary>
    /// <param name="headerLines">Lines that follow 0 HEAD and the GEDC structure, at level 1 or below.</param>
    /// <param name="recordLines">The lines that follow the header.</param>
    /// <returns>Every line of the file.</returns>
    public static IEnumerable<string> WithHeader(string[] headerLines, string[] recordLines)
    {
        string[] header = ["0 HEAD", "1 GEDC", "2 VERS 7.0"];
        string[] trailer = ["0 TRLR"];

        return [.. header, .. headerLines, .. recordLines, .. trailer];
    }

    /// <summary>
    /// Splits lines written as one string with a bar between them, the form that fits in <c>[InlineData]</c>.
    /// </summary>
    /// <param name="barSeparatedLines">Lines such as "0 @I1@ INDI|1 SEX X".</param>
    /// <returns>The lines.</returns>
    public static string[] Lines(string barSeparatedLines)
    {
        return barSeparatedLines.Split('|');
    }

    /// <summary>
    /// Writes a database as GEDCOM 5.5.1 with <see cref="GedcomRecordWriter"/>.
    /// </summary>
    /// <param name="files">Where to keep the temporary file.</param>
    /// <param name="database">The database to write.</param>
    /// <returns>Every line of the 5.5.1 file, without the blank lines the writer leaves between records.</returns>
    public static string[] WriteGedcom551(TempGedcomFiles files, GedcomDatabase database)
    {
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(database, output);
        return File.ReadAllLines(output).Where(line => line.Length > 0).ToArray();
    }
}
