// <copyright file="Gedcom7Calendars.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// Counts the days of the calendars GEDCOM 7.0 has, so dates in different calendars can be compared. A day has the same
/// number in every calendar: its Julian day number, 2,451,545 for 1 January 2000.
/// </summary>
internal static class Gedcom7Calendars
{
    /// <summary>
    /// Gets the first and last day of a year, a month or a day.
    /// </summary>
    /// <param name="calendar">The calendar's 7.0 tag: GREGORIAN, JULIAN, FRENCH_R or HEBREW.</param>
    /// <param name="year">The year. In GREGORIAN and JULIAN 1 BCE is 0 and 2 BCE is -1.</param>
    /// <param name="month">The month's place in the calendar's list of months, from 1, or null for the whole year.</param>
    /// <param name="day">The day, or null for the whole month.</param>
    /// <returns>The days' numbers.</returns>
    public static (long First, long Last) Days(string calendar, long year, int? month, int? day)
    {
        const int Adar = 6;
        const int AdarSheni = 7;

        // Only a leap year has two months of Adar. In another year both names are for the one it has.
        if (calendar == "HEBREW" && month == AdarSheni && !IsHebrewLeapYear(year))
        {
            month = Adar;
        }

        var first = DayNumber(calendar, year, month ?? 1, day ?? 1);

        if (day != null)
        {
            return (first, first);
        }

        // The last month of a French year is only five or six days long.
        var nextYear = DayNumber(calendar, year + 1, 1, 1);
        var next = month == null ? nextYear : Math.Min(nextYear, DayNumber(calendar, year, month.Value + 1, 1));

        return (first, next - 1);
    }

    private static long DayNumber(string calendar, long year, int month, int day)
    {
        return calendar switch
        {
            "HEBREW" => HebrewYearStart(year) + HebrewDaysBefore(year, month) + day - 1,
            "FRENCH_R" => FrenchDayNumber(year, month, day),
            _ => RomanDayNumber(year, month, day, isJulian: calendar == "JULIAN"),
        };
    }

    // The usual formula for a Julian day number, which counts years from 1 March 4801 BCE, so a leap day is a year's last.
    private static long RomanDayNumber(long year, int month, int day, bool isJulian)
    {
        var yearsFromMarch = year + 4800 - ((14 - month) / 12);
        var monthsFromMarch = (month + 9) % 12;
        var days = day + (((153 * monthsFromMarch) + 2) / 5) + (365 * yearsFromMarch) + Quotient(yearsFromMarch, 4);

        return isJulian ? days - 32083 : days - Quotient(yearsFromMarch, 100) + Quotient(yearsFromMarch, 400) - 32045;
    }

    // Twelve months of 30 days and five or six days more. The years 3, 7 and 11 had six. The first day was 22 September
    // 1792.
    private static long FrenchDayNumber(long year, int month, int day)
    {
        const long FirstDay = 2375840;

        return FirstDay + (365 * (year - 1)) + Quotient(year, 4) + (30 * (month - 1)) + day - 1;
    }

    // A Hebrew year starts with the new moon of its first month, put off by up to two days so that no year is too long
    // or too short and certain holidays miss certain weekdays.
    private static long HebrewYearStart(long year)
    {
        const long FirstDay = 347998;
        const int TooLong = 356;
        const int TooShort = 382;

        var start = HebrewNewMoon(year);
        var putOff = 0;

        if (HebrewNewMoon(year + 1) - start == TooLong)
        {
            putOff = 2;
        }
        else if (start - HebrewNewMoon(year - 1) == TooShort)
        {
            putOff = 1;
        }

        return FirstDay + start + putOff;
    }

    // Days from the first Hebrew year's start to the new moon that starts another. There are 235 months in 19 years, and
    // a month is 29 days and 13,753 parts of the 25,920 in a day.
    private static long HebrewNewMoon(long year)
    {
        const int PartsInDay = 25920;
        const int PartsBeforeFirst = 12084;

        var months = Quotient((235 * year) - 234, 19);
        var days = (29 * months) + Quotient(PartsBeforeFirst + (13753 * months), PartsInDay);
        var isOnDayPutOff = (3 * (days + 1)) - (7 * Quotient(3 * (days + 1), 7)) < 3;

        return isOnDayPutOff ? days + 1 : days;
    }

    // The days of a Hebrew year before a month. The second month is a day longer in a long year and the third a day
    // shorter in a short one. A leap year has 30 days of ADR, and then ADS, which another year doesn't have.
    private static int HebrewDaysBefore(long year, int month)
    {
        var daysInYear = HebrewYearStart(year + 1) - HebrewYearStart(year);
        var isLeapYear = IsHebrewLeapYear(year);
        var secondMonth = daysInYear % 10 == 5 ? 30 : 29;
        var thirdMonth = daysInYear % 10 == 3 ? 29 : 30;
        int[] lengths = [30, secondMonth, thirdMonth, 29, 30, isLeapYear ? 30 : 29, isLeapYear ? 29 : 0, 30, 29, 30, 29, 30, 29];

        return lengths.Take(month - 1).Sum();
    }

    // Seven years of every 19 have a thirteenth month.
    private static bool IsHebrewLeapYear(long year)
    {
        var number = (7 * year) + 1;

        return number - (19 * Quotient(number, 19)) < 7;
    }

    // Division that rounds down for a number below zero too.
    private static long Quotient(long number, long divisor)
    {
        return (number - (((number % divisor) + divisor) % divisor)) / divisor;
    }
}
