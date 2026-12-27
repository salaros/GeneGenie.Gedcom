// <copyright file="Gedcom7MapTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests that docs/gedcom7.md, the map of the GEDCOM 7.0 code, keeps up with the code.
/// </summary>
public sealed class Gedcom7MapTest
{
    /// <summary>
    /// Every 7.0 class next to the reader and writers is on the map, so a class can be found there by what it does.
    /// </summary>
    [Fact]
    public void Every_7_0_class_is_on_the_map()
    {
        var map = File.ReadAllText(Path.Combine(Repository.Root, "docs", "gedcom7.md"));
        var classes = Directory.EnumerateFiles(Path.Combine(Repository.Root, "GeneGenie.Gedcom", "Parser"), "Gedcom7*.cs").Select(Path.GetFileNameWithoutExtension);

        var missing = classes.Where(name => !Regex.IsMatch(map, $@"\b{name}\b")).ToList();

        Assert.Empty(missing);
    }
}
