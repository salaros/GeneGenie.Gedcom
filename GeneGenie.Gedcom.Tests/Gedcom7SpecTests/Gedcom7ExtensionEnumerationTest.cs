// <copyright file="Gedcom7ExtensionEnumerationTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads GEDCOM 7.0.18 enumeration values that are extension tags, such as <c>SEX _Q</c>, and writes them again.
/// 7.0 allows one in every structure with an enumeration payload: "Payload values that match production
/// <c>extTag</c> are always permitted" (gedcom-2-data-types.md, Enumeration). 5.5.1's enumerations have no
/// extension values, so a 5.5.1 file leaves them out.
/// </summary>
public sealed class Gedcom7ExtensionEnumerationTest : IDisposable
{
    private const string ExtensionSex = "0 @I1@ INDI|1 SEX _Q";
    private const string ExtensionCertainty = "0 @I1@ INDI|1 SOUR @S1@|2 QUAY _HIGH|0 @S1@ SOUR|1 TITL Census";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// An extension value is valid 7.0, so a 7.0 file read and written again keeps it, whatever enumeration it is in.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="expected">The line the 7.0 output should have.</param>
    [Theory]
    [InlineData(ExtensionSex, "1 SEX _Q")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI _STEP|0 @F1@ FAM|1 CHIL @I1@", "2 PEDI _STEP")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT _MAYBE|0 @F1@ FAM|1 CHIL @I1@", "2 STAT _MAYBE")]
    [InlineData(ExtensionCertainty, "2 QUAY _HIGH")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 SOUR @S1@|3 QUAY _HIGH|0 @S1@ SOUR|1 TITL Census", "3 QUAY _HIGH")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT _MAYBE|3 DATE 1 JAN 2000", "2 STAT _MAYBE")]
    [InlineData("0 @I1@ INDI|1 BAPL|2 STAT _MAYBE|3 DATE 1 JAN 2000", "2 STAT _MAYBE")]
    [InlineData("0 @I1@ INDI|1 RESN _SECRET", "1 RESN _SECRET")]
    [InlineData("0 @I1@ INDI|1 RESN LOCKED, _SECRET", "1 RESN LOCKED, _SECRET")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 RESN _SECRET", "2 RESN _SECRET")]
    [InlineData("0 @F1@ FAM|1 RESN _SECRET", "1 RESN _SECRET")]
    [InlineData("0 @I1@ INDI|1 NAME Ann /Lee/|2 TYPE _PSEUDONYM", "2 TYPE _PSEUDONYM")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN BIRT|3 ROLE _GODFATHER|0 @S1@ SOUR|1 TITL Census", "3 ROLE _GODFATHER")]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 EVEN _CENSUS|0 @S1@ SOUR|1 TITL Census", "2 EVEN _CENSUS")]
    [InlineData("0 @I1@ INDI|1 ASSO @I2@|2 ROLE _GODFATHER|0 @I2@ INDI", "2 ROLE _GODFATHER")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 REPO @R1@|2 CALN 12|3 MEDI _SCROLL|0 @R1@ REPO|1 NAME Archive", "3 MEDI _SCROLL")]
    [InlineData("0 @O1@ OBJE|1 FILE scan.jpg|2 FORM image/jpeg|3 MEDI _SCROLL", "3 MEDI _SCROLL")]
    [InlineData("0 @S1@ SOUR|1 TITL Census|1 DATA|2 EVEN _CENSUS", "2 EVEN _CENSUS")]
    [InlineData("0 @I1@ INDI|1 NO _CENSUS", "1 NO _CENSUS")]
    public void Extension_value_is_written_back_to_gedcom7(string recordLines, string expected)
    {
        var database = Read(recordLines);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(expected, written);
    }

    /// <summary>
    /// The lines under an extension value, such as a PHRASE under a pedigree, come back under it.
    /// </summary>
    [Fact]
    public void Phrase_under_an_extension_value_is_written_back_under_it()
    {
        var database = Read("0 @I1@ INDI|1 FAMC @F1@|2 PEDI _STEP|3 PHRASE Stepson|0 @F1@ FAM|1 CHIL @I1@");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 FAMC @F1@", "2 PEDI _STEP", "3 PHRASE Stepson"], Gedcom7Output.Structure(written, "1 FAMC @F1@"));
    }

    /// <summary>
    /// The date under an LDS sealing's extension status, which 7.0 requires, comes back under it.
    /// </summary>
    [Fact]
    public void Date_under_an_extension_sealing_status_is_written_back_under_it()
    {
        var database = Read("0 @F1@ FAM|1 SLGS|2 STAT _MAYBE|3 DATE 1 JAN 2000");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["2 STAT _MAYBE", "3 DATE 1 JAN 2000"], Gedcom7Output.Structure(written, "2 STAT _MAYBE"));
    }

    /// <summary>
    /// An extension value is valid 7.0, so reading one is not a problem to warn about.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    [Theory]
    [InlineData(ExtensionSex)]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI _STEP|0 @F1@ FAM|1 CHIL @I1@")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT _MAYBE|0 @F1@ FAM|1 CHIL @I1@")]
    [InlineData(ExtensionCertainty)]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT _MAYBE|3 DATE 1 JAN 2000")]
    [InlineData("0 @I1@ INDI|1 RESN _SECRET")]
    public void Extension_value_gives_no_warning(string recordLines)
    {
        var path = files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines)));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Empty(reader.Warnings);
    }

    /// <summary>
    /// A value set in code replaces the extension value read, rather than being written beside it, because 7.0
    /// allows one SEX.
    /// </summary>
    [Fact]
    public void Sex_set_in_code_replaces_an_extension_sex()
    {
        var database = Read(ExtensionSex);
        database.Individuals.Single().Sex = GedcomSex.Male;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 SEX M"], written.Where(line => line.StartsWith("1 SEX", StringComparison.Ordinal)));
    }

    /// <summary>
    /// A certainty set in code replaces the extension value read, rather than being written beside it, because 7.0
    /// allows a citation one QUAY.
    /// </summary>
    [Fact]
    public void Certainty_set_in_code_replaces_an_extension_certainty()
    {
        var database = Read(ExtensionCertainty);
        database.Individuals.Single().Sources.Single().Certainty = GedcomCertainty.Primary;

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["2 QUAY 3"], written.Where(line => line.StartsWith("2 QUAY", StringComparison.Ordinal)));
    }

    /// <summary>
    /// 5.5.1's enumerations have no extension values, and SEX, PEDI, STAT and QUAY may be left out, so a 5.5.1 file
    /// leaves the value out rather than write one 5.5.1 doesn't allow.
    /// </summary>
    /// <param name="recordLines">7.0 records, lines separated by a bar.</param>
    /// <param name="extensionValue">The extension value, which no line of the 5.5.1 output should hold.</param>
    [Theory]
    [InlineData(ExtensionSex, "_Q")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 PEDI _STEP|0 @F1@ FAM|1 CHIL @I1@", "_STEP")]
    [InlineData("0 @I1@ INDI|1 FAMC @F1@|2 STAT _MAYBE|0 @F1@ FAM|1 CHIL @I1@", "_MAYBE")]
    [InlineData(ExtensionCertainty, "_HIGH")]
    [InlineData("0 @F1@ FAM|1 SLGS|2 STAT _MAYBE|3 DATE 1 JAN 2000", "_MAYBE")]
    [InlineData("0 @I1@ INDI|1 RESN LOCKED, _SECRET", "_SECRET")]
    public void Extension_value_is_left_out_of_gedcom551(string recordLines, string extensionValue)
    {
        var database = Read(recordLines);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.DoesNotContain(written, line => line.Contains(extensionValue, StringComparison.Ordinal));
    }

    /// <summary>
    /// A RESN that is only an extension value is read as confidential, as an unknown restriction always has been,
    /// to protect the person's privacy, so 5.5.1 gets the restriction it can hold.
    /// </summary>
    [Fact]
    public void Extension_restriction_is_written_to_gedcom551_as_confidential()
    {
        var database = Read("0 @I1@ INDI|1 RESN _SECRET");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 RESN confidential", written);
    }

    /// <summary>
    /// A RESN list with an extension value is read as its first restriction that the library has, not as
    /// confidential, so the restriction the file gives isn't changed.
    /// </summary>
    [Fact]
    public void Restriction_list_with_an_extension_value_is_read_as_its_first_known_restriction()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 RESN _SECRET, LOCKED"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(GedcomRestrictionNotice.Locked, reader.Database.Individuals.Single().RestrictionNotice);
    }

    /// <summary>
    /// QUAY is a number in 5.5.1. A file whose QUAY isn't one, a common mistake, must still load, with the value
    /// left out, rather than stop with an exception.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 SOUR @S1@|2 QUAY high|0 @S1@ SOUR|1 TITL Census")]
    [InlineData("0 @I1@ INDI|1 BIRT|2 QUAY high")]
    public void Certainty_that_is_not_a_number_does_not_stop_a_gedcom551_file_loading(string recordLines)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", recordLines.Split('|')));

        var exception = Record.Exception(() => GedcomRecordReader.CreateReader(path));

        Assert.Null(exception);
    }

    /// <summary>
    /// A QUAY that isn't a number is reported, so the caller knows the value was left out.
    /// </summary>
    [Fact]
    public void Certainty_that_is_not_a_number_is_reported()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SOUR @S1@", "2 QUAY high", "0 @S1@ SOUR", "1 TITL Census"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue);
    }

    private GedcomDatabase Read(string recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
    }
}
