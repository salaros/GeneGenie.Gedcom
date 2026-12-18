// <copyright file="GedcomNameValueTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests that a NAME value is written back as it was read until calling code changes a name piece, and is then built
/// from the pieces.
/// </summary>
public sealed class GedcomNameValueTest : IDisposable
{
    private const string NameWithNickname = "1 NAME Joseph \"John\" /Allen/";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The pieces under a NAME don't hold all of its text, such as a nickname in quotes, so building the value from
    /// them would lose that text from the file.
    /// </summary>
    [Fact]
    public void Text_the_pieces_do_not_hold_is_written_back()
    {
        var database = ReadNameWithNickname();
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains(NameWithNickname, File.ReadAllLines(output));
    }

    /// <summary>
    /// A NAME value read from a file no longer matches a piece that calling code changes, so the value is built from
    /// the pieces instead.
    /// </summary>
    [Fact]
    public void Name_value_is_built_from_the_pieces_after_calling_code_changes_one()
    {
        var database = ReadNameWithNickname();
        database.Individuals.Single().Names.Single().Given = "Joe";
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("1 NAME Joe /Allen/", File.ReadAllLines(output));
    }

    private GedcomDatabase ReadNameWithNickname()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", NameWithNickname, "2 GIVN Joseph", "2 NICK John", "2 SURN Allen"));
        return GedcomRecordReader.CreateReader(path).Database;
    }
}
