// <copyright file="Gedcom7NameTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the names <see cref="Gedcom7RecordWriter"/> writes, against the migration guide's examples.
/// </summary>
public sealed class Gedcom7NameTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// ROMN and FONE are replaced by TRAN, with the 5.5.1 type mapped to a language tag.
    /// </summary>
    [Fact(Skip = Gedcom7SpecTests.Gedcom7Gap.Prefix + "the reader derives SURN 橘 and NSFX 逸勢 from the NAME value and the writer adds them as name pieces the file didn't have; ROMN and FONE also aren't migrated to TRAN with LANG yet")]
    public void Romanised_and_phonetic_names_are_written_as_translations()
    {
        var lines = Gedcom7Output.FromGedcom551(
            files,
            "0 @I1@ INDI",
            "1 NAME /橘/ 逸勢",
            "2 ROMN /Tachibana/ no Hayanari",
            "3 TYPE romaji",
            "2 FONE /たちばな/ の はやなり",
            "3 TYPE kana");

        Assert.Equal(
            ["1 NAME /橘/ 逸勢", "2 TRAN /Tachibana/ no Hayanari", "3 LANG ja-Latn", "2 TRAN /たちばな/ の はやなり", "3 LANG ja-hrkt"],
            Gedcom7Output.Structure(lines, "1 NAME /橘/ 逸勢"));
    }

    /// <summary>
    /// GEDCOM 7.0 name pieces aren't comma separated, so each part of a 5.5.1 piece is written on its own.
    /// </summary>
    [Fact]
    public void Comma_separated_name_piece_is_written_as_one_piece_per_part()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME Juan /Hernandez Martinez/", "2 GIVN Juan", "2 SURN Hernandez, Martinez");

        Assert.Equal(
            ["1 NAME Juan /Hernandez Martinez/", "2 GIVN Juan", "2 SURN Hernandez", "2 SURN Martinez"],
            Gedcom7Output.Structure(lines, "1 NAME Juan /Hernandez Martinez/"));
    }

    /// <summary>
    /// A GEDCOM 7.0 name piece needs a payload, so the empty pieces the 5.5.1 writer adds are left out.
    /// </summary>
    [Fact]
    public void Empty_name_pieces_are_left_out()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME John /Smith/");

        Assert.DoesNotContain(Gedcom7Output.Structure(lines, "1 NAME John /Smith/"), line => line.Split(' ').Length < 3);
    }
}
