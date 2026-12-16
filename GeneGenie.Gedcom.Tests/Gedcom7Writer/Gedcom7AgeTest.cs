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
}
