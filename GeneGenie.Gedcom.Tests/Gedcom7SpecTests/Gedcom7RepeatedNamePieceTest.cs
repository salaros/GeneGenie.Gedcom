// <copyright file="Gedcom7RepeatedNamePieceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads GEDCOM 7.0.18 names with more than one of a name piece, which PERSONAL_NAME_PIECES allows: <c>n NPFX
/// &lt;Text&gt; {0:M}</c>, and the same for GIVN, NICK, SPFX, SURN and NSFX (gedcom-3-structures-1-organization.md,
/// PERSONAL_NAME_PIECES). GEDCOM 5.5.1 allows one of each, whose parts are "separated by a comma" (ged551.pdf,
/// NAME_PIECE_GIVEN and NAME_PIECE_SURNAME).
/// </summary>
public sealed class Gedcom7RepeatedNamePieceTest : IDisposable
{
    private const string NameLine = "1 NAME Dr. John Paul /Smith/ Jr.";

    private const string RepeatedPieces = "0 @I1@ INDI|" + NameLine + "|2 NPFX Dr.|2 GIVN John|2 GIVN Paul|2 SURN Smith"
        + "|2 SURN Jones|2 NICK Jack|2 NICK Johnny|2 NSFX Jr.|2 NSFX III";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 7.0 repeats a name piece for each of its parts, so a comma in one is part of its text and not 5.5.1's separator.
    /// A suffix such as Jr., M.D. stays one piece.
    /// </summary>
    [Fact]
    public void Comma_in_a_name_piece_is_kept()
    {
        string[] expected = ["1 NAME Jan /Roe/ Jr., M.D.", "2 GIVN Jan", "2 SURN Roe", "2 NSFX Jr., M.D."];

        var written = Gedcom7Output.FromGedcom7(files, [], ["0 @I1@ INDI", .. expected]);

        Assert.Equal(expected, Gedcom7Output.Structure(written, expected[0]));
    }

    /// <summary>
    /// A 7.0 file read and written again keeps every piece under the NAME.
    /// </summary>
    /// <param name="pieceLine">A piece line of the file.</param>
    [Theory]
    [InlineData("2 GIVN John")]
    [InlineData("2 GIVN Paul")]
    [InlineData("2 SURN Smith")]
    [InlineData("2 SURN Jones")]
    [InlineData("2 NICK Jack")]
    [InlineData("2 NICK Johnny")]
    [InlineData("2 NSFX Jr.")]
    [InlineData("2 NSFX III")]
    public void Every_repeated_name_piece_is_written_back_to_gedcom7(string pieceLine)
    {
        var database = Read(RepeatedPieces);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(pieceLine, Gedcom7Output.Structure(written, NameLine));
    }

    /// <summary>
    /// The name's property holds the first piece with the tag; the others are kept beside it.
    /// </summary>
    [Fact]
    public void First_given_name_piece_is_the_given_name()
    {
        var database = Read(RepeatedPieces);

        var name = ((GedcomIndividualRecord)database["I1"]).Names[0];

        Assert.Equal("John", name.Given);
    }

    /// <summary>
    /// 5.5.1 allows one of each piece, so a 7.0 file written as 5.5.1 lists the pieces with a tag in it, with commas.
    /// </summary>
    /// <param name="pieceLine">The piece line written to 5.5.1.</param>
    [Theory]
    [InlineData("2 GIVN John, Paul")]
    [InlineData("2 SURN Smith, Jones")]
    [InlineData("2 NICK Jack, Johnny")]
    [InlineData("2 NSFX Jr., III")]
    public void Repeated_name_pieces_are_listed_in_one_gedcom551_piece(string pieceLine)
    {
        var database = Read(RepeatedPieces);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains(pieceLine, Gedcom7Output.Structure(written, NameLine));
    }

    /// <summary>
    /// An extension structure under any of the pieces is written under the one piece 5.5.1 has, so none is lost.
    /// </summary>
    /// <param name="pieceLines">The lines under the NAME, separated by a bar.</param>
    /// <param name="expected">The piece written to 5.5.1, lines separated by a bar.</param>
    [Theory]
    [InlineData("2 GIVN John|2 GIVN Paul|3 _X a", "2 GIVN John, Paul|3 _X a")]
    [InlineData("2 GIVN John|3 _X a|2 GIVN Paul|3 _X b|4 _Y c", "2 GIVN John, Paul|3 _X a|3 _X b|4 _Y c")]
    [InlineData("2 GIVN John|2 GIVN Paul|3 _X a|2 GIVN Mark|3 _X b", "2 GIVN John, Paul, Mark|3 _X a|3 _X b")]
    [InlineData("2 GIVN John|2 GIVN Paul|3 CONT Mark|3 _X a", "2 GIVN John, Paul|3 CONT Mark|3 _X a")]
    [InlineData("2 GIVN John|2 GIVN Paul|3 CONT Mark|4 _X a", "2 GIVN John, Paul|3 CONT Mark|3 _X a")]
    [InlineData("2 GIVN John|2 GIVN Paul|3 _X @VOID@|4 _Y b", "2 GIVN John, Paul|3 _X @VOID@|4 _Y b")]
    public void Extension_under_a_repeated_piece_is_written_to_gedcom551(string pieceLines, string expected)
    {
        var expectedLines = expected.Split('|');
        var database = Read("0 @I1@ INDI|1 NAME John Paul /Lee/|" + pieceLines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    private GedcomDatabase Read(string recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
    }
}
