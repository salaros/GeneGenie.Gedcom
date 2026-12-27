// <copyright file="GedcomNoteRecord.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// GEDCOM Note Record.
/// </summary>
/// <seealso cref="GedcomRecord" />

public class GedcomNoteRecord : GedcomRecord, IEquatable<GedcomNoteRecord>
{
    private string text;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomNoteRecord"/> class.
    /// </summary>
    public GedcomNoteRecord()
    {
        ParsedText = new StringBuilder();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomNoteRecord"/> class.
    /// </summary>
    /// <param name="database">The database to associate with this record.</param>
    public GedcomNoteRecord(GedcomDatabase database)
        : this()
    {
        Level = 0;
        Database = database;
        XRefID = database.GenerateXref("NOTE");
        Text = string.Empty;

        database.Add(XRefID, this);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the note belongs in the one structure that holds it, as a NOTE with
    /// its text in place, rather than being a note record that structures point to. The reader sets it for a NOTE
    /// with text, in a 5.5.1 or a 7.0 file; a note record, and a note created in code, are records unless this is set.
    /// The GEDCOM 7.0 writer writes an inline note as NOTE in place, and a note record as a shared note record (SNOTE).
    /// The GEDCOM 5.5.1 writer writes every note as a note record with a pointer to it, as before.
    /// </summary>
    /// <remarks>
    /// An inline note is still a record in <see cref="GedcomDatabase"/>, so the structure that holds it lists its
    /// <see cref="GedcomRecord.XRefID"/> in <see cref="GedcomRecord.Notes"/>. The 7.0 writer writes it as a shared note
    /// record after all when more than one structure points to it, or when it has a REFN, RIN or unique id, which a
    /// NOTE in place can't hold. Its change date is left out, since the holder's change date already takes it.
    /// </remarks>
    public bool IsInline { get; set; }

    /// <summary>
    /// Gets or sets the parsed text. HACK.
    /// </summary>
    public StringBuilder ParsedText { get; set; }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Note; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a note record.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "NOTE"; }
    }

    /// <summary>
    /// Gets or sets the text.
    /// </summary>
    /// <value>
    /// The text.
    /// </value>
    public string Text
    {
        get
        {
            return text;
        }

        set
        {
            if (value != text)
            {
                text = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Generates the XML.
    /// </summary>
    /// <param name="root">The root node.</param>
    public override void GenerateXML(XmlNode root)
    {
        XmlDocument doc = root.OwnerDocument;

        XmlNode node = doc.CreateElement("Note");

        XmlCDataSection data = doc.CreateCDataSection(Text);
        node.AppendChild(data);

        root.AppendChild(node);
    }

    /// <summary>
    /// Outputs this instance as a GEDCOM record.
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

        sw.Write("NOTE ");

        if (!string.IsNullOrEmpty(Text))
        {
            Util.SplitLineText(sw, Text, Level, 248);
        }

        OutputStandard(sw);

        // A 7.0 MIME, LANG and TRAN are of the text as read, so they are written only while that is unchanged.
        OutputGedcom7LinesUnder(sw, "NOTE", Text, Level + 1);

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
        var note = obj as GedcomNoteRecord;

        if (note == null)
        {
            return false;
        }

        if (!Equals(Text, note.Text))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomNoteRecord to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomNoteRecord other)
    {
        return IsEquivalentTo(other);
    }
}
