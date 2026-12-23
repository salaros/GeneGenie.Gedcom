// <copyright file="GedcomLineWithoutPlaceTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Tests the lines of a 5.5.1 file that the library knows but has no place for where they are, such as a person's second SEX.
/// Each is written back or reported, so nothing is lost silently, and none replaces a line before it.
/// </summary>
public sealed class GedcomLineWithoutPlaceTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A line that can be kept is written back as it was read, with the lines under it.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="expected">The structure in the file written, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @F1@ FAM|1 HUSB @I1@|1 HUSB @I2@", "0 @F1@ FAM|1 HUSB @I1@|1 HUSB @I2@")]
    [InlineData("0 @F1@ FAM|1 HUSB John|2 _X x", "1 HUSB John|2 _X x")]
    [InlineData("0 @F1@ FAM|1 CHIL|2 _X x", "1 CHIL|2 _X x")]
    [InlineData("0 @F1@ FAM|1 CHIL @S1@", "1 CHIL @S1@")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _FREL Adopted", "1 CHIL @I1@|2 _FREL Adopted")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _MREL Adopted", "1 CHIL @I1@|2 _MREL Adopted")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _FREL Step", "1 CHIL @I1@|2 _FREL Step")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 ADOP HUSB", "1 CHIL @I1@|2 ADOP HUSB")]
    [InlineData("0 @I1@ INDI|1 SEX M|1 SEX F", "0 @I1@ INDI|1 SEX M|1 SEX F")]
    [InlineData("0 @I1@ INDI|1 SEX male", "1 SEX male")]
    [InlineData("0 @I1@ INDI|1 _DEG PhD|2 DATE 1990", "1 _DEG PhD|2 DATE 1990")]
    [InlineData("0 @I1@ INDI|1 _MILT Navy|2 DATE 1940", "1 EVEN Military Service|2 TYPE Navy|2 DATE 1940")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 DATE 1900|2 DATE 1901", "1 BIRT Y|2 DATE 1900|2 DATE 1901")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|2 _PRIM N", "1 FILE a.jpg|2 FORM jpg|2 _PRIM N")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN|3 DATE FROM 1900 TO 1901", "2 EVEN|3 DATE FROM 1900 TO 1901")]
    public void Kept_line_is_written_back(string recordLines, string expected)
    {
        var expectedLines = expected.Split('|');

        var written = Written(recordLines);

        Assert.Equal(expectedLines, Gedcom7Writer.Gedcom7Output.Structure(written, expectedLines[0]));
    }

    /// <summary>
    /// A line that can't be kept, or a value that can't, is reported.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    /// <param name="code">What it is reported as.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 SEX M|1 SEX F", GedcomReaderWarningCode.UnknownTagKept)]
    [InlineData("0 @I1@ INDI|1 SEX male", GedcomReaderWarningCode.InvalidValue)]
    [InlineData("0 @F1@ FAM|1 HUSB John", GedcomReaderWarningCode.UnknownTagKept)]
    [InlineData("0 @S1@ SOUR|1 DATA|2 AGNC a|2 AGNC b", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 QUAY 7", GedcomReaderWarningCode.InvalidValue)]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 CONT more", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @I1@ INDI|1 OCCU @S1@", GedcomReaderWarningCode.InvalidValue)]
    [InlineData("0 @I1@ INDI|1 OBJE some text|2 FILE a.jpg", GedcomReaderWarningCode.InvalidValue)]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT COMPLETED|3 DATE 1 JAN 1950|4 NOTE x", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @S1@ SOUR|1 REFN 5|2 NOTE x", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @I1@ INDI|1 _UID 1234|2 FOO x", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @S1@ SOUR text", GedcomReaderWarningCode.InvalidValue)]
    public void Line_that_is_not_read_is_reported(string recordLines, GedcomReaderWarningCode code)
    {
        var reader = Read(recordLines);

        var codes = reader.Warnings.Select(warning => warning.Code).Where(warningCode => warningCode != GedcomReaderWarningCode.MissingRecord);

        Assert.Equal([code], codes);
    }

    /// <summary>
    /// A line that is read, or a custom tag that is kept, isn't reported.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|3 TYPE|2 TITL")]
    [InlineData("0 @I1@ INDI|1 OBJE|2 FILE a.jpg|3 FORM jpg|4 MEDI|3 TITL")]
    [InlineData("0 @S1@ SOUR|1 REPO @R1@|2 CALN 1|3 MEDI|0 @R1@ REPO|1 NAME r")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 _AKA Annie")]
    [InlineData("0 @S1@ SOUR|1 TITL t|1 _URL http://example.com")]
    [InlineData("0 @N1@ NOTE Text|1 _EMAIL a@@example.com")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 DATA|3 DATE 1900|2 DATA|3 TEXT t|0 @S1@ SOUR")]
    public void Line_that_is_read_or_kept_is_not_reported(string recordLines)
    {
        var reader = Read(recordLines);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// The first of two lines stays the one the library holds.
    /// </summary>
    [Fact]
    public void Second_line_does_not_replace_the_first()
    {
        var database = Read("0 @I1@ INDI|1 SEX M|1 SEX F").Database;

        Assert.Equal(GedcomSex.Male, database.Individuals.Single().Sex);
    }

    /// <summary>
    /// A second address is another residence and doesn't add its lines to the first.
    /// </summary>
    [Fact]
    public void Second_address_of_a_person_is_a_residence_of_its_own()
    {
        var database = Read("0 @I1@ INDI|1 ADDR a|2 CITY Leeds|1 ADDR b|2 POST 1").Database;

        var addresses = database.Individuals.Single().Events.Select(residence => (residence.Address.AddressLine, residence.Address.City, residence.Address.PostCode));

        Assert.Equal([("a", "Leeds", null), ("b", null, "1")], addresses.Select(address => (address.AddressLine, NullIfEmpty(address.City), NullIfEmpty(address.PostCode))));
    }

    /// <summary>
    /// A submitter described in place, where 5.5.1 has a pointer, gets the text as the name.
    /// </summary>
    /// <param name="recordLines">The record, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @N1@ SUBN|1 SUBM Joe Bloggs")]
    [InlineData("0 @I1@ INDI|1 SUBM Joe Bloggs")]
    [InlineData("0 @F1@ FAM|1 SUBM Joe Bloggs")]
    public void Submitter_described_in_place_keeps_the_name(string recordLines)
    {
        var database = Read(recordLines).Database;

        Assert.Equal("Joe Bloggs", database.Submitters.Single().Name);
    }

    /// <summary>
    /// Text that isn't UTF-8, in a file whose header says it is, is read as Windows-1252, and the rest of the file as UTF-8.
    /// </summary>
    [Fact]
    public void Text_not_in_utf8_is_read_as_windows_1252()
    {
        var path = files.NewPath();
        var lines = Encoding.UTF8.GetBytes(string.Join("\n", TempGedcomFiles.Gedcom("UTF-8", "0 @R1@ REPO", "1 NAME Zürich", "0 @R2@ REPO", "1 NAME N?rnberg")));
        lines[Array.LastIndexOf(lines, (byte)'?')] = 0xFC;
        File.WriteAllBytes(path, lines);

        var reader = GedcomRecordReader.CreateReader(path, replaceXRefs: false);

        string[] names = [.. reader.Database.Repositories.Select(repository => repository.Name).Order(StringComparer.Ordinal), $"reported at line {reader.Warnings.Single().LineNumber}"];
        Assert.Equal(["Nürnberg", "Zürich", "reported at line 5"], names);
    }

    private static string NullIfEmpty(string text)
    {
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private string[] Written(string recordLines)
    {
        var database = Read(recordLines).Database;
        return [.. Gedcom7SpecTests.Gedcom7Files.WriteGedcom551(files, database).Select(line => line.TrimEnd())];
    }

    private GedcomRecordReader Read(string recordLines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));
        return GedcomRecordReader.CreateReader(path, replaceXRefs: false);
    }
}
