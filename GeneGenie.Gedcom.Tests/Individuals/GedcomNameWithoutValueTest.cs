// <copyright file="GedcomNameWithoutValueTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Individuals;

/// <summary>
/// Tests a NAME with no value of its own, which some files give with the name only in the pieces under it.
/// </summary>
public sealed class GedcomNameWithoutValueTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The name is read from its pieces, so it isn't lost.
    /// </summary>
    [Fact]
    public void Name_given_only_by_its_pieces_is_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME", "2 TYPE aka", "2 GIVN Jan", "2 SURN Roe"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal("Jan /Roe/", reader.Database.Individuals.Single().Names.Single().Name);
    }

    /// <summary>
    /// 7.0 requires a NAME to have a value (grammar.abnf, PersonalName), so it is written from the pieces, each of which
    /// is written as it was read, a repeated one included.
    /// </summary>
    [Fact]
    public void Name_given_only_by_its_pieces_is_written_with_a_value()
    {
        string[] pieces = ["2 GIVN Jan", "2 GIVN Piet", "2 SURN Roe"];

        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", "1 NAME", .. pieces]);

        Assert.Equal(["1 NAME Jan /Roe/", .. pieces], Gedcom7Output.Structure(written, "1 NAME Jan /Roe/"));
    }

    /// <summary>
    /// A NAME with neither a value nor a piece keeps what is under it. 7.0's grammar allows a name whose parts are all
    /// left out, //, so the NAME is valid.
    /// </summary>
    [Fact]
    public void Name_with_only_a_note_is_written_with_no_parts()
    {
        var written = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 NAME", "2 NOTE Not known");

        Assert.Equal(["1 NAME //", "2 NOTE Not known"], Gedcom7Output.Structure(written, "1 NAME //"));
    }

    /// <summary>
    /// A NAME with nothing at all says nothing, so it isn't read as a name.
    /// </summary>
    [Fact]
    public void Name_with_nothing_under_it_is_not_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME", "1 SEX M"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Database.Individuals.Single().Names);
    }

    /// <summary>
    /// A NAME with only empty pieces, an empty note or a continuation line says nothing either, so the next name is the
    /// person's first and preferred one.
    /// </summary>
    /// <param name="emptyName">The empty NAME, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 NAME|2 GIVN|2 SURN")]
    [InlineData("1 NAME|2 CONT")]
    [InlineData("1 NAME|2 NOTE")]
    public void Name_with_only_empty_lines_under_it_is_not_read(string emptyName)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", ["0 @I1@ INDI", .. emptyName.Split('|'), "1 NAME John /Smith/"]));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([("John /Smith/", true)], reader.Database.Individuals.Single().Names.Select(name => (name.Name, name.PreferredName)));
    }

    /// <summary>
    /// The empty NAME is the one left out, not another NAME without a value that cites a source.
    /// </summary>
    [Fact]
    public void Name_with_only_a_citation_is_kept_beside_an_empty_one()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME John /Smith/", "1 NAME", "2 SOUR @S1@", "1 NAME", "2 GIVN", "0 @S1@ SOUR"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([0, 1], reader.Database.Individuals.Single().Names.Select(name => name.Sources.Count));
    }

    /// <summary>
    /// A NAME that only points to a note is read as a name until the note turns out to be empty, which can be after the
    /// person, and the next name is then the preferred one.
    /// </summary>
    /// <param name="recordLines">The records, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 NAME|2 NOTE @N1@|1 NAME John /Smith/|1 NAME Jack /Roe/|0 @N1@ NOTE")]
    [InlineData("0 @N1@ NOTE|0 @I1@ INDI|1 NAME|2 NOTE @N1@|1 NAME John /Smith/|1 NAME Jack /Roe/")]
    public void Name_with_only_a_link_to_an_empty_note_is_not_read(string recordLines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([("John /Smith/", true), ("Jack /Roe/", false)], reader.Database.Individuals.Single().Names.Select(name => (name.Name, name.PreferredName)));
    }

    /// <summary>
    /// A NAME with a real note beside the empty one is kept, and stays the preferred name.
    /// </summary>
    [Fact]
    public void Name_with_an_empty_note_and_another_one_is_kept()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME", "2 NOTE @N1@", "2 NOTE Not known", "1 NAME John", "0 @N1@ NOTE"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal([(1, true), (0, false)], reader.Database.Individuals.Single().Names.Select(name => (name.Notes.Count, name.PreferredName)));
    }
}
