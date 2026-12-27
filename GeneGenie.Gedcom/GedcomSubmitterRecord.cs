// <copyright file="GedcomSubmitterRecord.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// An individual or organization who contributes genealogical data to a file or transfers it to someone else.
/// </summary>
/// <seealso cref="GedcomRecord" />

public class GedcomSubmitterRecord : GedcomRecord, IEquatable<GedcomSubmitterRecord>
{
    // The most languages 5.5.1 gives a submitter (LANGUAGE_PREFERENCE {0:3}); 7.0 gives any number.
    private const int MaxGedcom551Languages = 3;

    private string name;
    private GedcomAddress address;
    private List<string> languagePreferences;
    private string registeredRFN;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomSubmitterRecord"/> class.
    /// </summary>
    public GedcomSubmitterRecord()
    {
        LanguagePreferences = new List<string>(3);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomSubmitterRecord"/> class.
    /// </summary>
    /// <param name="database">The database to associate with this record.</param>
    public GedcomSubmitterRecord(GedcomDatabase database)
        : this()
    {
        Database = database;

        Level = 0;
        XRefID = database.GenerateXref("S");

        database.Add(XRefID, this);
    }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Submitter; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a submitter record.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "SUBM"; }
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
    /// Gets or sets the address.
    /// </summary>
    /// <value>
    /// The address.
    /// </value>
    public GedcomAddress Address
    {
        get
        {
            return address;
        }

        set
        {
            if (value != address)
            {
                address = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the languages the submitter prefers to receive data in, most preferred first. A GEDCOM 5.5.1 file
    /// names up to 3 languages in English, and a 7.0 file gives any number as language tags, such as en or ja. Every
    /// language read is kept; the GEDCOM 5.5.1 writer writes the first 3, and the 7.0 writer writes them all.
    /// </summary>
    /// <value>
    /// The language preferences.
    /// </value>
    public List<string> LanguagePreferences
    {
        get
        {
            return languagePreferences;
        }

        set
        {
            if (value != languagePreferences)
            {
                languagePreferences = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the registered RFN.
    /// </summary>
    /// <value>
    /// The registered RFN.
    /// </value>
    public string RegisteredRFN
    {
        get
        {
            return registeredRFN;
        }

        set
        {
            if (value != registeredRFN)
            {
                registeredRFN = value;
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
            if (Address != null)
            {
                childChangeDate = Address.ChangeDate;
                if (childChangeDate != null && realChangeDate != null && childChangeDate > realChangeDate)
                {
                    realChangeDate = childChangeDate;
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
    /// Outputs this submitter record as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        sw.Write(Environment.NewLine);
        sw.Write(Level.ToString());
        sw.Write(" ");

        if (!string.IsNullOrEmpty(XrefId))
        {
            sw.Write("@");
            sw.Write(XrefId);
            sw.Write("@ ");
        }

        sw.Write(GedcomTag);

        string levelPlusOne = (Level + 1).ToString();

        // A NAME that couldn't be read, such as a pointer, is written with the other lines kept as read, though 5.5.1 has no
        // pointer to nothing.
        var isForGedcom7Writer = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };

        if (!string.IsNullOrEmpty(Name) || !CustomTags.Exists(line => line.Tag == "NAME" && (isForGedcom7Writer || !line.IsGedcom7Only)))
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" NAME ");
            sw.Write(Util.LineText(string.IsNullOrEmpty(Name) ? "Unknown" : Name, Level + 1));
        }

        if (Address != null)
        {
            Address.Output(sw, Level + 1);
        }

        var languagePreferences = LanguagePreferences.Where(languagePreference => !string.IsNullOrEmpty(languagePreference));

        // A GEDCOM 7.0 file's language tags are written as the 5.5.1 names of their languages, each once, leaving
        // out a tag whose language 5.5.1 doesn't name.
        if (IsGedcom7DataForGedcom551(sw))
        {
            languagePreferences = languagePreferences.Select(Parser.Gedcom7Language.ToLanguageName).Where(name => name != null).Distinct(StringComparer.OrdinalIgnoreCase);
        }

        if (sw is not Parser.GedcomStreamWriter { IsForGedcom7Writer: true })
        {
            languagePreferences = languagePreferences.Take(MaxGedcom551Languages);
        }

        foreach (var languagePreference in languagePreferences)
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" LANG ");
            sw.Write(Util.LineText(languagePreference, Level + 1));
        }

        if (!string.IsNullOrEmpty(RegisteredRFN))
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" RFN ");
            sw.Write(Util.LineText(RegisteredRFN, Level + 1));
        }

        OutputStandard(sw);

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
        var submitter = obj as GedcomSubmitterRecord;

        if (submitter == null)
        {
            return false;
        }

        if (!Equals(Address, submitter.Address))
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(LanguagePreferences, submitter.LanguagePreferences))
        {
            return false;
        }

        if (!Equals(Name, submitter.Name))
        {
            return false;
        }

        if (!Equals(RegisteredRFN, submitter.RegisteredRFN))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomSubmitterRecord to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomSubmitterRecord other)
    {
        return IsEquivalentTo(other);
    }
}
