// <copyright file="GedcomDateMatchTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Date.Tests;

/// <summary>
/// Checks the mechanism for testing how similar dates are.
/// </summary>

public class GedcomDateMatchTest
{
    [Theory]
    [InlineData("", "", 100)]
    [InlineData("19 APR 1996", "19 APR 1996", 100)]
    [InlineData("Jan 1990", "Jan 1990", 100)]
    [InlineData("Feb 2000", "FEB 2000", 100)]
    [InlineData("Jan 1 1990", "Jan 2 1990", 83.3)]
    private void Dates_should_match(string dateAText, string dateBText, decimal expectedMatch)
    {
        var dateA = CreateDate(dateAText);
        var dateB = CreateDate(dateBText);

        var matched = dateA.CalculateSimilarityScore(dateB);

        Assert.Equal(expectedMatch, matched, 1);
    }

    /// <summary>
    /// ABT and EST both say a date isn't exact, so a date written with one is as similar to the same date written
    /// with the other as it was when ABT was read as an estimate.
    /// </summary>
    /// <param name="dateAText">The first date.</param>
    /// <param name="dateBText">The date it is compared with.</param>
    [Theory]
    [InlineData("ABT 1900", "EST 1900")]
    [InlineData("EST 1900", "ABT 1900")]
    public void About_and_estimated_dates_of_the_same_year_match(string dateAText, string dateBText)
    {
        var dateA = CreateDate(dateAText);
        var dateB = CreateDate(dateBText);

        var matched = dateA.CalculateSimilarityScore(dateB);

        Assert.Equal(100m, matched);
    }

    private static GedcomDate CreateDate(string dateText)
    {
        var date = new GedcomDate();
        date.ParseDateString(dateText);
        return date;
    }
}
