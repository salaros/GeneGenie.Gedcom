// <copyright file="GedcomPlace.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// Represents a place or location.
/// </summary>
/// <seealso cref="GedcomRecord" />

public class GedcomPlace : GedcomRecord, IEquatable<GedcomPlace>, IComparable<GedcomPlace>, IComparable
{
    private string name;
    private string form;

    private GedcomRecordList<GedcomVariation> phoneticVariations;
    private GedcomRecordList<GedcomVariation> romanizedVariations;

    private string latitude;
    private string longitude;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomPlace"/> class.
    /// </summary>
    public GedcomPlace()
    {
    }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Place; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a place.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "PLAC"; }
    }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    /// <value>
    /// The name.
    /// </value>
    public string Name
    {
        get
        {
            return name;
        }

        set
        {
            if (value != name)
            {
                name = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the form.
    /// </summary>
    /// <value>
    /// The form.
    /// </value>
    public string Form
    {
        get
        {
            return form;
        }

        set
        {
            if (value != form)
            {
                form = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the phonetic variations.
    /// </summary>
    /// <value>
    /// The phonetic variations.
    /// </value>
    public GedcomRecordList<GedcomVariation> PhoneticVariations
    {
        get
        {
            if (phoneticVariations == null)
            {
                phoneticVariations = new GedcomRecordList<GedcomVariation>();
                phoneticVariations.CollectionChanged += ListChanged;
            }

            return phoneticVariations;
        }
    }

    /// <summary>
    /// Gets the romanized variations.
    /// </summary>
    /// <value>
    /// The romanized variations.
    /// </value>
    public GedcomRecordList<GedcomVariation> RomanizedVariations
    {
        get
        {
            if (romanizedVariations == null)
            {
                romanizedVariations = new GedcomRecordList<GedcomVariation>();
                romanizedVariations.CollectionChanged += ListChanged;
            }

            return romanizedVariations;
        }
    }

    /// <summary>
    /// Gets or sets the latitude.
    /// </summary>
    /// <value>
    /// The latitude.
    /// </value>
    public string Latitude
    {
        get
        {
            return latitude;
        }

        set
        {
            if (value != latitude)
            {
                latitude = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the XRefID of the stand-alone place (_LOC record) this place points to, from a _LOC
    /// line under PLAC, or null if it has none. Some programs keep the coordinates there rather than on the
    /// event (issue #168).
    /// </summary>
    public string LocationId { get; set; }

    /// <summary>
    /// Gets the stand-alone place (_LOC record) this place points to, or null if it has none or the record
    /// isn't in the database. Use it to find coordinates that aren't on the event itself.
    /// </summary>
    public GedcomLocationRecord Location
    {
        get
        {
            if (string.IsNullOrEmpty(LocationId) || Database == null)
            {
                return null;
            }

            return Database[LocationId] as GedcomLocationRecord;
        }
    }

    /// <summary>
    /// Gets or sets the longitude.
    /// </summary>
    /// <value>
    /// The longitude.
    /// </value>
    public string Longitude
    {
        get
        {
            return longitude;
        }

        set
        {
            if (value != longitude)
            {
                longitude = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the change date.
    /// </summary>
    /// <value>
    /// The change date.
    /// </value>
    public override GedcomChangeDate ChangeDate
    {
        get
        {
            GedcomChangeDate realChangeDate = base.ChangeDate;
            GedcomChangeDate childChangeDate;
            if (phoneticVariations != null)
            {
                foreach (GedcomVariation variation in phoneticVariations)
                {
                    childChangeDate = variation.ChangeDate;
                    if (childChangeDate != null && realChangeDate != null && childChangeDate > realChangeDate)
                    {
                        realChangeDate = childChangeDate;
                    }
                }
            }

            if (romanizedVariations != null)
            {
                foreach (GedcomVariation variation in romanizedVariations)
                {
                    childChangeDate = variation.ChangeDate;
                    if (childChangeDate != null && realChangeDate != null && childChangeDate > realChangeDate)
                    {
                        realChangeDate = childChangeDate;
                    }
                }
            }

            if (realChangeDate != null)
            {
                realChangeDate.Level = Level + 2;
            }

            return realChangeDate;
        }

        set
        {
            base.ChangeDate = value;
        }
    }

    /// <summary>
    /// Writes only the PLAC line with the place's name, for GEDCOM 5.5.1's place of a source's recorded events
    /// (SOURCE_RECORD: <c>+3 PLAC &lt;SOURCE_JURISDICTION_PLACE&gt;</c>), which has nothing under it. GEDCOM 7.0 made it
    /// a full place structure.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    internal void OutputName(TextWriter sw)
    {
        sw.Write(Environment.NewLine);
        sw.Write(Level.ToString());
        sw.Write(" PLAC ");

        if (!string.IsNullOrEmpty(Name))
        {
            // Every at sign doubled, and a line break set in code written as a CONT line.
            Util.SplitLineText(sw, Name, Level, int.MaxValue);
        }
    }

    /// <summary>
    /// Outputs this instance as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        OutputName(sw);

        OutputStandard(sw);

        // A 7.0 LANG and TRAN are of the place name as read, so they are written only while that is unchanged.
        OutputGedcom7LinesUnder(sw, "PLAC", Name, Level + 1);

        string levelPlusOne = null;
        string levelPlusTwo = null;

        if (!string.IsNullOrEmpty(Form))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            string line = Util.LineText(Form, Level + 1);
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" FORM ");
            sw.Write(line);
        }

        if (phoneticVariations != null)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            if (levelPlusTwo == null)
            {
                levelPlusTwo = (Level + 2).ToString();
            }

            foreach (GedcomVariation variation in PhoneticVariations)
            {
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusOne);
                sw.Write(" FONE ");
                string line = Util.LineText(variation.Value, Level + 1);
                sw.Write(line);
                if (!string.IsNullOrEmpty(variation.VariationType))
                {
                    sw.Write(Environment.NewLine);
                    sw.Write(levelPlusTwo);
                    sw.Write(" TYPE ");
                    line = Util.LineText(variation.VariationType, Level + 2);
                    sw.Write(line);
                }
            }
        }

        if (romanizedVariations != null)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            if (levelPlusTwo == null)
            {
                levelPlusTwo = (Level + 2).ToString();
            }

            foreach (GedcomVariation variation in RomanizedVariations)
            {
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusOne);
                sw.Write(" ROMN ");
                string line = Util.LineText(variation.Value, Level + 1);
                sw.Write(line);
                if (!string.IsNullOrEmpty(variation.VariationType))
                {
                    sw.Write(Environment.NewLine);
                    sw.Write(levelPlusTwo);
                    sw.Write(" TYPE ");
                    line = Util.LineText(variation.VariationType, Level + 2);
                    sw.Write(line);
                }
            }
        }

        if (!string.IsNullOrEmpty(Latitude) || !string.IsNullOrEmpty(Longitude) || KeptLinesUnder("MAP", null)?.Count > 0)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" MAP");
            if (!string.IsNullOrEmpty(Latitude))
            {
                if (levelPlusTwo == null)
                {
                    levelPlusTwo = (Level + 2).ToString();
                }

                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" LATI ");
                string line = Latitude.Replace("@", "@@");
                sw.Write(line);
            }

            if (!string.IsNullOrEmpty(Longitude))
            {
                if (levelPlusTwo == null)
                {
                    levelPlusTwo = (Level + 2).ToString();
                }

                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" LONG ");
                string line = Longitude.Replace("@", "@@");
                sw.Write(line);
            }

            OutputGedcom7LinesUnder(sw, "MAP", null, Level + 2);
        }

        if (!string.IsNullOrEmpty(LocationId))
        {
            sw.Write(Environment.NewLine);
            sw.Write((Level + 1).ToString());
            sw.Write(" _LOC @");
            sw.Write(LocationId);
            sw.Write("@");
        }

        OutputLinesWrittenLast(sw, Level + 1);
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
        return CompareTo(obj as GedcomPlace) == 0;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomPlace to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomPlace other)
    {
        return CompareTo(other) == 0;
    }

    /// <summary>
    /// Compares this place record to another record.
    /// </summary>
    /// <param name="place">A place record.</param>
    /// <returns>
    /// &lt;0 if the this record precedes the other in the sort order;
    /// &gt;0 if the other record precedes this one;
    /// 0 if the records are equal.
    /// </returns>
    public int CompareTo(GedcomPlace place)
    {
        if (place == null)
        {
            return 1;
        }

        var compare = string.Compare(Form, place.Form);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Latitude, place.Latitude);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Longitude, place.Longitude);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Name, place.Name);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericListComparer.CompareListOrder(PhoneticVariations, place.PhoneticVariations);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericListComparer.CompareListOrder(RomanizedVariations, place.RomanizedVariations);
        if (compare != 0)
        {
            return compare;
        }

        return compare;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The GedcomRepositoryRecord to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise False.
    /// </returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomPlace);
    }
}
