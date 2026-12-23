// <copyright file="Gedcom7PlaceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the places <see cref="Gedcom7RecordWriter"/> writes, against the migration guide.
/// </summary>
public sealed class Gedcom7PlaceTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 5.5.1 allows ROMN and FONE under a place too, and 7.0 replaces them there with TRAN and LANG as it does under
    /// a name, using the migration guide's mapping of the 5.5.1 types.
    /// </summary>
    [Fact]
    public void Romanised_and_phonetic_places_are_written_as_translations()
    {
        var lines = Gedcom7Output.FromGedcom551(
            files,
            "0 @I1@ INDI",
            "1 BIRT",
            "2 PLAC 東京",
            "3 ROMN Tokyo",
            "4 TYPE romaji",
            "3 FONE とうきょう",
            "4 TYPE kana");

        Assert.Equal(
            ["2 PLAC 東京", "3 TRAN Tokyo", "4 LANG ja-Latn", "3 TRAN とうきょう", "4 LANG ja-hrkt"],
            Gedcom7Output.Structure(lines, "2 PLAC 東京"));
    }

    /// <summary>
    /// A coordinate is N, S, E or W and degrees (grammar.abnf, Latitude and Longitude). Degrees with a sign, as maps
    /// give them, and other ways of writing the direction are written that way.
    /// </summary>
    /// <param name="latitude">The 5.5.1 latitude.</param>
    /// <param name="longitude">The 5.5.1 longitude.</param>
    /// <param name="expectedLatitude">The 7.0 latitude.</param>
    /// <param name="expectedLongitude">The 7.0 longitude.</param>
    [Theory]
    [InlineData("18.15", "-168.15", "N18.15", "W168.15")]
    [InlineData("-18", "+168", "S18", "E168")]
    [InlineData("n18.15", "e168.15", "N18.15", "E168.15")]
    [InlineData("18.15N", "168.15 W", "N18.15", "W168.15")]
    [InlineData("N 18.15", "E 5", "N18.15", "E5")]
    [InlineData("N018.15", "E005", "N18.15", "E005")]
    public void Coordinates_written_another_way_are_written_with_a_direction(string latitude, string longitude, string expectedLatitude, string expectedLongitude)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 PLAC Home", "3 MAP", $"4 LATI {latitude}", $"4 LONG {longitude}");

        Assert.Equal(["3 MAP", $"4 LATI {expectedLatitude}", $"4 LONG {expectedLongitude}"], Gedcom7Output.Structure(lines, "3 MAP"));
    }

    /// <summary>
    /// A map with a value that isn't a coordinate is replaced by a NOTE that gives both, as a map with only one is.
    /// </summary>
    /// <param name="latitude">The 5.5.1 latitude.</param>
    /// <param name="longitude">The 5.5.1 longitude.</param>
    [Theory]
    [InlineData("N18*15", "E5")]
    [InlineData("N91", "E5")]
    [InlineData("N18", "E180.5")]
    [InlineData("E5", "N18")]
    public void Map_with_a_value_that_is_not_a_coordinate_is_written_as_a_note(string latitude, string longitude)
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 BIRT", "2 PLAC Home", "3 MAP", $"4 LATI {latitude}", $"4 LONG {longitude}");

        Assert.Equal(["2 PLAC Home", $"3 NOTE Latitude: {latitude}, longitude: {longitude}"], Gedcom7Output.Structure(lines, "2 PLAC Home"));
    }

    /// <summary>
    /// An extension structure under a map that is written as a NOTE goes with it, so it isn't lost.
    /// </summary>
    [Fact]
    public void Extension_under_a_map_written_as_a_note_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 BIRT", "2 PLAC Here", "3 MAP", "4 LATI N90.5", "4 LONG E5", "4 _ACC 10m", "5 _BY hand");

        Assert.Equal(["3 NOTE Latitude: N90.5, longitude: E5", "4 _ACC 10m", "5 _BY hand"], Gedcom7Output.Structure(lines, "3 NOTE Latitude: N90.5, longitude: E5"));
    }
}
