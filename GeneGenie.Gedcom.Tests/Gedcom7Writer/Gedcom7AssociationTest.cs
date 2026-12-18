// <copyright file="Gedcom7AssociationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the associations <see cref="Gedcom7RecordWriter"/> writes, against the migration guide's RELA examples.
/// </summary>
public sealed class Gedcom7AssociationTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A relation that matches a 7.0 role is written as that role.
    /// </summary>
    [Fact]
    public void Relation_with_a_matching_role_is_written_as_the_role()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 ASSO @I2@", "2 RELA Witness", "0 @I2@ INDI");

        Assert.Equal(["1 ASSO @I2@", "2 ROLE WITN"], Gedcom7Output.Structure(lines, "1 ASSO @I2@"));
    }

    /// <summary>
    /// A relation that matches no 7.0 role is written as OTHER, with the relation as its phrase.
    /// </summary>
    [Fact]
    public void Relation_without_a_matching_role_is_written_as_other_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 ASSO @I2@", "2 RELA Honorary uncle", "0 @I2@ INDI");

        Assert.Equal(["1 ASSO @I2@", "2 ROLE OTHER", "3 PHRASE Honorary uncle"], Gedcom7Output.Structure(lines, "1 ASSO @I2@"));
    }

    /// <summary>
    /// A relation longer than the 25 characters 5.5.1 allows is still the whole phrase, with nothing left under ROLE.
    /// </summary>
    [Fact]
    public void Long_relation_is_written_whole_in_the_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 ASSO @I2@", "2 RELA Godparent of the bride at the christening", "0 @I2@ INDI");

        Assert.Equal(["1 ASSO @I2@", "2 ROLE OTHER", "3 PHRASE Godparent of the bride at the christening"], Gedcom7Output.Structure(lines, "1 ASSO @I2@"));
    }
}
