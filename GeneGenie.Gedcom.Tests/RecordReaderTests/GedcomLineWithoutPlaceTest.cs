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
    [InlineData("0 @I1@ INDI|1 _MILT Navy|2 DATE 1940", "1 EVEN Navy|2 TYPE Military Service|2 DATE 1940")]
    [InlineData("0 @I1@ INDI|1 BIRT Y|2 DATE 1900|2 DATE 1901", "1 BIRT Y|2 DATE 1900|2 DATE 1901")]
    [InlineData("0 @M1@ OBJE|1 FILE a.jpg|2 FORM jpg|2 _PRIM N", "1 FILE a.jpg|2 FORM jpg|2 _PRIM N")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN|3 DATE FROM 1900 TO 1901", "2 EVEN|3 DATE FROM 1900 TO 1901")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 NOTE x|3 CHAN|4 DATE 1 JAN 2000|4 SOUR @S1@|0 @S1@ SOUR", "1 CHAN|2 DATE 1 JAN 2000|2 SOUR @S1@")]
    [InlineData("0 @I1@ INDI|1 OBJE|2 FILE a|2 CHAN|3 DATE 1 JAN 2000|3 SOUR @S1@|0 @S1@ SOUR", "1 CHAN|2 DATE 1 JAN 2000|2 SOUR @S1@")]
    [InlineData("0 @I1@ INDI|1 NAME Earl /Grey/|2 GIVN Earl|2 NPFX Earl", "1 NAME Earl /Grey/|2 NPFX Earl|2 GIVN Earl|2 NICK|2 SPFX|2 SURN Grey|2 NSFX")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 DATE|2 DATE 3 MAR 1950|2 PLAC London", "1 DEAT|2 DATE 3 MAR 1950|2 PLAC London")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 DATE|2 DATE 3 MAR 1950", "1 SLGS|2 DATE 3 MAR 1950")]
    [InlineData("0 @S1@ SOUR|1 DATA|2 EVEN BIRT|3 DATE|3 DATE FROM 1900 TO 1901", "2 EVEN BIRT|3 DATE FROM 1900 TO 1901")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 DATA|3 DATE|3 DATE 17 JAN 1900|0 @S1@ SOUR", "2 DATA|3 DATE 17 JAN 1900")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 DATE 1 JAN 1900|3 TEXT told|2 DATA|3 DATE 2 FEB 1901|0 @S1@ SOUR", "2 EVEN BIRT|3 DATE 1 JAN 1900|3 TEXT told")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE 5|3 DATE 1905|0 @S1@ SOUR", "2 PAGE 5|3 DATE 1905")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE|3 DATE 1905|0 @S1@ SOUR", "2 PAGE|3 DATE 1905")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE|3 TEXT a|0 @S1@ SOUR", "2 PAGE|3 TEXT a")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE INT 5 MAY 1700 (per page @@#4@@)", "1 BIRT|2 DATE INT 5 MAY 1700 (per page @@#4@@)")]
    [InlineData("0 @S1@ SOUR|1 TITL a|2 _X x|2 CONT b", "1 TITL a|2 CONT b|2 _X x")]
    [InlineData("0 @R1@ REPO|1 NAME r|1 ADDR a|2 _X x|2 CONT b", "1 ADDR a|2 CONT b|2 _X x")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 ADDR a|3 _X x|3 CONT b|3 CITY c", "2 ADDR a|3 CONT b|3 _X x|3 CITY c")]
    [InlineData("0 @I1@ INDI|1 _HEIG 180|2 TYPE cm", "1 FACT 180|2 TYPE Height|2 TYPE cm")]
    [InlineData("0 @I1@ INDI|1 _MILT US Army|2 TYPE foo", "1 EVEN US Army|2 TYPE Military Service|2 TYPE foo")]
    [InlineData("0 @I1@ INDI|1 REFN a|1 REFN b|2 CHAN|3 DATE 13 MAY 1925|4 TIME 06:09:19", "1 REFN b|2 CHAN|3 DATE 13 MAY 1925|4 TIME 06:09:19")]
    [InlineData("0 @M1@ OBJE|1 FILE a|1 RESN privacy", "1 RESN privacy")]
    [InlineData("0 @S1@ SOUR|1 TEXT|2 CONT first|2 CONT second", "1 TEXT|2 CONT first|2 CONT second")]
    [InlineData("0 @S1@ SOUR|1 AUTH|2 CONC Ann", "1 AUTH Ann")]
    [InlineData("0 @S1@ SOUR|1 TEXT see|2 CONT @S1@", "1 TEXT see|2 CONT @@S1@@")]
    [InlineData("0 @S1@ SOUR|1 TITL a|2 CONC @S1@", "1 TITL a@@S1@@")]
    [InlineData("0 @N1@ NOTE see|1 CONT @N1@", "0 @N1@ NOTE see|1 CONT @@N1@@")]
    [InlineData("0 @I1@ INDI|1 OCCU a|2 CONT @I1@", "1 OCCU a|2 CONT @@I1@@")]
    [InlineData("0 @I1@ INDI|1 _X a|2 CONT @I1@", "1 _X a|2 CONT @@I1@@")]
    [InlineData("0 @U1@ SUBM|1 NAME @U1@", "0 @U1@ SUBM|1 NAME @U1@")]
    [InlineData("0 @L1@ _LOC Paris|1 NAME b", "0 @L1@ _LOC Paris|1 NAME b")]
    [InlineData("0 @L1@ _LOC @L1@|1 NAME b", "0 @L1@ _LOC @L1@|1 NAME b")]
    [InlineData("0 @L1@ _PLACE @L1@|1 _X a", "0 @L1@ _PLACE @L1@|1 _X a")]
    [InlineData("0 @F1@ FAM|1 WIFE @I1@|2 _X a|0 @I1@ INDI|1 SEX M", "0 @F1@ FAM|1 HUSB @I1@|2 _X a")]
    [InlineData("0 @S1@ SOUR|1 PUBL|2 CONT p", "1 PUBL|2 CONT p")]
    [InlineData("0 @S1@ SOUR|1 TITL|2 CONT x|1 TITL y", "0 @S1@ SOUR|1 TITL|2 CONT x|1 TITL y")]
    [InlineData("0 @R1@ REPO|1 NAME r|1 CHAN|2 DATE 13 JUN 2001|2 NOTE @N1@|1 NOTE own text|2 CHAN|3 DATE 21 JUN 2010|0 @N1@ NOTE checked", "0 @R1@ REPO|1 CHAN|2 DATE 21 JUN 2010|2 NOTE @N1@|1 NOTE @NOTE1@|1 NAME r")]
    [InlineData("0 @F1@ FAM|1 CHIL @I1@|2 _FREL Step|1 CHIL @I1@|0 @I1@ INDI|1 FAMC @F1@", "0 @F1@ FAM|1 CHIL @I1@|2 _FREL Step|1 CHIL @I1@")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE @#DISLAMIC@ 5 JAN 1400", "1 BIRT|2 DATE @#DISLAMIC@ 5 JAN 1400")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE FROM 1700 TO @#DSWEDISH@ 30 FEB 1712", "1 BIRT|2 DATE FROM 1700 TO @#DSWEDISH@ 30 FEB 1712")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE @#JULIAN@ 5 JAN 1700", "1 BIRT|2 DATE @#DJULIAN@ 5 JAN 1700")]
    [InlineData("0 @S1@ SOUR|1 TITL|2 _FOO a", "1 TITL|2 _FOO a")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI|3 _FOO a|0 @F1@ FAM|1 CHIL @I1@", "1 FAMC @F1@|2 PEDI|3 _FOO a")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 PAGE|3 _FOO a|0 @S1@ SOUR", "1 SOUR @S1@|2 PAGE|3 _FOO a")]
    [InlineData("0 @S1@ SOUR|1 REPO @R1@|2 CALN 1|3 MEDI Scrapbook|2 CALN 2|3 MEDI Tablet|0 @R1@ REPO|1 NAME r", "2 CALN 2|3 MEDI Tablet")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 RELA Uncle|3 _X a|0 @I2@ INDI", "1 ASSO @I2@|2 RELA Uncle|3 _X a")]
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
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 DATE 1 JAN 1900|0 @S1@ SOUR", GedcomReaderWarningCode.UnknownTagKept)]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 QUAY 2|3 DATE 1905|0 @S1@ SOUR", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @R1@ REPO|1 NAME r|1 NOTE a|2 OBJE cc|3 FILE d", GedcomReaderWarningCode.UnknownTagKept)]
    [InlineData("0 @I1@ INDI|1 FOO @I1@", GedcomReaderWarningCode.UnknownTagKept)]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE @#DISLAMIC@ 5 JAN 1400", GedcomReaderWarningCode.InvalidValue)]
    [InlineData("0 @I1@ INDI|1 BIRT|2 ADDR a|3 CITY|4 _FOO x", GedcomReaderWarningCode.UnknownTag)]
    [InlineData("0 @S1@ SOUR|1 DATA|2 AGNC|3 _FOO b", GedcomReaderWarningCode.UnknownTag)]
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
    /// A warning says why a line isn't read, and a tag that GEDCOM doesn't have is said to be unknown whatever its value.
    /// </summary>
    [Fact]
    public void Unknown_tag_with_a_pointer_is_reported_as_unknown()
    {
        var reader = Read("0 @I1@ INDI|1 WIVE @I1@");

        var message = reader.Warnings.Single().Message;

        Assert.StartsWith("The reader doesn't read WIVE here", message);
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
