// <copyright file="GedcomAgeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Age;

/// <summary>
/// Ages such as "42y 3m" are read from AGE tags, and each number has to keep its own digits.
/// </summary>
public sealed class GedcomAgeTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// The number of years is the number written, whether it has one digit or several.
    /// </summary>
    /// <param name="value">The AGE value.</param>
    /// <param name="expectedYears">The years it says.</param>
    [Theory]
    [InlineData("5y", 5)]
    [InlineData("10y", 10)]
    [InlineData("12y", 12)]
    [InlineData("42y 3m", 42)]
    [InlineData("< 1y", 1)]
    [InlineData("> 105y", 105)]
    public void Years_are_read_as_written(string value, int expectedYears)
    {
        var database = new GedcomDatabase();

        var age = GedcomAge.Parse(value, database);

        Assert.Equal(expectedYears, age.Years);
    }

    /// <summary>
    /// Months that follow the years are read as written, not run together with the years.
    /// </summary>
    [Fact]
    public void Months_after_years_are_read_as_written()
    {
        var database = new GedcomDatabase();

        var age = GedcomAge.Parse("42y 3m", database);

        Assert.Equal(3, age.Months);
    }

    /// <summary>
    /// Days are read as written.
    /// </summary>
    [Fact]
    public void Days_are_read_as_written()
    {
        var database = new GedcomDatabase();

        var age = GedcomAge.Parse("21d", database);

        Assert.Equal(21, age.Days);
    }

    /// <summary>
    /// An age on an event in a file is read with the years the file gives.
    /// </summary>
    [Fact]
    public void Age_at_death_is_read_from_a_file()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME Jane /Doe/", "1 DEAT", "2 AGE 42y"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(42, reader.Database.Individuals.Single().Death.Age.Years);
    }

    /// <summary>
    /// An age of years, months and days keeps all three when saved; the days aren't dropped because months are given.
    /// </summary>
    [Fact]
    public void Age_with_years_months_and_days_is_saved_with_all_three()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME Jane /Doe/", "1 DEAT", "2 AGE 35y 11m 21d"));
        var database = GedcomRecordReader.CreateReader(path).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 AGE 35y 11m 21d", File.ReadAllLines(output));
    }

    /// <summary>
    /// GEDCOM 5.5.1 allows the words CHILD, INFANT and STILLBORN as an age, in any case. Saving the file
    /// writes the word back, rather than replacing it with a number of years the file never gave.
    /// </summary>
    /// <param name="value">The AGE value as written in the file.</param>
    /// <param name="expected">The AGE value the saved file holds.</param>
    [Theory]
    [InlineData("CHILD", "CHILD")]
    [InlineData("INFANT", "INFANT")]
    [InlineData("STILLBORN", "STILLBORN")]
    [InlineData("child", "CHILD")]
    public void Age_word_is_saved_as_it_was_read(string value, string expected)
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME Jane /Doe/", "1 DEAT", $"2 AGE {value}"));
        var database = GedcomRecordReader.CreateReader(path).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains($"2 AGE {expected}", File.ReadAllLines(output));
    }

    /// <summary>
    /// An age whose every number is 0 is saved as the file gave it, not as the word STILLBORN, which says more: that
    /// the child was born dead.
    /// </summary>
    [Fact]
    public void Age_with_every_number_zero_is_saved_as_it_was_read()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME Jane /Doe/", "1 DEAT", "2 AGE 0y 0m 0d"));
        var database = GedcomRecordReader.CreateReader(path).Database;
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 AGE 0y 0m 0d", File.ReadAllLines(output));
    }

    /// <summary>
    /// GEDCOM 5.5.1 has no weeks (AGE_AT_EVENT gives only years, months and days), so weeks set in code are saved as
    /// days, 7 to a week.
    /// </summary>
    [Fact]
    public void Age_given_weeks_in_code_is_saved_as_days()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 NAME Jane /Doe/", "1 DEAT"))).Database;
        database.Individuals.Single().Death.Age = new GedcomAge { Weeks = 2 };
        var output = files.NewPath();

        GedcomRecordWriter.OutputGedcom(database, output);

        Assert.Contains("2 AGE 14d", File.ReadAllLines(output));
    }
}
