// <copyright file="Gedcom7OutputFileTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests what <see cref="Gedcom7RecordWriter"/> does with the file it writes to.
/// </summary>
public sealed class Gedcom7OutputFileTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// Saving over a file replaces all of it, even when the new file is shorter.
    /// </summary>
    [Fact]
    public void Existing_file_is_replaced()
    {
        var output = files.NewPath();
        File.WriteAllText(output, new string('x', 10_000));

        Gedcom7RecordWriter.OutputGedcom(new GedcomDatabase(), output);

        Assert.DoesNotContain('x', File.ReadAllText(output));
    }

    /// <summary>
    /// A file that another program is reading, such as a viewer or a backup, can still be saved when that program allows it.
    /// </summary>
    [Fact]
    public void File_another_program_is_reading_is_saved()
    {
        var output = files.NewPath();
        File.WriteAllText(output, "the user's file");
        using var otherProgram = new FileStream(output, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);

        var exception = Record.Exception(() => Gedcom7RecordWriter.OutputGedcom(new GedcomDatabase(), output));

        Assert.Null(exception);
    }

    /// <summary>
    /// When a record can't be written, the file that was there before is left as it was, so a failed save doesn't
    /// cost the user the file they already had.
    /// </summary>
    [Fact]
    public void Existing_file_is_kept_when_the_database_cannot_be_written()
    {
        var output = files.NewPath();
        File.WriteAllText(output, "the user's file");
        var database = new GedcomDatabase();
        _ = new UnwritableIndividual(database);

        _ = Record.Exception(() => Gedcom7RecordWriter.OutputGedcom(database, output));

        Assert.Equal("the user's file", File.ReadAllText(output));
    }
}
