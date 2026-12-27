// <copyright file="GedcomSourceCitation.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// TODO: Doc.
/// </summary>
/// <seealso cref="GedcomRecord" />

public class GedcomSourceCitation : GedcomRecord, IEquatable<GedcomSourceCitation>, IComparable<GedcomSourceCitation>, IComparable
{
    // GEDCOM 7.0's role for one its enumeration doesn't have, which a PHRASE describes.
    private const string OtherRole = "OTHER";

    // The roles GEDCOM 5.5.1 has as codes (ROLE_IN_EVENT); it writes any other as a descriptor in brackets.
    private static readonly HashSet<string> Gedcom551Roles = new(StringComparer.OrdinalIgnoreCase) { "CHIL", "HUSB", "WIFE", "MOTH", "FATH", "SPOU" };

    private string source;

    // source citation fields
    private string page;
    private string eventType;
    private string role;
    private GedcomCertainty certainty = GedcomCertainty.Unknown;

    private GedcomDate date;
    private string text;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomSourceCitation"/> class.
    /// </summary>
    public GedcomSourceCitation()
    {
    }

    /// <summary>
    /// Gets or sets the parsed text. HACK.
    /// </summary>
    public StringBuilder ParsedText { get; set; }

    /// <summary>
    /// Gets the second and later TEXT lines read under the citation's DATA, with the lines under them, as GEDCOM
    /// 5.5.1 and 7.0 both allow any number (TEXT_FROM_SOURCE {0:M}) and <see cref="Text"/> holds the first.
    /// </summary>
    internal List<GedcomCustomTag> FurtherTexts { get; } = [];

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.SourceCitation; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a source citation.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "SOUR"; }
    }

    /// <summary>
    /// Gets or sets the source.
    /// </summary>
    /// <value>
    /// The source.
    /// </value>
    public string Source
    {
        get
        {
            return source;
        }

        set
        {
            if (value != source)
            {
                source = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the page.
    /// </summary>
    /// <value>
    /// The page.
    /// </value>
    public string Page
    {
        get
        {
            return page;
        }

        set
        {
            if (value != page)
            {
                page = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the type of the event.
    /// </summary>
    /// <value>
    /// The type of the event.
    /// </value>
    public string EventType
    {
        get
        {
            return eventType;
        }

        set
        {
            if (value != eventType)
            {
                eventType = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the role.
    /// </summary>
    /// <value>
    /// The role.
    /// </value>
    public string Role
    {
        get
        {
            return role;
        }

        set
        {
            if (value != role)
            {
                role = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the certainty.
    /// </summary>
    /// <value>
    /// The certainty.
    /// </value>
    public GedcomCertainty Certainty
    {
        get
        {
            return certainty;
        }

        set
        {
            if (value != certainty)
            {
                certainty = value;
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
    /// Gets the web addresses for the cited record, read from WWW lines under the citation's DATA, in the
    /// order read. GEDCOM 5.5.1 only has WWW in addresses, but Ancestry.com writes it here to link to the
    /// record online (issue #153). Long addresses split over CONC lines are joined back together.
    /// </summary>
    public List<string> WebAddresses { get; } = [];

    /// <summary>
    /// Gets Ancestry.com's ids for the records this citation came from, read from its _APID lines, in the
    /// order read, such as 1,62308::204854828 (issue #166). They are kept in
    /// <see cref="GedcomRecord.CustomTags"/>, so add or remove one there.
    /// </summary>
    public IReadOnlyList<string> AncestryRecordIds
    {
        get { return CustomTags.Where(tag => tag.Tag == "_APID").Select(tag => tag.Value).ToList(); }
    }

    /// <summary>
    /// Deletes this instance.
    /// </summary>
    public override void Delete()
    {
        base.Delete();

        GedcomSourceRecord source = (GedcomSourceRecord)Database[Source];

        source.Citations.Remove(this);

        source.Delete();
    }

    /// <summary>
    /// Generates the XML.
    /// </summary>
    /// <param name="root">The root node.</param>
    public override void GenerateXML(XmlNode root)
    {
        XmlDocument doc = root.OwnerDocument;

        XmlNode node = doc.CreateElement("Citation");
        XmlAttribute attr;

        if (!string.IsNullOrEmpty(Source))
        {
            GedcomSourceRecord source = Database[Source] as GedcomSourceRecord;
            if (source != null)
            {
                XmlNode sourceNode = doc.CreateElement("Source");

                XmlNode linkNode = doc.CreateElement("Link");

                attr = doc.CreateAttribute("Target");
                attr.Value = "SourceRec";
                linkNode.Attributes.Append(attr);

                attr = doc.CreateAttribute("Ref");
                attr.Value = Source;
                linkNode.Attributes.Append(attr);

                sourceNode.AppendChild(linkNode);

                node.AppendChild(sourceNode);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Pointer to non existent source");
            }

            if (!string.IsNullOrEmpty(Page))
            {
                XmlNode whereNode = doc.CreateElement("WhereInSource");
                whereNode.AppendChild(doc.CreateTextNode(Page));

                node.AppendChild(whereNode);
            }

            if (Date != null)
            {
                XmlNode whenNode = doc.CreateElement("WhenRecorded");
                whenNode.AppendChild(doc.CreateTextNode(Date.DateString));
            }

            // TODO: output source citation fields
            //   Caption,     element
            //   Extract,    element
            GenerateNoteXML(node);
        }

        root.AppendChild(node);
    }

    /// <summary>
    /// Outputs this source citation as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        sw.Write(Environment.NewLine);
        sw.Write(Level.ToString());
        sw.Write(" SOUR ");

        // should always have a Source, but check anyway
        if (!string.IsNullOrEmpty(Source))
        {
            sw.Write("@");
            sw.Write(Source);
            sw.Write("@");
        }

        OutputStandard(sw);

        string levelPlusOne = null;
        string levelPlusTwo = null;

        if (!string.IsNullOrEmpty(Page))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" PAGE ");

            // Every at sign doubled, and a line break, which 7.0 allows here, written as a CONT line.
            Util.SplitLineText(sw, Page, Level + 1, int.MaxValue);
            OutputGedcom7LinesUnder(sw, "PAGE", Page, Level + 2);
        }

        if (!string.IsNullOrEmpty(EventType))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" EVEN ");
            sw.Write(Util.LineText(EventType, Level + 1));
            OutputGedcom7LinesUnder(sw, "EVEN", EventType, Level + 2);

            if (!string.IsNullOrEmpty(Role))
            {
                if (levelPlusTwo == null)
                {
                    levelPlusTwo = (Level + 2).ToString();
                }

                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" ROLE ");
                sw.Write(Util.LineText(IsGedcom7DataForGedcom551(sw) ? Gedcom551Role(Role, KeptLinesUnder("ROLE", Role)) : Role, Level + 2));
                OutputGedcom7LinesUnder(sw, "ROLE", Role, Level + 3);
            }
        }

        if (Date != null || !string.IsNullOrEmpty(Text) || FurtherTexts.Count > 0 || WebAddresses.Count > 0 || KeptLinesUnder("DATA", null)?.Count > 0)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" DATA ");

            if (Date != null)
            {
                Date.Output(sw);
            }

            if (!string.IsNullOrEmpty(Text))
            {
                if (levelPlusTwo == null)
                {
                    levelPlusTwo = (Level + 2).ToString();
                }

                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" TEXT ");

                Util.SplitLineText(sw, Text, Level + 2, 248);
                OutputGedcom7LinesUnder(sw, "TEXT", Text, Level + 3);
            }

            foreach (var furtherText in FurtherTexts)
            {
                furtherText.Output(sw, Level + 2);
            }

            foreach (var webAddress in WebAddresses)
            {
                sw.Write(Environment.NewLine);
                sw.Write((Level + 2).ToString());
                sw.Write(" WWW ");

                Util.SplitLineText(sw, webAddress, Level + 2, 248);
            }

            OutputGedcom7LinesUnder(sw, "DATA", null, Level + 2);
        }

        if (Certainty != GedcomCertainty.Unknown)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" QUAY ");
            sw.Write(((int)Certainty).ToString());
        }

        // A 7.0 QUAY with an extension value, such as QUAY _HIGH, while Certainty is still unknown.
        OutputGedcom7LinesUnder(sw, ExtensionValueName("QUAY"), Certainty, Level + 1);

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
        return CompareTo(obj as GedcomSourceCitation) == 0;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomSourceCitation to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomSourceCitation other)
    {
        return IsEquivalentTo(other);
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The object to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public override bool Equals(object obj)
    {
        return IsEquivalentTo(obj);
    }

    /// <summary>
    /// Compares another source citation to the current instance.
    /// </summary>
    /// <param name="citation">A citation.</param>
    /// <returns>
    /// &lt;0 if this citation precedes the other in the sort order;
    /// &gt;0 if the other citation precedes this one;
    /// 0 if the citations are equal.
    /// </returns>
    public int CompareTo(GedcomSourceCitation citation)
    {
        if (citation == null)
        {
            return 1;
        }

        var compare = Certainty.CompareTo(citation.Certainty);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Date, citation.Date);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(EventType, citation.EventType);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Page, citation.Page);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Role, citation.Role);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericComparer.SafeCompareOrder(Text, citation.Text);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericListComparer.CompareListOrder(WebAddresses, citation.WebAddresses);
        if (compare != 0)
        {
            return compare;
        }

        return compare;
    }

    /// <summary>
    /// Compares another object to the current instance.
    /// </summary>
    /// <param name="obj">A citation.</param>
    /// <returns>
    /// &lt;0 if this object precedes the other in the sort order;
    /// &gt;0 if the other object precedes this one;
    /// 0 if the objects are equal.
    /// </returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomSourceCitation);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            Certainty,
            Date,
            EventType,
            Page,
            Role,
            Text,
        }.GetHashCode();
    }

    /// <summary>
    /// Gets GEDCOM 5.5.1's ROLE_IN_EVENT for a GEDCOM 7.0 file's role: one 5.5.1 has as a code as it is, and any other
    /// 7.0 role as a descriptor in brackets, which is OTHER's PHRASE or else the role in words. Another value, such as an
    /// extension tag, is written as it is.
    /// </summary>
    /// <param name="gedcom7Role">The 7.0 role, such as GODP.</param>
    /// <param name="linesUnderRole">The lines under the role, or null if there are none.</param>
    /// <returns>The 5.5.1 role, such as (Godparent).</returns>
    internal static string Gedcom551Role(string gedcom7Role, List<GedcomCustomTag> linesUnderRole)
    {
        var role = gedcom7Role.Trim();

        if (Gedcom551Roles.Contains(role))
        {
            return gedcom7Role;
        }

        var phrase = string.Equals(role, OtherRole, StringComparison.OrdinalIgnoreCase)
            ? linesUnderRole?.FirstOrDefault(line => line.Tag == "PHRASE")?.Text
            : null;
        var descriptor = Util.OnOneLine(phrase) ?? Parser.Gedcom7Enumerations.RoleInWords(role);

        return descriptor == null ? gedcom7Role : $"({descriptor})";
    }
}
