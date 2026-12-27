// <copyright file="GedcomFamilyRecord.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// Defines a family, consisting of husband/wife and children, and
/// family events.
/// </summary>

public class GedcomFamilyRecord : GedcomRecord, IEquatable<GedcomFamilyRecord>
{
    private GedcomRecordList<GedcomFamilyEvent> events;

    private string husband;
    private string wife;

    private GedcomRecordList<string> children;

    // not just _Children.Count, may be unknown children
    private int numberOfChildren;

    private GedcomRecordList<string> submitterRecords;

    private GedcomRecordList<GedcomAssociation> associations;

    private GedcomRecordList<GedcomSpouseSealingRecord> spouseSealings;

    private MarriageStartStatus startStatus;

    // only used during parsing
    private Dictionary<string, PedigreeLinkageType> linkageTypes;
    private Dictionary<string, PedigreeLinkageType> husbLinkageTypes;
    private Dictionary<string, PedigreeLinkageType> wifeLinkageTypes;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomFamilyRecord"/> class.
    /// </summary>
    public GedcomFamilyRecord()
    {
        events = new GedcomRecordList<GedcomFamilyEvent>();
        events.CollectionChanged += ListChanged;
        children = new GedcomRecordList<string>();
        children.CollectionChanged += ListChanged;

        startStatus = MarriageStartStatus.Unknown;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomFamilyRecord" /> class.
    /// </summary>
    /// <param name="database">The database to associate with this record.</param>
    /// <param name="indi1">The first individual.</param>
    /// <param name="indi2">The second individual.</param>
    public GedcomFamilyRecord(GedcomDatabase database, GedcomIndividualRecord indi1, GedcomIndividualRecord indi2)
        : this()
    {
        Level = 0;
        Database = database;
        XRefID = database.GenerateXref("FAM");

        if (indi1 != null)
        {
            GedcomFamilyLink link = new GedcomFamilyLink();
            link.Database = database;
            link.Family = XRefID;
            link.Individual = indi1.XRefID;
            indi1.SpouseIn.Add(link);

            if (indi2 != null)
            {
                link = new GedcomFamilyLink();
                link.Database = database;
                link.Family = XRefID;
                link.Individual = indi2.XRefID;
                indi2.SpouseIn.Add(link);
            }

            switch (indi1.Sex)
            {
                case GedcomSex.Female:
                    Wife = indi1.XRefID;
                    if (indi2 != null)
                    {
                        Husband = indi2.XRefID;
                    }

                    break;
                default:
                    // got to put some where if not male or female,
                    // go with same as male
                    Husband = indi1.XRefID;
                    if (indi2 != null)
                    {
                        Wife = indi2.XRefID;
                    }

                    break;
            }
        }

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
        get { return GedcomRecordType.Family; }
    }

    /// <summary>
    /// Gets the gedcom tag for a family record.
    /// </summary>
    /// <value>
    /// The gedcom tag for a family record.
    /// </value>
    public override string GedcomTag
    {
        get { return "FAM"; }
    }

    /// <summary>
    /// Gets the family events.
    /// </summary>
    /// <value>
    /// The family events.
    /// </value>
    public GedcomRecordList<GedcomFamilyEvent> Events
    {
        get { return events; }
    }

    /// <summary>
    /// Gets or sets the husband.
    /// </summary>
    /// <value>
    /// The husband.
    /// </value>
    public string Husband
    {
        get
        {
            return husband;
        }

        set
        {
            if (value != husband)
            {
                husband = value;
                RemovePartnerLines(value);
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the wife.
    /// </summary>
    /// <value>
    /// The wife.
    /// </value>
    public string Wife
    {
        get
        {
            return wife;
        }

        set
        {
            if (value != wife)
            {
                wife = value;
                RemovePartnerLines(value);
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the children.
    /// </summary>
    /// <value>
    /// The children.
    /// </value>
    public GedcomRecordList<string> Children
    {
        get { return children; }
    }

    /// <summary>
    /// The name the NCHI lines are kept under that were read before <see cref="NumberOfChildren"/> and that it, being 0
    /// when it is unset, can't hold.
    /// </summary>
    internal const string UnreadNumberOfChildren = "NCHI as read";

    /// <summary>
    /// Gets the NCHI lines read after the one <see cref="NumberOfChildren"/> holds, with the lines under them. GEDCOM 7.0
    /// allows a family any number.
    /// </summary>
    internal List<GedcomCustomTag> FurtherNumbersOfChildren { get; } = [];

    /// <summary>
    /// Gets or sets the number of children.
    /// </summary>
    /// <value>
    /// The number of children.
    /// </value>
    public int NumberOfChildren
    {
        get
        {
            return numberOfChildren;
        }

        set
        {
            if (value != numberOfChildren)
            {
                numberOfChildren = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the submitter records.
    /// </summary>
    /// <value>
    /// The submitter records.
    /// </value>
    public GedcomRecordList<string> SubmitterRecords
    {
        get
        {
            if (submitterRecords == null)
            {
                submitterRecords = new GedcomRecordList<string>();
                submitterRecords.CollectionChanged += ListChanged;
            }

            return submitterRecords;
        }
    }

    /// <summary>
    /// Gets the family's associations to people outside it, such as the witnesses of a marriage. GEDCOM 7.0 allows
    /// these on a family; 5.5.1 doesn't, so the 5.5.1 writer leaves them out.
    /// </summary>
    /// <value>
    /// The associations.
    /// </value>
    public GedcomRecordList<GedcomAssociation> Associations
    {
        get
        {
            if (associations == null)
            {
                associations = new GedcomRecordList<GedcomAssociation>();
                associations.CollectionChanged += ListChanged;
            }

            return associations;
        }
    }

    // Util properties to get marriage event

    /// <summary>
    /// Gets the family's marriage, so it can be read without searching <see cref="Events"/>. This is the
    /// first MARR event. A family without one falls back to its first civil marriage
    /// (<see cref="GedcomEventType.MRCI"/>), which MacFamilyTree often writes as a family's only marriage
    /// (issue #188).
    /// </summary>
    /// <value>
    /// The first marriage event, or the first civil marriage if there is none, or <c>null</c> if the
    /// family has neither.
    /// </value>
    public GedcomFamilyEvent Marriage
    {
        get
        {
            GedcomFamilyEvent civilMarriage = null;

            foreach (GedcomFamilyEvent e in events)
            {
                if (e.EventType == GedcomEventType.MARR)
                {
                    return e;
                }

                if (e.EventType == GedcomEventType.MRCI && civilMarriage == null)
                {
                    civilMarriage = e;
                }
            }

            return civilMarriage;
        }
    }

    /// <summary>
    /// Gets the family's divorce (the GEDCOM DIV event), if it has one, so it can be read in the same way
    /// as <see cref="Marriage"/> without searching <see cref="Events"/>.
    /// </summary>
    /// <value>
    /// The first divorce event, or <c>null</c> if the family has none.
    /// </value>
    public GedcomFamilyEvent Divorce
    {
        get
        {
            return events.FirstOrDefault(familyEvent => familyEvent.EventType == GedcomEventType.DIV);
        }
    }

    /// <summary>
    /// Gets or sets the start status.
    /// </summary>
    /// <value>
    /// The start status.
    /// </value>
    public MarriageStartStatus StartStatus
    {
        get
        {
            return startStatus;
        }

        set
        {
            if (value != startStatus)
            {
                startStatus = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the family's last LDS spouse sealing, or null if it has none.
    /// </summary>
    /// <remarks>
    /// A family can have more than one sealing; <see cref="SpouseSealings"/> holds them all, in order. This property
    /// is the last of them, as it was when only the last sealing read was kept. Setting it replaces them all with the
    /// one given, or removes them all when it is null.
    /// </remarks>
    public GedcomSpouseSealingRecord SpouseSealing
    {
        get
        {
            return spouseSealings?.LastOrDefault();
        }

        set
        {
            if (value == SpouseSealing && (spouseSealings?.Count ?? 0) <= 1)
            {
                return;
            }

            SpouseSealings.Clear();

            if (value != null)
            {
                SpouseSealings.Add(value);
            }
        }
    }

    /// <summary>
    /// Gets the family's LDS spouse sealings, in the order they were read or added. GEDCOM 5.5.1 and 7.0 both allow a
    /// family more than one, such as a sealing that was cancelled and done again, and both writers write each one.
    /// </summary>
    public GedcomRecordList<GedcomSpouseSealingRecord> SpouseSealings
    {
        get
        {
            if (spouseSealings == null)
            {
                spouseSealings = new GedcomRecordList<GedcomSpouseSealingRecord>();
                spouseSealings.CollectionChanged += ListChanged;
            }

            return spouseSealings;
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
            foreach (GedcomFamilyEvent famEvent in Events)
            {
                childChangeDate = famEvent.ChangeDate;
                if (childChangeDate != null && realChangeDate != null && childChangeDate > realChangeDate)
                {
                    realChangeDate = childChangeDate;
                }
            }

            foreach (GedcomAssociation association in Associations)
            {
                childChangeDate = association.ChangeDate;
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
    /// Deletes this instance.
    /// </summary>
    public override void Delete()
    {
        base.Delete();

        if (events != null && RefCount == 0)
        {
            foreach (GedcomEvent ev in events)
            {
                ev.Delete();
            }
        }

        if (associations != null && RefCount == 0)
        {
            foreach (GedcomAssociation association in associations)
            {
                association.Delete();
            }
        }
    }

    /// <summary>
    /// Add a new family event for a given event type.
    /// </summary>
    /// <param name="type">The event type.</param>
    /// <returns>
    /// The new family event based on the given event type.
    /// </returns>
    public GedcomFamilyEvent AddNewEvent(GedcomEventType type)
    {
        GedcomFamilyEvent familyEvent = new GedcomFamilyEvent();
        familyEvent.EventType = type;
        familyEvent.Level = Level + 1;
        familyEvent.FamRecord = this;

        Events.Add(familyEvent);

        return familyEvent;
    }

    /// <summary>
    /// Add a child.
    /// </summary>
    /// <param name="indi">The child.</param>
    /// <returns>
    /// Returns True if a new child record is added; otherwise False.
    /// </returns>
    public bool AddChild(GedcomIndividualRecord indi)
    {
        bool added = false;

        if (indi != null && !Children.Contains(indi.XRefID))
        {
            if (string.IsNullOrEmpty(XRefID))
            {
                XRefID = Database.GenerateXref("FAM");
                Database.Add(XRefID, this);
            }

            if (!indi.ChildInFamily(XRefID))
            {
                GedcomFamilyLink link = new GedcomFamilyLink();
                link.Database = Database;
                link.Family = XRefID;
                link.Individual = indi.XRefID;
                link.Level = 1;
                indi.ChildIn.Add(link);
            }

            Children.Add(indi.XRefID);

            added = true;
        }

        return added;
    }

    /// <summary>
    /// Add a new child.
    /// </summary>
    /// <returns>
    /// The child's record.
    /// </returns>
    public GedcomIndividualRecord AddNewChild()
    {
        GedcomIndividualRecord husband = null;
        GedcomIndividualRecord wife = null;

        if (!string.IsNullOrEmpty(this.husband))
        {
            husband = Database[this.husband] as GedcomIndividualRecord;
        }

        if (!string.IsNullOrEmpty(this.wife))
        {
            wife = Database[this.wife] as GedcomIndividualRecord;
        }

        string surname = "unknown";

        if (husband != null)
        {
            GedcomName husbandName = husband.GetName();
            if (husbandName != null)
            {
                surname = husbandName.Surname;
            }
        }
        else if (wife != null)
        {
            GedcomName wifeName = wife.GetName();
            if (wifeName != null)
            {
                surname = wifeName.Surname;
            }
        }

        GedcomIndividualRecord indi = new GedcomIndividualRecord(Database, surname);

        // don't care about failure here, won't happen as indi isn't null
        // and they aren't already in the family
        AddChild(indi);

        return indi;
    }

    /// <summary>
    /// Remove a child.
    /// </summary>
    /// <param name="child">The child.</param>
    public void RemoveChild(GedcomIndividualRecord child)
    {
        Children.Remove(child.XRefID);

        GedcomFamilyLink link;
        if (child.ChildInFamily(XRefID, out link))
        {
            child.ChildIn.Remove(link);
        }

        // A birth, christening or adoption that names this family says the person is its child too.
        foreach (var childEvent in child.Events.Where(childEvent => childEvent.Famc == XRefID))
        {
            childEvent.Famc = null;
        }
    }

    /// <summary>
    /// Changes the husband.
    /// </summary>
    /// <param name="indi">The husband.</param>
    public void ChangeHusband(GedcomIndividualRecord indi)
    {
        GedcomIndividualRecord husband = null;
        GedcomIndividualRecord wife = null;

        if (!string.IsNullOrEmpty(this.husband))
        {
            husband = Database[this.husband] as GedcomIndividualRecord;
        }

        if (!string.IsNullOrEmpty(this.wife))
        {
            wife = Database[this.wife] as GedcomIndividualRecord;
        }

        if (string.IsNullOrEmpty(XRefID))
        {
            XRefID = Database.GenerateXref("FAM");
            Database.Add(XRefID, this);
        }

        if (husband != null)
        {
            GedcomFamilyLink link;
            if (husband.SpouseInFamily(XRefID, out link))
            {
                husband.SpouseIn.Remove(link);
            }
        }

        husband = indi;
        this.husband = string.Empty;
        RemovePartnerLines(indi?.XRefID);

        if (husband != null)
        {
            this.husband = husband.XRefID;

            if (!husband.SpouseInFamily(XRefID))
            {
                GedcomFamilyLink link = new GedcomFamilyLink();
                link.Database = Database;
                link.Family = XRefID;
                link.Individual = this.husband;
                husband.SpouseIn.Add(link);
            }
        }

        if (wife != null)
        {
            this.wife = wife.XRefID;

            if (!wife.SpouseInFamily(XRefID))
            {
                GedcomFamilyLink link = new GedcomFamilyLink();
                link.Database = Database;
                link.Family = XRefID;
                link.Individual = this.wife;
                wife.SpouseIn.Add(link);
            }
        }
    }

    /// <summary>
    /// Changes the wife.
    /// </summary>
    /// <param name="indi">The wife.</param>
    public void ChangeWife(GedcomIndividualRecord indi)
    {
        GedcomIndividualRecord husband = null;
        GedcomIndividualRecord wife = null;

        if (!string.IsNullOrEmpty(this.husband))
        {
            husband = Database[this.husband] as GedcomIndividualRecord;
        }

        if (!string.IsNullOrEmpty(this.wife))
        {
            wife = Database[this.wife] as GedcomIndividualRecord;
        }

        if (string.IsNullOrEmpty(XRefID))
        {
            XRefID = Database.GenerateXref("FAM");
            Database.Add(XRefID, this);
        }

        if (wife != null)
        {
            GedcomFamilyLink link;
            if (wife.SpouseInFamily(XRefID, out link))
            {
                wife.SpouseIn.Remove(link);
            }
        }

        wife = indi;
        this.wife = string.Empty;
        RemovePartnerLines(indi?.XRefID);

        if (husband != null)
        {
            this.husband = husband.XRefID;

            if (!husband.SpouseInFamily(XRefID))
            {
                GedcomFamilyLink link = new GedcomFamilyLink();
                link.Database = Database;
                link.Family = XRefID;
                link.Individual = this.husband;
                husband.SpouseIn.Add(link);
            }
        }

        if (wife != null)
        {
            this.wife = wife.XRefID;

            if (!wife.SpouseInFamily(XRefID))
            {
                GedcomFamilyLink link = new GedcomFamilyLink();
                link.Database = Database;
                link.Family = XRefID;
                link.Individual = this.wife;
                wife.SpouseIn.Add(link);
            }
        }
    }

    /// <summary>
    /// Removes the husband.
    /// </summary>
    /// <param name="indi">The husband.</param>
    public void RemoveHusband(GedcomIndividualRecord indi)
    {
        GedcomFamilyLink link;

        if (husband == indi.XRefID)
        {
            husband = string.Empty;
        }

        RemovePartnerLines(indi.XRefID);

        if (indi.SpouseInFamily(XRefID, out link))
        {
            indi.SpouseIn.Remove(link);
        }
    }

    /// <summary>
    /// Removes the wife.
    /// </summary>
    /// <param name="indi">The wife.</param>
    public void RemoveWife(GedcomIndividualRecord indi)
    {
        GedcomFamilyLink link;

        if (wife == indi.XRefID)
        {
            wife = string.Empty;
        }

        RemovePartnerLines(indi.XRefID);

        if (indi.SpouseInFamily(XRefID, out link))
        {
            indi.SpouseIn.Remove(link);
        }
    }

    /// <summary>
    /// Clears the linkage types.
    /// </summary>
    public void ClearLinkageTypes()
    {
        if (linkageTypes != null)
        {
            linkageTypes.Clear();
            linkageTypes = null;
        }

        if (husbLinkageTypes != null)
        {
            husbLinkageTypes.Clear();
            husbLinkageTypes = null;
        }

        if (wifeLinkageTypes != null)
        {
            wifeLinkageTypes.Clear();
            wifeLinkageTypes = null;
        }
    }

    /// <summary>
    /// Sets the type of the linkage.
    /// </summary>
    /// <param name="childXrefID">The child xref identifier.</param>
    /// <param name="type">The pedigree linkage type.</param>
    public void SetLinkageType(string childXrefID, PedigreeLinkageType type)
    {
        SetLinkageType(childXrefID, type, GedcomAdoptionType.HusbandAndWife);
    }

    /// <summary>
    /// Sets the type of the linkage.
    /// </summary>
    /// <param name="childXrefID">The child xref identifier.</param>
    /// <param name="type">The pedigree linkage type.</param>
    /// <param name="to">The adoption type.</param>
    public void SetLinkageType(string childXrefID, PedigreeLinkageType type, GedcomAdoptionType to)
    {
        Dictionary<string, PedigreeLinkageType> dict;

        switch (to)
        {
            case GedcomAdoptionType.Husband:
                if (husbLinkageTypes == null)
                {
                    husbLinkageTypes = new Dictionary<string, PedigreeLinkageType>();
                }

                dict = husbLinkageTypes;
                break;
            case GedcomAdoptionType.Wife:
                if (wifeLinkageTypes == null)
                {
                    wifeLinkageTypes = new Dictionary<string, PedigreeLinkageType>();
                }

                dict = wifeLinkageTypes;
                break;
            case GedcomAdoptionType.HusbandAndWife:
            default:
                if (linkageTypes == null)
                {
                    linkageTypes = new Dictionary<string, PedigreeLinkageType>();
                }

                dict = linkageTypes;
                break;
        }

        if (dict.ContainsKey(childXrefID))
        {
            dict[childXrefID] = type;
        }
        else
        {
            dict.Add(childXrefID, type);
        }
    }

    /// <summary>
    /// Gets the type of the husband linkage.
    /// </summary>
    /// <param name="childXrefID">The child xref identifier.</param>
    /// <returns>
    /// Pedigree linkage type for husband.
    /// </returns>
    public PedigreeLinkageType GetHusbandLinkageType(string childXrefID)
    {
        PedigreeLinkageType ret = PedigreeLinkageType.Unknown;

        if (husbLinkageTypes != null && husbLinkageTypes.ContainsKey(childXrefID))
        {
            ret = husbLinkageTypes[childXrefID];
        }
        else
        {
            var child = Database[childXrefID] as GedcomIndividualRecord;
            if (child != null)
            {
                GedcomFamilyLink link = null;
                if (child.ChildInFamily(XrefId, out link))
                {
                    ret = link.FatherPedigree;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Child " + childXrefID + " is not in family " +
                                                       XrefId + " in GetLinkageType");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Attempt to GetLinkageType of unknown child " +
                                                   childXrefID + " in " + XrefId);
            }
        }

        return ret;
    }

    /// <summary>
    /// Gets the type of the wife linkage.
    /// </summary>
    /// <param name="childXrefID">The child xref identifier.</param>
    /// <returns>
    /// Pedigree linkage type for wife.
    /// </returns>
    public PedigreeLinkageType GetWifeLinkageType(string childXrefID)
    {
        PedigreeLinkageType ret = PedigreeLinkageType.Unknown;

        if (wifeLinkageTypes != null && wifeLinkageTypes.ContainsKey(childXrefID))
        {
            ret = wifeLinkageTypes[childXrefID];
        }
        else
        {
            var child = Database[childXrefID] as GedcomIndividualRecord;
            if (child != null)
            {
                GedcomFamilyLink link = null;
                if (child.ChildInFamily(XrefId, out link))
                {
                    ret = link.MotherPedigree;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Child " + childXrefID + " is not in family " +
                                                       XrefId + " in GetLinkageType");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Attempt to GetLinkageType of unknown child " +
                                                   childXrefID + " in " + XrefId);
            }
        }

        return ret;
    }

    /// <summary>
    /// Gets the type of the linkage.
    /// </summary>
    /// <param name="childXrefID">The child xref identifier.</param>
    /// <returns>
    /// Pedigree linkage type.
    /// </returns>
    public PedigreeLinkageType GetLinkageType(string childXrefID)
    {
        PedigreeLinkageType ret = PedigreeLinkageType.Unknown;

        if (linkageTypes != null && linkageTypes.ContainsKey(childXrefID))
        {
            ret = linkageTypes[childXrefID];
        }
        else
        {
            var child = Database[childXrefID] as GedcomIndividualRecord;
            if (child != null)
            {
                GedcomFamilyLink link = null;
                if (child.ChildInFamily(XrefId, out link))
                {
                    ret = link.Pedigree;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Child " + childXrefID + " is not in family " +
                                                       XrefId + " in GetLinkageType");
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Attempt to GetLinkageType of unknown child " +
                                                   childXrefID + " in " + XrefId);
            }
        }

        return ret;
    }

    /// <summary>
    /// Generates the XML.
    /// </summary>
    /// <param name="root">The root node.</param>
    public override void GenerateXML(XmlNode root)
    {
        XmlDocument doc = root.OwnerDocument;

        XmlNode node;
        XmlAttribute attr;

        XmlNode famNode = doc.CreateElement("FamilyRec");
        attr = doc.CreateAttribute("Id");
        attr.Value = XRefID;
        famNode.Attributes.Append(attr);

        if (!string.IsNullOrEmpty(Husband))
        {
            GedcomIndividualRecord husb = Database[Husband] as GedcomIndividualRecord;
            if (husb != null)
            {
                node = doc.CreateElement("HusbFath");

                XmlNode linkNode = doc.CreateElement("Link");

                attr = doc.CreateAttribute("Target");
                attr.Value = "IndividualRec";
                linkNode.Attributes.Append(attr);

                attr = doc.CreateAttribute("Ref");
                attr.Value = Husband;
                linkNode.Attributes.Append(attr);

                node.AppendChild(linkNode);

                famNode.AppendChild(node);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Pointer to non existent husband");
            }
        }

        if (!string.IsNullOrEmpty(Wife))
        {
            GedcomIndividualRecord wife = Database[Wife] as GedcomIndividualRecord;
            if (wife != null)
            {
                node = doc.CreateElement("WifeMoth");

                XmlNode linkNode = doc.CreateElement("Link");

                attr = doc.CreateAttribute("Target");
                attr.Value = "IndividualRec";
                linkNode.Attributes.Append(attr);

                attr = doc.CreateAttribute("Ref");
                attr.Value = Wife;
                linkNode.Attributes.Append(attr);

                node.AppendChild(linkNode);

                famNode.AppendChild(node);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Pointer to non existent wife");
            }
        }

        foreach (string child in Children)
        {
            GedcomIndividualRecord indi = Database[child] as GedcomIndividualRecord;
            if (indi != null)
            {
                node = doc.CreateElement("Child");

                XmlNode linkNode = doc.CreateElement("Link");

                attr = doc.CreateAttribute("Target");
                attr.Value = "IndividualRec";
                linkNode.Attributes.Append(attr);

                attr = doc.CreateAttribute("Ref");
                attr.Value = child;
                linkNode.Attributes.Append(attr);

                node.AppendChild(linkNode);

                // TODO: add in <ChildNbr>
                GedcomFamilyLink link = null;

                if (indi.ChildInFamily(XRefID, out link))
                {
                    XmlNode relNode = doc.CreateElement("RelToFath");
                    string relType = string.Empty;
                    switch (link.FatherPedigree)
                    {
                        case PedigreeLinkageType.Adopted:
                            relType = "adopted";
                            break;
                        case PedigreeLinkageType.Birth:
                            relType = "birth";
                            break;
                        case PedigreeLinkageType.Foster:
                            relType = "foster";
                            break;
                        case PedigreeLinkageType.Sealing:
                            relType = "sealing";
                            break;
                        default:
                            relType = "unknown";
                            break;
                    }

                    relNode.AppendChild(doc.CreateTextNode(relType));

                    relNode = doc.CreateElement("RelToMoth");
                    relType = string.Empty;
                    switch (link.MotherPedigree)
                    {
                        case PedigreeLinkageType.Adopted:
                            relType = "adopted";
                            break;
                        case PedigreeLinkageType.Birth:
                            relType = "birth";
                            break;
                        case PedigreeLinkageType.Foster:
                            relType = "foster";
                            break;
                        case PedigreeLinkageType.Sealing:
                            relType = "sealing";
                            break;
                        default:
                            relType = "unknown";
                            break;
                    }

                    relNode.AppendChild(doc.CreateTextNode(relType));
                }

                famNode.AppendChild(node);
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Pointer to non existent child");
            }
        }

        XmlNode basedOnNode = doc.CreateElement("BasedOn");

        foreach (GedcomFamilyEvent famEvent in Events)
        {
            node = doc.CreateElement("Event");

            XmlNode linkNode = doc.CreateElement("Link");

            attr = doc.CreateAttribute("Target");
            attr.Value = "EventRec";
            linkNode.Attributes.Append(attr);

            attr = doc.CreateAttribute("Ref");
            attr.Value = famEvent.EventXRefID;
            linkNode.Attributes.Append(attr);

            node.AppendChild(linkNode);

            basedOnNode.AppendChild(node);
        }

        famNode.AppendChild(basedOnNode);

        GenerateNoteXML(famNode);
        GenerateCitationsXML(famNode);
        GenerateMultimediaXML(famNode);

        GenerateChangeDateXML(famNode);

        root.AppendChild(famNode);
    }

    /// <summary>
    /// Gets the lines read under each child's CHIL that give the child's pedigree with one parent, such as Family Tree
    /// Maker's <c>_FREL Adopted</c>, by the child's id. Once the whole file is read, those of the children in it are kept with
    /// the pedigree they gave.
    /// </summary>
    internal Dictionary<string, List<GedcomCustomTag>> ParentPedigreeLines { get; } = [];

    /// <summary>
    /// Names, for <see cref="GedcomRecord.Gedcom7LinesUnder"/>, the lines that give a child's pedigree with one parent.
    /// </summary>
    /// <param name="child">The child's id.</param>
    /// <returns>The name.</returns>
    internal static string ParentPedigreeName(string child)
    {
        return $"CHIL {child} parent pedigree";
    }

    /// <summary>
    /// Gets a value indicating whether nobody is left in the family, not even a second HUSB or WIFE kept as read.
    /// </summary>
    internal bool HasNobody => string.IsNullOrEmpty(Husband) && string.IsNullOrEmpty(Wife) && Children.Count == 0
        && !CustomTags.Exists(IsPartnerLine);

    /// <summary>
    /// Leaves out the second HUSB or WIFE line kept for a person who no longer belongs there, as the person was given a place
    /// of their own in the family or was removed from it.
    /// </summary>
    /// <param name="person">The person's id.</param>
    internal void RemovePartnerLines(string person)
    {
        if (Database?.Loading != true)
        {
            CustomTags.RemoveAll(line => IsPartnerLine(line) && line.Value == person);
        }
    }

    /// <summary>
    /// Makes the family's only partner the husband instead of the wife, or the other way round, with the lines kept under
    /// the pointer to them.
    /// </summary>
    /// <param name="isHusband">Whether the partner becomes the husband.</param>
    internal void MoveLonePartner(bool isHusband)
    {
        var (from, to) = isHusband ? ("WIFE", "HUSB") : ("HUSB", "WIFE");
        var person = isHusband ? Wife : Husband;
        var linesUnder = KeptLinesUnder(from, person);

        if (isHusband)
        {
            Husband = person;
            Wife = null;
        }
        else
        {
            Wife = person;
            Husband = null;
        }

        if (linesUnder != null)
        {
            Gedcom7LinesUnder(to, person).AddRange(linesUnder);
            linesUnder.Clear();
        }
    }

    /// <summary>
    /// Checks whether a line is a second HUSB or WIFE that points to a person, whom changing the first doesn't remove.
    /// </summary>
    /// <param name="line">The line, kept as read.</param>
    /// <returns>True if it is.</returns>
    internal static bool IsPartnerLine(GedcomCustomTag line)
    {
        return line is { IsPointer: true, Tag: "HUSB" or "WIFE" } && line.Value != Parser.GedcomParser.VoidXref;
    }

    // Family Tree Maker's _FREL and _MREL for a child whose pedigree differs between the parents. Every other pedigree goes on
    // the child's FAMC line as standard PEDI. Both are written, so the natural parent isn't lost when the file is read back.
    private void OutputParentPedigrees(TextWriter sw, string child, GedcomFamilyLink link)
    {
        var linesRead = KeptLinesUnder(ParentPedigreeName(child), link.ParentPedigrees);

        if (linesRead?.Count > 0)
        {
            OutputGedcom7LinesUnder(sw, ParentPedigreeName(child), link.ParentPedigrees, Level + 2);
            return;
        }

        var isAsRead = linesRead != null;
        var (father, mother) = link.Pedigree switch
        {
            PedigreeLinkageType.FatherAdopted => (PedigreeLinkageType.Adopted, PedigreeLinkageType.Birth),
            PedigreeLinkageType.MotherAdopted => (PedigreeLinkageType.Birth, PedigreeLinkageType.Adopted),

            // The PEDI on the child's own FAMC line says it for both.
            _ when isAsRead || (link.FatherPedigree == link.MotherPedigree && link.Pedigree != PedigreeLinkageType.Unknown) => (PedigreeLinkageType.Unknown, PedigreeLinkageType.Unknown),
            _ => (link.FatherPedigree, link.MotherPedigree),
        };

        OutputParentPedigree(sw, "_FREL", father);
        OutputParentPedigree(sw, "_MREL", mother);
    }

    private void OutputParentPedigree(TextWriter sw, string tag, PedigreeLinkageType pedigree)
    {
        var word = pedigree switch
        {
            PedigreeLinkageType.Adopted => "Adopted",
            PedigreeLinkageType.Birth => "Natural",
            _ => null,
        };

        if (word != null)
        {
            sw.Write(Environment.NewLine);
            sw.Write($"{Level + 2} {tag} {word}");
        }
    }

    /// <summary>
    /// Output GEDCOM format for this instance.
    /// </summary>
    /// <param name="sw">Where to output the data to.</param>
    public override void Output(TextWriter sw)
    {
        base.Output(sw);

        string levelPlusOne = (Level + 1).ToString();

        if (RestrictionNotice != GedcomRestrictionNotice.None)
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" RESN ");
            sw.Write(RestrictionNoticeList(sw) ?? RestrictionNotice.ToString().ToLower());
        }

        // 5.5.1 has no FACT or ASSO on a family, so only the 7.0 writer gets them.
        var isForGedcom7Writer = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };

        foreach (GedcomFamilyEvent familyEvent in events)
        {
            if (familyEvent.EventType != GedcomEventType.GenericFact || isForGedcom7Writer)
            {
                familyEvent.Output(sw);
            }
        }

        if (!string.IsNullOrEmpty(husband))
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" HUSB ");
            sw.Write("@");
            sw.Write(husband);
            sw.Write("@");
            OutputGedcom7LinesUnder(sw, "HUSB", husband, Level + 2);
        }

        if (!string.IsNullOrEmpty(wife))
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" WIFE ");
            sw.Write("@");
            sw.Write(wife);
            sw.Write("@");
            OutputGedcom7LinesUnder(sw, "WIFE", wife, Level + 2);
        }

        foreach (var (position, childID) in children.Index())
        {
            OutputVoidPointersAt(sw, "CHIL", position, Level + 1);
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" CHIL ");
            sw.Write("@");
            sw.Write(childID);
            sw.Write("@");

            // Each child's kept lines are named by the child, so they stay with the child when others are removed.
            OutputGedcom7LinesUnder(sw, RepeatedValueName("CHIL", children, position), childID, Level + 2);

            if (children.IndexOf(childID) < position)
            {
                // The same child again: its pedigree is written once, under the first.
                continue;
            }

            foreach (var line in ParentPedigreeLines.GetValueOrDefault(childID) ?? [])
            {
                line.Output(sw, Level + 2);
            }

            var child = Database[childID] as GedcomIndividualRecord;
            if (child != null)
            {
                GedcomFamilyLink link = null;
                if (child.ChildInFamily(XrefId, out link))
                {
                    OutputParentPedigrees(sw, childID, link);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Missing child linkage for " + childID + " to family " + XrefId);
                }
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Missing child " + childID + " when outputting family " + XrefId);
            }
        }

        OutputVoidPointersAfter(sw, "CHIL", children.Count, Level + 1);

        // An NCHI the number can't hold, such as NCHI 0 or NCHI three, read before the number, while that is as read.
        OutputGedcom7LinesUnder(sw, UnreadNumberOfChildren, numberOfChildren, Level + 1);

        if (numberOfChildren != 0)
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" NCHI ");
            sw.Write(numberOfChildren.ToString());
            OutputGedcom7LinesUnder(sw, "NCHI", numberOfChildren, Level + 2);
        }

        foreach (var furtherNumber in FurtherNumbersOfChildren)
        {
            furtherNumber.Output(sw, Level + 1);
        }

        if (associations != null && isForGedcom7Writer)
        {
            foreach (var (position, association) in associations.Index())
            {
                OutputVoidPointersAt(sw, "ASSO", position, Level + 1);
                association.Output(sw);
            }
        }

        OutputVoidPointersAfter(sw, "ASSO", associations?.Count ?? 0, Level + 1);

        if (spouseSealings != null)
        {
            foreach (var sealing in spouseSealings)
            {
                sealing.Output(sw);
            }
        }

        if (submitterRecords != null)
        {
            foreach (var (position, submitter) in SubmitterRecords.Index())
            {
                OutputVoidPointersAt(sw, "SUBM", position, Level + 1);
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusOne);
                sw.Write(" SUBM ");
                sw.Write("@");
                sw.Write(submitter);
                sw.Write("@");
            }
        }

        OutputVoidPointersAfter(sw, "SUBM", submitterRecords?.Count ?? 0, Level + 1);

        if (StartStatus != MarriageStartStatus.Unknown)
        {
            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" _MSTAT ");
            sw.Write(StartStatus.ToString());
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
        var family = obj as GedcomFamilyRecord;

        if (family == null)
        {
            return false;
        }

        if (!Equals(NumberOfChildren, family.NumberOfChildren))
        {
            return false;
        }

        if (!Children.All(family.Children.Contains))
        {
            return false;
        }

        if (!Events.All(family.Events.Contains))
        {
            return false;
        }

        if (!Equals(Husband, family.Husband))
        {
            return false;
        }

        if (!Equals(Wife, family.Wife))
        {
            return false;
        }

        if (!Equals(Marriage, family.Marriage))
        {
            return false;
        }

        if (!Equals(StartStatus, family.StartStatus))
        {
            return false;
        }

        if (!SubmitterRecords.All(family.SubmitterRecords.Contains))
        {
            return false;
        }

        if (Associations.Count != family.Associations.Count
            || !Associations.All(association => family.Associations.Any(association.IsEquivalentTo)))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomFamilyRecord to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomFamilyRecord other)
    {
        return IsEquivalentTo(other);
    }

    /// <summary>
    /// Compares the current and passed-in object to see if they are the same.
    /// </summary>
    /// <param name="obj">The object to compare the current instance against.</param>
    /// <returns>True if they match, False otherwise.</returns>
    public override bool Equals(object obj)
    {
        return Equals(obj as GedcomFamilyRecord);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            NumberOfChildren,
            Children,
            Events,
            Husband,
            Wife,
            Marriage,
            StartStatus,
            SubmitterRecords,
            Associations,
        }.GetHashCode();
    }
}
