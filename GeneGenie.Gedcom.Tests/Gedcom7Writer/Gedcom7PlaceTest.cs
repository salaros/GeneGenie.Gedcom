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
}
