// <copyright file="Gedcom7EmptyStructureTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes no substructure that has neither a payload nor substructures:
/// "A structure must have either a non-empty payload or at least 1 substructure" (gedcom-1-hierarchical-container-format.md).
/// An event with neither says nothing: without a DATE, a PLAC or the payload Y it doesn't say the event happened, and
/// it holds no research notes (FamilySearchGEDCOMv7.html, Events). 5.5.1 lets a program prune such a line ("GEDCOM
/// processors which may remove (prune) lines that have no value and also no subordinate lines", changelog.md), so it
/// is left out.
/// </summary>
public sealed class Gedcom7EmptyStructureTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An individual's event or attribute with nothing in it, or with nothing left in it once the reader has dropped what
    /// it couldn't read, is left out, and so is an empty DATE or PLAC under an event.
    /// </summary>
    /// <param name="structure">The 5.5.1 structure, with a bar between lines.</param>
    [Theory]
    [InlineData("1 DEAT")]
    [InlineData("1 BURI")]
    [InlineData("1 BIRT")]
    [InlineData("1 ADOP")]
    [InlineData("1 RELI ")]
    [InlineData("1 OCCU")]
    [InlineData("1 EVEN")]
    [InlineData("1 BIRT|2 AGE ")]
    [InlineData("1 BIRT|2 PLAC|2 DATE")]
    [InlineData("1 DEAT|2 NOTE")]
    public void Empty_structure_of_an_individual_is_left_out(string structure)
    {
        string[] individual = ["0 @I1@ INDI", "1 NAME John /Smith/", .. Gedcom7SpecTests.Gedcom7Files.Lines(structure)];

        var lines = Gedcom7Output.FromGedcom551(files, individual);

        Assert.Equal(["0 @I1@ INDI", "1 NAME John /Smith/"], Gedcom7Output.Structure(lines, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A family's event, or an LDS spouse sealing, with nothing in it is left out, as presidents.ged's 665 bare MARR are.
    /// </summary>
    /// <param name="structure">The 5.5.1 structure.</param>
    [Theory]
    [InlineData("1 MARR")]
    [InlineData("1 ANUL")]
    [InlineData("1 SLGS")]
    public void Empty_structure_of_a_family_is_left_out(string structure)
    {
        string[] records = ["0 @F1@ FAM", "1 HUSB @I1@", structure, "0 @I1@ INDI", "1 FAMS @F1@"];

        var lines = Gedcom7Output.FromGedcom551(files, records);

        Assert.Equal(["0 @F1@ FAM", "1 HUSB @I1@"], Gedcom7Output.Structure(lines, "0 @F1@ FAM"));
    }

    /// <summary>
    /// An event whose only substructures are kept is written with them.
    /// </summary>
    [Fact]
    public void Event_with_a_substructure_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 CAUS Fever");

        Assert.Equal(["1 DEAT", "2 CAUS Fever"], Gedcom7Output.Structure(lines, "1 DEAT"));
    }

    /// <summary>
    /// A record with nothing under it is kept: its cross-reference identifier is what other structures point to, and
    /// FamilySearch's own xref.ged has such records.
    /// </summary>
    [Fact]
    public void Record_with_nothing_under_it_is_kept()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 NAME John /Smith/", "0 @I2@ INDI");

        Assert.Equal(["0 @I2@ INDI"], Gedcom7Output.Structure(lines, "0 @I2@ INDI"));
    }

    /// <summary>
    /// An event or an LDS ordinance has no text of its own in 7.0, so one with only empty lines is left out as well.
    /// </summary>
    [Fact]
    public void Event_with_only_empty_continuation_lines_is_left_out()
    {
        string[] person = ["0 @I1@ INDI", "1 SEX F"];

        var written = Gedcom7Output.FromGedcom551(files, [.. person, "1 CREM", "2 CONT", "1 BAPL", "2 CONT", "2 CONT"]);

        Assert.Equal(person, Gedcom7Output.Structure(written, person[0]));
    }
}
