// <copyright file="GedcomRecord.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// GEDCOM Record.
/// </summary>

public abstract class GedcomRecord
{
    private GedcomRestrictionNotice restrictionNotice;

    // A RESN list as read, such as "CONFIDENTIAL, LOCKED", and the RestrictionNotice it was read as.
    private (string Text, GedcomRestrictionNotice ReadAs)? restrictionNoticeList;

    /// <summary>
    /// The level.
    /// </summary>
    private int level;

    /// <summary>
    /// The user reference number.
    /// </summary>
    private string userReferenceNumber;

    /// <summary>
    /// The user reference type.
    /// </summary>
    private string userReferenceType;

    /// <summary>
    /// The automated record identifier.
    /// </summary>
    private string automatedRecordId;

    /// <summary>
    /// The change date.
    /// </summary>
    private GedcomChangeDate changeDate;

    /// <summary>
    /// The notes.
    /// </summary>
    private GedcomRecordList<string> notes;

    /// <summary>
    /// The multimedia.
    /// </summary>
    private GedcomRecordList<string> multimedia;

    /// <summary>
    /// The sources.
    /// </summary>
    private GedcomRecordList<GedcomSourceCitation> sources;

    // Created when first used, as most records have no custom tags.
    private List<GedcomCustomTag> customTags;

    // GEDCOM 7.0 lines kept from under one of the record's values, such as a PHRASE under a family's HUSB pointer,
    // by the name of the value they belong under, with the value as read. Created when first used, as only 7.0
    // files have them.
    private Dictionary<string, (object Value, List<GedcomCustomTag> Lines)> gedcom7LinesUnderValues;

    // Created when first used, as most records link to no multimedia.
    private List<GedcomMultimediaLink> multimediaLinks;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomRecord"/> class.
    /// </summary>
    public GedcomRecord()
    {
    }

    /// <summary>
    /// Gets or sets a backpointer to know which database this record is in.
    /// </summary>
    public virtual GedcomDatabase Database { get; set; }

    /// <summary>
    /// Gets or sets the xref identifier.
    /// </summary>
    public string XrefId { get; set; }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public virtual GedcomRecordType RecordType
    {
        get { return GedcomRecordType.GenericRecord; }
    }

    /// <summary>
    /// Gets the GEDCOM tag.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public virtual string GedcomTag
    {
        get { return "_UNKN"; }
    }

    /// <summary>
    /// Gets or sets the level.
    /// </summary>
    /// <value>
    /// The level.
    /// </value>
    public int Level
    {
        get
        {
            return level;
        }

        set
        {
            level = value;
            ParsingLevel = value;
        }
    }

    /// <summary>
    /// Gets or sets the parsing level.
    /// When we are removing inline note records etc. the new
    /// record is set to level 0, this breaks the parsing mechanism,
    /// so we need to record the level the record used to occur on
    /// TODO: this is a bit of a hack as it adds parsing related code to non
    /// parsing data.
    /// </summary>
    public int ParsingLevel { get; set; }

    /// <summary>
    /// Gets the custom tags directly under this record that the library doesn't otherwise model, such as
    /// Ancestry's _APID on a citation, each with the lines under it, in the order read. They are written
    /// back when the file is saved, and tags added here in code are written too (issue #166).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Tags without an underscore that the reader doesn't read where they are, such as MacFamilyTree's DEED
    /// on a person or a DATE directly under a source, are listed here too (issue #188). They aren't valid
    /// GEDCOM, so the reader also reports them as <see cref="GedcomReaderWarningCode.UnknownTagKept"/>. A lone
    /// CONT or CONC line isn't kept, because it would be written back away from the line it continues.
    /// </para>
    /// <para>
    /// A line the library does read is listed here as well when the record has no place for it as it is, such as a
    /// person's second SEX or a family's HUSB with a name in place of a pointer. It is written after the lines the
    /// library has properties for.
    /// </para>
    /// <para>
    /// Custom tags the library reads itself, such as _UID on a person, aren't listed here. Nor are custom
    /// tags in a change date, or below a line that isn't a record of its own, such as one under a citation's
    /// DATA.
    /// </para>
    /// </remarks>
    public List<GedcomCustomTag> CustomTags
    {
        get { return customTags ??= []; }
    }

    /// <summary>
    /// Gets the record's unique identifiers, which stay the same when the file is exported again, unlike
    /// <see cref="XRefID"/>. GEDCOM 7.0 allows any number of them, as UID, on a person, family, multimedia,
    /// repository, shared note, source or submitter record. They are read from UID on those records in a 7.0
    /// file, and on a person from UID and from _UID, which many GEDCOM 5.5.1 programs write, in any file. The
    /// GEDCOM 7.0 writer writes them as UID, and the GEDCOM 5.5.1 writer, which has no UID, as _UID.
    /// </summary>
    public List<string> UniqueIds { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether this record was read from a NOTE or OBJE inside a custom tag.
    /// The custom tag writes those lines itself, so the writer leaves the record out rather than saving
    /// a second, unlinked copy each time the file is saved.
    /// </summary>
    internal bool IsInsideCustomTag { get; set; }

    /// <summary>
    /// Gets the level <see cref="OutputStandard"/> writes the pointers to this record's notes at: one below the
    /// record's own line.
    /// </summary>
    private protected virtual int NoteLevel => Level + 1;

    /// <summary>
    /// Gives a citation the level its lines are written at, where that isn't the one it was read at.
    /// </summary>
    /// <param name="citation">The citation.</param>
    private protected virtual void MoveToNoteLevel(GedcomSourceCitation citation)
    {
    }

    /// <summary>
    /// Gets or sets the x reference identifier.
    /// </summary>
    /// <value>
    /// The x reference identifier.
    /// </value>
    public string XRefID
    {
        get { return XrefId; }
        set { XrefId = value; }
    }

    /// <summary>
    /// Gets or sets the user reference number.
    /// </summary>
    /// <value>
    /// The user reference number.
    /// </value>
    public string UserReferenceNumber
    {
        get
        {
            return userReferenceNumber;
        }

        set
        {
            if (value != userReferenceNumber)
            {
                userReferenceNumber = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the type of the user reference.
    /// </summary>
    /// <value>
    /// The type of the user reference.
    /// </value>
    public string UserReferenceType
    {
        get
        {
            return userReferenceType;
        }

        set
        {
            if (value != userReferenceType)
            {
                userReferenceType = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the automated record identifier.
    /// </summary>
    /// <value>
    /// The automated record identifier.
    /// </value>
    public string AutomatedRecordId
    {
        get
        {
            return automatedRecordId;
        }

        set
        {
            // A number set in code is one in the program that saves the file.
            RecordNumberSystemId = null;

            if (value != automatedRecordId)
            {
                automatedRecordId = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the id of the program whose number <see cref="AutomatedRecordId"/> is. For a record that was read it
    /// is the one that made the file, or empty when the file doesn't say. It is null for a number set in code.
    /// </summary>
    internal string RecordNumberSystemId { get; set; }

    /// <summary>
    /// Gets or sets when this record was last changed, or when a note written in place or a citation under it was, if
    /// that is later. A later change to a shared note or multimedia object it points to doesn't count, as that is a
    /// record with a change date of its own.
    /// </summary>
    /// <value>
    /// The change date.
    /// </value>
    /// <exception cref="Exception">MISSING DATABASE: " + this.RecordType.ToString().</exception>
    public virtual GedcomChangeDate ChangeDate
    {
        get
        {
            GedcomChangeDate realChangeDate = changeDate;
            GedcomChangeDate childChangeDate;
            if (Database == null)
            {
                // TODO: Don't throw exceptions in properties, need to work around.
                throw new Exception("MISSING DATABASE: " + this.RecordType.ToString());
            }

            // A note written in place is part of this record, so a change to it is a change to this record. A shared note
            // and a multimedia object are records with a CHAN of their own (GEDCOM 5.5.1 and 7.0), so theirs aren't. A
            // shared note may also point back here through its citations, which would never end.
            if (notes != null)
            {
                foreach (string noteID in Notes)
                {
                    if (Database[noteID] is GedcomNoteRecord { IsInline: true } note)
                    {
                        childChangeDate = note.ChangeDate;

                        if (childChangeDate != null && realChangeDate != null && childChangeDate > realChangeDate)
                        {
                            realChangeDate = childChangeDate;
                        }
                    }
                }
            }

            if (sources != null)
            {
                foreach (GedcomSourceCitation citation in Sources)
                {
                    childChangeDate = citation.ChangeDate;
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
            changeDate = value;
        }
    }

    /// <summary>
    /// Gets a list of cross references to notes for this record.
    /// </summary>
    public GedcomRecordList<string> Notes
    {
        // TODO: This lookup is not easy to use, can we simply this to a list of note records?
        get
        {
            if (notes == null)
            {
                notes = new GedcomRecordList<string>();
                notes.CollectionChanged += ListChanged;
            }

            return notes;
        }
    }

    /// <summary>
    /// Gets the multimedia.
    /// </summary>
    /// <value>
    /// The multimedia.
    /// </value>
    public GedcomRecordList<string> Multimedia
    {
        get
        {
            if (multimedia == null)
            {
                multimedia = new GedcomRecordList<string>();
                multimedia.CollectionChanged += ListChanged;
            }

            return multimedia;
        }
    }

    /// <summary>
    /// Gets what sits under each of the record's links to a multimedia record, such as the GEDCOM 7 crop
    /// marking a person's face in a photo, in the order read (issue #112).
    /// </summary>
    /// <remarks>
    /// <see cref="Multimedia"/> is still the list of linked records, and it is what gets written. When the
    /// file is saved, each of its ids is written with the details of a link here that points to the same
    /// record, so to add a link with a crop in code, add the id to <see cref="Multimedia"/> as well.
    /// </remarks>
    public List<GedcomMultimediaLink> MultimediaLinks
    {
        get { return multimediaLinks ??= []; }
    }

    /// <summary>
    /// Gets the sources.
    /// </summary>
    /// <value>
    /// The sources.
    /// </value>
    public GedcomRecordList<GedcomSourceCitation> Sources
    {
        get
        {
            if (sources == null)
            {
                sources = new GedcomRecordList<GedcomSourceCitation>();
                sources.CollectionChanged += ListChanged;
            }

            return sources;
        }
    }

    /// <summary>
    /// Gets or sets the reference count.
    /// </summary>
    /// <value>
    /// The reference count.
    /// </value>
    public int RefCount { get; set; }

    /// <summary>
    /// Gets or sets the restriction notice.
    /// </summary>
    /// <remarks>
    /// Not standard GEDCOM, but no reason not to put a restriction notice at this level.
    /// </remarks>
    /// <value>
    /// The restriction notice.
    /// </value>
    public GedcomRestrictionNotice RestrictionNotice
    {
        get
        {
            return restrictionNotice;
        }

        set
        {
            if (value != restrictionNotice)
            {
                restrictionNotice = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the list of informational, warning and error messages generated when parsing this record.
    /// </summary>
    public List<GedcomParserMessage> ParserMessages { get; } = new List<GedcomParserMessage>();

    /// <summary>
    /// Deletes this instance.
    /// </summary>
    /// <exception cref="Exception">Ref Count already 0.</exception>
    public virtual void Delete()
    {
        /* if (RefCount == 0) // This was causing individual deletes not to happen properly.
        {
            // TODO: Not good, need to feed back to user instead of blowing up.
            throw new Exception("Ref Count already 0");
        } */

        RefCount--;
        if (RefCount <= 0)
        {
            if (multimedia != null)
            {
                foreach (string objeID in multimedia)
                {
                    GedcomMultimediaRecord obje = (GedcomMultimediaRecord)Database[objeID];
                    obje.Delete();
                }
            }

            if (sources != null)
            {
                foreach (GedcomSourceCitation citation in sources)
                {
                    citation.Delete();
                }
            }

            if (notes != null)
            {
                foreach (string noteID in notes)
                {
                    GedcomNoteRecord note = (GedcomNoteRecord)Database[noteID];
                    note.Delete();
                }
            }

            if (!string.IsNullOrEmpty(XrefId))
            {
                Database.Remove(XrefId, this);
            }
        }
    }

    /// <summary>
    /// Generates the XML.
    /// </summary>
    /// <param name="root">The root node.</param>
    public virtual void GenerateXML(XmlNode root)
    {
    }

    /// <summary>
    /// Generates the note XML.
    /// </summary>
    /// <param name="root">The root node.</param>
    public void GenerateNoteXML(XmlNode root)
    {
        foreach (string noteID in Notes)
        {
            GedcomNoteRecord note = Database[noteID] as GedcomNoteRecord;
            if (note != null)
            {
                note.GenerateXML(root);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Pointer to non existent note");
            }
        }
    }

    /// <summary>
    /// Generates the citations XML.
    /// </summary>
    /// <param name="recNode">The record node.</param>
    public void GenerateCitationsXML(XmlNode recNode)
    {
        XmlDocument doc = recNode.OwnerDocument;

        if (Sources.Count > 0)
        {
            XmlNode evidenceNode = doc.CreateElement("Evidence");

            foreach (GedcomSourceCitation citation in Sources)
            {
                citation.GenerateXML(evidenceNode);
            }

            recNode.AppendChild(evidenceNode);
        }
    }

    /// <summary>
    /// Generates the multimedia XML.
    /// </summary>
    /// <param name="recNode">The record node.</param>
    public void GenerateMultimediaXML(XmlNode recNode)
    {
        // TODO: append media
    }

    /// <summary>
    /// Generates the change date XML.
    /// </summary>
    /// <param name="recNode">The record node.</param>
    public void GenerateChangeDateXML(XmlNode recNode)
    {
        XmlDocument doc = recNode.OwnerDocument;

        if (ChangeDate != null)
        {
            XmlNode changeNode = doc.CreateElement("Changed");

            changeNode.Attributes.Append(doc.CreateAttribute("Date"));
            changeNode.Attributes.Append(doc.CreateAttribute("Time"));

            // Should always have a GedcomDate that can be a DateTime,
            // if not pretend the change date is right now so the
            // xml stays valid
            DateTime date = ChangeDate.DateTime1 ?? DateTime.Now;

            changeNode.Attributes["Date"].Value = date.ToString("dd MMM yyyy");
            changeNode.Attributes["Time"].Value = date.ToString("HH:mm:ss");

            ChangeDate.GenerateNoteXML(changeNode);
        }
    }

    /// <summary>
    /// Outputs this instance as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public virtual void Output(TextWriter sw)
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

        OutputStandard(sw);
    }

    /// <summary>
    /// Must be overridden in derived classes to compare the user entered data for that instance.
    /// Called from the <see cref="Equals(GedcomRecord)" /> method before it checks common
    /// data elements (notes, sources etc.).
    /// We use the word equivalent so that we avoid using the word equals. This is because we are
    /// checking user entered data only and as far as the end user cares, two records can be equivalent
    /// (matching) but they might be two different individuals / families etc.
    /// </summary>
    /// <param name="obj">The object to compare this instance against.</param>
    /// <returns>True if instance matches user data, otherwise False.</returns>
    public abstract bool IsEquivalentTo(object obj);

    /// <summary>
    /// Compares the inheriting instance user entered data against the passed GedcomRecord.
    /// If that matches, will then compare the common elements of the passed GedcomRecord
    /// against this instance (Source etc. which are common to all inheritors).
    /// </summary>
    /// <param name="obj">The GedcomRecord to compare against.</param>
    /// <returns>True if the core base properties match, otherwise False.</returns>
    public bool Equals(GedcomRecord obj)
    {
        if (obj == null || GetType() != obj.GetType())
        {
            return false;
        }

        // Ask the inheriting object if its user entered data is the same.
        if (!IsEquivalentTo(obj))
        {
            return false;
        }

        var record = obj as GedcomRecord;

        if (!Equals(Level, record.Level))
        {
            return false;
        }

        if (!Equals(RestrictionNotice, record.RestrictionNotice))
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareGedcomRecordLists(Sources, record.Sources))
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(Multimedia, record.Multimedia))
        {
            return false;
        }

        /* TODO: Notes are hard work, we need to do lookups by xref instead of just having a list of GedcomNote records attached. Need to fix this as a pain to test and use as well.
        //if (!GedcomGenericListComparer.CompareLists(Notes, record.Notes))
        //{
        //    return false;
        //}
        */

        return true;
    }

    /// <inheritdoc/>
    public override bool Equals(object obj)
    {
        return Equals(obj as GedcomRecord);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        // Overflow is fine, just wrap.
        unchecked
        {
            int hash = 17;

            // TODO: Add in more here and match up with Equals above.
            hash *= 23 + Sources.GetHashCode();

            return hash;
        }
    }

    /// <summary>
    /// Splits the text.
    /// </summary>
    /// <param name="sw">The streamwriter.</param>
    /// <param name="line">The line.</param>
    /// <param name="level">The level.</param>
    protected static void SplitText(StreamWriter sw, string line, int level)
    {
        Gedcom.Util.SplitText(sw, line, level, 248, int.MaxValue, false);
    }

    /// <summary>
    /// Adds a warning, information or error message for the user to review after parsing.
    /// </summary>
    /// <param name="warningId">The warning identifier.</param>
    /// <param name="additional">An array of additional data for context on the error.</param>
    protected void AddParserMessage(ParserMessageIds warningId, params object[] additional)
    {
        // TODO: Can we figure out what field this issue occurred on? For date, death, burial etc.
        ParserMessages.Add(new GedcomParserMessage(warningId, additional));
    }

    /// <summary>
    /// Update the GedcomChangeDate for this record.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void ListChanged(object sender, EventArgs e)
    {
        Changed();
    }

    /// <summary>
    /// Update the GedcomChangeDate for this record.
    /// </summary>
    protected virtual void Changed()
    {
        if (Database == null)
        {
            // System.Console.WriteLine("Changed() called on record with no database set");
            //
            //              System.Diagnostics.StackTrace trace = new System.Diagnostics.StackTrace();
            //              foreach (System.Diagnostics.StackFrame f in trace.GetFrames())
            //              {
            //                  System.Console.WriteLine(f);
            //              }
        }
        else if (!Database.Loading && Database.UpdateChangeDates)
        {
            if (changeDate == null)
            {
                changeDate = new GedcomChangeDate(Database);
                changeDate.Level = Level + 1;
            }

            DateTime now = SystemTime.Now;

            changeDate.Date1 = now.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
            changeDate.Time = now.ToString("HH:mm:ss");
            changeDate.DatePeriod = GedcomDatePeriod.Exact;
        }
    }

    /// <summary>
    /// Splits the text.
    /// </summary>
    /// <param name="sw">The stream writer.</param>
    /// <param name="line">The line.</param>
    protected void SplitText(StreamWriter sw, string line)
    {
        Gedcom.Util.SplitText(sw, line, Level + 1, 248, int.MaxValue, false);
    }

    /// <summary>
    /// Outputs the standard.
    /// </summary>
    /// <param name="sw">The writer.</param>
    protected void OutputStandard(TextWriter sw)
    {
        string levelPlusOne = null;

        var latestChangeDate = ChangeDate;

        if (latestChangeDate != null)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" CHAN ");

            latestChangeDate.Output(sw);

            // Extension structures kept from under CHAN, beside its DATE.
            latestChangeDate.OutputGedcom7LinesUnder(sw, "CHAN", null, Level + 2);

            // The date may be a later one, of a note written in place for example, but the record's own CHAN keeps its notes.
            if (!ReferenceEquals(latestChangeDate, changeDate))
            {
                changeDate.Level = latestChangeDate.Level;
                changeDate.OutputStandard(sw);
                changeDate.OutputGedcom7LinesUnder(sw, "CHAN", null, Level + 2);
            }
        }

        if (notes != null)
        {
            foreach (var (position, noteID) in Notes.Index())
            {
                OutputVoidPointersAt(sw, "NOTE", position, NoteLevel);
                sw.Write(Environment.NewLine);
                sw.Write("{0} NOTE @{1}@", NoteLevel, noteID);
            }
        }

        OutputVoidPointersAfter(sw, "NOTE", notes?.Count ?? 0, NoteLevel);

        if (sources != null)
        {
            foreach (var (position, citation) in Sources.Index())
            {
                OutputVoidPointersAt(sw, "SOUR", position, NoteLevel);
                MoveToNoteLevel(citation);
                citation.Output(sw);
            }
        }

        OutputVoidPointersAfter(sw, "SOUR", sources?.Count ?? 0, NoteLevel);

        if (multimedia != null)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            // Each link's details go with the first id that points to its record, so two links to the same
            // record keep their own details.
            var unwritten = multimediaLinks?.ToList() ?? [];

            foreach (var (position, multimediaID) in Multimedia.Index())
            {
                OutputVoidPointersAt(sw, "OBJE", position, Level + 1);
                sw.Write(Environment.NewLine);
                sw.Write("{0} OBJE @{1}@", levelPlusOne, multimediaID);

                var link = unwritten.FirstOrDefault(candidate => candidate.MultimediaId == multimediaID);

                if (link != null)
                {
                    link.OutputDetails(sw, Level + 2);
                    unwritten.Remove(link);
                }
            }
        }

        OutputVoidPointersAfter(sw, "OBJE", multimedia?.Count ?? 0, Level + 1);

        if (!string.IsNullOrEmpty(UserReferenceNumber))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" REFN ");
            string line = Util.LineText(UserReferenceNumber, Level + 1);
            sw.Write(line);

            if (!string.IsNullOrEmpty(UserReferenceType))
            {
                sw.Write(Environment.NewLine);
                sw.Write((Level + 2).ToString());
                sw.Write(" TYPE ");
                line = Util.LineText(UserReferenceType, Level + 2);
                sw.Write(line);
            }
        }

        if (!string.IsNullOrEmpty(AutomatedRecordId))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            // 7.0 has no RIN. A number from a file that was read is written as 7.0 has it here, where the program that gave
            // it is known, and the migration does the same with one from the program that saves.
            var isMigrated = RecordNumberSystemId != null && !string.IsNullOrWhiteSpace(AutomatedRecordId) && sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(isMigrated ? " EXID " : " RIN ");
            sw.Write(Util.LineText(AutomatedRecordId, Level + 1));

            if (isMigrated)
            {
                sw.Write(Environment.NewLine);
                sw.Write($"{Level + 2} TYPE {Util.LineText(Parser.Gedcom7Migration.RecordNumberType(RecordNumberSystemId), Level + 2)}");
            }
        }

        // GEDCOM 5.5.1 has no UID tag, so unique ids are written to it as _UID, which most programs read.
        var uniqueIdTag = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true } ? " UID " : " _UID ";

        foreach (var uniqueId in UniqueIds)
        {
            sw.Write(Environment.NewLine);
            sw.Write(Level + 1);
            sw.Write(uniqueIdTag);
            sw.Write(Util.LineText(uniqueId, Level + 1));
        }

        OutputCustomTags(sw, Level + 1);
    }

    /// <summary>
    /// Writes the record's custom tags. <see cref="OutputStandard"/> calls it; a record whose lines another
    /// record writes, such as a person's FAMC and FAMS links, is written with it directly.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="level">The level to write the custom tags at.</param>
    internal void OutputCustomTags(TextWriter sw, int level)
    {
        if (customTags == null)
        {
            return;
        }

        foreach (var customTag in customTags.Where(customTag => customTag.SameTagPosition == null && !customTag.IsWrittenLast && IsStillBesideValue(customTag)))
        {
            customTag.Output(sw, level);
        }
    }

    /// <summary>
    /// Writes the lines the record has no place for although it knows their tags (<see cref="GedcomCustomTag.IsWrittenLast"/>).
    /// Each kind of record calls it once all its own lines are written.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="level">The level to write the lines at.</param>
    internal void OutputLinesWrittenLast(TextWriter sw, int level)
    {
        foreach (var customTag in customTags?.Where(customTag => customTag.IsWrittenLast && IsStillBesideValue(customTag)) ?? [])
        {
            customTag.Output(sw, level);
        }
    }

    /// <summary>
    /// Writes the GEDCOM 7.0 void pointers with a tag that were read at a position among the record's values with
    /// that tag, such as a <c>CHIL @VOID@</c> read after the first child, which goes before the second. The record
    /// calls it before writing each value, and <see cref="OutputVoidPointersAfter"/> after the last.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="tag">The values' tag, such as CHIL.</param>
    /// <param name="position">The number of values with the tag written so far.</param>
    /// <param name="level">The level to write the pointers at.</param>
    internal void OutputVoidPointersAt(TextWriter sw, string tag, int position, int level)
    {
        OutputVoidPointers(sw, tag, level, readPosition => readPosition == position);
    }

    /// <summary>
    /// Writes the GEDCOM 7.0 void pointers with a tag that were read after as many of the record's values with that
    /// tag as it has now, or more, so they follow the last value, even when values have been removed since.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="tag">The values' tag, such as CHIL.</param>
    /// <param name="count">The number of values with the tag written.</param>
    /// <param name="level">The level to write the pointers at.</param>
    internal void OutputVoidPointersAfter(TextWriter sw, string tag, int count, int level)
    {
        OutputVoidPointers(sw, tag, level, readPosition => readPosition >= count);
    }

    /// <summary>
    /// Keeps a RESN list as read, such as <c>CONFIDENTIAL, LOCKED</c>, which GEDCOM 7.0 allows. Call it after
    /// setting <see cref="RestrictionNotice"/> to the value the list is read as.
    /// </summary>
    /// <param name="text">The RESN payload as read.</param>
    internal void KeepRestrictionNoticeList(string text)
    {
        restrictionNoticeList = (text, RestrictionNotice);
    }

    /// <summary>
    /// Gets the RESN list kept by <see cref="KeepRestrictionNoticeList"/>, for the GEDCOM 7.0 writer to write while
    /// <see cref="RestrictionNotice"/> is unchanged. GEDCOM 5.5.1's RESN holds one value.
    /// </summary>
    /// <param name="sw">The writer that writes the RESN.</param>
    /// <returns>The list as read, or null when the writer writes <see cref="RestrictionNotice"/>.</returns>
    internal string RestrictionNoticeList(TextWriter sw)
    {
        var isWritten = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true }
            && restrictionNoticeList is { } list && list.ReadAs == RestrictionNotice;

        return isWritten ? restrictionNoticeList.Value.Text : null;
    }

    /// <summary>
    /// Gets the GEDCOM 7.0 lines kept from under one of this record's values, which the record has a property
    /// for but whose lines it doesn't model, such as the PHRASE under a family's HUSB pointer. The lines describe
    /// the value as it was read, so they are kept with it and written only while the value is unchanged.
    /// </summary>
    /// <param name="name">Names the value, such as HUSB; the reader and the writer must use the same name.</param>
    /// <param name="value">The value as read, such as the husband's id.</param>
    /// <returns>The lines, which the caller may add to.</returns>
    internal List<GedcomCustomTag> Gedcom7LinesUnder(string name, object value)
    {
        gedcom7LinesUnderValues ??= [];

        if (!gedcom7LinesUnderValues.TryGetValue(name, out var kept) || !Equals(kept.Value, value))
        {
            kept = (value, []);
            gedcom7LinesUnderValues[name] = kept;
        }

        return kept.Lines;
    }

    /// <summary>
    /// Keeps the lines under a value with it when a line after them changes the value, such as a CONT that adds to it or the
    /// PHRASE that takes the place of an association's role OTHER.
    /// </summary>
    /// <param name="name">Names the value, as for <see cref="Gedcom7LinesUnder"/>.</param>
    /// <param name="value">The value as read so far.</param>
    internal void MoveLinesUnder(string name, object value)
    {
        if (gedcom7LinesUnderValues?.TryGetValue(name, out var kept) == true)
        {
            gedcom7LinesUnderValues[name] = (value, kept.Lines);
        }
    }

    /// <summary>
    /// Names, for <see cref="Gedcom7LinesUnder"/>, one of several values with the same tag, such as a family's children, by
    /// the value, so its lines stay with it when others are removed. A value that is there twice has a name for each.
    /// </summary>
    /// <param name="tag">The values' tag, such as CHIL.</param>
    /// <param name="values">The values, such as the children's ids.</param>
    /// <param name="position">The value's position among them.</param>
    /// <returns>The name.</returns>
    internal static string RepeatedValueName(string tag, IReadOnlyList<string> values, int position)
    {
        var value = values[position];
        var earlierCount = values.Take(position).Count(earlier => earlier == value);

        return earlierCount == 0 ? $"{tag} {value}" : $"{tag} {value} {earlierCount + 1}";
    }

    /// <summary>
    /// Names, for <see cref="Gedcom7LinesUnder"/>, a GEDCOM 7.0 enumeration line whose value is an extension tag, such
    /// as <c>SEX _Q</c>, which 7.0 allows in every enumeration but the record's property has no value for. The whole
    /// line is kept with the property's value as read, so it is written in place of the property only while the
    /// property is unchanged.
    /// </summary>
    /// <param name="tag">The enumeration's tag, such as SEX.</param>
    /// <returns>The name.</returns>
    internal static string ExtensionValueName(string tag)
    {
        return $"{tag} extension value";
    }

    /// <summary>
    /// Gets a value indicating whether the writer writes GEDCOM 5.5.1 from a GEDCOM 7.0 file's data, whose values
    /// may be in a form only 7.0 has, such as a BCE epoch, a language tag or a media type, so they are written in
    /// 5.5.1's form. A 5.5.1 file's data is written as read.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <returns>True if the record's database was read from a 7.0 file and the writer isn't the 7.0 writer.</returns>
    internal bool IsGedcom7DataForGedcom551(TextWriter sw)
    {
        return Database?.IsReadFromGedcom7 == true && sw is not Parser.GedcomStreamWriter { IsForGedcom7Writer: true };
    }

    /// <summary>
    /// Gets a value indicating whether <see cref="OutputGedcom7LinesUnder"/> would write lines for a value.
    /// </summary>
    /// <param name="sw">The writer that would write them.</param>
    /// <param name="name">Names the value, as the reader named it.</param>
    /// <param name="value">The value as it is now.</param>
    /// <returns>
    /// True if lines are kept for the value as it is now, and the writer is the GEDCOM 7.0 writer or GEDCOM 5.5.1 has at
    /// least one of them.
    /// </returns>
    internal bool HasGedcom7LinesUnder(TextWriter sw, string name, object value)
    {
        var isForGedcom7Writer = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };

        return KeptLinesUnder(name, value)?.Exists(line => isForGedcom7Writer || !line.IsGedcom7Only) == true;
    }

    /// <summary>
    /// Writes the lines <see cref="Gedcom7LinesUnder"/> keeps for a value, straight after the value's line, if the
    /// value is still the one they were read under. Lines that only GEDCOM 7.0 has there, such as a PHRASE, are
    /// written only for the GEDCOM 7.0 writer; extension structures are written for both writers.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="name">Names the value, as the reader named it.</param>
    /// <param name="value">The value as it is now.</param>
    /// <param name="level">The level to write the lines at, one below the value's line.</param>
    internal void OutputGedcom7LinesUnder(TextWriter sw, string name, object value, int level)
    {
        foreach (var line in KeptLinesUnder(name, value) ?? [])
        {
            line.Output(sw, level);
        }
    }

    // Whether the value a kept line was read beside, such as the husband beside HUSB @VOID@, is the one the record still holds.
    private bool IsStillBesideValue(GedcomCustomTag customTag)
    {
        // A second husband is another person, who stays when the first is changed.
        var isAnotherPartner = this is GedcomFamilyRecord && GedcomFamilyRecord.IsPartnerLine(customTag) && !Equals(customTag.Value, customTag.ValueReadBeside);

        return !customTag.IsReadBesideValue || isAnotherPartner || Equals(Parser.GedcomLineRules.ValueOf(this, customTag.Tag), customTag.ValueReadBeside);
    }

    // Writes the custom tags with a tag whose position among the record's values with that tag passes the test.
    private void OutputVoidPointers(TextWriter sw, string tag, int level, Func<int, bool> isAtPosition)
    {
        if (customTags == null)
        {
            return;
        }

        var voidPointers = customTags.Where(customTag => customTag.Tag == tag
            && customTag.SameTagPosition is int position && isAtPosition(position) && IsStillBesideValue(customTag));

        foreach (var customTag in voidPointers)
        {
            customTag.Output(sw, level);
        }
    }

    /// <summary>
    /// Gets a value indicating whether anything that any record may have is under this one: a note, a citation, a
    /// multimedia object, a custom tag or a line kept as read.
    /// </summary>
    protected bool HasSubstructures => notes is { Count: > 0 } || sources is { Count: > 0 } || multimedia is { Count: > 0 }
        || customTags is { Count: > 0 } || gedcom7LinesUnderValues?.Values.Any(kept => kept.Lines.Count > 0) == true;

    /// <summary>
    /// Gets the lines kept under a value without starting a list for it, as <see cref="Gedcom7LinesUnder"/> does.
    /// </summary>
    /// <param name="name">Names the value, as the reader named it.</param>
    /// <param name="value">The value as it is now.</param>
    /// <returns>The lines, or null if there are none or the value has changed since they were read.</returns>
    internal List<GedcomCustomTag> KeptLinesUnder(string name, object value)
    {
        if (gedcom7LinesUnderValues == null || !gedcom7LinesUnderValues.TryGetValue(name, out var kept) || !Equals(kept.Value, value))
        {
            return null;
        }

        return kept.Lines;
    }
}
