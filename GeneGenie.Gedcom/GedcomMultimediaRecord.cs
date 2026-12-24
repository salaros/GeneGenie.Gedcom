// <copyright file="GedcomMultimediaRecord.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// A multimedia record, this can consist of any number of files
/// of varying types.
/// </summary>

public class GedcomMultimediaRecord : GedcomRecord, IEquatable<GedcomMultimediaRecord>
{
    // The longest text a title line holds before the rest goes on a CONC line, as GedcomHeader writes its copyright.
    private const int MaxLineValueLength = 248;

    // GEDCOM 7.0's medium for one its enumeration doesn't have, which a PHRASE describes.
    private const string OtherMedium = "OTHER";

    private GedcomRecordList<GedcomMultimediaFile> files;

    private string title;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomMultimediaRecord"/> class.
    /// </summary>
    public GedcomMultimediaRecord()
    {
        files = new GedcomRecordList<GedcomMultimediaFile>();
        files.CollectionChanged += ListChanged;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomMultimediaRecord"/> class.
    /// </summary>
    /// <param name="database">The database to associate with this record.</param>
    public GedcomMultimediaRecord(GedcomDatabase database)
        : this()
    {
        Database = database;
        Level = 0;

        XRefID = database.GenerateXref("OBJE");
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
        get { return GedcomRecordType.Multimedia; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for a multimedia record.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "OBJE"; }
    }

    /// <summary>
    /// Gets the multimedia files.
    /// </summary>
    /// <value>
    /// The multimedia files.
    /// </value>
    public GedcomRecordList<GedcomMultimediaFile> Files
    {
        get { return files; }
    }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    /// <value>
    /// The title. When no title has been set, a list of the file names is returned instead;
    /// that fallback is worked out on each read and is never stored or written out.
    /// </value>
    public string Title
    {
        get
        {
            if (string.IsNullOrEmpty(title))
            {
                StringBuilder sb = new StringBuilder();
                foreach (GedcomMultimediaFile file in files)
                {
                    if (sb.Length > 0)
                    {
                        sb.Append(", ");
                    }

                    sb.Append(file.Filename);
                }

                return sb.ToString();
            }

            return title;
        }

        set
        {
            if (value != title)
            {
                title = value;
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
            foreach (GedcomMultimediaFile file in Files)
            {
                childChangeDate = file.ChangeDate;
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
    /// Compares the two passed records by title.
    /// </summary>
    /// <param name="mediaA">The first multimedia record.</param>
    /// <param name="mediaB">The second multimedia record.</param>
    /// <returns>
    /// &lt;0 if the first record's title precedes the second in the sort order;
    /// &gt;0 if the second record's title precedes the first;
    /// 0 if the titles are equal.
    /// </returns>
    public static int CompareByTitle(GedcomMultimediaRecord mediaA, GedcomMultimediaRecord mediaB)
    {
        return string.Compare(mediaA.Title, mediaB.Title);
    }

    /// <summary>
    /// Adds the multimedia file.
    /// </summary>
    /// <param name="filename">The filename.</param>
    public void AddMultimediaFile(string filename)
    {
        FileInfo info = new FileInfo(filename);

        GedcomMultimediaFile file = new GedcomMultimediaFile();
        file.Database = Database;

        file.Filename = filename;
        file.Format = info.Extension;

        files.Add(file);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the record's restriction notice was read from a 5.5.1 file, so it is written
    /// back to one although 5.5.1 has none here.
    /// </summary>
    internal bool IsRestrictedInGedcom551 { get; set; }

    /// <summary>
    /// Outputs this instance as a GEDCOM record.
    /// </summary>
    /// <remarks>
    /// 5.5.1's MULTIMEDIA_RECORD has no RESN, so the GEDCOM 5.5.1 writer writes only one that a 5.5.1 file had.
    /// </remarks>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        base.Output(sw);

        if (RestrictionNotice != GedcomRestrictionNotice.None && (IsRestrictedInGedcom551 || sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true }))
        {
            sw.Write(Environment.NewLine);
            sw.Write(Level + 1);
            sw.Write(" RESN ");
            sw.Write(RestrictionNoticeList(sw) ?? RestrictionNotice.ToString().ToLower());
        }

        string levelPlusOne = null;
        string levelPlusTwo = null;

        foreach (GedcomMultimediaFile file in files)
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
                levelPlusTwo = (Level + 2).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" FILE ");

            // TODO: we don't support BLOB so we can end up without a filename
            if (!string.IsNullOrEmpty(file.Filename))
            {
                sw.Write(Util.LineText(file.Filename, Level + 1));
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusTwo);
            sw.Write(" FORM ");
            if (!string.IsNullOrEmpty(file.Format) && IsGedcom7DataForGedcom551(sw))
            {
                // 7.0's FORM is a media type, 5.5.1's a format word such as jpg.
                sw.Write(Parser.Gedcom7MultimediaFiles.Gedcom551Format(file.Format, file.Filename));
            }
            else if (!string.IsNullOrEmpty(file.Format))
            {
                sw.Write(Util.LineText(file.Format, Level + 2));
            }
            else
            {
                sw.Write("Unknown");
            }

            // The medium goes under FORM: 5.5.1 calls it TYPE (SOURCE_MEDIA_TYPE), 7.0 calls it MEDI. 5.5.1 has no
            // OTHER medium, which 7.0 describes in a PHRASE 5.5.1 doesn't have, so a 7.0 file's is left out of 5.5.1.
            if (!string.IsNullOrEmpty(file.SourceMediaType) && !(IsGedcom7DataForGedcom551(sw) && IsOtherMedium(file.SourceMediaType)))
            {
                sw.Write(Environment.NewLine);
                sw.Write(Level + 3);
                sw.Write(sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true } ? " MEDI " : " TYPE ");
                sw.Write(Util.LineText(file.SourceMediaType, Level + 3));

                OutputGedcom7LinesUnder(sw, $"MEDI {file.Filename}", file.SourceMediaType, Level + 4);
            }

            // Extension structures kept from under the file's FORM.
            OutputGedcom7LinesUnder(sw, $"FORM {file.Filename}", file.Format, Level + 3);

            // GEDCOM 5.5.1 file-level title, written beside FORM under FILE.
            if (!string.IsNullOrEmpty(file.Title))
            {
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" TITL ");
                Util.SplitLineText(sw, file.Title, Level + 2, MaxLineValueLength);
            }

            if (file.IsPrimary)
            {
                sw.Write(Environment.NewLine);
                sw.Write(levelPlusTwo);
                sw.Write(" _PRIM Y");
            }

            // A GEDCOM 7.0 file's TRAN, kept as read, and the extension structures under FILE.
            OutputGedcom7LinesUnder(sw, $"FILE {file.Filename}", file.Filename, Level + 2);
        }

        // The record-level title (GEDCOM 5.5) is kept separately from each file's title (GEDCOM 5.5.1).
        // Only a title that was actually set is written, so read the field: the Title property falls back to
        // the file names, which must not be written as a title.
        if (!string.IsNullOrEmpty(title))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" TITL ");
            Util.SplitLineText(sw, title, Level + 1, MaxLineValueLength);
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
        var media = obj as GedcomMultimediaRecord;

        if (media == null)
        {
            return false;
        }

        if (!GedcomGenericListComparer.CompareLists(Files, media.Files))
        {
            return false;
        }

        if (!Equals(Title, media.Title))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Compare the user entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomMultimediaRecord to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public bool Equals(GedcomMultimediaRecord other)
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

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            Files,
            Title,
        }.GetHashCode();
    }

    // Whether a medium is GEDCOM 7.0's OTHER.
    private static bool IsOtherMedium(string medium)
    {
        return string.Equals(medium.Trim(), OtherMedium, StringComparison.OrdinalIgnoreCase);
    }
}
