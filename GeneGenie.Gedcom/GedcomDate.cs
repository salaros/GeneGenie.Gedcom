// <copyright file="GedcomDate.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// Defines a date, allowing partial dates, date ranges etc.
/// </summary>

public partial class GedcomDate : GedcomRecord, IComparable, IComparable<GedcomDate>, IEquatable<GedcomDate>
{
    // GEDCOM 5.5.1's epoch before the common era, written after the year, where GEDCOM 7.0 writes BCE.
    private const string Gedcom551Epoch = " B.C.";

    // The calendar names GEDCOM 7 writes before a date, and the GEDCOM 5.5.1 escapes they stand for. 7.0 has no
    // ROMAN or UNKNOWN calendar, and the migration guide writes them as the extension calendars _ROMAN and _UNKNOWN.
    private static readonly (string Name, string Escape)[] Gedcom7Calendars =
    [
        ("GREGORIAN", "DGREGORIAN"),
        ("JULIAN", "DJULIAN"),
        ("HEBREW", "DHEBREW"),
        ("FRENCH_R", "DFRENCH R"),
        ("_ROMAN", "DROMAN"),
        ("_UNKNOWN", "DUNKNOWN"),
    ];

    // A GEDCOM 7 calendar name after a date keyword, as in FROM JULIAN 1 JAN 1700 or BEF FRENCH_R 1 VEND 8.
    private static readonly Regex Gedcom7CalendarAfterKeyword = new(
        $@"\b(FROM|TO|BEF|AFT|BET|AND|ABT|CAL|EST|INT)( +)({string.Join('|', Gedcom7Calendars.Select(calendar => calendar.Name))}) ",
        RegexOptions.IgnoreCase);

    // The months and words a GEDCOM 5.5.1 Gregorian date is written with.
    private static readonly HashSet<string> GedcomDateWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC",
        "ABT", "AFT", "AND", "BEF", "BET", "CAL", "EST", "FROM", "INT", "TO",
    };

    private GedcomDateType dateType;
    private GedcomDatePeriod datePeriod;

    private string period = null;

    // The date text as it was parsed, without the calendar escape in front of the whole date (a calendar escape
    // after a keyword, as in BEF @#DJULIAN@ 1700, stays in it). It is written back unchanged so that
    // interpreting the date (a year on its own as a range, CIRCA as an estimate) doesn't change the file.
    // It is cleared when the date is changed in code.
    private string textAsParsed;

    // True when DatePeriod is the parser's interpretation rather than something the date said, such as a
    // year on its own read as a range. Such a period isn't written as FROM when the date is rebuilt.
    private bool periodInferred;

    // True when the text as parsed names the first date's calendar after a keyword, as in BEF @#DJULIAN@ 1700, so
    // no calendar escape is written in front of it.
    private bool calendarInText;

    // True when the date names the default Gregorian calendar in front of it, as in GREGORIAN 1601 or
    // @#DGREGORIAN@ 1601, so the escape is written back. It is cleared when the calendar is changed in code.
    private bool isGregorianNamed;
    private string time;
    private string date1;
    private int partsParsed1;
    private string date2;
    private int partsParsed2;

    private DateTime? dateTime1;
    private DateTime? dateTime2;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomDate"/> class.
    /// </summary>
    public GedcomDate()
    {
        date1 = string.Empty;
        date2 = string.Empty;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomDate"/> class.
    /// </summary>
    /// <param name="database">The database to associate the date with.</param>
    public GedcomDate(GedcomDatabase database)
        : this()
    {
        this.Database = database;
    }

    /// <inheritdoc/>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Date; }
    }

    /// <inheritdoc/>
    public override string GedcomTag
    {
        get { return "DATE"; }
    }

    // The GEDCOM 5.5.1 escape naming the date's calendar, spelled as the specification spells it, such as
    // @#DJULIAN@, or empty for the default Gregorian calendar unless the date named it.
    private string CalendarEscape
    {
        get
        {
            return dateType switch
            {
                GedcomDateType.Gregorian => isGregorianNamed ? "@#DGREGORIAN@ " : string.Empty,
                GedcomDateType.French => "@#DFRENCH R@ ",
                _ => $"@#D{dateType.ToString().ToUpperInvariant()}@ ",
            };
        }
    }

    // What is written in front of the date's text: the calendar escape, unless the text as parsed names the
    // calendar of its first date itself.
    private string CalendarPrefix
    {
        get
        {
            return textAsParsed != null && calendarInText ? string.Empty : CalendarEscape;
        }
    }

    /// <summary>
    /// Gets or sets the calendar type. When the two dates of a period or range name different calendars, as in
    /// FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750, this is the calendar of the first date; each
    /// DateTime is read in its own date's calendar.
    /// </summary>
    public GedcomDateType DateType
    {
        get
        {
            return dateType;
        }

        set
        {
            if (value != dateType)
            {
                dateType = value;
                isGregorianNamed = false;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the date was read with an escape for a calendar that GEDCOM 5.5.1 doesn't have, such as
    /// <c>@#DISLAMIC@</c>, so it is kept as text.
    /// </summary>
    internal bool HasUnknownCalendar { get; private set; }

    /// <summary>
    /// Gets or sets the date period.
    /// </summary>
    public GedcomDatePeriod DatePeriod
    {
        get
        {
            return datePeriod;
        }

        set
        {
            if (value != datePeriod)
            {
                datePeriod = value;
                period = null;
                textAsParsed = null;
                periodInferred = false;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the time.
    /// </summary>
    public string Time
    {
        get
        {
            return time;
        }

        set
        {
            if (value != time)
            {
                time = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the date, or the first date in a date range.
    /// </summary>
    public string Date1
    {
        get
        {
            return date1;
        }

        set
        {
            if (value != date1)
            {
                date1 = value;
                period = null;
                textAsParsed = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the DateTime, or the first DateTime in a date range.
    /// </summary>
    public DateTime? DateTime1
    {
        get { return dateTime1; }
    }

    /// <summary>
    /// Gets or sets the second date in a date range.
    /// </summary>
    public string Date2
    {
        get
        {
            return date2;
        }

        set
        {
            if (value != date2)
            {
                date2 = value;
                period = null;
                textAsParsed = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the second DateTime in a date range.
    /// </summary>
    public DateTime? DateTime2
    {
        get { return dateTime2; }
    }

    // Util properties to get the date as a string

    /// <summary>
    /// Gets.
    /// </summary>
    /// TODO: Doc
    /// TODO: cache this value, clear cache when _DatePeriod / _Date1 / _Date2 / _Time change
    public string DateString
    {
        get
        {
            string ret;

            if (!string.IsNullOrEmpty(Time))
            {
                ret = Period + " " + Time;
            }
            else
            {
                ret = Period;
            }

            return ret;
        }
    }

    /// <summary>
    /// Gets a text representation of the date period and date.
    /// TODO: Seems wrongly named, returns original value as well as period.
    /// </summary>
    public string Period
    {
        get
        {
            if (textAsParsed != null)
            {
                return textAsParsed;
            }

            if (period == null)
            {
                switch (datePeriod)
                {
                    case GedcomDatePeriod.Exact:
                        period = date1;
                        break;
                    case GedcomDatePeriod.After:
                        period = string.Format("AFT {0}", date1);
                        break;
                    case GedcomDatePeriod.Before:
                        period = string.Format("BEF {0}", date1);
                        break;
                    case GedcomDatePeriod.Between:
                        // TODO: this is a hack as we don't parse _Date2 in
                        // properly yet and just end up with it all in _Date1
                        if (string.IsNullOrEmpty(date2))
                        {
                            period = string.Format("BET {0}", date1);
                        }
                        else
                        {
                            period = string.Format("BET {0} AND {1}", date1, date2);
                        }

                        break;
                    case GedcomDatePeriod.About:
                        period = string.Format("ABT {0}", date1);
                        break;
                    case GedcomDatePeriod.Calculated:
                        period = string.Format("CAL {0}", date1);
                        break;
                    case GedcomDatePeriod.Estimate:
                        period = string.Format("EST {0}", date1);
                        break;
                    case GedcomDatePeriod.Interpretation:
                        period = string.Format("INT {0}", date1);
                        break;
                    case GedcomDatePeriod.Range:
                        // TODO: this is a hack as we don't parse _Date2 in
                        // properly yet and just end up with it all in _Date1
                        if (periodInferred)
                        {
                            // The date didn't say FROM; the parser read a partial date as a range.
                            period = date1;
                        }
                        else if (string.IsNullOrEmpty(date2))
                        {
                            period = string.Format("FROM {0}", date1);
                        }
                        else
                        {
                            period = string.Format("FROM {0} TO {1}", date1, date2);
                        }

                        break;
                }
            }

            return period;
        }
    }

    /// <summary>
    /// Compare two dates to see if first is greater than the second.
    /// </summary>
    /// <param name="a">First date to compare.</param>
    /// <param name="b">Second date to compare.</param>
    /// <returns>bool.</returns>
    public static bool operator <(GedcomDate a, GedcomDate b)
    {
        int ret = CompareByDate(a, b);

        return ret < 0;
    }

    /// <summary>
    /// Compare two dates to see if first is less than the second.
    /// </summary>
    /// <param name="a">First date to compare.</param>
    /// <param name="b">Second date to compare.</param>
    /// <returns>bool.</returns>
    public static bool operator >(GedcomDate a, GedcomDate b)
    {
        int ret = CompareByDate(a, b);

        return ret > 0;
    }

    /// <summary>
    /// Compare two dates to see if they are not equal.
    /// </summary>
    /// <param name="a">First date to compare.</param>
    /// <param name="b">Second date to compare.</param>
    /// <returns>bool.</returns>
    public static bool operator !=(GedcomDate a, GedcomDate b)
    {
        return !(a == b);
    }

    /// <summary>
    /// Compare two dates to see if they are equal.
    /// </summary>
    /// <param name="a">First date to compare.</param>
    /// <param name="b">Second date to compare.</param>
    /// <returns>bool.</returns>
    public static bool operator ==(GedcomDate a, GedcomDate b)
    {
        bool ret = false;

        bool anull = Equals(a, null);
        bool bnull = Equals(b, null);

        if (!anull && !bnull)
        {
            ret = CompareByDate(a, b) == 0;
        }
        else if (anull && bnull)
        {
            ret = true;
        }

        return ret;
    }

    /// <summary>
    /// Compare two GEDCOM format dates.
    /// </summary>
    /// <param name="datea">First date to compare.</param>
    /// <param name="dateb">Second date to compare.</param>
    /// <returns>0 if equal, -1 if datea less than dateb, else 1.</returns>
    public static int CompareByDate(GedcomDate datea, GedcomDate dateb)
    {
        bool anull = Equals(datea, null);
        bool bnull = Equals(dateb, null);

        if (anull && bnull)
        {
            return 0;
        }
        else if (anull)
        {
            return -1;
        }
        else if (bnull)
        {
            return 1;
        }

        int ret = CompareNullableDateTime(datea.DateTime1, dateb.DateTime1);

        if (ret == 0)
        {
            ret = CompareNullableDateTime(datea.DateTime2, dateb.DateTime2);

            if (ret == 0)
            {
                ret = string.Compare(datea.Date1, dateb.Date1, true);
                if (ret == 0)
                {
                    ret = string.Compare(datea.Date2, dateb.Date2, true);
                }
            }
        }

        return ret;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The object to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public override bool IsEquivalentTo(object obj)
    {
        return CompareTo(obj as GedcomDate) == 0;
    }

    /// <summary>
    /// Determines whether the specified <see cref="object" />, is equal to this instance.
    /// </summary>
    /// <param name="obj">The <see cref="object" /> to compare with this instance.</param>
    /// <returns>
    ///   <c>true</c> if the specified <see cref="object" /> is equal to this instance; otherwise, <c>false</c>.
    /// </returns>
    public override bool Equals(object obj)
    {
        return this == (GedcomDate)obj;
    }

    /// <summary>
    /// Compares the current and passed-in object to see if they are the same.
    /// </summary>
    /// <param name="obj">The object to compare the current instance against.</param>
    /// <returns>A 32-bit signed integer that indicates whether this instance precedes, follows, or appears in the same position in the sort order as the value parameter.</returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomDate);
    }

    /// <summary>
    /// Compares the current and passed-in date to see if they are the same.
    /// </summary>
    /// <param name="otherDate">The date to compare the current instance against.</param>
    /// <returns>A 32-bit signed integer that indicates whether this instance precedes, follows, or appears in the same position in the sort order as the value parameter.</returns>
    public int CompareTo(GedcomDate otherDate)
    {
        return CompareByDate(this, otherDate);
    }

    /// <summary>
    /// Compares the current and passed-in date to see if they are the same.
    /// </summary>
    /// <param name="otherDate">The date to compare the current instance against.</param>
    /// <returns>True if they match, False otherwise.</returns>
    public bool Equals(GedcomDate otherDate)
    {
        return this == otherDate;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Overflow is fine, just wrap.
        unchecked
        {
            int hash = 17;

            hash *= 23 + DateTime1.GetHashCode();
            hash *= 23 + DateTime2.GetHashCode();
            hash *= 23 + Date1.GetHashCode();
            hash *= 23 + Date2.GetHashCode();

            return hash;
        }
    }

    /// <summary>
    /// Returns a percentage based score on how similar the passed record is to the current instance.
    /// </summary>
    /// <param name="date">The date to compare this instance against.</param>
    /// <returns>A score from 0 to 100 representing the percentage match.</returns>
    public decimal CalculateSimilarityScore(GedcomDate date)
    {
        var match = decimal.Zero;

        if (Date1 == date.Date1 && Date2 == date.Date2 && (DatePeriod == date.DatePeriod || AreBothApproximate(DatePeriod, date.DatePeriod)))
        {
            return 100m;
        }

        // compare date components in DateTime if present
        var matches = decimal.Zero;
        int parts = 0;

        DateTime? dateDate1 = date.DateTime1;
        DateTime? dateDate2 = date.DateTime2;

        // same type, nice and simple,
        // range is the same as between as far as we are concerned
        // for instance an Occupation could have been FROM a TO B
        // or BETWEEN a AND b
        // logic doesn't hold for one off events such a birth, but
        // then a Range doesn't make sense for those anyway so if
        // we have one should be safe to assume it is Between
        if (DateType == date.DateType &&
            (DatePeriod == date.DatePeriod ||
            AreBothApproximate(DatePeriod, date.DatePeriod) ||
            (DatePeriod == GedcomDatePeriod.Range && date.DatePeriod == GedcomDatePeriod.Between) ||
            (DatePeriod == GedcomDatePeriod.Between && date.DatePeriod == GedcomDatePeriod.Range)))
        {
            matches++;

            // checked 1 value
            parts++;

            parts += partsParsed1;
            var date1Match = MatchDateTimes(DateTime1, date.DateTime1);

            // correct for number of date parts parsed
            date1Match *= partsParsed1 / 3m;

            matches += date1Match;

            parts += partsParsed2;
            var date2Match = MatchDateTimes(DateTime2, date.DateTime2);

            // correct for number of date parts parsed
            date2Match *= partsParsed2 / 3m;

            matches += date2Match;

            match = (matches / parts) * 100m;
        }

        return match;
    }

    /// <summary>
    /// Extracts the date period from raw text and attempts to guess if the date period is not present.
    /// </summary>
    /// <param name="dataString">The data string.</param>
    /// <returns>A <see cref="GedcomDatePeriodParseResult"/> object with the period and the text removed from the input string.</returns>
    public GedcomDatePeriodParseResult ExtractDatePeriod(string dataString)
    {
        var result = new GedcomDatePeriodParseResult { DatePeriod = GedcomDatePeriod.Unknown };
        int start = 0, len = dataString.Length;
        var culture = CultureInfo.CurrentCulture;

        foreach (var periodMapping in StaticDateData.PeriodMappings)
        {
            if (periodMapping.TextPosition == GedcomDatePeriodPosition.Prefix)
            {
                if (dataString.StartsWith(periodMapping.Text, true, culture))
                {
                    start = periodMapping.Text.Length;
                    len = dataString.Length - start;
                    result.DatePeriod = periodMapping.MapsTo;
                    break;
                }
            }
            else if (periodMapping.TextPosition == GedcomDatePeriodPosition.Suffix)
            {
                if (dataString.TrimEnd().EndsWith(periodMapping.Text, true, culture))
                {
                    start = 0;
                    len = dataString.LastIndexOf(periodMapping.Text);
                    result.DatePeriod = periodMapping.MapsTo;
                    break;
                }
            }
        }

        result.DataAfterExtraction = dataString.Substring(start, len).TrimStart(new char[] { ' ', '\t' });

        // An interpreted date is followed by the phrase it was interpreted from, as in INT 2000 (about then).
        // The phrase stays in the date's text, but isn't part of the date to parse (issue #118).
        var phraseStart = result.DataAfterExtraction.IndexOf('(');

        if (result.DatePeriod == GedcomDatePeriod.Interpretation && phraseStart > 0)
        {
            result.DataAfterExtraction = result.DataAfterExtraction.Substring(0, phraseStart).TrimEnd();
        }

        if (result.DatePeriod == GedcomDatePeriod.Unknown || result.DatePeriod == GedcomDatePeriod.Exact)
        {
            // A lot of the time we'll get a partial date that maps to a date range, these should be treated as ranges and not exact dates.
            string[] dateSplit = SplitDateString(result.DataAfterExtraction);
            if (dateSplit.Length == 1 || dateSplit.Length == 2)
            {
                result.DatePeriod = GedcomDatePeriod.Range;
                result.PeriodInferred = true;
            }
            else
            {
                result.DatePeriod = GedcomDatePeriod.Exact;
            }
        }

        return result;
    }

    /// <summary>
    /// Adds the wording GEDCOM 7 writes in a PHRASE line under a date. GEDCOM 5.5.1 writes a phrase in
    /// brackets, after INT when there is a date too, as in INT 1 JAN 2000 (New year's day). It has no form
    /// for a phrase with a date such as BEF 1900, which is kept as it is (issue #118).
    /// </summary>
    /// <param name="phrase">The text from the PHRASE line.</param>
    /// <returns>True if the date now holds the phrase, false if it has no form for it.</returns>
    internal bool AddPhrase(string phrase)
    {
        if (string.IsNullOrWhiteSpace(phrase))
        {
            return false;
        }

        if (string.IsNullOrEmpty(Period))
        {
            // Some programs, such as MyFamilyTree, leave the date empty and put a date like AFT 2000 in the
            // phrase. Use it as the date if it is made only of GEDCOM date words and parses, as the parser
            // would also read wording such as "around 1900" as a date. It is tried on a spare date, so a
            // phrase that isn't a valid date leaves no warnings here.
            var isDate = false;

            if (phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(IsDateWord))
            {
                var attempt = new GedcomDate();
                attempt.ParseDateString(phrase);
                isDate = attempt.DateTime1 != null;
            }

            ParseDateString(isDate ? phrase : $"({phrase})");
            return true;
        }

        if (DateTime1 != null && (DatePeriod == GedcomDatePeriod.Exact || periodInferred))
        {
            ParseDateString($"{CalendarPrefix}INT {Period} ({phrase})");
            return true;
        }

        return false;
    }

    // Whether a word can be part of a GEDCOM 5.5.1 Gregorian date: a number such as 2000 or 1680/81, a month,
    // or a word such as AFT or BET.
    private static bool IsDateWord(string word)
    {
        return word.All(character => char.IsAsciiDigit(character) || character == '/')
            || GedcomDateWords.Contains(word);
    }

    /// <summary>
    /// Parse passed date into instance properties.
    /// </summary>
    /// <param name="inputDate">The date to parse as a text string.</param>
    public void ParseDateString(string inputDate)
    {
        // clear possible Period cached value;
        this.period = null;
        textAsParsed = null;

        // A calendar in front of the whole date, as the library writes it (@#DJULIAN@ BEF 1700), is the calendar of
        // each of its dates.
        var (wholeDateCalendar, dataString) = TakeCalendar(inputDate);

        // GEDCOM 7 names the calendar without the escape, as in JULIAN 1 JAN 1700 (issue #118). Where it follows a
        // keyword, as in FROM JULIAN 1 JAN 1700, it is kept in the text as the GEDCOM 5.5.1 escape.
        dataString = Gedcom7CalendarsAsEscapes(dataString);

        period = dataString;
        var textWithoutCalendar = dataString;
        var periodResult = ExtractDatePeriod(period);
        dataString = periodResult.DataAfterExtraction;
        DatePeriod = periodResult.DatePeriod;
        periodInferred = periodResult.PeriodInferred;

        // GEDCOM 5.5.1 and 7.0 give each date of a period or range its own calendar, after the keyword, as in
        // BEF @#DJULIAN@ 1700 or FROM @#DJULIAN@ 1 JAN 1700 TO @#DGREGORIAN@ 2 FEB 1750. A date that names none is
        // Gregorian. DateType reports the calendar of the first date.
        string firstCalendar;
        (firstCalendar, dataString) = TakeCalendar(dataString);
        string secondCalendar = null;

        if (DatePeriod == GedcomDatePeriod.Between || DatePeriod == GedcomDatePeriod.Range)
        {
            (secondCalendar, dataString) = TakeSecondCalendar(dataString);
        }

        calendarInText = firstCalendar != null;
        DateType = DateTypeOf(firstCalendar ?? wholeDateCalendar);

        // Set after DateType, whose setter clears it.
        isGregorianNamed = wholeDateCalendar == "DGREGORIAN";

        // An escape that names a calendar 5.5.1 doesn't have, such as @#DISLAMIC@, stays in the text, as the date means
        // nothing without it.
        HasUnknownCalendar = CalendarEscapes().Matches(SplitPhrase(inputDate).Date).Any(match => EscapeOf(match.Groups[1].Value) == null);

        if (HasUnknownCalendar)
        {
            DateType = GedcomDateType.Unknown;
            calendarInText = true;
            textWithoutCalendar = Gedcom7CalendarsAsEscapes(inputDate);
        }

        // GEDCOM 7 can name a calendar, month or epoch with an extension tag, as in _CALENDAR 8 _MONTH 190 _EPOCH.
        // The library can't convert such a date. A date that starts with one, and names no other calendar, is in an
        // extension calendar, which stays in the text.
        var hasExtensionTag = ExtensionTag().IsMatch(dataString);

        if (hasExtensionTag && firstCalendar == null && wholeDateCalendar == null && ExtensionCalendar().IsMatch(dataString))
        {
            DateType = GedcomDateType.Unknown;
            calendarInText = true;
        }

        dateTime1 = null;
        dateTime2 = null;

        partsParsed1 = 0;
        partsParsed2 = 0;

        Date1 = dataString;
        var calendar = hasExtensionTag || HasUnknownCalendar ? null : CalendarOf(DateType);
        var calendar2 = CalendarOf(DateTypeOf(secondCalendar ?? wholeDateCalendar));

        if (calendar == null)
        {
            // .NET has no French Republican calendar, GEDCOM 5.5.1 leaves the Roman and unknown
            // calendars "for future definition", and an extension calendar or month is defined
            // elsewhere, so the date is kept as text, with no DateTime to compare it by.
            textAsParsed = textWithoutCalendar;
            return;
        }

        string[] dateSplit = SplitDateString(dataString);

        if (dateSplit.Length == 1)
        {
            partsParsed1 = 1;
            partsParsed2 = 0;
            dateTime1 = GetDateInfo(dateSplit, 0, 1, calendar, inputDate);
            if (dateTime1 != null)
            {
                // We only got a year, so we need to interpret that as a range from the start to the end of the year.
                dateTime2 = LastSecond(dateTime1.Value, 12);
                partsParsed2 = 1;
                AddParserMessage(ParserMessageIds.InterpretedAsYearRange, inputDate, dateTime1, dateTime2);
            }
        }
        else if (dateSplit.Length == 2)
        {
            partsParsed1 = 2;
            partsParsed2 = 0;
            dateTime1 = GetDateInfo(dateSplit, 0, 2, calendar, inputDate);
            if (dateTime1 != null)
            {
                // We only got a month and year, so we need to interpret that as a range from the start to the end of the month.
                dateTime2 = LastSecond(dateTime1.Value, 1);
                partsParsed2 = 2;
                AddParserMessage(ParserMessageIds.InterpretedAsMonthRange, inputDate, dateTime1, dateTime2);
            }
        }
        else if (dateSplit.Length == 3)
        {
            // day month year  or year (AND/TO) year
            if (string.Compare(dateSplit[1], "AND", true) != 0 &&
                   string.Compare(dateSplit[1], "TO", true) != 0)
            {
                partsParsed1 = 1;
                partsParsed2 = 0;
                dateTime1 = GetDateInfo(dateSplit, 0, 3, calendar, inputDate);
            }
            else
            {
                partsParsed1 = 1;
                partsParsed2 = 1;
                dateTime1 = GetDateInfo(dateSplit, 0, 1, calendar, inputDate);

                dateTime2 = GetDateInfo(dateSplit, 2, 1, calendar2, inputDate);
            }
        }
        else if (dateSplit.Length > 4)
        {
            // AND ?  TO ?
            if (DatePeriod == GedcomDatePeriod.Between ||
                   DatePeriod == GedcomDatePeriod.Range)
            {
                // where is the AND / TO ?
                if (string.Compare(dateSplit[1], "AND", true) == 0 ||
                       string.Compare(dateSplit[1], "TO", true) == 0)
                {
                    partsParsed1 = 1;
                    partsParsed2 = 3;
                    dateTime1 = GetDateInfo(dateSplit, 0, 1, calendar, inputDate);
                    dateTime2 = GetDateInfo(dateSplit, 2, 3, calendar2, inputDate);
                }
                else if (string.Compare(dateSplit[2], "AND", true) == 0 ||
                         string.Compare(dateSplit[2], "TO", true) == 0)
                {
                    partsParsed1 = 2;
                    partsParsed2 = 3;
                    dateTime1 = GetDateInfo(dateSplit, 0, 2, calendar, inputDate);
                    dateTime2 = GetDateInfo(dateSplit, 3, 3, calendar2, inputDate);
                }
                else
                {
                    // lets assume dateSplit[3] is AND / TO
                    partsParsed1 = 3;
                    partsParsed2 = 3;
                    dateTime1 = GetDateInfo(dateSplit, 0, 3, calendar, inputDate);
                    dateTime2 = GetDateInfo(dateSplit, 4, 3, calendar2, inputDate);
                }
            }
            else
            {
                // assume date is generic text, can't do much with it
                // TODO: We should feed back to the user here.
            }
        }

        if ((DatePeriod == GedcomDatePeriod.Exact &&
            dateTime1 == null) || !dateTime1.HasValue)
        {
            // unable to parse, let's try some more methods
            // as these dates are used for analysis it doesn't matter
            // too much if the format is wrong, e.g. we read 12-11-1994
            // as 12 NOV 1994 when it is meant as 11 DEC 1994, we don't
            // throw away the original data at all or use these dates
            // when writing the data back out
            // TODO: format provider instead of null?
            DateTime date;
            if (DateTime.TryParseExact(dataString, new string[] { "d-M-yyyy", "M-d-yyyy", "yyyy-M-d", "d.M.yyyy", "M.d.yyyy", "yyyy.M.d" }, null, DateTimeStyles.None, out date))
            {
                dateTime1 = date;
                partsParsed1 = 3;
                partsParsed2 = 0;
            }

            // other values seen,  UNKNOWN, PRIVATE, DECEASED, DEAD
            // These have probably been entered so the system
            // it was entered on doesn't remove the event due
            // to lack of any date entered.
            // accept as unparsable
        }

        // Set last, because the property setters above clear it.
        textAsParsed = textWithoutCalendar;
    }

    /// <summary>
    /// Output GEDCOM format for this instance.
    /// </summary>
    /// <param name="tw">Where to output the data to.</param>
    public override void Output(TextWriter tw)
    {
        Output(tw, isTimeWritten: true);
    }

    /// <summary>
    /// Writes the date as <see cref="Output(TextWriter)"/> does, but without its TIME when a GEDCOM 7.0 file's data
    /// is written as GEDCOM 5.5.1, for a DATE that has no TIME in 5.5.1, such as the one under an LDS spouse
    /// sealing's STAT. 7.0 allows a TIME under any exact date.
    /// </summary>
    /// <param name="tw">Where to output the data to.</param>
    internal void OutputWithoutGedcom7Time(TextWriter tw)
    {
        Output(tw, isTimeWritten: !IsGedcom7DataForGedcom551(tw));
    }

    // Writes the DATE line, and its TIME line if the date has a time and the caller has it written.
    private void Output(TextWriter tw, bool isTimeWritten)
    {
        tw.Write(Environment.NewLine);
        tw.Write(Level.ToString());
        tw.Write(" DATE ");

        // only output type if it isn't the default (Gregorian), and the text doesn't name it after a keyword
        tw.Write(CalendarPrefix);

        if (!string.IsNullOrWhiteSpace(Period))
        {
            var period = EscapeAtSigns(Period);

            if (IsGedcom7DataForGedcom551(tw))
            {
                period = Gedcom7Epoch().Replace(period, Gedcom551Epoch);
            }

            tw.Write(period);
        }

        if (!string.IsNullOrEmpty(Time) && isTimeWritten)
        {
            var line = Time.Replace("@", "@@");

            tw.Write(Environment.NewLine);
            tw.Write("{0} TIME {1}", (Level + 1).ToString(), line);
        }

        // GEDCOM 7.0 lines kept from under the DATE line, such as a PHRASE the date can't hold, while the date is
        // the one they were read under.
        OutputGedcom7LinesUnder(tw, "DATE", Period, Level + 1);

        OutputStandard(tw);
    }

    // Whether both periods say only that a date isn't exact. ABT was read as an estimate until it was read as
    // about, as GEDCOM 5.5.1 and 7.0 define it, so for matching an about date is still the same as an estimate.
    private static bool AreBothApproximate(GedcomDatePeriod a, GedcomDatePeriod b)
    {
        return (a is GedcomDatePeriod.About or GedcomDatePeriod.Estimate) && (b is GedcomDatePeriod.About or GedcomDatePeriod.Estimate);
    }

    // Takes the calendar named at the start of a date off the text: a GEDCOM 5.5.1 escape such as @#DJULIAN@, or a
    // GEDCOM 7 name such as JULIAN. Returns the escape's name, such as DJULIAN, or null if the date names none.
    private static (string Calendar, string Text) TakeCalendar(string text)
    {
        if (text.StartsWith("@#", StringComparison.Ordinal))
        {
            var end = text.IndexOf('@', 2);

            if (end != -1 && EscapeOf(text[2..end]) is string escapeName)
            {
                return (escapeName, text[(end + 1)..].TrimStart());
            }
        }

        foreach (var (name, escape) in Gedcom7Calendars)
        {
            if (text.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase))
            {
                return (escape, text[(name.Length + 1)..].TrimStart());
            }
        }

        return (null, text);
    }

    // Takes the calendar escape of the second date of a period or range off the text, as the @#DGREGORIAN@ of
    // 1700 TO @#DGREGORIAN@ 1750. Returns the escape's name, such as DGREGORIAN, or null if the date names none.
    private static (string Calendar, string Text) TakeSecondCalendar(string text)
    {
        var match = SecondDateCalendar().Match(text);

        if (!match.Success || EscapeOf(match.Groups[2].Value) is not string escapeName)
        {
            return (null, text);
        }

        var rest = text[..match.Index] + match.Groups[1].Value + " " + text[(match.Index + match.Length)..];
        return (escapeName, rest);
    }

    // Writes each GEDCOM 7 calendar name that follows a date keyword as the GEDCOM 5.5.1 escape, as
    // FROM JULIAN 1700 becomes FROM @#DJULIAN@ 1700. The phrase of an interpreted date is left as it is.
    private static string Gedcom7CalendarsAsEscapes(string text)
    {
        var (date, phrase) = SplitPhrase(text);

        date = Gedcom7CalendarAfterKeyword.Replace(date, match =>
        {
            var name = match.Groups[3].Value;
            var escape = Gedcom7Calendars.First(calendar => calendar.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Escape;
            return $"{match.Groups[1].Value}{match.Groups[2].Value}@#{escape}@ ";
        });

        return date + phrase;
    }

    // Splits a date from the bracketed phrase after it, as in INT 1 JAN 1900 (New year's day). What is in the phrase is text.
    private static (string Date, string Phrase) SplitPhrase(string text)
    {
        var phraseStart = text.IndexOf('(');
        return phraseStart < 0 ? (text, string.Empty) : (text[..phraseStart], text[phraseStart..]);
    }

    // The 5.5.1 name of the calendar in an escape, or null if 5.5.1 has none by that name. Some programs leave out the D that
    // starts each name, or the R of the French one.
    private static string EscapeOf(string name)
    {
        var word = name.Trim().ToUpperInvariant();
        word = word.StartsWith('D') ? word[1..].TrimStart() : word;

        return word switch
        {
            "FRENCH" or "FRENCH R" => "DFRENCH R",
            "GREGORIAN" or "HEBREW" or "JULIAN" or "ROMAN" or "UNKNOWN" => $"D{word}",
            _ => null,
        };
    }

    // The calendar a GEDCOM 5.5.1 escape name, such as DJULIAN, names. A date that names none is Gregorian.
    private static GedcomDateType DateTypeOf(string calendar)
    {
        return calendar switch
        {
            "DJULIAN" => GedcomDateType.Julian,
            "DHEBREW" => GedcomDateType.Hebrew,
            "DFRENCH R" => GedcomDateType.French,
            "DROMAN" => GedcomDateType.Roman,
            "DUNKNOWN" => GedcomDateType.Unknown,
            _ => GedcomDateType.Gregorian,
        };
    }

    // The .NET calendar a date is read with, or null for a calendar .NET doesn't have.
    private static Calendar CalendarOf(GedcomDateType dateType)
    {
        return dateType switch
        {
            GedcomDateType.Gregorian => new GregorianCalendar(),
            GedcomDateType.Hebrew => new HebrewCalendar(),
            GedcomDateType.Julian => new JulianCalendar(),
            _ => null,
        };
    }

    // The .NET HebrewCalendar month of a GEDCOM Hebrew month. GEDCOM numbers TSH to ELL 1 to 13 in every year
    // (https://gedcom.io/terms/v7/cal-HEBREW), as .NET does in a leap year. A common year has no Adar I, so .NET numbers
    // its months from Adar on one lower, and an ADR there is read as Adar, as cal-HEBREW recommends.
    private static int HebrewCalendarMonth(Calendar calendar, int year, int gedcomMonth)
    {
        const int adarRishon = 6;

        if (calendar.IsLeapYear(year) || gedcomMonth <= adarRishon)
        {
            return gedcomMonth;
        }

        return gedcomMonth - 1;
    }

    // The last second of the months that start with a date, or the last a DateTime has, as in December 9999.
    private static DateTime LastSecond(DateTime start, int months)
    {
        return start > DateTime.MaxValue.AddMonths(-months) ? DateTime.MaxValue.Date.Add(new TimeSpan(23, 59, 59)) : start.AddMonths(months).AddSeconds(-1);
    }

    // The calendar escape after AND or TO that starts the second date of a period or range.
    [GeneratedRegex(@"\b(AND|TO) +@#([^@]*)@ *", RegexOptions.IgnoreCase)]
    private static partial Regex SecondDateCalendar();

    // A GEDCOM 7 extension tag, such as _MONTH, as a word of a date.
    [GeneratedRegex(@"(?:^|\s)_[A-Za-z0-9_]+(?=\s|$)")]
    private static partial Regex ExtensionTag();

    // A date that starts with a GEDCOM 7 extension tag followed by more of the date: its calendar, as in _CAL2 23 _MON2 88.
    [GeneratedRegex(@"^_[A-Za-z0-9_]+\s+\S")]
    private static partial Regex ExtensionCalendar();

    /// <summary>
    /// Doubles each at sign in a date's text for a 5.5.1 line, except in a calendar escape such as the @#DJULIAN@ of
    /// BEF @#DJULIAN@ 1700, which isn't text.
    /// </summary>
    /// <param name="dateText">The date as it is written after DATE.</param>
    /// <returns>The date with its other at signs doubled.</returns>
    internal static string EscapeAtSigns(string dateText)
    {
        var (date, phrase) = SplitPhrase(dateText);
        return CalendarEscapeOrAtSign().Replace(date, match => match.Length > 1 ? match.Value : "@@") + phrase.Replace("@", "@@");
    }

    // A calendar escape, with the name in it.
    [GeneratedRegex("@#([^@]*)@")]
    private static partial Regex CalendarEscapes();

    // A calendar escape such as @#DJULIAN@, or an at sign on its own.
    [GeneratedRegex("@#[A-Za-z][^@]*@|@")]
    private static partial Regex CalendarEscapeOrAtSign();

    // GEDCOM 7.0's epoch after a year, as in 1042 BCE, outside the bracketed phrase of a date such as INT 1042 BCE
    // (phrase).
    [GeneratedRegex(@"(?<=\d) +BCE(?=\s|$)(?![^(]*\))")]
    private static partial Regex Gedcom7Epoch();

    /// <summary>
    /// Compare two possibly null dates.
    /// </summary>
    /// <param name="dateaDate">First date to compare.</param>
    /// <param name="datebDate">Second date to compare.</param>
    /// <returns>0 if dates match, -1 if dateaDate is less than datebDate, otherwise 1.</returns>
    private static int CompareNullableDateTime(DateTime? dateaDate, DateTime? datebDate)
    {
        if (dateaDate == null && datebDate == null)
        {
            return 0;
        }

        if (dateaDate.HasValue && datebDate.HasValue)
        {
            return DateTime.Compare(dateaDate.Value, datebDate.Value);
        }

        if (!dateaDate.HasValue)
        {
            return -1;
        }

        return 1;
    }

    /// <summary>
    /// Fuzzy matching of dates. TODO: Unit test coverage, no idea how well this works.
    /// </summary>
    /// <param name="dateTimeA">First date to compare.</param>
    /// <param name="dateTimeB">Second date to compare.</param>
    /// <returns>Returns a float rather than an int to allow for some fuzziness
    /// e.g.  10-11-2000 is 10 NOV 2000 or 11 OCT 2000.
    /// </returns>
    private decimal MatchDateTimes(DateTime? dateTimeA, DateTime? dateTimeB)
    {
        var matches = decimal.Zero;

        if ((dateTimeA == null && dateTimeB == null) ||
            ((!dateTimeA.HasValue) && (!dateTimeB.HasValue)))
        {
            matches += 3;
        }
        else if (dateTimeA != null && dateTimeA.HasValue && dateTimeB != null && dateTimeB.HasValue)
        {
            DateTime a = dateTimeA.Value;
            DateTime b = dateTimeB.Value;

            if (a.Year == b.Year)
            {
                matches++;
            }
            else
            {
                // TODO: arbitrary delta
                const int delta = 5;

                if (a.Year >= b.Year - delta && a.Year <= b.Year + delta)
                {
                    matches += 0.25m;
                }
                else if (b.Year >= a.Year - delta && b.Year <= a.Year + delta)
                {
                    matches += 0.25m;
                }
            }

            if (a.Month == b.Month)
            {
                matches++;
            }
            else
            {
                // TODO: what delta should we check for?
            }

            if (a.Day == b.Day)
            {
                matches++;
            }
            else
            {
                // TODO: what delta should we check for?
            }

            // date formats may differ
            if (a.Day == b.Month && a.Month == b.Day && a.Month != b.Month && a.Day != b.Day)
            {
                // day + month should be +2, however
                // as this is a fudge to handle diff formats don't
                // give full weighting
                matches += 0.75m;
            }
        }

        return matches;
    }

    /// <summary>
    /// Split a date string into parts.
    /// </summary>
    /// <param name="dataString">The date to split.</param>
    /// <returns>Array of strings representing parts of a date.</returns>
    private string[] SplitDateString(string dataString)
    {
        // TODO: the split here accounts for large(ish) amounts of memory allocation
        // Need to do this better, ideally without any splitting.
        return dataString.Split(StaticDateData.GedcomDateParseDelimiters, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>
    /// Get DateTime information from an array representing parts of a date.
    /// </summary>
    /// <param name="dateSplit">The parts of a valid date.</param>
    /// <param name="start">The first element in the array that contains a valid date part.</param>
    /// <param name="num">The number of elements in the array that contain valid date parts.</param>
    /// <param name="calendar">The calendar for the given date, or null for a calendar .NET doesn't have.</param>
    /// <param name="inputDate">The original date string, used for feedback to the user if the date cannot be parsed.</param>
    /// <returns>Return a DateTime if the passed-in values could be parsed into a valid DateTime; otherwise null.</returns>
    private DateTime? GetDateInfo(string[] dateSplit, int start, int num, Calendar calendar, string inputDate)
    {
        if (calendar == null)
        {
            // The second date of a period is in a calendar .NET doesn't have, such as the French Republican.
            return null;
        }

        string year = string.Empty;
        string month = string.Empty;
        string day = string.Empty;
        //// bool bc = false;

        DateTime? ret = null;

        CultureInfo culture = System.Globalization.CultureInfo.CurrentCulture;

        // only parse if we have the expected number of date parts
        if (!(start != 0 && num == 3 && (dateSplit.Length < start + num)))
        {
            if (num == 1)
            {
                // year only
                year = dateSplit[start];
                //// bc = false;
                if (year.EndsWith("B.C.", true, culture))
                {
                    //// bc = true;
                    year = year.Substring(0, year.Length - "B.C.".Length);
                }
            }
            else if (num == 2)
            {
                // month
                month = dateSplit[start];

                // year
                year = dateSplit[start + 1];
                //// bc = false;
                if (year.EndsWith("B.C.", true, culture))
                {
                    //// bc = true;
                    year = year.Substring(0, year.Length - "B.C.".Length);
                }
            }
            else if (num == 3)
            {
                // day
                day = dateSplit[start];

                // month
                month = dateSplit[start + 1];

                // year
                year = dateSplit[start + 2];
                //// bc = false;
                if (year.EndsWith("B.C.", true, culture))
                {
                    // bc = true;
                    year = year.Substring(0, year.Length - "B.C.".Length);
                }
            }

            int y = 1;
            int m = 1;
            int d = 1;
            var isMonthName = false;

            if ((!int.TryParse(month, out m)) && month != string.Empty)
            {
                isMonthName = true;

                // month name, find month number
                foreach (string[] names in StaticDateData.MonthNames)
                {
                    int i = 1;
                    bool match = false;
                    foreach (string monthName in names)
                    {
                        if (string.Compare(monthName, month, true) == 0)
                        {
                            match = true;
                            break;
                        }

                        i++;
                    }

                    if (match)
                    {
                        m = i;
                        break;
                    }
                }
            }

            int.TryParse(day, out d);

            // year could be of the form 1980/81
            // have 2 datetimes for each date ?
            // only having 1 won't lose the data, could prevent proper merge
            // though as the DateTime will be used for comparison
            if (year.IndexOf('/') != -1)
            {
                year = year.Substring(0, year.IndexOf('/'));
            }

            // GEDCOM names the Hebrew months in a 13-month year, so ELL is month 13, not a sign of mm dd yyyy.
            var isHebrewMonthName = isMonthName && calendar is HebrewCalendar;

            // if we have the month as > 12 then must be mm dd yyyy
            // and not dd mm yyyy
            if (m > 12 && !isHebrewMonthName)
            {
                int tmp = d;
                d = m;
                m = tmp;
            }

            if (int.TryParse(year, out y))
            {
                if (m == 0)
                {
                    m = 1;
                }

                if (d == 0)
                {
                    d = 1;
                }

                if (y == 0)
                {
                    y = 1;
                }

                // ignore era, dates won't be bc, no way to get info back
                // that far reliably so shouldn't be an issue

                // try and correct for invalid dates, such as
                // in presidents.ged with 29 FEB 1634/35
                int daysInMonth = 0;

                // A calendar converts only some years, such as 5343 to 5999 for .NET's Hebrew calendar. A year outside
                // them is left to the DateTime below, which reports the date as not valid.
                var isSupportedYear = y >= calendar.GetYear(calendar.MinSupportedDateTime) && y <= calendar.GetYear(calendar.MaxSupportedDateTime);

                if (isHebrewMonthName && isSupportedYear)
                {
                    m = HebrewCalendarMonth(calendar, y, m);
                }

                if (isSupportedYear && m > 0 && m <= calendar.GetMonthsInYear(y))
                {
                    daysInMonth = calendar.GetDaysInMonth(y, m);
                    if (d > daysInMonth)
                    {
                        AddParserMessage(ParserMessageIds.DayOfDateAdjusted, inputDate, d, daysInMonth);
                        d = daysInMonth;
                    }
                }

                try
                {
                    ret = new DateTime(y, m, d, calendar);
                }
                catch
                {
                    AddParserMessage(ParserMessageIds.DateIsNotValid, inputDate, y, m, d, calendar);
                }
            }
        }

        return ret;
    }
}
