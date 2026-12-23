// <copyright file="GedcomRepositoryCitation.cs" company="GeneGenie.com">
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

public class GedcomRepositoryCitation : GedcomRecord, IEquatable<GedcomRepositoryCitation>
{
    // GEDCOM 7.0's medium for one its enumeration doesn't have, which a PHRASE describes.
    private const string Gedcom7OtherMedium = "OTHER";

    private string repository;

    private GedcomRecordList<string> callNumbers;
    private GedcomRecordList<SourceMediaType> mediaTypes;

    // This is a hack for broken GEDCOM files that misuse MEDI
    private GedcomRecordList<string> otherMediaTypes;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomRepositoryCitation"/> class.
    /// </summary>
    public GedcomRepositoryCitation()
    {
        callNumbers = new GedcomRecordList<string>();
        callNumbers.CollectionChanged += ListChanged;

        mediaTypes = new GedcomRecordList<SourceMediaType>();
        mediaTypes.CollectionChanged += ListChanged;
    }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.RepositoryCitation; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a repository citation.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "REPO"; }
    }

    /// <summary>
    /// Gets or sets the repository.
    /// </summary>
    /// <value>
    /// The repository.
    /// </value>
    public string Repository
    {
        get
        {
            return repository;
        }

        set
        {
            if (value != repository)
            {
                repository = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the call numbers.
    /// </summary>
    /// <value>
    /// The call numbers.
    /// </value>
    public GedcomRecordList<string> CallNumbers
    {
        get { return callNumbers; }
    }

    /// <summary>
    /// Gets the media types.
    /// </summary>
    /// <value>
    /// The media types.
    /// </value>
    public GedcomRecordList<SourceMediaType> MediaTypes
    {
        get { return mediaTypes; }
    }

    /// <summary>
    /// Gets or sets the other media types.
    /// </summary>
    /// <value>
    /// The other media types.
    /// </value>
    public GedcomRecordList<string> OtherMediaTypes
    {
        get
        {
            if (otherMediaTypes == null)
            {
                otherMediaTypes = new GedcomRecordList<string>();
                otherMediaTypes.CollectionChanged += ListChanged;
            }

            return otherMediaTypes;
        }

        set
        {
            if (value != otherMediaTypes)
            {
                otherMediaTypes = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Deletes this instance.
    /// </summary>
    public override void Delete()
    {
        base.Delete();

        GedcomRepositoryRecord repo = (GedcomRepositoryRecord)Database[Repository];

        repo.Citations.Remove(this);

        repo.Delete();
    }

    /// <summary>
    /// Generates the XML.
    /// </summary>
    /// <param name="root">The root.</param>
    /// <param name="num">The number.</param>
    public void GenerateXML(XmlNode root, int num)
    {
        XmlDocument doc = root.OwnerDocument;

        XmlNode node = doc.CreateElement("Repository");

        if (!string.IsNullOrEmpty(Repository))
        {
            XmlNode repoLink = doc.CreateElement("Link");

            XmlAttribute attr = doc.CreateAttribute("Target");
            attr.Value = "RepositoryRec";
            repoLink.Attributes.Append(attr);

            attr = doc.CreateAttribute("Ref");
            attr.Value = Repository;
            repoLink.Attributes.Append(attr);

            node.AppendChild(repoLink);
        }

        // GEDCOM 6 doesn't map to GEDCOM 5.5 very well,
        // have to do some work in GedcomSourceRec to output one SourceRec
        // per call number in each citation
        string callNumber = CallNumbers[num];

        XmlNode callNo = doc.CreateElement("CallNbr");
        callNo.AppendChild(doc.CreateTextNode(callNumber));

        node.AppendChild(callNo);

        root.AppendChild(node);
    }

    /// <summary>
    /// Outputs this repository citation as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        sw.Write(Environment.NewLine);
        sw.Write(Level.ToString());
        sw.Write(" ");
        sw.Write(GedcomTag);

        if (!string.IsNullOrEmpty(Repository))
        {
            sw.Write(" @");
            sw.Write(Repository);
            sw.Write("@ ");
        }

        OutputStandard(sw);

        if (CallNumbers.Count > 0)
        {
            string levelPlusOne = (Level + 1).ToString();
            string levelPlusTwo = null;

            int i = 0;
            foreach (string callNumber in CallNumbers)
            {
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusOne);
                sw.Write(" CALN ");
                string line = Util.LineText(callNumber, Level + 1);
                sw.Write(line);

                SourceMediaType mediaType = MediaTypes[i];
                int otherIndex = 0;
                var medium = mediaType switch
                {
                    SourceMediaType.None => null,
                    SourceMediaType.Other => OtherMediaTypes[otherIndex++],
                    _ => mediaType.ToString().Replace('_', ' '),
                };

                // 5.5.1 has no OTHER medium, which GEDCOM 7.0 describes in a PHRASE 5.5.1 doesn't have, so a 7.0
                // file's is left out of 5.5.1, with the lines under it.
                if (medium != null && !(IsGedcom7DataForGedcom551(sw) && string.Equals(medium, Gedcom7OtherMedium, StringComparison.OrdinalIgnoreCase)))
                {
                    if (levelPlusTwo == null)
                    {
                        levelPlusTwo = (Level + 2).ToString();
                    }

                    sw.Write(Environment.NewLine);
                    sw.Write(levelPlusTwo);
                    sw.Write(" MEDI ");
                    sw.Write(Util.LineText(medium, Level + 2));

                    // The reader names the lines under each call number's MEDI by the call number, so they stay with it
                    // when call numbers are added or removed.
                    OutputGedcom7LinesUnder(sw, $"MEDI {callNumber}", mediaType, Level + 3);
                }

                i++;
            }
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
        var repository = obj as GedcomRepositoryCitation;

        if (repository == null)
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(CallNumbers, repository.CallNumbers))
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(MediaTypes, repository.MediaTypes))
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(OtherMediaTypes, repository.OtherMediaTypes))
        {
            return false;
        }

        if (!Equals(Repository, repository.Repository))
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public bool Equals(GedcomRepositoryCitation other)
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
        return IsEquivalentTo(obj as GedcomRepositoryCitation);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            CallNumbers,
            MediaTypes,
            OtherMediaTypes,
            Repository,
        }.GetHashCode();
    }
}
