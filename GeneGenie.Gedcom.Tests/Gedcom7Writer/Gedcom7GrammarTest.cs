// <copyright file="Gedcom7GrammarTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that the lines the library keeps from a 5.5.1 file, but has no property for, are written to 7.0 only where 7.0 has
/// them. "All other non-standard structures are prohibited", such as "any substructure with cardinality {0:1} appearing more
/// than once" (gedcom-1-hierarchical-container-format.md, Extensions).
/// </summary>
public sealed class Gedcom7GrammarTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The table the writer uses says the same as FamilySearch's.
    /// </summary>
    [Fact]
    public void Table_is_the_official_one()
    {
        var official = new Gedcom7OfficialTables().Structures.ToList();
        var types = official.Select(structure => structure.Split(' ')[0]).Distinct(StringComparer.Ordinal);

        var table = types.SelectMany(type => Gedcom7Grammar.SubstructuresOf(type)
            .Select(entry => Gedcom7OfficialTables.Describe(type, entry.Key, entry.Value.Type, entry.Value.IsRepeatable, Gedcom7Grammar.IsPointer(entry.Value.Type))));

        Assert.Equal(official.Order(StringComparer.Ordinal), table.Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// A line kept as it was read becomes an extension structure where 7.0 has no such line, or has one already.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BAPL|2 FOO x", "1 BAPL|2 _FOO x")]
    [InlineData("0 @U1@ SUBM|1 NAME Ann|1 PHON 1|1 PHON 2|1 PHON 3|1 PHON 4|2 FOO y", "1 PHON 4|2 _FOO y")]
    [InlineData("0 @N1@ SNOTE Text|1 FOO x", "0 @N1@ SNOTE Text|1 _FOO x")]
    [InlineData("0 @N1@ NOTE Text|1 SNOTE @N1@", "0 @N1@ SNOTE Text|1 _SNOTE @N1@")]
    [InlineData("0 @I1@ INDI|1 ASSO @I1@|2 RELA Friend|2 ROLE WITN", "1 ASSO @I1@|2 ROLE FRIEND|2 _ROLE WITN")]
    [InlineData("0 @I1@ INDI|1 SEX M|1 SEX F", "0 @I1@ INDI|1 SEX M|1 _SEX F")]
    [InlineData("0 @F1@ FAM|1 HUSB John", "0 @F1@ FAM|1 _HUSB John")]
    public void Kept_line_7_0_does_not_have_there_becomes_an_extension(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// The header's own lines follow the same rules.
    /// </summary>
    /// <param name="headerLines">The header's lines, separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 DEST Y|2 FOO a|3 BAR b", "1 DEST Y|2 _FOO a|3 BAR b")]
    [InlineData("1 PLAC|2 FORM City|2 FOO x", "1 PLAC|2 FORM City|2 _FOO x")]
    [InlineData("1 PLAC City, County", "1 PLAC|2 FORM City, County")]
    [InlineData("1 PLAC City, County|2 FORM Town", "1 PLAC|2 FORM Town")]
    [InlineData("1 COPR Ann|1 COPR Bob", "1 _COPR Bob")]
    public void Kept_header_line_follows_the_same_rules(string headerLines, string expected)
    {
        var expectedLines = expected.Split('|');
        string[] file = ["0 HEAD", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", .. headerLines.Split('|'), "0 TRLR"];

        var written = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// 7.0 requires a FORM under HEAD.PLAC, so one that has none, nor a value to make it from, is left out.
    /// </summary>
    [Fact]
    public void Header_place_without_a_form_is_left_out()
    {
        string[] file = ["0 HEAD", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 PLAC", "2 _FOO x", "0 TRLR"];

        var written = Gedcom7Output.FromGedcom551File(files, file);

        Assert.DoesNotContain("1 PLAC", written);
    }

    /// <summary>
    /// 5.5.1 programs write two men or two women as two HUSB or two WIFE lines. 7.0 has one of each, and FamilySearch's
    /// same-sex-marriage.ged has two men as HUSB and WIFE.
    /// </summary>
    /// <param name="tag">The tag that is there twice.</param>
    /// <param name="other">The tag the second becomes.</param>
    [Theory]
    [InlineData("HUSB", "WIFE")]
    [InlineData("WIFE", "HUSB")]
    public void Second_partner_with_the_same_tag_takes_the_place_that_is_free(string tag, string other)
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @F1@ FAM", $"1 {tag} @I1@", $"1 {tag} @I2@", "0 @I1@ INDI", "0 @I2@ INDI");

        Assert.Equal(["0 @F1@ FAM", $"1 {tag} @I1@", $"1 {other} @I2@"], Gedcom7Output.Structure(written, "0 @F1@ FAM"));
    }

    /// <summary>
    /// A pointer under an extension structure stays a pointer, and follows its record when that gets an id 7.0 allows. A
    /// value that starts with two at signs would be text.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The line with the pointer in the 7.0 file.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 FOO x|2 PERS @I2@", "2 PERS @I2@")]
    [InlineData("0 @I1@ INDI|1 FOO x|2 PERS @i-3@", "2 PERS @I_3@")]
    [InlineData("0 @I1@ INDI|1 _FOO x|2 HUSB @i-3@|3 WIFE @I2@", "3 WIFE @I2@")]
    [InlineData("0 @L1@ PLACE|1 BOSS @i-3@", "1 BOSS @I_3@")]
    public void Pointer_under_an_extension_stays_a_pointer(string recordLines, string expected)
    {
        var written = Gedcom7Output.FromGedcom551(files, [.. recordLines.Split('|'), "0 @I2@ INDI", "0 @i-3@ INDI"]);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// 5.5.1 has nothing under a CONC or CONT, so a line there belongs to the line they continue. It mustn't stop the file
    /// from being saved.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the 7.0 file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEED abc|2 CONC def|3 FOO x|3 BAR y", "1 _DEED abcdef|2 FOO x|2 BAR y")]
    [InlineData("0 @I1@ INDI|1 DEED abc|2 CONT def|3 FOO x", "1 _DEED abc|2 CONT def|2 FOO x")]
    public void Line_under_a_continuation_goes_under_the_line_continued(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expectedLines, Gedcom7Output.Structure(written, expectedLines[0]));
    }
}
