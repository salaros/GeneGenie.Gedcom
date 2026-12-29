// <copyright file="GedcomFileWriter.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// What <see cref="GedcomRecordWriter"/> and <see cref="Gedcom7RecordWriter"/> have in common: the program that saves
/// the file, which both name in the file's header (HEAD.SOUR).
/// Set <see cref="ApplicationName"/> or <see cref="ApplicationSystemId"/> to name your program. Without either, the
/// header names the program set on <see cref="GedcomDatabase.Header"/> in code, or this library. It never names the
/// program that made a file that was read, as that program didn't make the new one.
/// </summary>
public abstract class GedcomFileWriter
{
    private protected GedcomFileWriter()
    {
    }

    /// <summary>
    /// Gets or sets the name of the program that saves the file.
    /// </summary>
    public string ApplicationName { get; set; }

    /// <summary>
    /// Gets or sets the version of the program that saves the file. It is written with the program's name or id.
    /// </summary>
    public string ApplicationVersion { get; set; }

    /// <summary>
    /// Gets or sets the id of the program that saves the file. The program's name is its id if none is set. GEDCOM 5.5.1
    /// allows an id 20 characters, and 7.0 recommends a URI the program's owner controls.
    /// </summary>
    public string ApplicationSystemId { get; set; }

    /// <summary>
    /// Gets or sets the company that owns the program that saves the file.
    /// </summary>
    public string Corporation { get; set; }

    /// <summary>
    /// Gets or sets the address of the company that owns the program. It is written with the company's name.
    /// </summary>
    public GedcomAddress CorporationAddress { get; set; }

    /// <summary>
    /// Gets the clock the date in the header comes from, which a test can replace.
    /// </summary>
    internal TimeProvider Clock { get; init; } = TimeProvider.System;

    /// <summary>
    /// Replaces a file with the finished output. Opening the file empties it, so everything that can fail on the database
    /// is done before this. Another program may have the file open to read, such as a viewer, if it lets others write.
    /// </summary>
    /// <param name="file">The path of the file to write.</param>
    /// <param name="content">What to write.</param>
    private protected static void ReplaceFile(string file, MemoryStream content)
    {
        using var stream = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.Read);
        content.WriteTo(stream);
    }
}
