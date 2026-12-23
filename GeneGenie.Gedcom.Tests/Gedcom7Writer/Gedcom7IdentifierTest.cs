// <copyright file="Gedcom7IdentifierTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the external identifiers <see cref="Gedcom7RecordWriter"/> writes, against the migration guide's example.
/// </summary>
public sealed class Gedcom7IdentifierTest : IDisposable
{
    private static readonly string[] MigrationExample =
    [
        "0 HEAD",
        "1 SOUR MySystem",
        "1 CHAR UTF-8",
        "1 GEDC",
        "2 VERS 5.5.1",
        "2 FORM LINEAGE-LINKED",
        "0 @5@ INDI",
        "1 AFN 123456789",
        "1 RIN 9876",
        "1 RFN Resource:5431",
        "0 TRLR",
    ];

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// AFN, RIN and RFN are replaced by EXID, with a TYPE naming where the identifier comes from.
    /// </summary>
    /// <param name="identifier">The EXID line.</param>
    /// <param name="type">The TYPE line under it.</param>
    [Theory]
    [InlineData("1 EXID 123456789", "2 TYPE https://gedcom.io/terms/v7/AFN")]
    [InlineData("1 EXID 9876", "2 TYPE https://gedcom.io/terms/v7/RIN#MySystem")]
    [InlineData("1 EXID 5431", "2 TYPE https://gedcom.io/terms/v7/RFN#Resource")]
    public void Old_identifier_is_written_as_an_external_identifier(string identifier, string type)
    {
        var lines = Gedcom7Output.FromGedcom551File(files, MigrationExample);

        Assert.Equal([identifier, type], Gedcom7Output.Structure(lines, "0 @5@ INDI").SkipWhile(line => line != identifier).Take(2));
    }

    /// <summary>
    /// EXID's TYPE is a URI (payloads.tsv: xsd:anyURI, an RFC 3986 URI-reference), so a character the fragment
    /// can't hold, such as a space, is percent-encoded as UTF-8 bytes (RFC 3986 sections 2.1 and 3.5), and a
    /// character it can hold is kept as it is.
    /// </summary>
    /// <param name="sourceSystem">The 5.5.1 header's SOUR.</param>
    /// <param name="type">The TYPE line under the EXID a RIN becomes.</param>
    [Theory]
    [InlineData("Family Tree Maker", "2 TYPE https://gedcom.io/terms/v7/RIN#Family%20Tree%20Maker")]
    [InlineData("Généalogie", "2 TYPE https://gedcom.io/terms/v7/RIN#G%C3%A9n%C3%A9alogie")]
    [InlineData("100%", "2 TYPE https://gedcom.io/terms/v7/RIN#100%25")]
    [InlineData("A#B", "2 TYPE https://gedcom.io/terms/v7/RIN#A%23B")]
    [InlineData("My-System_1.0~(beta):x/y?z=1&w@v", "2 TYPE https://gedcom.io/terms/v7/RIN#My-System_1.0~(beta):x/y?z=1&w@v")]
    public void Record_id_type_names_the_source_system_as_a_uri_fragment(string sourceSystem, string type)
    {
        string[] file = ["0 HEAD", $"1 SOUR {sourceSystem}", "1 CHAR UTF-8", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "0 @I1@ INDI", "1 RIN 9876", "0 TRLR"];

        var lines = Gedcom7Output.FromGedcom551File(files, file);

        Assert.Equal(["1 EXID 9876", type], Gedcom7Output.Structure(lines, "1 EXID 9876"));
    }

    /// <summary>
    /// The resource name in front of an RFN's colon goes into the TYPE's fragment the same way.
    /// </summary>
    [Fact]
    public void Record_file_number_type_names_the_resource_as_a_uri_fragment()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 RFN My Archive:5431");

        Assert.Equal(["1 EXID 5431", "2 TYPE https://gedcom.io/terms/v7/RFN#My%20Archive"], Gedcom7Output.Structure(lines, "1 EXID 5431"));
    }

    /// <summary>
    /// REFN is kept in 7.0, with its type still a TYPE line under it.
    /// </summary>
    [Fact]
    public void User_reference_number_keeps_its_type_line()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 REFN 123", "2 TYPE user");

        Assert.Equal(["1 REFN 123", "2 TYPE user"], Gedcom7Output.Structure(lines, "1 REFN 123"));
    }
}
