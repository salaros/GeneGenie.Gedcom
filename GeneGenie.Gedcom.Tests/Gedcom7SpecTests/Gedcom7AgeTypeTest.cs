// <copyright file="Gedcom7AgeTypeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Checks <see cref="GedcomAge"/> against the Age data type of FamilySearch GEDCOM 7.0.18 (the Age rules of
/// grammar.abnf, and section 2.5 of the specification).
/// </summary>
public class Gedcom7AgeTypeTest
{
    /// <summary>
    /// <c>ageDuration = years [D months] [D weeks] [D days]</c>, with lower case unit letters.
    /// </summary>
    [Fact]
    public void Years_months_and_days_are_read()
    {
        var age = GedcomAge.Parse("35y 11m 21d", new GedcomDatabase());

        Assert.Equal((35, 11, 21), (age.Years, age.Months, age.Days));
    }

    /// <summary>
    /// <c>ageBound = "&lt;" / "&gt;"</c>, followed by a space: the age is less than or more than the duration.
    /// </summary>
    /// <param name="payload">The AGE payload.</param>
    /// <param name="expected">-1 for less than, 1 for more than.</param>
    [Theory]
    [InlineData("< 1y", -1)]
    [InlineData("> 8d", 1)]
    public void Bound_is_read(string payload, int expected)
    {
        var age = GedcomAge.Parse(payload, new GedcomDatabase());

        Assert.Equal(expected, age.Equality);
    }

    /// <summary>
    /// 7.0 added weeks: <c>weeks = Integer %x77</c>.
    /// </summary>
    /// <param name="payload">The AGE payload.</param>
    [Theory(Skip = Gedcom7Gap.Prefix + "GedcomAge has no weeks, and an age that holds weeks isn't read at all.")]
    [InlineData("8w")]
    [InlineData("8w 3d")]
    [InlineData("35y 11m 2w 1d")]
    public void Age_with_weeks_is_read(string payload)
    {
        var age = GedcomAge.Parse(payload, new GedcomDatabase());

        Assert.NotNull(age);
    }

    /// <summary>
    /// <c>Age = [[ageBound D] ageDuration]</c> may be empty, which is how an age given only as a PHRASE is written.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "GedcomAge.Parse throws IndexOutOfRangeException for an empty payload.")]
    public void Empty_age_does_not_throw()
    {
        var database = new GedcomDatabase();

        var exception = Record.Exception(() => GedcomAge.Parse(string.Empty, database));

        Assert.Null(exception);
    }
}
