// <copyright file="GedcomRecordedEvent.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// TODO: Doc.
/// </summary>

public class GedcomRecordedEvent : IComparable<GedcomRecordedEvent>, IComparable, IEquatable<GedcomRecordedEvent>
{
    private GedcomDatabase database;

    private GedcomRecordList<GedcomEventType> types;
    private GedcomDate date;
    private GedcomPlace place;

    private GedcomChangeDate changeDate;

    // The list as read, such as "DEAT, _CHILD", and the types read from it. The list is written as read while the
    // types are unchanged, so a value with no event type, such as an extension tag, isn't lost.
    private string typesAsRead;
    private List<GedcomEventType> typesWhenRead;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomRecordedEvent"/> class.
    /// </summary>
    public GedcomRecordedEvent()
    {
    }

    /// <summary>
    /// Gets or sets the date that this record was changed.
    /// </summary>
    /// <value>
    /// The date of the change.
    /// </value>
    public GedcomChangeDate ChangeDate { get; set; }

    /// <summary>
    /// Gets or sets the database.
    /// </summary>
    /// <value>
    /// The database.
    /// </value>
    public GedcomDatabase Database
    {
        get { return database; }
        set { database = value; }
    }

    /// <summary>
    /// Gets or sets the types.
    /// </summary>
    /// <value>
    /// The types.
    /// </value>
    public GedcomRecordList<GedcomEventType> Types
    {
        get
        {
            if (types == null)
            {
                types = new GedcomRecordList<GedcomEventType>();
            }

            return types;
        }

        set
        {
            if (types != value)
            {
                types = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the date.
    /// </summary>
    /// <value>
    /// The date.
    /// </value>
    public GedcomDate Date
    {
        get
        {
            return date;
        }

        set
        {
            // By reference, as a date just made has no content yet and equals any other without one.
            if (!ReferenceEquals(value, date))
            {
                date = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the place.
    /// </summary>
    /// <value>
    /// The place.
    /// </value>
    public GedcomPlace Place
    {
        get
        {
            return place;
        }

        set
        {
            if (value != place)
            {
                place = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the lines under the recorded events that the library has no property for, such as a program's own
    /// <c>_CREATOR</c>, with the lines under them, so they are written back.
    /// </summary>
    internal List<GedcomCustomTag> CustomTags { get; } = [];

    /// <summary>
    /// Keeps the list of event types as read, to be written while <see cref="Types"/> holds the types read from it.
    /// </summary>
    /// <param name="text">The list, such as <c>DEAT, _CHILD</c>.</param>
    internal void KeepTypesAsRead(string text)
    {
        typesAsRead = text;
        typesWhenRead = Types.ToList();
    }

    /// <summary>
    /// Gets the list of event types to write: as read while the types are unchanged, otherwise the tag of each type with
    /// a comma between them.
    /// </summary>
    /// <returns>The list, such as <c>BIRT,CHR</c>.</returns>
    internal string TypesText()
    {
        if (typesAsRead != null && Types.SequenceEqual(typesWhenRead))
        {
            return typesAsRead;
        }

        return string.Join(",", Types.Select(GedcomEvent.TypeToTag));
    }

    /// <summary>
    /// Compares this event to another record.
    /// </summary>
    /// <param name="other">A recorded event.</param>
    /// <returns>
    /// &lt;0 if the first event precedes the second in the sort order;
    /// &gt;0 if the second event precedes the first;
    /// 0 if the events are equal.
    /// </returns>
    public int CompareTo(GedcomRecordedEvent other)
    {
        if (other == null)
        {
            return 1;
        }

        var compare = CompareEvents(Types, other.Types);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Date, other.Date);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Place, other.Place);
        if (compare != 0)
        {
            return compare;
        }

        return compare;
    }

    /// <summary>
    /// Compares this event to another record.
    /// </summary>
    /// <param name="obj">A recorded event.</param>
    /// <returns>
    /// &lt;0 if the first event precedes the second in the sort order;
    /// &gt;0 if the second event precedes the first;
    /// 0 if the events are equal.
    /// </returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomRecordedEvent);
    }

    /// <summary>
    /// Compare the GedcomRecordedEvent against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The other instance to compare this instance against.</param>
    /// <returns>
    /// True if other instance matches this instance, otherwise False.
    /// </returns>
    public bool Equals(GedcomRecordedEvent other)
    {
        return CompareTo(other) == 0;
    }

    /// <summary>
    /// Compare the GedcomRecordedEvent against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The other instance to compare this instance against.</param>
    /// <returns>
    /// True if other instance matches this instance, otherwise False.
    /// </returns>
    public override bool Equals(object obj)
    {
        return CompareTo(obj as GedcomRecordedEvent) == 0;
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            Types,
            Date,
            Place,
        }.GetHashCode();
    }

    /// <summary>
    /// Updates the changed date and time.
    /// </summary>
    protected virtual void Changed()
    {
        if (database == null)
        {
            // System.Console.WriteLine("Changed() called on record with no database set");
            //
            //              System.Diagnostics.StackTrace trace = new System.Diagnostics.StackTrace();
            //              foreach (System.Diagnostics.StackFrame f in trace.GetFrames())
            //              {
            //                  System.Console.WriteLine(f);
            //              }
        }
        else if (!database.Loading && database.UpdateChangeDates)
        {
            if (changeDate == null)
            {
                changeDate = new GedcomChangeDate(database); // TODO: what level?
            }

            DateTime now = DateTime.Now;

            changeDate.Date1 = now.ToString("dd MMM yyyy");
            changeDate.Time = now.ToString("hh:mm:ss");
        }
    }

    private static int CompareEvents(GedcomRecordList<GedcomEventType> list1, GedcomRecordList<GedcomEventType> list2)
    {
        if (list1.Count > list2.Count)
        {
            return 1;
        }

        if (list1.Count < list2.Count)
        {
            return -1;
        }

        var sortedList1 = list1.OrderBy(n => n.GetHashCode()).ToList();
        var sortedList2 = list2.OrderBy(n => n.GetHashCode()).ToList();
        for (var i = 0; i < sortedList1.Count; i++)
        {
            var compare = sortedList1.ElementAt(i).CompareTo(sortedList2.ElementAt(i));
            if (compare != 0)
            {
                return compare;
            }
        }

        return 0;
    }
}
