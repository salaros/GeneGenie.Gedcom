// <copyright file="GedcomUnreadAgeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Age;

/// <summary>
/// Tests an AGE that isn't written the way GEDCOM allows, such as 25 for 25y (5.5.1 AGE_AT_EVENT, 7.0 type-Age). It
/// can't be read into numbers, so the caller is told, and its text is kept and written back rather than lost.
/// </summary>
public sealed class GedcomUnreadAgeTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The age's text is written back to 5.5.1 as read.
    /// </summary>
    /// <param name="structure">The event or attribute with the age, lines separated by a bar.</param>
    [Theory]
    [InlineData("1 DEAT|2 AGE 25")]
    [InlineData("1 DEAT|2 AGE about 20")]
    public void Individual_age_that_cannot_be_read_is_written_back_to_gedcom_5_5_1(string structure)
    {
        var expected = structure.Split('|');
        var database = Read("0 @I1@ INDI", expected).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(written, expected[0]));
    }

    /// <summary>
    /// A spouse's age under a family event is written back to 5.5.1 as read too.
    /// </summary>
    [Fact]
    public void Spouse_age_that_cannot_be_read_is_written_back_to_gedcom_5_5_1()
    {
        string[] expected = ["1 MARR", "2 HUSB", "3 AGE 30", "2 WIFE", "3 AGE of age"];
        var database = Read("0 @F1@ FAM", expected).Database;

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(expected, Gedcom7Output.Structure(written, "1 MARR"));
    }

    /// <summary>
    /// The Age property can't hold the text, so a warning tells the caller where it is.
    /// </summary>
    /// <param name="record">The record's first line.</param>
    /// <param name="structure">The event with the age, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI", "1 DEAT|2 AGE about 20")]
    [InlineData("0 @F1@ FAM", "1 MARR|2 WIFE|3 AGE about 20")]
    public void Age_that_cannot_be_read_is_reported(string record, string structure)
    {
        var reader = Read(record, structure.Split('|'));

        Assert.Contains(reader.Warnings, warning => warning.Code == GedcomReaderWarningCode.InvalidValue && warning.Message.StartsWith("about 20 "));
    }

    /// <summary>
    /// An age set in code replaces the text that couldn't be read.
    /// </summary>
    [Fact]
    public void Age_set_in_code_replaces_the_text()
    {
        var database = Read("0 @I1@ INDI", ["1 DEAT", "2 AGE 25"]).Database;
        database.Individuals.Single().Death.Age = new GedcomAge { Years = 25 };

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Equal(["1 DEAT", "2 AGE 25y"], Gedcom7Output.Structure(written, "1 DEAT"));
    }

    private GedcomRecordReader Read(string record, string[] lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", [record, .. lines])), replaceXRefs: false);
    }
}
