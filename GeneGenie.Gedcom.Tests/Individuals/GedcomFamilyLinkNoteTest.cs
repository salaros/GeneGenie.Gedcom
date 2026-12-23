// <copyright file="GedcomFamilyLinkNoteTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests that the 5.5.1 writer writes a NOTE under a person's FAMC or FAMS link, which GEDCOM 5.5.1 allows in
/// CHILD_TO_FAMILY_LINK and SPOUSE_TO_FAMILY_LINK. Left out, the note becomes a record that nothing points to, and
/// is no longer about the link.
/// </summary>
public sealed class GedcomFamilyLinkNoteTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The note under a family link is read back under the same link from the file the 5.5.1 writer writes.
    /// </summary>
    /// <param name="link">The link's tag.</param>
    [Theory]
    [InlineData("FAMC")]
    [InlineData("FAMS")]
    public void Note_under_a_family_link_comes_back_under_it(string link)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", $"1 {link} @F1@", "2 NOTE Link note", "0 @F1@ FAM"));
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Equal("Link note", LinkNoteText(GedcomRecordReader.CreateReader(output, replaceXRefs: false).Database, link));
    }

    private static string LinkNoteText(GedcomDatabase database, string link)
    {
        var individual = database.Individuals.Single();
        var familyLink = link == "FAMC" ? individual.ChildIn.Single() : individual.SpouseIn.Single();
        return familyLink.Notes.Select(id => (database[id] as GedcomNoteRecord)?.Text).SingleOrDefault();
    }
}
