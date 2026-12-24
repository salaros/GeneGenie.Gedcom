// <copyright file="GedcomAddressLongValueTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Address;

/// <summary>
/// Tests that an address longer than 5.5.1's field sizes is written whole. "The field sizes show the minimum recommended
/// field length within a database that is constrained to fixed length fields", and CONC lines "can be used to expand a
/// field" beyond a line's 255 characters (Primitive Elements of the Lineage-Linked Form in 5.5.1).
/// </summary>
public sealed class GedcomAddressLongValueTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A value longer than its field size, and one longer than a line may be, is read back as it was.
    /// </summary>
    /// <param name="tag">The value's tag.</param>
    /// <param name="length">The value's length.</param>
    [Theory]
    [InlineData("ADDR", 300)]
    [InlineData("ADR1", 61)]
    [InlineData("ADR2", 61)]
    [InlineData("ADR3", 61)]
    [InlineData("CITY", 61)]
    [InlineData("STAE", 61)]
    [InlineData("POST", 11)]
    [InlineData("CTRY", 61)]
    [InlineData("PHON", 26)]
    [InlineData("EMAIL", 121)]
    [InlineData("FAX", 61)]
    [InlineData("WWW", 121)]
    [InlineData("CITY", 300)]
    [InlineData("WWW", 600)]
    public void Long_value_keeps_every_character_when_saved_and_read_again(string tag, int length)
    {
        var value = string.Concat(Enumerable.Repeat("ab c@ ", length)).Substring(0, length - 1) + "z";
        var address = new GedcomAddress();
        SetValue(address, tag, value);

        var reread = SaveAndRead(address);

        Assert.Equal(value, Value(reread, tag));
    }

    /// <summary>
    /// A line and its terminator "must not exceed 255 (wide) characters" (Grammar Rules in 5.5.1).
    /// </summary>
    [Fact]
    public void Long_value_is_written_on_lines_of_the_length_5_5_1_allows()
    {
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(DatabaseWith(new GedcomAddress { AddressLine = new string('a', 900), City = new string('@', 900) }), output);

        var longest = File.ReadAllLines(output).Max(line => line.Length + Environment.NewLine.Length);

        Assert.InRange(longest, 200, 255);
    }

    private static GedcomDatabase DatabaseWith(GedcomAddress address)
    {
        var database = new GedcomDatabase { Header = new GedcomHeader() };
        var submitter = new GedcomSubmitterRecord(database) { Name = "Ann" };
        submitter.Address = address;

        return database;
    }

    private static void SetValue(GedcomAddress address, string tag, string value)
    {
        typeof(GedcomAddress).GetProperty(PropertyOf(tag)).SetValue(address, value);
    }

    private static string Value(GedcomAddress address, string tag)
    {
        return (string)typeof(GedcomAddress).GetProperty(PropertyOf(tag)).GetValue(address);
    }

    private static string PropertyOf(string tag)
    {
        return tag switch
        {
            "ADDR" => nameof(GedcomAddress.AddressLine),
            "ADR1" => nameof(GedcomAddress.AddressLine1),
            "ADR2" => nameof(GedcomAddress.AddressLine2),
            "ADR3" => nameof(GedcomAddress.AddressLine3),
            "CITY" => nameof(GedcomAddress.City),
            "STAE" => nameof(GedcomAddress.State),
            "POST" => nameof(GedcomAddress.PostCode),
            "CTRY" => nameof(GedcomAddress.Country),
            "PHON" => nameof(GedcomAddress.Phone1),
            "EMAIL" => nameof(GedcomAddress.Email1),
            "FAX" => nameof(GedcomAddress.Fax1),
            "WWW" => nameof(GedcomAddress.Www1),
            _ => throw new ArgumentException($"{tag} isn't one of an address's tags.", nameof(tag)),
        };
    }

    private GedcomAddress SaveAndRead(GedcomAddress address)
    {
        var output = files.NewPath();
        GedcomRecordWriter.OutputGedcom(DatabaseWith(address), output);

        return GedcomRecordReader.CreateReader(output).Database.Submitters.Single().Address;
    }
}
