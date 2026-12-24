// <copyright file="GedcomHeader.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// The header from / for a GEDCOM file.
/// </summary>

public class GedcomHeader : GedcomRecord, IEquatable<GedcomHeader>
{
    // The longest value the writer puts on a line before it continues the text on a CONC line, as elsewhere in the
    // library; GEDCOM 5.5.1 allows 255 characters on a whole line.
    private const int MaxLineValueLength = 248;

    // The id of the submitter written for a GEDCOM 7.0 file's data without one, or the start of it if a record has
    // that id.
    private const string PlaceholderSubmitterXRefID = "SUBM";

    private const string LibrarySystemId = "GeneGenie.Gedcom";

    // The properties about the program that code hasn't set, so they hold what was read from a file, or the library's id.
    private readonly HashSet<string> programPropertiesNotSet = [nameof(ApplicationSystemId)];

    // The company and its address as they were read, to tell whether the address is that of the company code has set.
    private string corporationAsRead;
    private string addressAsRead;

    private string applicationName = string.Empty;
    private string applicationVersion = string.Empty;
    private string applicationSystemId = LibrarySystemId;
    private string corporation = string.Empty;
    private GedcomAddress corporationAddress;

    private GedcomNoteRecord contentDescription;

    private string submitterXRefID;

    private GedcomDate transmissionDate;

    private string copyright;

    private string language;

    private string sourceName = string.Empty;
    private GedcomDate sourceDate;
    private string sourceCopyright;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomHeader"/> class.
    /// </summary>
    public GedcomHeader()
    {
    }

    /// <summary>
    /// Gets or sets the database.
    /// </summary>
    /// <value>
    /// The database.
    /// </value>
    /// <exception cref="Exception">Database can only have one header.</exception>
    public override GedcomDatabase Database
    {
        get
        {
            return base.Database;
        }

        set
        {
            base.Database = value;
            if (Database != null)
            {
                if (Database.Header != null)
                {
                    throw new Exception("Database can only have one header");
                }

                Database.Header = this;
            }
        }
    }

    /// <summary>
    /// Gets or sets the name of the application.
    /// </summary>
    /// <value>
    /// The name of the application.
    /// </value>
    public string ApplicationName
    {
        get
        {
            return applicationName;
        }

        set
        {
            applicationName = value;
            programPropertiesNotSet.Remove(nameof(ApplicationName));
        }
    }

    /// <summary>
    /// Gets or sets the application version.
    /// </summary>
    /// <value>
    /// The application version.
    /// </value>
    public string ApplicationVersion
    {
        get
        {
            return applicationVersion;
        }

        set
        {
            applicationVersion = value;
            programPropertiesNotSet.Remove(nameof(ApplicationVersion));
        }
    }

    /// <summary>
    /// Gets or sets the application system identifier.
    /// </summary>
    /// <value>
    /// The application system identifier.
    /// </value>
    public string ApplicationSystemId
    {
        get
        {
            return applicationSystemId;
        }

        set
        {
            applicationSystemId = value;
            programPropertiesNotSet.Remove(nameof(ApplicationSystemId));
        }
    }

    /// <summary>
    /// Gets or sets the corporation.
    /// </summary>
    /// <value>
    /// The corporation.
    /// </value>
    public string Corporation
    {
        get
        {
            return corporation;
        }

        set
        {
            corporation = value;
            programPropertiesNotSet.Remove(nameof(Corporation));
        }
    }

    /// <summary>
    /// Gets or sets the corporation address.
    /// </summary>
    /// <value>
    /// The corporation address.
    /// </value>
    public GedcomAddress CorporationAddress
    {
        get
        {
            return corporationAddress;
        }

        set
        {
            corporationAddress = value;
            programPropertiesNotSet.Remove(nameof(CorporationAddress));
        }
    }

    /// <summary>
    /// Gets or sets the content description.
    /// </summary>
    /// <value>
    /// The content description.
    /// </value>
    public GedcomNoteRecord ContentDescription
    {
        get
        {
            return contentDescription;
        }

        set
        {
            if (value != contentDescription)
            {
                contentDescription = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the submitter x reference identifier.
    /// </summary>
    /// <value>
    /// The submitter x reference identifier.
    /// </value>
    public string SubmitterXRefID
    {
        get
        {
            return submitterXRefID;
        }

        set
        {
            if (submitterXRefID != value)
            {
                if (!string.IsNullOrEmpty(submitterXRefID))
                {
                    Submitter.Delete();
                }

                submitterXRefID = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the submitter.
    /// </summary>
    /// <value>
    /// The submitter.
    /// </value>
    public GedcomSubmitterRecord Submitter
    {
        get
        {
            return Database[SubmitterXRefID] as GedcomSubmitterRecord;
        }

        set
        {
            if (value == null)
            {
                SubmitterXRefID = null;
            }
            else
            {
                SubmitterXRefID = value.XRefID;
            }
        }
    }

    /// <summary>
    /// Gets or sets the transmission date.
    /// </summary>
    /// <value>
    /// The transmission date.
    /// </value>
    public GedcomDate TransmissionDate
    {
        get
        {
            return transmissionDate;
        }

        set
        {
            if (transmissionDate != value)
            {
                transmissionDate = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the copyright.
    /// </summary>
    /// <value>
    /// The copyright.
    /// </value>
    public string Copyright
    {
        get
        {
            return copyright;
        }

        set
        {
            if (copyright != value)
            {
                copyright = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the language.
    /// </summary>
    /// <value>
    /// The language.
    /// </value>
    public string Language
    {
        get
        {
            return language;
        }

        set
        {
            if (language != value)
            {
                language = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the filename.
    /// </summary>
    /// <value>
    /// The filename.
    /// </value>
    public string Filename { get; set; }

    /// <summary>
    /// Gets or sets the name of the source.
    /// </summary>
    /// <value>
    /// The name of the source.
    /// </value>
    public string SourceName
    {
        get
        {
            return sourceName;
        }

        set
        {
            if (sourceName != value)
            {
                sourceName = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the source date.
    /// </summary>
    /// <value>
    /// The source date.
    /// </value>
    public GedcomDate SourceDate
    {
        get
        {
            return sourceDate;
        }

        set
        {
            if (sourceDate != value)
            {
                sourceDate = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the source copyright.
    /// </summary>
    /// <value>
    /// The source copyright.
    /// </value>
    public string SourceCopyright
    {
        get
        {
            return sourceCopyright;
        }

        set
        {
            if (sourceCopyright != value)
            {
                sourceCopyright = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether the header was read from a file, and so named the program that made it.
    /// </summary>
    internal bool IsProgramRead => addressAsRead != null;

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Header; }
    }

    /// <summary>
    /// Output GEDCOM format for this instance.
    /// </summary>
    /// <param name="sw">Where to output the data to.</param>
    public override void Output(TextWriter sw)
    {
        sw.Write("0 HEAD");

        sw.Write(Environment.NewLine);
        sw.Write($"1 SOUR {Util.LineText(ApplicationSystemId ?? string.Empty, 1)}");

        if (!string.IsNullOrEmpty(ApplicationName))
        {
            sw.Write(Environment.NewLine);
            sw.Write($"2 NAME {Util.LineText(ApplicationName, 2)}");
        }

        if (!string.IsNullOrEmpty(ApplicationVersion))
        {
            sw.Write(Environment.NewLine);
            sw.Write($"2 VERS {Util.LineText(ApplicationVersion, 2)}");
        }

        if (!string.IsNullOrEmpty(Corporation))
        {
            sw.Write(Environment.NewLine);
            sw.Write($"2 CORP {Util.LineText(Corporation, 2)}");
        }

        // ADDR belongs to CORP, so without a company there is nowhere to write its address.
        if (CorporationAddress != null && !string.IsNullOrEmpty(Corporation))
        {
            CorporationAddress.Output(sw, 3);
        }

        if (!string.IsNullOrEmpty(SourceName) ||
            !string.IsNullOrEmpty(SourceCopyright) ||
            SourceDate != null)
        {
            sw.Write(Environment.NewLine);
            sw.Write("2 DATA");
            if (!string.IsNullOrEmpty(SourceName))
            {
                sw.Write(" ");
                sw.Write(Util.LineText(SourceName, 2));
            }

            if (!string.IsNullOrEmpty(SourceCopyright))
            {
                sw.Write(Environment.NewLine);
                sw.Write($"3 COPR {Util.LineText(SourceCopyright, 3)}");
            }

            if (SourceDate != null)
            {
                SourceDate.Output(sw);
            }
        }

        if (TransmissionDate != null)
        {
            TransmissionDate.Output(sw);
        }

        // FILE_NAME has at least one character, so a header with no file name has no FILE line.
        if (!string.IsNullOrEmpty(Filename))
        {
            sw.Write(Environment.NewLine);
            sw.Write("1 FILE {0}", Filename);
        }

        if (!string.IsNullOrEmpty(Copyright))
        {
            sw.Write(Environment.NewLine);
            sw.Write("1 COPR ");
            Util.SplitLineText(sw, Copyright, Level + 1, MaxLineValueLength);
        }

        OutputContentDescription(sw);

        sw.Write(Environment.NewLine);
        sw.Write("1 GEDC");

        sw.Write(Environment.NewLine);
        sw.Write("2 VERS 5.5.1");

        sw.Write(Environment.NewLine);
        sw.Write("2 FORM LINEAGE-LINKED");

        sw.Write(Environment.NewLine);
        sw.Write("1 CHAR UTF-8");

        // A GEDCOM 7.0 language tag is written to 5.5.1 as the name 5.5.1 has for its language, if it has one.
        var language = IsGedcom7DataForGedcom551(sw) ? Parser.Gedcom7Language.ToLanguageName(Language) : Language;

        sw.Write(Environment.NewLine);
        if (!string.IsNullOrWhiteSpace(language))
        {
            sw.Write($"1 LANG {Util.LineText(language, 1)}");
        }

        var submitter = string.IsNullOrEmpty(submitterXRefID) ? Gedcom551PlaceholderSubmitterXRefID(sw) : submitterXRefID;

        if (!string.IsNullOrEmpty(submitter))
        {
            sw.Write(Environment.NewLine);
            sw.Write($"1 SUBM @{submitter}@");
        }

        // The lines kept from a GEDCOM 7.0 file's header: its SCHMA, which only the 7.0 writer writes, and its extension
        // structures, such as _HME, which both writers write.
        OutputCustomTags(sw, Level + 1);

        OutputLinesWrittenLast(sw, Level + 1);
    }

    /// <summary>
    /// Notes that the header names the program that made the file it was read from, which a saved file doesn't name.
    /// A property that code sets later is of the program that saves. So is the address when code changes it, or sets the
    /// company it was read for, as a program does that saves its own file again.
    /// </summary>
    internal void MarkProgramAsRead()
    {
        programPropertiesNotSet.UnionWith([nameof(ApplicationName), nameof(ApplicationVersion), nameof(ApplicationSystemId), nameof(Corporation), nameof(CorporationAddress)]);
        corporationAsRead = Corporation;
        addressAsRead = AddressLines();
    }

    /// <summary>
    /// Makes the header to write to a file: this one, with the time the file is saved and the program that saves it.
    /// This header isn't changed.
    /// </summary>
    /// <param name="database">The database that is saved.</param>
    /// <param name="writer">The writer that saves it, which may name the program.</param>
    /// <param name="savedAt">The time the file is saved, in UTC for a 7.0 file and local for a 5.5.1 one.</param>
    /// <param name="timeFormat">How the version writes a time.</param>
    /// <returns>The header to write.</returns>
    internal GedcomHeader ForSaving(GedcomDatabase database, Parser.GedcomFileWriter writer, DateTimeOffset savedAt, string timeFormat)
    {
        var header = (GedcomHeader)MemberwiseClone();

        // The header's fields are set rather than its properties, and the date gets its database last, so none of this
        // is recorded as a change.
        var date = new GedcomDate { Level = Level + 1, Time = savedAt.ToString(timeFormat, CultureInfo.InvariantCulture) };
        date.ParseDateString(savedAt.ToString("d MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant());
        date.Database = database;
        header.transmissionDate = date;

        if (IsProgramNamed(writer.ApplicationSystemId, writer.ApplicationName))
        {
            header.SetProgram(writer.ApplicationSystemId, writer.ApplicationName, writer.ApplicationVersion, writer.Corporation, writer.CorporationAddress);
            return header;
        }

        var systemId = IfSet(ApplicationSystemId, nameof(ApplicationSystemId));
        var name = IfSet(ApplicationName, nameof(ApplicationName));

        if (IsProgramNamed(systemId, name) || !IsProgramRead)
        {
            var company = IfSet(Corporation, nameof(Corporation));
            var isAddressOfAnother = programPropertiesNotSet.Contains(nameof(CorporationAddress)) && addressAsRead == AddressLines() && company != corporationAsRead;
            header.SetProgram(systemId, name, IfSet(ApplicationVersion, nameof(ApplicationVersion)), company, isAddressOfAnother ? null : CorporationAddress);
        }
        else
        {
            // A version or company set after reading, without a program, isn't the library's.
            header.SetProgram(LibrarySystemId, null, null, null, null);
        }

        return header;
    }

    private static bool IsProgramNamed(string systemId, string name)
    {
        return !string.IsNullOrWhiteSpace(systemId) || !string.IsNullOrWhiteSpace(name);
    }

    private string IfSet(string value, string property)
    {
        return programPropertiesNotSet.Contains(property) ? null : value;
    }

    private string AddressLines()
    {
        using var lines = new StringWriter();
        CorporationAddress?.Output(lines, 3);
        return lines.ToString();
    }

    // HEAD.SOUR needs an id, so a program with only a name has that as its id, and one with neither is the library.
    private void SetProgram(string systemId, string name, string version, string company, GedcomAddress companyAddress)
    {
        applicationSystemId = new[] { systemId, name, LibrarySystemId }.First(id => !string.IsNullOrWhiteSpace(id));
        applicationName = name;
        applicationVersion = version;
        corporation = company;
        corporationAddress = companyAddress;
    }

    /// <summary>
    /// Gets the id of the submitter the header points to when a GEDCOM 7.0 file's data without one is written as
    /// GEDCOM 5.5.1, which requires one (HEADER: <c>+1 SUBM @&lt;XREF:SUBM&gt;@ {1:1}</c>). 7.0 made it optional. The
    /// id is one no record in the database has, and the writer writes a submitter with it.
    /// </summary>
    /// <param name="sw">The writer that writes the header.</param>
    /// <returns>The id, or null if the header has a submitter or isn't written to 5.5.1 from 7.0 data.</returns>
    internal string Gedcom551PlaceholderSubmitterXRefID(TextWriter sw)
    {
        if (!string.IsNullOrEmpty(submitterXRefID) || !IsGedcom7DataForGedcom551(sw))
        {
            return null;
        }

        var xref = PlaceholderSubmitterXRefID;

        for (var number = 1; Database[xref] != null; number++)
        {
            xref = $"{PlaceholderSubmitterXRefID}{number}";
        }

        return xref;
    }

    /// <summary>
    /// Checks if the passed header is equal in terms of user content to the current instance.
    /// If new fields are added to the header they should also be added in here for comparison.
    /// </summary>
    /// <param name="obj">The object to compare against this instance.</param>
    /// <returns>Returns true if headers match in user entered content, otherwise false.</returns>
    public override bool IsEquivalentTo(object obj)
    {
        var header = obj as GedcomHeader;

        if (header == null)
        {
            return false;
        }

        if (!Equals(ApplicationName, header.ApplicationName))
        {
            return false;
        }

        if (!Equals(ApplicationSystemId, header.ApplicationSystemId))
        {
            return false;
        }

        if (!Equals(ApplicationVersion, header.ApplicationVersion))
        {
            return false;
        }

        if (!Equals(ContentDescription, header.ContentDescription))
        {
            return false;
        }

        if (!Equals(Copyright, header.Copyright))
        {
            return false;
        }

        if (!Equals(Corporation, header.Corporation))
        {
            return false;
        }

        if (!Equals(CorporationAddress, header.CorporationAddress))
        {
            return false;
        }

        if (!Equals(Filename, header.Filename))
        {
            return false;
        }

        if (!Equals(Language, header.Language))
        {
            return false;
        }

        if (!Equals(SourceCopyright, header.SourceCopyright))
        {
            return false;
        }

        if (!Equals(SourceDate, header.SourceDate))
        {
            return false;
        }

        if (!Equals(SourceName, header.SourceName))
        {
            return false;
        }

        if (!Equals(TransmissionDate, header.TransmissionDate))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Checks if the passed header is equal in terms of user content to the current instance.
    /// If new fields are added to the header they should also be added in here for comparison.
    /// </summary>
    /// <param name="other">The GedcomHeader to compare against this instance.</param>
    /// <returns>Returns true if headers match in user entered content, otherwise false.</returns>
    public bool Equals(GedcomHeader other)
    {
        return IsEquivalentTo(other);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Overflow is fine, just wrap.
        unchecked
        {
            int hash = 17;

            hash *= 23 + ApplicationName.GetHashCode();
            hash *= 23 + ApplicationSystemId.GetHashCode();
            hash *= 23 + ApplicationVersion.GetHashCode();
            hash *= 23 + ContentDescription.GetHashCode();
            hash *= 23 + Copyright.GetHashCode();
            hash *= 23 + Corporation.GetHashCode();
            hash *= 23 + CorporationAddress.GetHashCode();
            hash *= 23 + Filename.GetHashCode();
            hash *= 23 + Language.GetHashCode();
            hash *= 23 + SourceCopyright.GetHashCode();
            hash *= 23 + SourceDate.GetHashCode();
            hash *= 23 + SourceName.GetHashCode();
            hash *= 23 + TransmissionDate.GetHashCode();

            return hash;
        }
    }

    // The header's NOTE. A note written in the header is written there. A shared note the header points to, as a
    // 7.0 header's SNOTE @N1@ does, stays a record: the 7.0 writer points to it, and the 5.5.1 writer writes its text
    // in place, as 5.5.1's header NOTE is the text that describes the file, never a pointer.
    private void OutputContentDescription(TextWriter sw)
    {
        if (ContentDescription == null)
        {
            return;
        }

        var xref = ContentDescription.XRefID;

        if (string.IsNullOrEmpty(xref))
        {
            ContentDescription.Output(sw);
            return;
        }

        var level = Level + 1;
        sw.Write(Environment.NewLine);

        if (sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true } && ReferenceEquals(Database?[xref], ContentDescription))
        {
            sw.Write($"{level} NOTE @{xref}@");
            return;
        }

        sw.Write($"{level} NOTE ");

        if (!string.IsNullOrEmpty(ContentDescription.Text))
        {
            Util.SplitLineText(sw, ContentDescription.Text, level, MaxLineValueLength);
        }
    }
}
