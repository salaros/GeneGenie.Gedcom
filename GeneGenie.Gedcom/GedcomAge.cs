// <copyright file="GedcomAge.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// Used for holding the age of an individual for a given event,
/// this is an object rather than it just being a straight forward
/// number to allow for vague values to be given, e.g. &lt; 10.
/// </summary>

public class GedcomAge
{
    private const int DaysPerWeek = 7;

    private int equality = 0; // -1 if <, 0 if =, 1 if >

    private int years = -1;
    private int months = -1;
    private int days = -1;

    private int weeks = -1;

    // The GEDCOM 5.5.1 age word (CHILD, INFANT or STILLBORN) the age was read from, written back in place
    // of the numbers it stands for. Null when the age wasn't read from a word, or has changed since.
    private string word;

    // GEDCOM 7.0 lines kept from under the AGE line, such as a PHRASE. Created when first used, and dropped when the
    // age changes, as they describe the age as read.
    private List<GedcomCustomTag> gedcom7Lines;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomAge"/> class.
    /// </summary>
    public GedcomAge()
    {
    }

    /// <summary>
    /// Gets or sets the date on which the age of an individual changed.
    /// </summary>
    public GedcomChangeDate ChangeDate { get; set; }

    /// <summary>
    /// Gets or sets.
    /// </summary>
    /// TODO: Docs
    public int Equality
    {
        get
        {
            return equality;
        }

        set
        {
            if (value != equality)
            {
                equality = value;
                word = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the individual is considered stillborn.
    /// </summary>
    public bool StillBorn
    {
        get
        {
            return equality == 0 && years == 0 && months == 0 && TotalDays() == 0;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the individual is considered an infant.
    /// </summary>
    public bool Infant
    {
        get
        {
            return equality == 0 && years < 1;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the individual is considered a child.
    /// </summary>
    public bool Child
    {
        get
        {
            return equality == 0 && years < 8;
        }
    }

    /// <summary>
    /// Gets or sets the year portion of the individual's age.
    /// </summary>
    public int Years
    {
        get
        {
            return years;
        }

        set
        {
            if (value != years)
            {
                years = value;
                word = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the month portion of the individual's age.
    /// </summary>
    public int Months
    {
        get
        {
            return months;
        }

        set
        {
            if (value != months)
            {
                months = value;
                word = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the week portion of the individual's age, between its months and days, as a GEDCOM 7.0 age can give
    /// it. -1 when the age gives no weeks. GEDCOM 5.5.1 has no weeks, so the GEDCOM 5.5.1 writer writes them as days,
    /// 7 to a week, together with <see cref="Days"/>.
    /// </summary>
    public int Weeks
    {
        get
        {
            return weeks;
        }

        set
        {
            if (value != weeks)
            {
                weeks = value;
                word = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the day portion of the individual's age, besides any <see cref="Weeks"/>, so <c>1w 30d</c> gives 30
    /// and <c>3w</c> gives -1.
    /// </summary>
    public int Days
    {
        get
        {
            return days;
        }

        set
        {
            if (value != days)
            {
                days = value;
                word = null;
                Changed();
            }
        }
    }

    private GedcomDatabase Database { get; set; }

    /// <summary>
    /// Parses a string for a GEDCOM format date.
    /// </summary>
    /// <param name="str">The string to parse.</param>
    /// <param name="database">The database to associate the result of the parsing with.</param>
    /// <returns>The parsed age or a null if the date is not recognised.</returns>
    public static GedcomAge Parse(string str, GedcomDatabase database)
    {
        GedcomAge age = null;

        if (string.IsNullOrEmpty(str))
        {
            // GEDCOM 7 allows an empty age, given only by a PHRASE under it. It gives no duration to read.
            return age;
        }

        if (string.Compare(str, "INFANT", true) == 0)
        {
            age = new GedcomAge();
            age.Database = database;
            age.Equality = -1;
            age.Years = 1;
            age.word = "INFANT";
        }
        else if (string.Compare(str, "CHILD", true) == 0)
        {
            age = new GedcomAge();
            age.Database = database;
            age.Equality = -1;
            age.Years = 8;
            age.word = "CHILD";
        }
        else if (string.Compare(str, "STILLBORN", true) == 0)
        {
            age = new GedcomAge();
            age.Database = database;
            age.Equality = 0;
            age.Years = 0;
            age.Months = 0;
            age.Days = 0;
            age.word = "STILLBORN";
        }
        else
        {
            int equality = 0;
            int off = 0;
            if (str[0] == '<')
            {
                equality = -1;
                off = 1;
            }
            else if (str[0] == '>')
            {
                equality = 1;
                off = 1;
            }

            int val = -1;
            bool isAge = true;
            int year = -1;
            int month = -1;
            int day = -1;
            int week = -1;
            while (isAge && (off < str.Length))
            {
                char c = str[off];

                if (!char.IsWhiteSpace(c))
                {
                    bool isDigit = char.IsDigit(c);

                    if (val == -1 && !isDigit)
                    {
                        isAge = false;
                    }
                    else if (isDigit)
                    {
                        var thisVal = c - '0';

                        if (val == -1)
                        {
                            val = thisVal;
                        }
                        else
                        {
                            val *= 10;
                            val += thisVal;
                        }
                    }
                    else if (c == 'Y' || c == 'y')
                    {
                        if (year != -1)
                        {
                            isAge = false;
                        }
                        else
                        {
                            year = val;
                            val = -1;
                        }
                    }
                    else if (c == 'M' || c == 'm')
                    {
                        if (month != -1)
                        {
                            isAge = false;
                        }
                        else
                        {
                            month = val;
                            val = -1;
                        }
                    }
                    else if (c == 'W' || c == 'w')
                    {
                        // GEDCOM 7 only.
                        if (week != -1)
                        {
                            isAge = false;
                        }
                        else
                        {
                            week = val;
                            val = -1;
                        }
                    }
                    else if (c == 'D' || c == 'd')
                    {
                        if (day != -1)
                        {
                            isAge = false;
                        }
                        else
                        {
                            day = val;
                            val = -1;
                        }
                    }
                    else
                    {
                        isAge = false;
                    }
                }

                off++;
            }

            isAge &= year != -1 || month != -1 || week != -1 || day != -1;

            if (isAge)
            {
                age = new GedcomAge();
                age.Database = database;
                age.Equality = equality;
                age.Years = year;
                age.Months = month;
                age.Days = day;
                age.Weeks = week;
            }
        }

        return age;
    }

    /// <summary>
    /// Output GEDCOM formatted text representing the age.
    /// </summary>
    /// <param name="tw">The writer to output to.</param>
    /// <param name="level">The GEDCOM level.</param>
    public void Output(TextWriter tw, int level)
    {
        tw.Write(Environment.NewLine);
        tw.Write(level);
        tw.Write(" AGE ");

        // An age read from a word, and not changed since, is written as that word.
        // Otherwise, never write out INFANT CHILD or STILLBORN, this potentially loses information,
        // always write out < 1 or < 8  and includes months days if set. An age of 0y 0m 0d doesn't say that the child
        // was born dead, so it is written as numbers too.
        if (word != null)
        {
            tw.Write(word);
        }
        else
        {
            if (Equality < 0)
            {
                tw.Write("< ");
            }
            else if (Equality > 0)
            {
                tw.Write("> ");
            }

            if (Years != -1)
            {
                tw.Write(Years.ToString());
                tw.Write("y ");
            }

            if (Months != -1)
            {
                tw.Write(Months.ToString());
                tw.Write("m ");
            }

            // GEDCOM 5.5.1 has no weeks, so only the GEDCOM 7.0 writer writes them; the GEDCOM 5.5.1 writer writes them
            // in the days.
            if (weeks != -1 && tw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true })
            {
                tw.Write(weeks.ToString());
                tw.Write("w ");

                if (days != -1)
                {
                    tw.Write(days.ToString());
                    tw.Write("d");
                }
            }
            else if (TotalDays() != -1)
            {
                tw.Write(TotalDays().ToString());
                tw.Write("d");
            }
        }

        if (gedcom7Lines != null)
        {
            foreach (var line in gedcom7Lines)
            {
                line.Output(tw, level + 1);
            }
        }
    }

    /// <summary>
    /// Gets the GEDCOM 7.0 lines kept from under the AGE line, such as a PHRASE, which are written after the age
    /// for the GEDCOM 7.0 writer only.
    /// </summary>
    internal List<GedcomCustomTag> Gedcom7Lines => gedcom7Lines ??= [];

    /// <summary>
    /// Called after one of the date elements for this instance is changed.
    /// </summary>
    protected virtual void Changed()
    {
        gedcom7Lines = null;

        if (Database == null)
        {
            // System.Console.WriteLine("Changed() called on record with no database set");
            //
            // System.Diagnostics.StackTrace trace = new System.Diagnostics.StackTrace();
            // foreach (System.Diagnostics.StackFrame f in trace.GetFrames())
            // {
            //    System.Console.WriteLine(f);
            // }
        }
        else if (!Database.Loading && Database.UpdateChangeDates)
        {
            if (ChangeDate == null)
            {
                ChangeDate = new GedcomChangeDate(Database); // TODO: what level?
            }

            DateTime now = DateTime.Now;

            ChangeDate.Date1 = now.ToString("dd MMM yyyy");
            ChangeDate.Time = now.ToString("hh:mm:ss");
        }
    }

    // The days the age gives in all, counting its weeks as days, 7 to a week, as GEDCOM 5.5.1, which has no weeks,
    // writes them. -1 when the age gives neither weeks nor days.
    private int TotalDays()
    {
        return weeks == -1 ? days : (weeks * DaysPerWeek) + Math.Max(days, 0);
    }
}
