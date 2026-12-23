// <copyright file="Gedcom7AgeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests the ages <see cref="Gedcom7RecordWriter"/> writes, against the migration guide's examples.
/// </summary>
public sealed class Gedcom7AgeTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// GEDCOM 7.0 has no age words, so an age is written as years.
    /// </summary>
    [Fact]
    public void Age_is_written_without_trailing_space()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 AGE 42y");

        Assert.Contains("2 AGE 42y", lines);
    }

    /// <summary>
    /// The age word CHILD is written as under eight years, with the word kept as a phrase.
    /// </summary>
    [Fact]
    public void Age_word_child_is_written_as_years_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 AGE CHILD");

        Assert.Equal(["1 DEAT", "2 AGE < 8y", "3 PHRASE Child"], Gedcom7Output.Structure(lines, "1 DEAT"));
    }

    /// <summary>
    /// GEDCOM 7.0 has no age word INFANT, which the migration guide says meant under one year, so it is
    /// written as that.
    /// </summary>
    [Fact]
    public void Age_word_infant_is_written_as_under_one_year()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 AGE INFANT");

        Assert.Contains("2 AGE < 1y", lines);
    }

    /// <summary>
    /// An age whose every number is 0, as in the official age.ged, is a 7.0 age (grammar.abnf, age), and isn't the
    /// 5.5.1 word STILLBORN, which 7.0 doesn't have, so it is written as read.
    /// </summary>
    [Fact]
    public void Age_with_every_number_zero_is_written_as_read()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 CHR", "2 AGE 0y 0m 0d");

        Assert.Contains("2 AGE 0y 0m 0d", lines);
    }

    /// <summary>
    /// An age 7.0 doesn't allow keeps its text in a PHRASE under an empty AGE (type-Age may be empty), so an event that
    /// says nothing else isn't lost.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The event as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE 25", "1 DEAT|2 AGE|3 PHRASE 25")]
    [InlineData("0 @I1@ INDI|1 DEAT|2 AGE about 20", "1 DEAT|2 AGE|3 PHRASE about 20")]
    [InlineData("0 @F1@ FAM|1 MARR|2 HUSB|3 AGE of age", "1 MARR|2 HUSB|3 AGE|4 PHRASE of age")]
    public void Age_that_7_does_not_allow_is_written_as_a_phrase(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }

    /// <summary>
    /// A 7.0 file's invalid age may already have a PHRASE, of which 7.0 allows one, so the age's text goes in front of
    /// it.
    /// </summary>
    [Fact]
    public void Age_that_7_does_not_allow_is_written_before_its_phrase()
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 DEAT", "2 AGE 25", "3 PHRASE Says his widow");

        Assert.Equal(["1 DEAT", "2 AGE", "3 PHRASE 25 (Says his widow)"], Gedcom7Output.Structure(lines, "1 DEAT"));
    }

    /// <summary>
    /// 7.0 removed STILLBORN, which the migration guide (Age Words) says means 0y and a PHRASE may name.
    /// </summary>
    [Fact]
    public void Stillborn_age_is_written_as_0y_with_a_phrase()
    {
        var lines = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 DEAT", "2 AGE STILLBORN");

        Assert.Equal(["1 DEAT", "2 AGE 0y", "3 PHRASE Stillborn"], Gedcom7Output.Structure(lines, "1 DEAT"));
    }

    /// <summary>
    /// 7.0 ages have weeks, between months and days (grammar.abnf, <c>ageDuration</c> and <c>weeks</c>), so an age
    /// read in weeks is written in weeks.
    /// </summary>
    /// <param name="age">The AGE payload, as read and as written.</param>
    [Theory]
    [InlineData("3w")]
    [InlineData("0w")]
    [InlineData("< 0w")]
    [InlineData("> 0w 0d")]
    [InlineData("1y 2w")]
    [InlineData("5m 3w 2d")]
    [InlineData("1w 30d")]
    public void Age_in_weeks_is_written_in_weeks(string age)
    {
        var lines = Gedcom7Output.FromGedcom7(files, [], "0 @I1@ INDI", "1 CHR", $"2 AGE {age}");

        Assert.Contains($"2 AGE {age}", lines);
    }

    /// <summary>
    /// The days of an age are its days besides its weeks (grammar.abnf, <c>ageDuration</c>), so days set in code on an
    /// age in weeks are written after the weeks, not in place of them.
    /// </summary>
    [Fact]
    public void Age_in_weeks_given_days_in_code_is_written_in_weeks_and_days()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 DEAT", "2 AGE 3w")), replaceXRefs: false).Database;
        database.Individuals.Single().Death.Age.Days = 2;

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("2 AGE 3w 2d", lines);
    }

    /// <summary>
    /// 7.0 ages have weeks (grammar.abnf, <c>weeks = Integer %x77</c>), so weeks set in code are written as weeks.
    /// </summary>
    [Fact]
    public void Age_given_weeks_in_code_is_written_in_weeks()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 DEAT")), replaceXRefs: false).Database;
        database.Individuals.Single().Death.Age = new GedcomAge { Weeks = 2 };

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("2 AGE 2w", lines);
    }

    /// <summary>
    /// Weeks set in code to -1, for no weeks, take the weeks out of an age in weeks, so only its days are written.
    /// </summary>
    [Fact]
    public void Age_in_weeks_given_no_weeks_in_code_is_written_without_them()
    {
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7SpecTests.Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 DEAT", "2 AGE 3w 2d")), replaceXRefs: false).Database;
        database.Individuals.Single().Death.Age.Weeks = -1;

        var lines = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("2 AGE 2d", lines);
    }
}
