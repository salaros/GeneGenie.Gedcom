// <copyright file="GedcomRecordReader.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>
// <author> Copyright (C) 2007-2008 David A Knight david@ritter.demon.co.uk </author>

namespace GeneGenie.Gedcom.Parser;

/// <summary>
/// GedcomRecordReader will read in a given gedcom file
/// producing a GedcomDatabase and related objects.
/// This is generally what you want to use to read in a GEDCOM
/// file for manipulation.
/// </summary>

public partial class GedcomRecordReader
{
    // How far below a source citation the DATE in its DATA is: SOUR, then DATA, then DATE.
    private const int DataDateDepth = 2;

    // How far below the header the DATE of the data it was made from is: SOUR, then DATA, then DATE.
    private const int HeaderSourceDateDepth = 3;

    private GedcomParseState parseState;

    private XRefIndexedKeyCollection xrefCollection;

    private int percent;

    // Each pointer read, with its line and the kind of record its tag points to, checked once the whole
    // file is read (issue #182).
    private List<(string Xref, int Line, string Kind)> missingReferences;

    private List<GedcomSourceCitation> sourceCitations;
    private List<GedcomRepositoryCitation> repoCitations;

    // The id of the program that made the file, or empty until the header has said.
    private string fileProgramId = string.Empty;

    // The multimedia file whose own FILE line had no name but has lines under it, so a later FILE line is another file's.
    private GedcomMultimediaFile fileWithoutName;

    private List<string> removedNotes;

    // Each link to a note read, with the record that holds it, so a link to a note dropped for having no text can be
    // removed once the whole file is read, even when the link comes before the note.
    private List<(GedcomRecord Holder, string Xref)> noteLinks;

    // The name whose surname prefix was given explicitly by an SPFX tag, rather than split from the NAME line.
    private GedcomName nameWithExplicitSurnamePrefix;

    // While a custom tag is being kept, the level of each line above the current one and the list its
    // children go in (issue #166). Empty when no custom tag is being kept.
    private readonly Stack<(int Level, List<GedcomCustomTag> Children)> customTagParents = new();

    // The kinds of line read under each record being read, such as FILE.FORM, which say whether the library already holds
    // one. Emptied at the start of each top-level record.
    private readonly Dictionary<GedcomRecord, HashSet<string>> pathsRead = new(ReferenceEqualityComparer.Instance);

    // The line before, if it had no value. It only counts as read once there is a line under it.
    private (HashSet<string> Paths, string Path, int Level) emptyPathRead;

    // Stands in pathsRead for an address read under a person, so a second one is told from the first.
    private const string HeldAddress = "address held";

    // The citation, if any, whose source was described in place, so CONT and CONC lines under it continue the source's title.
    private GedcomSourceCitation citationOfInlineSource;

    // The number of the header's CHAR line, or 1 without one.
    private int charsetLine = 1;

    // The character set the header names, as written, or empty without one.
    private string characterSet = string.Empty;

    // Notes whether the file has a byte that its character set doesn't define.
    private UnreadableBytesFallback unreadableBytes;

    // Whether an ANSEL file has such a byte, such as 0xFC, which the library's own decoder reads as U+FFFD.
    private bool hasUnreadableAnsel;

    // Whether all of the file is UTF-8, whatever character set its header names. Only a file in ASCII is both by chance.
    private bool isValidUtf8;

    // What to report about the current line's value once the line is read, if nothing else is reported about it, and the
    // number of warnings before it.
    private (string Message, int WarningCount) unreadValue;

    // The lines kept because the record holds another value in their place, or none, with the record.
    private readonly List<(GedcomRecord Owner, GedcomCustomTag Line)> linesBesideValues = [];

    // The tags that the TAG lines of a 7.0 file's SCHMA define.
    private readonly HashSet<string> tagsDefinedBySchema = new(StringComparer.Ordinal);

    // The record the custom tag being kept belongs to.
    private GedcomRecord customTagOwner;

    // Whether the line being kept is a GEDCOM 7.0 file's standard structure, not a custom tag, so the lines
    // under it that only 7.0 has, such as a PHRASE, can be left out of 5.5.1 output.
    private bool isKeepingGedcom7Structure;

    // The GEDCOM 7.0 structure being kept, with its level, so a line under it can change how it is written.
    private (GedcomCustomTag Structure, int Level) keptGedcom7Structure;

    // The ids in the file that records of more than one kind use, each with the tags of those records in
    // the order they first appear (issues #180 and #181). Empty for a valid file.
    private Dictionary<string, List<string>> sharedXrefs = [];

    // The ids on the file's level 0 lines, which ids the reader makes up mustn't use when the file's ids
    // are kept (issue #75). Kept here, not only in the database, because a CHAR line can make the reader
    // start again with a new database (issue #184).
    private List<string> xrefsInFile = [];

    // Whether the file's header says it is GEDCOM 7.0, found by reading ahead, so the parser applies 7.0 rules
    // from the first line, including after a CHAR line makes the reader start again.
    private bool headerSaysGedcom7;

    // The new id given to each kind of record but one that shares an id, by the shared id as the parser
    // hands it over and the record's tag. Worked out again after each ResetParse.
    private readonly Dictionary<(string Xref, string Kind), string> kindXrefs = [];

    private bool kindXrefsReady;

    // What the reader changed, dropped or couldn't read in the file (issue #182).
    private readonly List<GedcomReaderWarning> warnings = [];

    // The line each top-level record starts on, including inline notes, which become top-level records, for
    // warnings raised once the record has been read. Records compare by their contents, so they are looked
    // up by reference.
    private readonly Dictionary<GedcomRecord, int> topLevelRecordLines = new(ReferenceEqualityComparer.Instance);

    // The level of the last tag reported as unknown, so the lines under it aren't reported too, or -1.
    private int unknownTagLevel = -1;

    // The last DATE line read and its level, for a GEDCOM 7 PHRASE under it (issue #118).
    private (GedcomDate Date, int Level) lastDateLine;

    // The name whose piece lines are being read and the tags of those read so far, such as GIVN, so a GEDCOM 7.0
    // file's second GIVN under the same NAME is known to be one.
    private (GedcomName Name, HashSet<string> Tags) namePieceLines;

    // The line before the current one: its level, its tag, whether it has a value, and its number. A 7.0 structure
    // with no value has nothing under it when the next line isn't below it.
    private (int Level, string Tag, bool HasValue, int Number) previousLine;

    private int lineNumber = 0; // For reporting errors and warnings.
    private int level;
    private string tag;
    private string xrefId;
    private string lineValue;
    private GedcomLineValueType lineValueType;

    private StreamReader stream;

    // Reads the CONT and CONC lines that are read as part of the line above them.
    private GedcomParser continuationParser;

    // The next line of the file when it has been read ahead, which is read before the rest of the stream.
    private string nextLine;

    // The lines read since the last were counted: a line, the empty lines before it and the lines that continue it.
    private int uncountedLineCount;

    // The empty lines, which the parser skips, before the next line.
    private int emptyLineCount;

    // The characters that end a line in the file.
    private int newlineLength;

    // The characters read from the file, for the percentage done.
    private long charactersRead;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomRecordReader"/> class.
    /// Create a GedcomRecordReader for reading a GEDCOM file into a GedcomDatabase.
    /// </summary>
    public GedcomRecordReader()
    {
        Parser = new GedcomParser();

        // we don't care if delims are multiple spaces
        Parser.IgnoreInvalidDelim = true;

        // we don't care if lines are missing delimiters
        Parser.IgnoreMissingTerms = true;

        // apply hack for lines that are just part of the line value
        // for the previous CONC/CONT in invalid GEDCOM files
        Parser.ApplyConcContOnNewLineHack = true;

        // allow tabs in line values, seen from RootsMagic and GenealogyJ
        Parser.AllowTabs = true;

        // allow line tabs in line values, seen from Legacy
        Parser.AllowLineTabs = true;

        // allow information separator one chars, seen from that bastion
        // of spec compliance RootsMagic
        Parser.AllowInformationSeparatorOne = true;

        // allow - or _ in tag names (GenealogyJ?)
        Parser.AllowHyphenOrUnderscoreInTag = true;

        Parser.ParserError += Parser_ParseError;
        Parser.TagFound += Parser_TagFound;
    }

    /// <summary>
    /// Fired as each line is parsed from the given file in GedcomRead
    /// </summary>
    public event EventHandler PercentageDone;

    /// <summary>
    /// Gets or sets the parser to be used when reading the GEDCOM file.
    /// </summary>
    public GedcomParser Parser { get; set; }

    /// <summary>
    /// Gets or sets the GEDCOM file being read.
    /// </summary>
    public string GedcomFile { get; set; }

    /// <summary>
    /// Gets the database the records will be added to.
    /// </summary>
    public GedcomDatabase Database
    {
        get { return parseState.Database; }
    }

    /// <summary>
    /// Gets or sets a value indicating whether records are given new ids, such as XREF12, in place of the
    /// ids they have in the file. New ids let files be combined without their ids clashing. Set this to
    /// false to keep the file's ids, such as I123, so they can be used as permanent identifiers and are
    /// written back unchanged (issue #75).
    /// </summary>
    public bool ReplaceXRefs { get; set; }

    /// <summary>
    /// Gets what the reader changed, dropped or couldn't read in the last file it read, in the order
    /// found, for example to show the user (issue #182). The reader is forgiving of files that break the
    /// GEDCOM specification, so most still load, and this list says what it did to them.
    /// </summary>
    /// <remarks>
    /// Not every warning means the file is invalid: <see cref="GedcomReaderWarningCode.UnknownTag"/> and
    /// <see cref="GedcomReaderWarningCode.UnknownTagKept"/> are also given for valid tags the library
    /// doesn't read yet, and <see cref="GedcomReaderWarningCode.UnknownTagKept"/> means nothing was lost.
    /// Code that needs a valid file should look at the <see cref="GedcomReaderWarning.Code"/> of each
    /// warning rather than reject any file with one. A few lines that say nothing new are left out without a
    /// warning, such as a TYPE that repeats the tag it is under or Family Tree Maker's _FREL Natural.
    /// </remarks>
    public IReadOnlyList<GedcomReaderWarning> Warnings
    {
        get { return warnings; }
    }

    /// <summary>
    /// Gets percentage progress of GedcomRead.
    /// </summary>
    public int Progress
    {
        get { return percent; }
    }

    /// <summary>
    /// A static helper for reading a gedcom file and returning the reader in one go.
    /// </summary>
    /// <param name="gedcomFilePath">The gedcom file path.</param>
    /// <param name="replaceXRefs">
    /// True, the default, to give records new ids; false to keep the ids from the file. See
    /// <see cref="ReplaceXRefs"/>.
    /// </param>
    /// <returns>The reader used to load the file.</returns>
    public static GedcomRecordReader CreateReader(string gedcomFilePath, bool replaceXRefs = true)
    {
        var reader = new GedcomRecordReader();
        reader.ReplaceXRefs = replaceXRefs;
        reader.ReadGedcom(gedcomFilePath);
        return reader;
    }

    /// <summary>
    /// Starts reading the gedcom file currently set via the GedcomFile property.
    /// </summary>
    /// <returns>bool indicating if the file was successfully read.</returns>
    public bool ReadGedcom()
    {
        return ReadGedcom(GedcomFile);
    }

    /// <summary>
    /// Starts reading the specified gedcom file.
    /// </summary>
    /// <param name="gedcomFile">Filename to read.</param>
    /// <returns>bool indicating if the file was successfully read.</returns>
    public bool ReadGedcom(string gedcomFile)
    {
        bool success = false;

        GedcomFile = gedcomFile;

        // The ids of any file read before, which the scan below replaces.
        xrefsInFile = [];

        percent = 0;

        FileInfo info = new FileInfo(gedcomFile);
        long fileSize = info.Length;

        missingReferences = [];
        sourceCitations = new List<GedcomSourceCitation>();
        repoCitations = new List<GedcomRepositoryCitation>();
        customTagParents.Clear();
        var parseStateBefore = parseState;

        // Register additional code pages from nuget package so we can deal with exotic character sets.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        try
        {
            stream = null;
            Encoding enc = Encoding.Default;

            using (FileStream fileStream = File.OpenRead(gedcomFile))
            {
                ResetParse();

                byte[] bom = new byte[4];

                var bytesRead = fileStream.ReadAtLeast(bom, bom.Length, throwOnEndOfStream: false);

                // A file shorter than a byte order mark has none, and the unread bytes would
                // otherwise be zeros that look like UTF-16.
                if (bytesRead == bom.Length)
                {
                    // look for BOMs, if found we will ignore the CHAR tag
                    // don't use .net look for bom as we also want to detect
                    // unicode where there isn't a BOM, as far as the parser
                    // is concerned the data is utf16le if we detect this way
                    // as the conversion is already done
                    if (bom[0] == 0xEF && bom[1] == 0xBB && bom[2] == 0xBF)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.UTF8;
                    }
                    else if (bom[0] == 0xFE && bom[1] == 0xFF)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.BigEndianUnicode;
                    }
                    else if (bom[0] == 0xFF && bom[1] == 0xFE && bom[2] == 0x00 && bom[3] == 0x00)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.UTF32;
                    }
                    else if (bom[0] == 0xFF && bom[1] == 0xFE)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.Unicode;
                    }
                    else if (bom[0] == 0x00 && bom[1] == 0x00 && bom[2] == 0xFE && bom[3] == 0xFF)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = new UTF32Encoding(bigEndian: true, byteOrderMark: true);
                    }
                    else if (bom[0] == 0x00 && bom[2] == 0x00)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.BigEndianUnicode;
                    }
                    else if (bom[1] == 0x00 && bom[3] == 0x00)
                    {
                        Parser.Charset = GedcomCharset.UTF16LE;
                        enc = Encoding.Unicode;
                    }
                }
            }

            newlineLength = DetectNewline(gedcomFile, enc).Length;

            var bytesNotInUtf8 = new UnreadableBytesFallback(enc);
            ScanXrefsInFile(gedcomFile, bytesNotInUtf8.CreateEncoding());
            isValidUtf8 = enc.CodePage == Encoding.UTF8.CodePage && !bytesNotInUtf8.IsUsed;
            headerSaysGedcom7 = HeaderSaysGedcom7(gedcomFile, enc);
            Parser.IsGedcom7 = headerSaysGedcom7;

            stream = OpenFile(enc);

            charactersRead = 0;

            while (PeekLine() != null)
            {
                var line = TakeLine();
                CountLines();

                if (IsOnlyALevel(line))
                {
                    Warn(GedcomReaderWarningCode.UnknownTag, "This line has a level but no tag, so it was skipped.");
                    continue;
                }

                Parser.GedcomParse(line);

                // The lines read with this one are counted after it, so a warning about it has its own number.
                CountLines();

                // to allow for inaccuracy above
                int percentDone = (int)Math.Min(100, (charactersRead * 100.0F) / fileSize);

                if (percentDone != percent)
                {
                    percent = percentDone;

                    if (PercentageDone != null)
                    {
                        PercentageDone(this, EventArgs.Empty);
                    }
                }
            }

            Flush();

            var isReadAsUtf8 = stream.CurrentEncoding.CodePage == Encoding.UTF8.CodePage;

            if (unreadableBytes.IsUsed || hasUnreadableAnsel)
            {
                Warn(GedcomReaderWarningCode.InvalidValue, CharacterSetProblem(isReadAsUtf8), charsetLine, string.Empty);
            }

            Database.IsReadFromGedcom7 = Parser.IsGedcom7;
        }
        finally
        {
            // A file that can't be opened leaves the database from before, if any, which isn't from this file.
            if (!ReferenceEquals(parseState, parseStateBefore))
            {
                FinishProgram(Database.Header);
            }

            if (stream != null)
            {
                stream.Dispose();
            }
        }

        success = Parser.ErrorState == GedcomErrorState.NoError;

        if (success)
        {
            percent = 100;

            RemoveLinksToRemovedNotes();

            // cleanup header record, don't want submitter record or content description in the main
            // database submitters / notes
            GedcomHeader header = Database.Header;

            if (header != null)
            {
                if (header.Notes.Count > 0)
                {
                    string xref = header.Notes[0];

                    // belongs in content description, not top level record notes
                    header.Notes.Remove(xref);
                    header.ContentDescription = Database[xref] as GedcomNoteRecord;

                    if (header.ContentDescription == null)
                    {
                        header.CustomTags.Add(new GedcomCustomTag { Tag = "NOTE", Value = xref, IsPointer = true });
                    }

                    // A pointer to a shared note, such as 7.0's SNOTE @N1@, leaves the note a record, as other
                    // structures may point to it too. Only a note written in the header moves into it.
                    if (header.ContentDescription is { IsInline: true })
                    {
                        // fix up level, note is inline in the header + remove from database
                        // list of notes
                        header.ContentDescription.Level = 1;
                        header.ContentDescription.XRefID = string.Empty;
                        Database.Remove(xref, header.ContentDescription);

                        // Its citations were read for a note record at level 0, so they move down with it.
                        foreach (var citation in header.ContentDescription.Sources)
                        {
                            citation.Level = header.ContentDescription.Level + 1;

                            if (citation.Date != null)
                            {
                                citation.Date.Level = citation.Level + DataDateDepth;
                            }
                        }
                    }
                }

            }

            // add any missing child in and spouse in linkage
            foreach (GedcomFamilyRecord family in Database.Families)
            {
                // Only 5.5.1 programs are known to write a father with no partner as WIFE, so a 7.0 file's stay as they are.
                if (!Parser.IsGedcom7)
                {
                    MoveLoneSpouseToMatchSex(family);
                }

                string husbandID = family.Husband;
                if (!string.IsNullOrEmpty(husbandID))
                {
                    GedcomIndividualRecord husband = Database[husbandID] as GedcomIndividualRecord;
                    if (husband != null)
                    {
                        GedcomFamilyLink famLink = null;

                        if (!husband.SpouseInFamily(family.XRefID, out famLink))
                        {
                            famLink = new GedcomFamilyLink();
                            famLink.Database = Database;
                            famLink.Family = family.XRefID;
                            famLink.Individual = husbandID;
                            famLink.Level = 1;
                            famLink.PreferedSpouse = husband.SpouseIn.Count == 0;
                            husband.SpouseIn.Add(famLink);
                        }
                    }
                }

                string wifeID = family.Wife;
                if (!string.IsNullOrEmpty(wifeID))
                {
                    GedcomIndividualRecord wife = Database[wifeID] as GedcomIndividualRecord;
                    if (wife != null)
                    {
                        GedcomFamilyLink famLink = null;

                        if (!wife.SpouseInFamily(family.XRefID, out famLink))
                        {
                            famLink = new GedcomFamilyLink();
                            famLink.Database = Database;
                            famLink.Family = family.XRefID;
                            famLink.Individual = wifeID;
                            famLink.Level = 1;
                            wife.SpouseIn.Add(famLink);
                        }
                    }
                }

                foreach (string childID in family.Children)
                {
                    GedcomIndividualRecord child = Database[childID] as GedcomIndividualRecord;

                    if (child != null)
                    {
                        GedcomFamilyLink famLink = null;

                        // add a family link record if one doesn't already exist
                        if (!child.ChildInFamily(family.XRefID, out famLink))
                        {
                            famLink = new GedcomFamilyLink();
                            famLink.Database = Database;
                            famLink.Family = family.XRefID;
                            famLink.Individual = childID;
                            famLink.Level = 1;
                            famLink.Status = ChildLinkageStatus.Unknown;

                            // pedigree now set below
                            child.ChildIn.Add(famLink);
                        }

                        // A pedigree given on the child's own FAMC line, which a 7.0 extension value is too.
                        var isPedigreeGiven = famLink.Pedigree != PedigreeLinkageType.Unknown
                            || famLink.KeptLinesUnder(GedcomRecord.ExtensionValueName("PEDI"), famLink.Pedigree)?.Count > 0;

                        // set pedigree here to allow for ADOP/FOST in the FAM tag
                        // FAM record overrides link status if they differ
                        famLink.Pedigree = family.GetLinkageType(childID);
                        famLink.FatherPedigree = family.GetHusbandLinkageType(childID);
                        famLink.MotherPedigree = family.GetWifeLinkageType(childID);
                        SetPedigreeFromParents(famLink);
                        var pedigreeOfFamily = famLink.Pedigree;

                        // check BIRT event for a FAMC record, check ADOP for FAMC / ADOP records
                        foreach (GedcomIndividualEvent indiEv in child.Events)
                        {
                            if (indiEv.Famc == family.XRefID)
                            {
                                switch (indiEv.EventType)
                                {
                                    case GedcomEventType.Birth when !isPedigreeGiven:
                                        // BIRT records do not state father/mother birth,
                                        // all we can say is both are natural
                                        famLink.Pedigree = PedigreeLinkageType.Birth;
                                        famLink.PedigreeOfEvent = famLink.Pedigree;
                                        break;
                                    case GedcomEventType.ADOP:
                                        switch (indiEv.AdoptedBy)
                                        {
                                            case GedcomAdoptionType.Husband:
                                                famLink.FatherPedigree = PedigreeLinkageType.Adopted;
                                                break;
                                            case GedcomAdoptionType.Wife:
                                                famLink.MotherPedigree = PedigreeLinkageType.Adopted;
                                                break;
                                            case GedcomAdoptionType.HusbandAndWife:
                                            default:
                                                // default is both as well, has to be adopted by someone if
                                                // there is an event on the family.
                                                if (!isPedigreeGiven)
                                                {
                                                    famLink.Pedigree = PedigreeLinkageType.Adopted;
                                                    famLink.PedigreeOfEvent = famLink.Pedigree;
                                                }

                                                break;
                                        }

                                        break;
                                }
                            }
                        }

                        // One that the family's own lines give too isn't the event's alone.
                        if (famLink.PedigreeOfEvent == pedigreeOfFamily)
                        {
                            famLink.PedigreeOfEvent = null;
                        }

                        SettleParentPedigree(family, childID, famLink);

                        // Notes the pedigree as read, which the file says somewhere, so only a change to it needs new lines.
                        _ = family.Gedcom7LinesUnder(GedcomFamilyRecord.ParentPedigreeName(childID), famLink.ParentPedigrees);
                    }
                }

                family.ClearLinkageTypes();
            }

            // look for any broken references / update ref counts
            foreach (var (xref, line, kind) in missingReferences)
            {
                GedcomRecord record = Database[xref];

                if (record != null && IsStandardKind(kind) && record.GedcomTag != kind)
                {
                    Warn(GedcomReaderWarningCode.WrongKindOfRecord, $"This line points to a {record.GedcomTag} record where it should point to a {kind} record, so the link wasn't followed.", line, string.Empty);
                }

                if (record != null)
                {
                    switch (record.RecordType)
                    {
                        case GedcomRecordType.Individual:
                            // TODO: don't increase ref count on individuals,
                            // a bit of a hack, only place where it may be
                            // needed is on associations
                            break;
                        case GedcomRecordType.Family:
                            // TODO: don't increase ref count on families
                            break;
                        default:
                            record.RefCount++;
                            break;
                    }
                }
                else if (!removedNotes.Contains(xref))
                {
                    Warn(GedcomReaderWarningCode.MissingRecord, "This line points to a record that isn't in the file.", line, string.Empty);
                }
            }

            missingReferences = null;

            // link sources with citations which reference them
            foreach (GedcomSourceCitation citation in sourceCitations)
            {
                (Database[citation.Source] as GedcomSourceRecord)?.Citations.Add(citation);
            }

            sourceCitations = null;

            // link repos with citations which reference them
            foreach (GedcomRepositoryCitation citation in repoCitations)
            {
                (Database[citation.Repository] as GedcomRepositoryRecord)?.Citations.Add(citation);
            }

            repoCitations = null;

            // Now that the ids are the final ones, so changing a value in code leaves out the line read beside it.
            foreach (var (owner, line) in linesBesideValues)
            {
                line.ReadBeside(GedcomLineRules.ValueOf(owner, line.Tag));
            }

            Database.Name = gedcomFile;
        }

        if (PercentageDone != null)
        {
            PercentageDone(this, EventArgs.Empty);
        }

        Database.Loading = false;

        return success;
    }

    // Opens the file from its start. Only the mark in front of it, which the caller has looked at, or its CHAR says what the
    // encoding is, so .NET doesn't replace this one with its own.
    private StreamReader OpenFile(Encoding encoding)
    {
        unreadableBytes = new UnreadableBytesFallback(encoding);
        var fileEncoding = encoding is AnselEncoder ? encoding : unreadableBytes.CreateEncoding();
        return new StreamReader(GedcomFile, fileEncoding, detectEncodingFromByteOrderMarks: false);
    }

    private static string DetectNewline(string gedcomFile, Encoding enc)
    {
        using (var sr = new StreamReader(gedcomFile, enc))
        {
            return DetectNewline(sr);
        }
    }

    internal static string DetectNewline(StreamReader sr)
    {
        int i = 0;
        while (!sr.EndOfStream && i < 512)
        {
            var nextChar = sr.Read();

            if (nextChar == '\r')
            {
                nextChar = sr.Read();

                if (nextChar == '\n')
                {
                    // This is a Windows CRLF formatted line.
                    return "\r\n";
                }

                // Odd format, just a CR on it's own.
                return "\r";
            }
            else if (nextChar == '\n')
            {
                // Looks like Linux / Unix.
                sr.Read(); // Throw away the LF character.
                return "\n";
            }

            i++;
        }

        return Environment.NewLine;
    }

    // The next line of the file that isn't empty, without moving past it, or null at the end.
    private string PeekLine()
    {
        while (nextLine == null && stream.ReadLine() is string line)
        {
            if (line.Length == 0)
            {
                emptyLineCount++;
            }
            else
            {
                nextLine = line;
            }
        }

        return nextLine;
    }

    private string TakeLine()
    {
        var line = PeekLine();
        hasUnreadableAnsel |= stream.CurrentEncoding is AnselEncoder && line.Contains('\uFFFD');
        uncountedLineCount += emptyLineCount + 1;
        charactersRead += line.Length;
        emptyLineCount = 0;
        nextLine = null;
        return line;
    }

    // Whether a line has a level, which has two digits at most, and nothing else, so skipping it loses nothing.
    private static bool IsOnlyALevel(string line)
    {
        var text = line.Trim();

        return text.Length is 1 or 2 && text.All(char.IsAsciiDigit);
    }

    // What the user is told when letters may have been read as others, or not at all.
    private string CharacterSetProblem(bool isReadAsUtf8)
    {
        const string ReadAsWindows1252 = "so it was read as Windows-1252, which some programs write by mistake.";

        return (isReadAsUtf8, characterSet.ToUpperInvariant()) switch
        {
            (false, _) => $"Some of the file's text isn't in {characterSet}, the character set its header names, so some letters couldn't be read.",
            (true, "" or "UTF-8" or "UTF8") => $"Some of the file's text isn't in UTF-8, {ReadAsWindows1252}",
            (true, "ASCII" or "UNICODE") => $"Some of the file's text isn't in {characterSet}, the character set its header names, {ReadAsWindows1252}",
            _ => $"The library doesn't know the character set the file's header names, {characterSet}, and some of its text isn't in UTF-8, {ReadAsWindows1252}",
        };
    }

    // The character set a program names that GEDCOM doesn't have, such as MACINTOSH or CP1251, or null if .NET doesn't know it
    // or the header couldn't have been read as far as here in it.
    private static Encoding NamedEncoding(string name)
    {
        const int Ascii = 20127;
        const string FirstLine = "0 HEAD";
        var codePage = CodePageName().Match(name ?? string.Empty);

        try
        {
            var encoding = codePage.Success
                ? Encoding.GetEncoding(int.Parse(codePage.Groups["number"].Value, CultureInfo.InvariantCulture))
                : Encoding.GetEncoding(name ?? string.Empty);

            var isUsable = encoding.CodePage is not Ascii && encoding.CodePage != Encoding.UTF8.CodePage
                && encoding.GetString(Encoding.ASCII.GetBytes(FirstLine)) == FirstLine;

            return isUsable ? encoding : null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    [GeneratedRegex("^(?:CP|IBM|WINDOWS)[- ]?(?<number>[0-9]{3,5})$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CodePageName();

    private void CountLines()
    {
        lineNumber += uncountedLineCount;
        charactersRead += uncountedLineCount * newlineLength;
        uncountedLineCount = 0;
    }

    // Whether the next line is below the current one.
    private bool HasLinesUnderIt()
    {
        var line = PeekLine()?.TrimStart() ?? string.Empty;
        var levelText = line[..line.TakeWhile(char.IsAsciiDigit).Count()];

        return int.TryParse(levelText, NumberStyles.None, CultureInfo.InvariantCulture, out var nextLevel) && nextLevel > level;
    }

    // Whether the next line is one below the current one that is kept there: a custom tag, or a citation's DATE or TEXT that
    // belongs under its DATA.
    private bool HasKeptLineUnderIt(GedcomRecord current)
    {
        return HasLinesUnderIt() && PeekLine().TrimStart().Split(' ', 3) is [_, var nextTag, ..]
            && (nextTag.StartsWith('_') || (current is GedcomSourceCitation && nextTag is "DATE" or "TEXT"));
    }

    // Whether a line's text may run over CONT and CONC lines that no record's own reader reads. A record that keeps its
    // lines as read keeps those too. A person's NAME has a grammar of its own, which has no line breaks, and a multimedia
    // file's format and medium are words from a list.
    private static bool IsTextOverManyLines(GedcomRecord current, string textTag, string parentTag)
    {
        if (current is null or GedcomLocationRecord or GedcomUserDefinedRecord or GedcomCustomRecord)
        {
            return false;
        }

        return textTag switch
        {
            "NAME" => current is not GedcomIndividualRecord,
            "UID" => current is GedcomIndividualRecord,
            "FORM" => current is GedcomPlace,
            "TEMP" => current is GedcomSpouseSealingRecord,
            "AUTH" or "PUBL" or "TEXT" => current is GedcomSourceRecord,
            "FILE" => current is GedcomMultimediaRecord,
            "EVEN" or "ROLE" => current is GedcomSourceCitation,
            "TYPE" => current is not GedcomMultimediaRecord || parentTag == "REFN",
            "COPR" => current is GedcomHeader,
            "_HEIG" or "_MDCL" or "_MILT" or "_WEIG" => current is GedcomIndividualRecord,
            "DATA" or "VERS" => current is GedcomHeader && parentTag == "SOUR",
            "ABBR" or "ADR1" or "ADR2" or "ADR3" or "AFN" or "AGNC" or "CALN" or "CAUS" or "CITY" or "CORP" or "CTRY" or "EMAIL" or "FAX"
                or "FONE" or "GIVN" or "NICK" or "NPFX" or "NSFX" or "PAGE" or "PHON" or "PLAC" or "POST" or "REFN" or "RELA"
                or "RELI" or "RFN" or "RIN" or "ROMN" or "SPFX" or "STAE" or "SURN" or "TITL" or "WWW" => true,
            _ => false,
        };
    }

    // Reports a CONT or CONC that isn't right after the text it is under, or that is under a NAME, unless the record's own
    // reader adds it to the text, as it does for a source's title and an event's or attribute's own text.
    private bool WarnContinuationOutOfPlace(GedcomRecord current)
    {
        var isReadByRecord = current is GedcomSourceRecord { TitleText: not null } or GedcomSourceRecord { OriginatorText: not null }
                or GedcomSourceRecord { PublicationText: not null } or GedcomSourceRecord { TextText: not null }
            || (current is GedcomEvent && level == current.ParsingLevel + 1);

        if (tag is not ("CONT" or "CONC") || customTagParents.Count > 0 || isReadByRecord
            || !IsTextOverManyLines(current, parseState.ParentTag(level), parseState.ParentTag(level - 1)))
        {
            return false;
        }

        Warn(GedcomReaderWarningCode.InvalidValue, $"This {tag} line can't continue the {parseState.ParentTag(level)} above it, so its text, {lineValue}, wasn't read.");
        return true;
    }

    // Adds the CONT and CONC lines under the current line to its value, which is then read as one.
    private void ReadContinuationLines()
    {
        var text = new StringBuilder(lineValue);
        var isAfterContinuation = false;

        while (PeekContinuationLine(isAfterContinuation) is var (continuationTag, continuedText))
        {
            TakeLine();
            isAfterContinuation = true;
            text.Append(continuationTag == "CONT" ? Environment.NewLine : string.Empty).Append(continuedText);
            lineValueType = GedcomLineValueType.DataType;
            emptyPathRead.Paths?.Add(emptyPathRead.Path);
        }

        lineValue = text.ToString();
        previousLine.HasValue = !string.IsNullOrWhiteSpace(lineValue);
    }

    // The next line, if it is a CONT or CONC under the current one. It is parsed apart from the file's other lines,
    // with the same settings, so the parser's state is untouched if it turns out to be another line.
    private (string Tag, string Text)? PeekContinuationLine(bool isAfterContinuation)
    {
        var line = PeekLine();

        // Text with a line break in it, which some programs write, can follow a CONT as a line with no level.
        if (line == null || !(isAfterContinuation || line.Contains(" CON", StringComparison.Ordinal)))
        {
            return null;
        }

        continuationParser ??= new GedcomParser
        {
            AllowHyphenOrUnderscoreInTag = Parser.AllowHyphenOrUnderscoreInTag,
            AllowInformationSeparatorOne = Parser.AllowInformationSeparatorOne,
            AllowLineTabs = Parser.AllowLineTabs,
            AllowTabs = Parser.AllowTabs,
            ApplyConcContOnNewLineHack = Parser.ApplyConcContOnNewLineHack,
            IgnoreInvalidDelim = Parser.IgnoreInvalidDelim,
            IgnoreMissingTerms = Parser.IgnoreMissingTerms,
        };

        if (!isAfterContinuation)
        {
            continuationParser.ResetParseState();
            continuationParser.Charset = Parser.Charset;
            continuationParser.IsGedcom7 = Parser.IsGedcom7;
        }

        (string Tag, string Text)? continuation = null;
        void ReadContinuation(object sender, EventArgs e)
        {
            if (continuationParser.Level == level + 1 && continuationParser.Tag is "CONT" or "CONC")
            {
                continuation = (continuationParser.Tag, continuationParser.LineValue);
            }
        }

        continuationParser.TagFound += ReadContinuation;
        continuationParser.GedcomParse(line);
        continuationParser.TagFound -= ReadContinuation;

        return continuation;
    }

    private void Parser_ParseError(object sender, EventArgs e)
    {
        var error = GedcomParser.GedcomErrorString(Parser.ErrorState);
        Warn(GedcomReaderWarningCode.ParseError, $"This line couldn't be read ({error}), so the file wasn't loaded.");
    }

    private void Parser_TagFound(object sender, EventArgs e)
    {
        var emptyLine = EmptyGedcom7Line(Parser.Level);

        level = Parser.Level;
        xrefId = Parser.XrefID;
        tag = TagMap(Parser.Tag);
        lineValue = Parser.LineValue;
        lineValueType = Parser.LineValueType;
        previousLine = (level, tag, !string.IsNullOrWhiteSpace(lineValue), lineNumber);

        if (level <= unknownTagLevel)
        {
            unknownTagLevel = -1;
        }

        if (Parser.IsGedcom7 && tag == "TAG" && parseState.ParentTag(level) == "SCHMA" && lineValue?.Split(' ') is [var definedTag, _, ..])
        {
            tagsDefinedBySchema.Add(definedTag);
        }

        FollowKindOfRecord();

        GedcomRecord current = null;

        // pop previous levels from the stack
        current = PopStack(level);
        UseTagAsWrittenWhereUnread(current);
        FollowPathsRead();

        // After the stack is popped, as the reader reports some empty structures, such as a NOTE, as it pops them.
        WarnEmptyGedcom7Structure(emptyLine);

        var isUnderKeptCustomTag = KeepCustomTagLine(current) || KeepGedcom7Line(current) || KeepGedcom551Ordinance(current)
            || KeepExtensionUnderValue(current)
            || KeepRepeatedNamePiece(current) || KeepFurtherContact(current) || ReadGedcom7UniqueId(current)
            || KeepFurtherUserReference(current) || KeepFurtherCitationText(current) || KeepNumberOfChildren(current)
            || KeepDateOrTextUnderCitationValue(current) || KeepLineWithoutPlace(current) || KeepUnreadAge(current);

        // After the checks above, so a structure that is kept as read has its CONT lines under it.
        if (!isUnderKeptCustomTag && customTagParents.Count == 0)
        {
            if (lineValueType != GedcomLineValueType.PointerType && IsTextOverManyLines(current, tag, parseState.PreviousTag))
            {
                ReadContinuationLines();
            }

            isUnderKeptCustomTag = WarnContinuationOutOfPlace(current);
        }

        // A PHRASE only belongs to the DATE directly above it, not to a DATE the library doesn't read.
        if (lastDateLine.Date != null && level <= lastDateLine.Level)
        {
            lastDateLine = default;
        }

        if (tag == "PHRASE" && parseState.PreviousTag == "DATE" && lastDateLine.Date != null && level == lastDateLine.Level + 1)
        {
            // GEDCOM 7 gives a date's wording in a PHRASE under it (issue #118). A date such as BEF 1900 can't
            // hold it, so a 7.0 file's PHRASE is then kept as read, to be written back to 7.0.
            var date = lastDateLine.Date;
            var linesUnderDate = date.KeptLinesUnder("DATE", date.Period);

            if (customTagParents.Count == 0)
            {
                ReadContinuationLines();
            }

            // A 5.5.1 date phrase is one line, so wording over several is held with spaces, and kept as read for 7.0.
            var phrase = Util.OnOneLine(lineValue);
            var isOverManyLines = phrase != lineValue;
            var isHeld = lineValueType == GedcomLineValueType.DataType && date.AddPhrase(phrase);

            // The lines kept under the date, such as a TIME read before the PHRASE, stay with it as the PHRASE
            // changes its text, to INT 27 MAR 2022 (Afternoon) for example.
            if (linesUnderDate?.Count > 0)
            {
                var linesUnderHeldDate = date.Gedcom7LinesUnder("DATE", date.Period);

                if (linesUnderHeldDate != linesUnderDate)
                {
                    linesUnderHeldDate.AddRange(linesUnderDate);
                }
            }

            if (Parser.IsGedcom7)
            {
                if ((!isHeld || isOverManyLines) && customTagParents.Count == 0)
                {
                    KeepGedcom7Structure(current, lastDateLine.Date.Gedcom7LinesUnder("DATE", lastDateLine.Date.Period), isGedcom7Only: true);
                }

                isUnderKeptCustomTag = true;
            }
            else if (isHeld)
            {
                isUnderKeptCustomTag = true;
            }
        }

        if (!isUnderKeptCustomTag)
        {
            WarnDeepCustomTag(current);
        }

        if (current == null)
        {
            var hasNoValue = (IsStandardRecordTag(tag) && tag != "NOTE" && !string.IsNullOrEmpty(xrefId)) || (level == 0 && tag is "HEAD" or "TRLR");

            if (hasNoValue && !string.IsNullOrWhiteSpace(lineValue))
            {
                Warn(GedcomReaderWarningCode.InvalidValue, $"A {tag} record has no value of its own, so {lineValue} wasn't read.");
            }

            if (level == 0 && string.IsNullOrEmpty(xrefId) && IsRecordTag(tag))
            {
                if (Parser.IsGedcom7)
                {
                    // 7.0 lets a record that nothing points to leave out its id, so it is given a new one.
                    xrefId = Database.GenerateXref(XrefPrefix(tag));
                }
                else
                {
                    Warn(GedcomReaderWarningCode.RecordWithoutXref, $"This {tag} record has no id, so nothing can point to it, and it wasn't read.");
                }
            }

            switch (tag)
            {
                case "FAM":

                    // must have an xref id to have a family record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomFamilyRecord();
                    }

                    break;
                case "INDI":

                    // must have an xref id to have an individual record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomIndividualRecord();
                    }

                    break;
                case "OBJE":

                    // must have an xref id to have a multimedia record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomMultimediaRecord();
                    }

                    break;
                case "NOTE":

                    // must have an xref id to have a note record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        GedcomNoteRecord note = new GedcomNoteRecord();
                        current = note;

                        // set initial note text if needed
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            note.ParsedText.Append(lineValue);
                        }
                        else if (lineValue != string.Empty)
                        {
                            // pointer to a note, this should not occur
                            // as we should be at level 0 here
                            Warn(GedcomReaderWarningCode.InvalidValue, "This note record has a pointer where its text should be, so the pointer was ignored.");
                        }
                    }

                    break;
                case "REPO":

                    // must have an xref id to have a repository record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomRepositoryRecord();
                    }

                    break;
                case "SOUR":

                    // must have an xref id to have a source record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomSourceRecord();
                    }

                    break;
                case "SUBM":

                    // must have an xref id to have a submitter record
                    // otherwise it can't be referenced anywhere
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomSubmitterRecord();
                    }

                    break;
                case "HEAD":

                    if (Database.Header == null)
                    {
                        current = new GedcomHeader();
                    }
                    else
                    {
                        Warn(GedcomReaderWarningCode.UnknownTag, "The file already has a header, so this one and the lines under it weren't read.");
                    }

                    break;

                case "SUBN":

                    // Submission record
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomSubmissionRecord();
                    }

                    break;

                case "_LOC":

                    // Stand-alone place, pointed to from an event's PLAC (issue #168)
                    if (!string.IsNullOrEmpty(xrefId))
                    {
                        current = new GedcomLocationRecord { Value = RecordValue(), IsPointer = lineValueType == GedcomLineValueType.PointerType };
                    }

                    break;

                case "TRLR":

                    if (HasLinesUnderIt())
                    {
                        Warn(GedcomReaderWarningCode.UnknownTag, "The trailer ends the file, so the lines under it weren't read.");
                    }

                    break;
                default:

                    if ((tag.StartsWith('_') || level == 0) && !string.IsNullOrEmpty(xrefId))
                    {
                        // A top-level record with a custom tag, such as Ancestry's _MTTAG (issue #166), or
                        // one the specification doesn't have, such as MacFamilyTree's LABL (issue #188).
                        if (!tag.StartsWith('_'))
                        {
                            Warn(GedcomReaderWarningCode.UnknownTagKept, $"The reader doesn't read top-level {tag} records, so it and the lines under it were kept as they are.");
                        }

                        var userDefinedRecord = new GedcomUserDefinedRecord
                        {
                            Tag = tag,
                            Value = RecordValue(),
                            IsPointer = lineValueType == GedcomLineValueType.PointerType,
                        };
                        customTagParents.Push((level, userDefinedRecord.Children));
                        customTagOwner = userDefinedRecord;
                        isKeepingGedcom7Structure = false;
                        current = userDefinedRecord;
                    }
                    else if (level == 0 && !IsRecordTag(tag))
                    {
                        // Lines under a record that wasn't read aren't reported again.
                        Warn(GedcomReaderWarningCode.UnknownTag, $"The reader doesn't read top-level {tag} records, so it and the lines under it weren't read.");
                    }

                    break;
            }

            // if we created a new record push it onto the stack
            if (current != null)
            {
                if (!string.IsNullOrEmpty(xrefId))
                {
                    current.XRefID = xrefId;
                }

                if (level == 0)
                {
                    topLevelRecordLines[current] = lineNumber;
                }

                current.Database = parseState.Database;
                current.Level = level;
                parseState.Records.Push(current);
            }
        }
        else if (!isUnderKeptCustomTag && (unknownTagLevel < 0 || level < unknownTagLevel))
        {
            // Lines under a custom tag that belongs to this record are kept with the tag, and those under a dropped
            // tag are dropped with it, so the record's own reader doesn't mistake them for its date, text and so on
            // (issue #166).
            switch (current.RecordType)
            {
                case GedcomRecordType.Header:
                    ReadHeaderRecord();
                    break;
                case GedcomRecordType.Family:
                    ReadFamilyRecord();
                    break;
                case GedcomRecordType.Individual:
                    ReadIndividualRecord();
                    break;
                case GedcomRecordType.Multimedia:
                    ReadMultimediaRecord();
                    break;
                case GedcomRecordType.Note:
                    ReadNoteRecord();
                    break;
                case GedcomRecordType.Repository:
                    ReadRepositoryRecord();
                    break;
                case GedcomRecordType.Source:
                    ReadSourceRecord();
                    break;
                case GedcomRecordType.Submitter:
                    ReadSubmitterRecord();
                    break;
                case GedcomRecordType.Submission:
                    ReadSubmissionRecord();
                    break;

                // Non top level records
                case GedcomRecordType.Event:
                    ReadEventRecord();
                    break;
                case GedcomRecordType.FamilyEvent:
                    ReadEventRecord();
                    break;
                case GedcomRecordType.IndividualEvent:
                    ReadEventRecord();
                    break;

                case GedcomRecordType.Place:
                    ReadPlaceRecord();
                    break;
                case GedcomRecordType.SourceCitation:
                    ReadSourceCitationRecord();
                    break;
                case GedcomRecordType.SpouseSealing:
                    ReadSpouseSealingRecord();
                    break;
                case GedcomRecordType.FamilyLink:
                    ReadFamilyLinkRecord();
                    break;
                case GedcomRecordType.Association:
                    ReadAssociationRecord();
                    break;
                case GedcomRecordType.Name:
                    ReadNameRecord();
                    break;
                case GedcomRecordType.Date:
                    ReadDateRecord();
                    break;
                case GedcomRecordType.RepositoryCitation:
                    ReadRepositoryCitation();
                    break;
                case GedcomRecordType.CustomRecord:
                    ReadEventRecord();
                    break;
                case GedcomRecordType.Location:
                    ReadLocationRecord();
                    break;
                case GedcomRecordType.MultimediaLink:
                    ReadMultimediaLinkRecord();
                    break;
            }
        }

        // Only if nothing else was reported about the line, such as that its tag isn't read here.
        if (unreadValue.Message != null && warnings.Count == unreadValue.WarningCount)
        {
            Warn(GedcomReaderWarningCode.InvalidValue, unreadValue.Message);
        }

        unreadValue = default;
        parseState.AddPreviousTag(tag, level);
    }

    private GedcomRecord PopStack(int level)
    {
        GedcomRecord current = null;

        if (parseState.Records.Count != 0)
        {
            current = parseState.Records.Peek();
        }

        while ((parseState.PreviousTags.Count > 0) &&
               (parseState.PreviousTags.Peek().Level >= level))
        {
            parseState.PreviousTags.Pop();
        }

        while (current != null && level <= current.ParsingLevel)
        {
            switch (current.RecordType)
            {
                // hack for ADDR appearing on INDI, done by Family Tree Maker
                // convert it to a RESI
                case GedcomRecordType.Individual:
                    GedcomIndividualRecord indi = (GedcomIndividualRecord)current;

                    if (indi.Address != null)
                    {
                        ReadAddressAsResidence(indi);
                    }

                    break;

                // hacks to avoid allocating lots of strings, we use a string builder
                // as we have hit the end of the record set the value from the string builder
                case GedcomRecordType.Note:
                    GedcomNoteRecord note = (GedcomNoteRecord)current;
                    note.Text = note.ParsedText.ToString();
                    note.ParsedText = null;

                    if (string.IsNullOrWhiteSpace(note.Text))
                    {
                        Warn(GedcomReaderWarningCode.EmptyNoteDropped, "This note has no text, so it was dropped, along with the links to it.", RecordLine(note), note.XRefID);
                        removedNotes.Add(note.XRefID);
                        current = null;
                    }

                    break;
                case GedcomRecordType.Multimedia:
                    // A FILE line with no name and nothing under it says nothing.
                    var media = (GedcomMultimediaRecord)current;

                    foreach (var emptyFile in media.Files.Where(file => IsEmptyFile(media, file)).ToList())
                    {
                        media.Files.Remove(emptyFile);
                    }

                    break;
                case GedcomRecordType.SourceCitation:
                    GedcomSourceCitation citation = (GedcomSourceCitation)current;
                    if (citation.ParsedText != null)
                    {
                        citation.Text = citation.ParsedText.ToString();
                        citation.ParsedText = null;
                    }

                    break;
                case GedcomRecordType.Name:
                    // A NAME with no value was read for the lines under it, which turned out to be empty.
                    var name = (GedcomName)current;

                    if (name.IsEmpty && parseState.Records.ElementAt(1) is GedcomIndividualRecord { Names: [.., var last] and var names } && ReferenceEquals(last, name))
                    {
                        // By its place, as another name that only cites a source counts as equal to it.
                        names.RemoveAt(names.Count - 1);
                    }

                    break;
                case GedcomRecordType.Source:
                    GedcomSourceRecord source = (GedcomSourceRecord)current;
                    if (source.TitleText != null)
                    {
                        source.Title = source.TitleText.ToString();
                        source.TitleText = null;
                    }
                    else if (source.OriginatorText != null)
                    {
                        source.Originator = source.OriginatorText.ToString();
                        source.OriginatorText = null;
                    }
                    else if (source.PublicationText != null)
                    {
                        source.PublicationFacts = source.PublicationText.ToString();
                        source.PublicationText = null;
                    }
                    else if (source.TextText != null)
                    {
                        source.Text = source.TextText.ToString();
                        source.TextText = null;
                    }

                    break;
            }

            if (current != null)
            {
                // ensure database is set on all records
                // or at least those that have been pushed on the stack
                if (current.Database != Database)
                {
                    current.Database = Database;
                }

                // pop as we are at a higher level now
                if (current.Level == 0 && current.RecordType != GedcomRecordType.Header)
                {
                    AddTopLevelRecord(current);

                    if (current is GedcomMultimediaRecord multimedia)
                    {
                        WarnAboutMissingFile(multimedia);
                    }
                }

                current = null;
            }

            parseState.Records.Pop();

            if (parseState.Records.Count > 0)
            {
                current = parseState.Records.Peek();
            }
        }

        return current;
    }

    private void ReadAddressAsResidence(GedcomIndividualRecord individual)
    {
        Warn(GedcomReaderWarningCode.AddressReadAsResidence, "This person has an ADDR line directly under them, which isn't valid GEDCOM, so the address was read as a residence (RESI).", RecordLine(individual), individual.XRefID);

        individual.Events.Add(new GedcomIndividualEvent
        {
            EventType = GedcomEventType.RESIFact,
            Database = Database,
            Level = individual.Level + 1,
            IndiRecord = individual,
            Address = individual.Address,
        });

        individual.Address = null;
    }

    private static bool IsEmptyFile(GedcomMultimediaRecord multimedia, GedcomMultimediaFile file)
    {
        return string.IsNullOrEmpty(file.Filename + file.Format + file.Title + file.SourceMediaType) && !file.IsPrimary
            && multimedia.KeptLinesUnder($"FILE {file.Filename}", file.Filename) is not { Count: > 0 };
    }

    // The 7.0 writer has to leave out what names no file, so the caller is told while there is time to add one.
    private void WarnAboutMissingFile(GedcomMultimediaRecord multimedia)
    {
        if (multimedia.IsInsideCustomTag)
        {
            return;
        }

        if (multimedia.Files.All(file => string.IsNullOrWhiteSpace(file.Filename)))
        {
            Warn(GedcomReaderWarningCode.MultimediaWithoutFile, "This multimedia record names no file, which GEDCOM 7.0 requires, so it can't be saved as 7.0.", RecordLine(multimedia), multimedia.XRefID);
        }
        else if (multimedia.Files.Any(file => string.IsNullOrWhiteSpace(file.Filename)))
        {
            Warn(GedcomReaderWarningCode.MultimediaWithoutFile, "This multimedia record has a file with no name, which GEDCOM 7.0 requires, so that file can't be saved as 7.0.", RecordLine(multimedia), multimedia.XRefID);
        }
    }

    // Two records of the same kind with one id, such as two 0 @I1@ INDI, aren't valid GEDCOM, but mustn't
    // stop the file loading (issue #181). The later record gets a new id, so both are kept and saved. A
    // link can't tell the two apart, so links find the first. Records of different kinds with one id are
    // given ids of their own before they get here (see FollowKindOfRecord).
    private void AddTopLevelRecord(GedcomRecord record)
    {
        var database = parseState.Database;

        if (database[record.XRefID] != null)
        {
            record.XRefID = database.GenerateXref(XrefPrefix(record.XRefID));
            Warn(GedcomReaderWarningCode.DuplicateXref, $"This {record.GedcomTag} record has the same id as an earlier {record.GedcomTag} record, so it was given the id {record.XRefID}. Links to the id find the earlier record.", RecordLine(record), record.XRefID);
        }

        if (record.AutomatedRecordId != null)
        {
            record.RecordNumberSystemId = fileProgramId;
        }

        foreach (var recordNumber in record.CustomTags.Where(customTag => customTag.Tag == "RIN"))
        {
            recordNumber.RecordNumberSystemId = fileProgramId;
        }

        database.Add(record.XRefID, record);
    }

    // Some programs give records of different kinds the same id: MacFamilyTree's _PTF and _STF records
    // (issue #180), and programs that number each kind of record from 1, so 0 @1@ INDI and 0 @1@ FAM
    // (issue #181). A link's tag names the kind of record it points to, as in 1 WIFE @1@ or
    // 1 _STF @TF0@, so the file isn't ambiguous. Each kind but one gets a new id here, and each record and
    // link uses the id for its kind, so every link still finds the right record. A standard record keeps
    // the file's id, so standard links that name no kind still find it.
    private void FollowKindOfRecord()
    {
        if (sharedXrefs.Count == 0)
        {
            return;
        }

        if (!kindXrefsReady)
        {
            GiveEachKindAnId();
        }

        if (level == 0 && !string.IsNullOrEmpty(xrefId))
        {
            var kindXref = XrefForKind(xrefId, tag);

            if (kindXref != xrefId)
            {
                Warn(GedcomReaderWarningCode.DuplicateXref, $"This {tag} record has the same id as a record of another kind, so it was given the id {kindXref}. Links whose tag names a {tag} record find it.", lineNumber, kindXref);
                xrefId = kindXref;
            }
        }
        else if (lineValueType == GedcomLineValueType.PointerType)
        {
            lineValue = XrefForKind(lineValue, KindOfPointer(tag));
        }
    }

    private void GiveEachKindAnId()
    {
        foreach (var (fileXref, kinds) in sharedXrefs)
        {
            // The id as the parser hands it over, which is a new one when the file's ids are replaced.
            var xref = xrefCollection[fileXref, 0, fileXref.Length];
            var keeper = kinds.Find(IsStandardRecordTag) ?? kinds[0];

            foreach (var kind in kinds.Where(kind => kind != keeper))
            {
                kindXrefs[(xref, kind)] = Database.GenerateXref(XrefPrefix(xref));
            }
        }

        kindXrefsReady = true;
    }

    private string XrefForKind(string xref, string kind)
    {
        return kindXrefs.TryGetValue((xref, kind), out var kindXref) ? kindXref : xref;
    }

    // The tag of the kind of record a pointer with this tag points to. ANCI and DESI point to the
    // submitters interested in a person's ancestors or descendants. A custom pointer, such as _STF, points
    // to a custom record with the same tag.
    private static string KindOfPointer(string pointerTag)
    {
        return pointerTag switch
        {
            "ALIA" or "ASSO" or "CHIL" or "HUSB" or "WIFE" => "INDI",
            "ANCI" or "DESI" => "SUBM",
            "FAMC" or "FAMS" => "FAM",
            _ => pointerTag,
        };
    }

    // Reports a problem on the current line, against the top-level record being read, if there is one.
    private void Warn(GedcomReaderWarningCode code, string message)
    {
        var record = parseState.Records.LastOrDefault();

        Warn(code, message, lineNumber, record?.XRefID);
    }

    private void Warn(GedcomReaderWarningCode code, string message, int line, string xref)
    {
        warnings.Add(new GedcomReaderWarning(line, code, message, xref));
    }

    // The line before, if it is a substructure of a 7.0 file with no value and nothing under it: "A structure must
    // have either a non-empty payload or at least 1 substructure" (gedcom-1-hierarchical-container-format.md), so the
    // 7.0 writer leaves it out. 5.5.1 allows such a line. A record may have nothing under it, as in FamilySearch's
    // xref.ged; CONT and CONC are pseudo-structures, which may be empty. A line under a tag reported as unknown isn't
    // reported. It is called before the next line is read, with the next line's level.
    private (int Number, string Tag, string Xref)? EmptyGedcom7Line(int nextLevel)
    {
        var (emptyLevel, emptyTag, hasValue, number) = previousLine;

        if (!Parser.IsGedcom7 || number == 0 || emptyLevel == 0 || hasValue || nextLevel > emptyLevel || emptyTag is "CONT" or "CONC"
            || (unknownTagLevel >= 0 && emptyLevel > unknownTagLevel))
        {
            return null;
        }

        return (number, emptyTag, parseState.Records.LastOrDefault()?.XRefID);
    }

    // Reports an empty 7.0 structure, unless the reader has already reported its line, as it does an empty NOTE.
    private void WarnEmptyGedcom7Structure((int Number, string Tag, string Xref)? emptyLine)
    {
        if (emptyLine is not var (number, emptyTag, xref) || warnings.Exists(warning => warning.LineNumber == number))
        {
            return;
        }

        Warn(
            GedcomReaderWarningCode.InvalidValue,
            $"This {emptyTag} has no value and nothing under it, which GEDCOM 7.0 doesn't allow, so the GEDCOM 7.0 writer leaves it out.",
            number,
            xref);
    }

    // Reports a tag the reader doesn't read where it is. Directly under a record it is kept like a custom
    // tag, with the lines under it (issue #188); deeper down it is dropped. Custom tags are kept (issue
    // #166), and the lines under a kept or dropped tag go with it, so neither is reported.
    private void WarnUnknownTag()
    {
        var isUnderKeptTag = customTagParents.Count > 0;

        if (tag.StartsWith('_') || isUnderKeptTag || (unknownTagLevel >= 0 && level > unknownTagLevel))
        {
            return;
        }

        var current = parseState.Records.Peek();

        // A CONT or CONC line continues the value above it, so on its own it would be written back in the
        // wrong place.
        if (tag is not ("CONT" or "CONC") && CanKeepTagOn(current))
        {
            StartCustomTag(current);
            current.CustomTags[^1].IsUnknownToGedcom7 = !Gedcom7UnreadTags.IsValidUnder(current, tag);
            Warn(GedcomReaderWarningCode.UnknownTagKept, $"The reader doesn't read {tag} here, so it and the lines under it were kept as they are.");
            return;
        }

        WarnDroppedTag();
    }

    private void WarnDroppedTag()
    {
        unknownTagLevel = level;
        Warn(GedcomReaderWarningCode.UnknownTag, $"The reader doesn't read {tag} here, so it and the lines under it were dropped.");
    }

    // Reports a custom tag that isn't directly under a record, where it would be kept, nor under a value it can be kept
    // with, unless it is one that the library reads.
    private void WarnDeepCustomTag(GedcomRecord current)
    {
        if (!tag.StartsWith('_') || customTagParents.Count > 0 || current == null || CanKeepTagOn(current)
            || (unknownTagLevel >= 0 && level > unknownTagLevel)
            || current is GedcomCustomRecord or GedcomLocationRecord or GedcomUserDefinedRecord || IsReadUnderValue(current))
        {
            return;
        }

        WarnDroppedTag();
    }

    // The custom tags the library reads under a value, and writes to 7.0 too: the kind of parent under a family's CHIL, and
    // the file to show first under a multimedia record's FILE. A 7.0 file's _PRIM with lines under it is kept with them.
    private bool IsReadUnderValue(GedcomRecord current)
    {
        return (current is GedcomFamilyRecord && tag is "_FREL" or "_MREL" && parseState.PreviousTag == "CHIL")
            || (current is GedcomMultimediaRecord && tag == "_PRIM" && level == current.ParsingLevel + 2 && IsPrimaryMark()
                && !(Parser.IsGedcom7 && HasLinesUnderIt()));
    }

    // The line the record starts on, or the current line for a record that isn't top-level.
    private int RecordLine(GedcomRecord record)
    {
        return topLevelRecordLines.TryGetValue(record, out var line) ? line : lineNumber;
    }

    // Notes a pointer on the current line, to check once the whole file is read that it points to a
    // record of the kind its tag names.
    private void AddReference(string xref)
    {
        missingReferences.Add((xref, lineNumber, KindOfPointer(tag)));
    }

    // Whether a link's kind is a standard record, so the link can be checked against it. A link with any
    // other tag, such as one kept under a custom tag, may point to any kind of record.
    private static bool IsStandardKind(string kind)
    {
        return kind is "FAM" or "INDI" or "NOTE" or "OBJE" or "REPO" or "SOUR" or "SUBM" or "SUBN";
    }

    // The letters an id starts with, such as TF for TF0, so a new id looks like the one it replaces.
    private static string XrefPrefix(string xref)
    {
        var prefix = new string(xref.TakeWhile(char.IsLetter).ToArray());

        return prefix.Length > 0 ? prefix : "XREF";
    }

    // Reads the id on each level 0 line, as in 0 @I1@ INDI, before the file is parsed.
    // When the file's ids are kept, an id the reader makes up for an inline record, such as NOTE1, mustn't
    // be one a record later in the file uses (issue #75), so each is reserved. Ids that records of more
    // than one kind use are noted, so each kind can be given an id of its own (issues #180 and #181).
    private void ScanXrefsInFile(string gedcomFile, Encoding encoding)
    {
        var kindsByXref = new Dictionary<string, List<string>>();
        xrefsInFile = [];

        foreach (var line in File.ReadLines(gedcomFile, encoding))
        {
            var trimmed = line.TrimStart();
            var start = trimmed.IndexOf('@');

            if (!trimmed.StartsWith('0') || start < 1 || trimmed[1..start].Trim().Length > 0)
            {
                continue;
            }

            var end = trimmed.IndexOf('@', start + 1);

            if (end <= start + 1)
            {
                continue;
            }

            var xref = trimmed[(start + 1)..end].Trim();
            xrefsInFile.Add(xref);

            var recordTag = trimmed[(end + 1)..].TrimStart().Split(' ')[0];

            // Every other top-level line with an id is read as a record, kept as it is if the library
            // doesn't model it (issue #188).
            if (recordTag is "HEAD" or "TRLR")
            {
                continue;
            }

            if (!kindsByXref.TryGetValue(xref, out var kinds))
            {
                kinds = [];
                kindsByXref[xref] = kinds;
            }

            if (!kinds.Contains(recordTag))
            {
                kinds.Add(recordTag);
            }
        }

        sharedXrefs = kindsByXref.Where(entry => entry.Value.Count > 1).ToDictionary(entry => entry.Key, entry => entry.Value);
        ReserveXrefsInFile();
    }

    // Reads the header ahead of the parse for HEAD > GEDC > VERS, as version-detection.md does. 7.0 lets the
    // header's substructures come in any order, so the lines before GEDC must follow 7.0's rules too, or a
    // SCHMA, a SNOTE pointer or an extension structure there would be dropped.
    private static bool HeaderSaysGedcom7(string gedcomFile, Encoding encoding)
    {
        var isInGedc = false;

        foreach (var line in File.ReadLines(gedcomFile, encoding))
        {
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (fields.Length < 2)
            {
                continue;
            }

            var (lineLevel, lineTag) = (fields[0], fields[1]);

            if (lineLevel == "0" && lineTag != "HEAD")
            {
                break;
            }

            if (lineLevel == "1")
            {
                isInGedc = lineTag == "GEDC";
            }
            else if (lineLevel == "2" && isInGedc && lineTag == "VERS")
            {
                return fields.Length > 2 && fields[2].StartsWith("7.", StringComparison.Ordinal);
            }
        }

        return false;
    }

    // When the file's ids are kept, stops the database handing out one the file uses (issue #75). Called
    // after the scan, and again whenever ResetParse starts a new database (issue #184).
    private void ReserveXrefsInFile()
    {
        if (ReplaceXRefs)
        {
            return;
        }

        foreach (var xref in xrefsInFile)
        {
            Database.ReserveXref(xref);
        }
    }

    // The tags of the top-level records the specification defines, and custom ones, which the reader
    // expects to have an id.
    private static bool IsRecordTag(string recordTag)
    {
        return IsStandardRecordTag(recordTag) || recordTag.StartsWith('_');
    }

    // The tags of the top-level records the specification defines. One of these keeps an id it shares
    // with a record of another kind, so the links to it still find it (issue #180).
    private static bool IsStandardRecordTag(string recordTag)
    {
        return recordTag is "FAM" or "INDI" or "NOTE" or "OBJE" or "REPO" or "SOUR" or "SUBM" or "SUBN";
    }

    private void ResetParse()
    {
        // set specialist IndexedKeyCollection that supports replacing xrefs
        xrefCollection = new XRefIndexedKeyCollection();

        // always replace xrefs
        xrefCollection.ReplaceXRefs = ReplaceXRefs;
        Parser.XrefCollection = xrefCollection;

        Parser.ResetParseState();
        Parser.IsGedcom7 = headerSaysGedcom7;
        parseState = new GedcomParseState();
        xrefCollection.Database = parseState.Database;
        ReserveXrefsInFile();
        missingReferences = [];
        sourceCitations = new List<GedcomSourceCitation>();
        repoCitations = new List<GedcomRepositoryCitation>();
        customTagParents.Clear();
        pathsRead.Clear();
        emptyPathRead = default;
        linesBesideValues.Clear();
        tagsDefinedBySchema.Clear();
        hasUnreadableAnsel = false;
        characterSet = string.Empty;
        charsetLine = 1;
        citationOfInlineSource = null;
        kindXrefs.Clear();
        kindXrefsReady = false;
        warnings.Clear();
        topLevelRecordLines.Clear();
        fileWithoutName = null;
        fileProgramId = string.Empty;
        unknownTagLevel = -1;
        lastDateLine = default;
        previousLine = default;

        removedNotes = new List<string>();
        noteLinks = [];
        lineNumber = 0;
        nextLine = null;
        uncountedLineCount = 0;
        emptyLineCount = 0;
        continuationParser = null;

        Database.Loading = true;
    }

    private void Flush()
    {
        // process / clean up anything left in the parser
        PopStack(0);
    }

    private bool AddressParse(GedcomAddress address, string tag, string lineValue, GedcomLineValueType lineValueType)
    {
        bool done = false;

        // TODO: checking for ADDR is wrong, doesn't work properly, ok to just
        // check address is not null?  Real solution is to use a stack for PreviousTag
        // like it should have been doing in the first place
        // PreviousTag is now using a stack so will return the parent tag, which should be ADDR
        if (address != null && parseState.PreviousTag == "ADDR")
        {
            switch (tag)
            {
                case "CONT":
                case "CONC":
                    address.AddressLine += ContinuedText();
                    address.MoveLinesUnder("ADDR", address.AddressLine);
                    done = true;
                    break;
                case "ADR1":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.AddressLine1 = lineValue;
                    }

                    done = true;
                    break;
                case "ADR2":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.AddressLine2 = lineValue;
                    }

                    done = true;
                    break;
                case "ADR3":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.AddressLine3 = lineValue;
                    }

                    done = true;
                    break;
                case "CITY":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.City = lineValue;
                    }

                    done = true;
                    break;
                case "STAE":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.State = lineValue;
                    }

                    done = true;
                    break;
                case "POST":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.PostCode = lineValue;
                    }

                    done = true;
                    break;
                case "CTRY":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        address.Country = lineValue;
                    }

                    done = true;
                    break;
            }
        }

        return done;
    }

    private void DateParse(GedcomDate date, string lineValue)
    {
        date.ParseDateString(lineValue);

        if (date.HasUnknownCalendar)
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"The library doesn't know the calendar of {lineValue}, so the date was kept as text.");
            return;
        }

        // no parsed date, perhaps it was an age?
        if (date.DateTime1 == null)
        {
            // date handling is severly broken in genealogy applications,
            // with many not taking any notice of the mandated formats when
            // outputting gedcom, and some such as Family Tree Maker
            // inserting what belongs in AGE as the date, e.g. INFANT

            // this is the date record
            GedcomRecord record = parseState.Records.Pop();

            // this is the one we are interested in
            record = parseState.Records.Peek();

            // put the date record back
            parseState.Records.Push(date);

            GedcomIndividualEvent ev = record as GedcomIndividualEvent;
            if (ev != null)
            {
                GedcomAge age = GedcomAge.Parse(lineValue, Database);
                if (age != null)
                {
                    // we have a valid age, could calc a date at some point
                    // based off birth of individual, don't do that here though

                    // don't clear lineValue, we need something to keep
                    // the event active!
                    ev.Age = age;
                }
            }
        }
    }

    private void ReadHeaderRecord()
    {
        GedcomHeader headerRecord;

        headerRecord = parseState.Records.Peek() as GedcomHeader;

        if (tag.StartsWith('_'))
        {
            // Kept as a custom tag.
            return;
        }

        if (level == headerRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "CHAR":
                    charsetLine = lineNumber;
                    characterSet = lineValue?.Trim() ?? string.Empty;

                    // special case to get the character set we should be using
                    // only do if charset is unknown or we will get in a nice loop
                    if (Parser.Charset == GedcomCharset.Unknown)
                    {
                        Encoding enc = null;
                        GedcomCharset charset = GedcomCharset.Unsupported;
                        switch (characterSet.ToUpperInvariant())
                        {
                            case var _ when Parser.IsGedcom7:
                                // 7.0 is always UTF-8, and has no CHAR.
                                charset = GedcomCharset.UTF16LE;
                                break;
                            case "ANSEL":
                                charset = GedcomCharset.Ansel;
                                enc = new AnselEncoder();
                                break;
                            case not ("UTF-8" or "UTF8" or "ASCII") when isValidUtf8:
                                // The program wrote UTF-8 and named the character set of the computer it ran on.
                                charset = GedcomCharset.UTF16LE;
                                break;
                            case "ANSI":
                                charset = GedcomCharset.Ansi;
                                enc = Encoding.GetEncoding(1252);
                                break;
                            case "IBMPC": // Not a valid character set as the code page is ambiguous, but we try to import it anyway.
                                enc = Encoding.GetEncoding(437);
                                break;
                            case "UTF-8": // The GEDCOM 5.5.1 spelling.
                            case "UTF8": // Non-standard, but written by some programs.
                                // This is correct: the file is already being read as UTF-8 (the default
                                // encoding), so the text has already been converted to UTF-16 strings.
                                charset = GedcomCharset.UTF16LE;
                                break;
                            case "ASCII":
                                // UTF-8 has ASCII's letters, and any others, which ASCII would lose, are read as they are in a UTF-8 file.
                                charset = GedcomCharset.Ascii;
                                break;
                            default:
                                enc = NamedEncoding(characterSet);
                                break;
                        }

                        if (enc != null)
                        {
                            stream.Close();
                            stream.Dispose();
                            stream = OpenFile(enc);

                            ResetParse();
                        }

                        Parser.Charset = charset;
                    }

                    break;
                case "SOUR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.ApplicationSystemId = lineValue;
                        fileProgramId = lineValue;
                    }

                    break;
                case "DEST":
                case "PLAC":
                case "SUBN":
                    // The library has no property for these, so they are written back as they were read.
                    StartCustomTag(headerRecord);
                    break;
                case "GEDC":
                    break;
                case "SUBM":
                    string submXref = AddSubmitterRecord(headerRecord);
                    headerRecord.SubmitterXRefID = submXref;
                    break;
                case "COPR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.Copyright = lineValue;
                    }

                    break;
                case "FILE":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.Filename = lineValue;
                    }

                    break;
                case "LANG":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.Language = lineValue;
                    }

                    break;
                case "DATE":
                    GedcomDate date = new GedcomDate(Database);
                    date.Level = level;
                    parseState.Records.Push(date);
                    headerRecord.TransmissionDate = date;
                    level++;
                    ReadDateRecord();
                    level--;
                    parseState.Records.Pop();
                    break;
                case "NOTE":
                    AddNoteRecord(headerRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (level == headerRecord.ParsingLevel + 2)
        {
            switch (tag)
            {
                case "NAME" when parseState.PreviousTag == "SOUR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.ApplicationName = lineValue;
                    }

                    break;
                case "VERS":
                    switch (parseState.ParentTag(level))
                    {
                        case "SOUR":
                            if (lineValueType == GedcomLineValueType.DataType)
                            {
                                headerRecord.ApplicationVersion = lineValue;
                            }

                            break;
                        case "CHAR":
                            break;
                        case "GEDC":
                            break;
                        default:
                            WarnUnknownTag();
                            break;
                    }

                    break;
                case "FORM" when parseState.ParentTag(level) == "GEDC":
                    break;
                case "CORP" when parseState.PreviousTag == "SOUR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.Corporation = lineValue;
                    }

                    break;

                case "DATA" when parseState.PreviousTag == "SOUR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.SourceName = lineValue;
                    }

                    break;
                case "TIME" when parseState.PreviousTag == "DATE":
                    // The time of day under HEAD.DATE, the transmission date.
                    if (lineValueType == GedcomLineValueType.DataType && headerRecord.TransmissionDate != null)
                    {
                        headerRecord.TransmissionDate.Time = lineValue;
                    }

                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (level == headerRecord.ParsingLevel + 3)
        {
            switch (tag)
            {
                case "DATE":
                    GedcomDate date = new GedcomDate(Database);
                    date.Level = level;
                    parseState.Records.Push(date);
                    headerRecord.SourceDate = date;
                    level++;
                    ReadDateRecord();
                    level--;
                    parseState.Records.Pop();
                    break;
                case "COPR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.SourceCopyright = lineValue;
                    }

                    break;
                case "ADDR":
                    if (headerRecord.CorporationAddress == null)
                    {
                        headerRecord.CorporationAddress = new GedcomAddress();
                        headerRecord.CorporationAddress.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        headerRecord.CorporationAddress.AddressLine = lineValue;
                    }

                    break;
                case "PHON":
                    if (headerRecord.CorporationAddress == null)
                    {
                        headerRecord.CorporationAddress = new GedcomAddress();
                        headerRecord.CorporationAddress.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Phone1))
                        {
                            headerRecord.CorporationAddress.Phone1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Phone2))
                        {
                            headerRecord.CorporationAddress.Phone2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Phone3))
                        {
                            headerRecord.CorporationAddress.Phone3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 phone numbers are allowed
                        }
                    }

                    break;
                case "EMAIL":
                    if (headerRecord.CorporationAddress == null)
                    {
                        headerRecord.CorporationAddress = new GedcomAddress();
                        headerRecord.CorporationAddress.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Email1))
                        {
                            headerRecord.CorporationAddress.Email1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Email2))
                        {
                            headerRecord.CorporationAddress.Email2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Email3))
                        {
                            headerRecord.CorporationAddress.Email3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 emails are allowed
                        }
                    }

                    break;
                case "FAX":
                    if (headerRecord.CorporationAddress == null)
                    {
                        headerRecord.CorporationAddress = new GedcomAddress();
                        headerRecord.CorporationAddress.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Fax1))
                        {
                            headerRecord.CorporationAddress.Fax1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Fax2))
                        {
                            headerRecord.CorporationAddress.Fax2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Fax3))
                        {
                            headerRecord.CorporationAddress.Fax3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 fax numbers are allowed
                        }
                    }

                    break;
                case "WWW":
                    if (headerRecord.CorporationAddress == null)
                    {
                        headerRecord.CorporationAddress = new GedcomAddress();
                        headerRecord.CorporationAddress.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Www1))
                        {
                            headerRecord.CorporationAddress.Www1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Www2))
                        {
                            headerRecord.CorporationAddress.Www2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(headerRecord.CorporationAddress.Www3))
                        {
                            headerRecord.CorporationAddress.Www3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 urls are allowed
                        }
                    }

                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (level != headerRecord.ParsingLevel + 4 || !AddressParse(headerRecord.CorporationAddress, tag, lineValue, lineValueType))
        {
            WarnUnknownTag();
        }
    }

    private void ReadFamilyRecord()
    {
        GedcomFamilyRecord familyRecord;

        // allowed sub records
        GedcomFamilyEvent familyEvent;

        familyRecord = parseState.Records.Peek() as GedcomFamilyRecord;

        if (tag.StartsWith("_"))
        {
            switch (tag)
            {
                case "_MSTAT":
                    try
                    {
                        familyRecord.StartStatus = EnumHelper.Parse<MarriageStartStatus>(lineValue, true);
                    }
                    catch
                    {
                        KeepUnreadValue(familyRecord, "isn't a marriage start status the library knows");
                    }

                    break;
                case "_FREL" when parseState.PreviousTag == "CHIL":
                case "_MREL" when parseState.PreviousTag == "CHIL":
                    var linkTo = tag == "_MREL" ? GedcomAdoptionType.Wife : GedcomAdoptionType.Husband;

                    switch (lineValue)
                    {
                        case "Natural":
                            familyRecord.SetLinkageType(familyRecord.Children[^1], PedigreeLinkageType.Birth, linkTo);
                            break;
                        case "Adopted":
                            familyRecord.SetLinkageType(familyRecord.Children[^1], PedigreeLinkageType.Adopted, linkTo);
                            break;
                        default:
                            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a value the reader understands for {tag}, so it was kept as text.");
                            break;
                    }

                    ReadParentPedigreeLine(familyRecord);
                    break;
                default:
                    GedcomCustomRecord custom = new GedcomCustomRecord();
                    custom.Level = level;
                    custom.XRefID = xrefId;
                    custom.Tag = tag;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        custom.Classification = lineValue;
                    }

                    // TODO: may want to use customs at some point
                    // familyRecord.Events.Add(custom);
                    parseState.Records.Push(custom);
                    break;
            }
        }
        else if (level == familyRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "RESN":
                    ReadRestrictionNotice(familyRecord);
                    break;
                case "ANUL":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.ANUL);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "CENS":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.CENS_FAM);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "DIV":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.DIV);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "DIVF":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.DIVF);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "ENGA":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.ENGA);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MARB":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MARB);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MARC":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MARC);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MARR":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MARR);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MRCI": // Non-standard civil marriage, written by MacFamilyTree (issue #188).
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MRCI);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MARL":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MARL);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "MARS":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.MARS);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "RESI":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.RESI);
                    ReadEventPayload(familyEvent);
                    parseState.Records.Push(familyEvent);

                    break;
                case "EVEN":

                    // event
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.GenericEvent);

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        familyEvent.EventName = lineValue;
                    }

                    parseState.Records.Push(familyEvent);

                    break;
                case "FACT" when Parser.IsGedcom7:

                    // A 7.0 family attribute, read like an individual's FACT.
                    familyEvent = familyRecord.AddNewEvent(GedcomEventType.GenericFact);

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        familyEvent.EventName = lineValue;
                    }

                    parseState.Records.Push(familyEvent);

                    break;
                case "ASSO" when Parser.IsGedcom7 && lineValueType == GedcomLineValueType.PointerType:
                    GedcomAssociation association = new GedcomAssociation();
                    association.Level = level;
                    association.Individual = lineValue;

                    AddReference(lineValue);

                    familyRecord.Associations.Add(association);
                    parseState.Records.Push(association);

                    break;

                case "HUSB":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        familyRecord.Husband = lineValue;
                        AddReference(lineValue);
                    }

                    break;
                case "WIFE":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        familyRecord.Wife = lineValue;
                        AddReference(lineValue);
                    }

                    break;
                case "CHIL":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        familyRecord.Children.Add(lineValue);
                        AddReference(lineValue);
                    }

                    break;
                case "NCHI":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // A value that isn't a number is kept by KeepNumberOfChildren.
                        familyRecord.NumberOfChildren = int.Parse(lineValue, NumberStyles.Integer, CultureInfo.InvariantCulture);
                    }

                    break;
                case "SUBM":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        familyRecord.SubmitterRecords.Add(lineValue);
                        AddReference(lineValue);
                    }
                    else
                    {
                        familyRecord.SubmitterRecords.Add(AddSubmitterRecord(familyRecord));
                    }

                    break;
                case "SLGS": // LDS spouse sealing.
                    var sealing = new GedcomSpouseSealingRecord();
                    sealing.Description = lineValue;
                    sealing.Level = level;
                    familyRecord.SpouseSealings.Add(sealing);
                    parseState.Records.Push(sealing);

                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        familyRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        familyRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    familyRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(familyRecord);
                    break;
                case "SOUR":
                    AddSourceCitation(familyRecord);
                    break;
                case "OBJE":
                    AddMultimediaRecord(familyRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                    parseState.PreviousTag == "REFN" &&
                    level == parseState.PreviousLevel + 1)
        {
            if (tag == "TYPE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    familyRecord.UserReferenceType = lineValue;
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }

        // not valid GEDCOM, but Family Tree Maker adds ADOP/FOST tags
        // to CHIL in a FAM, this is apparently valid in GEDCOM < 5.5
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                 parseState.PreviousTag == "CHIL" &&
                 level == parseState.PreviousLevel + 1)
        {
            string childID = familyRecord.Children[familyRecord.Children.Count - 1];
            switch (tag)
            {
                case "ADOP":
                    switch (lineValue)
                    {
                        case "HUSB":
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Adopted, GedcomAdoptionType.Husband);
                            break;
                        case "WIFE":
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Adopted, GedcomAdoptionType.Wife);
                            break;
                        case "BOTH":
                        default:
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Adopted);
                            break;
                    }

                    ReadParentPedigreeLine(familyRecord);
                    break;
                case "FOST":
                    switch (lineValue)
                    {
                        case "HUSB":
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Foster, GedcomAdoptionType.Husband);
                            break;
                        case "WIFE":
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Foster, GedcomAdoptionType.Wife);
                            break;
                        case "BOTH":
                        default:
                            familyRecord.SetLinkageType(childID, PedigreeLinkageType.Foster);
                            break;
                    }

                    ReadParentPedigreeLine(familyRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadIndividualRecord()
    {
        GedcomIndividualRecord individualRecord;

        individualRecord = parseState.Records.Peek() as GedcomIndividualRecord;

        GedcomIndividualEvent individualEvent;

        // Family Tree Maker's own tags for some facts become a generic fact or event. Its text is the line's value, and
        // its TYPE, which code sees as Classification, is the kind of fact the tag stands for.
        string customToGenericClassification = string.Empty;

        if (tag.StartsWith("_"))
        {
            switch (tag)
            {
                case "_MILT":
                    tag = "EVEN";
                    customToGenericClassification = "Military Service";
                    break;

                case "_MDCL":
                    tag = "FACT";
                    customToGenericClassification = "Medical";
                    break;

                case "_HEIG":
                    tag = "FACT";
                    customToGenericClassification = "Height";
                    break;

                case "_WEIG":
                    tag = "FACT";
                    customToGenericClassification = "Weight";
                    break;
                default:
                    GedcomCustomRecord custom = new GedcomCustomRecord();
                    custom.Level = level;
                    custom.XRefID = xrefId;
                    custom.Tag = tag;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        custom.Classification = lineValue;

                        // _UID is also kept as a custom record, so code that reads it from there still works.
                        if (tag == "_UID")
                        {
                            individualRecord.UniqueIds.Add(lineValue);
                        }
                    }

                    individualRecord.Custom.Add(custom);
                    parseState.Records.Push(custom);
                    break;
            }
        }

        if (level == individualRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "FAMC":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        GedcomFamilyLink childIn = new GedcomFamilyLink();
                        childIn.Level = level;
                        childIn.Family = lineValue;
                        childIn.Individual = individualRecord.XRefID;

                        AddReference(lineValue);

                        individualRecord.ChildIn.Add(childIn);
                        parseState.Records.Push(childIn);
                    }

                    break;
                case "FAMS":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        GedcomFamilyLink spouseIn = new GedcomFamilyLink();
                        spouseIn.Level = level;
                        spouseIn.Family = lineValue;
                        spouseIn.Individual = individualRecord.XRefID;
                        spouseIn.PreferedSpouse = individualRecord.SpouseIn.Count == 0;

                        AddReference(lineValue);

                        individualRecord.SpouseIn.Add(spouseIn);
                        parseState.Records.Push(spouseIn);
                    }

                    break;
                case "ASSO":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        GedcomAssociation association = new GedcomAssociation();
                        association.Level = level;
                        association.Individual = lineValue;

                        AddReference(lineValue);

                        individualRecord.Associations.Add(association);
                        parseState.Records.Push(association);
                    }

                    break;
                case "RESN":
                    ReadRestrictionNotice(individualRecord);
                    break;
                case "NAME":
                    // Some files leave the value out and give the name only in the pieces under it.
                    var hasValue = lineValueType == GedcomLineValueType.DataType;

                    if (hasValue || HasLinesUnderIt())
                    {
                        GedcomName name = new GedcomName();
                        name.Database = parseState.Database;
                        name.Level = level;

                        if (hasValue)
                        {
                            name.Name = lineValue;
                        }

                        name.PreferredName = individualRecord.Names.Count == 0;

                        individualRecord.Names.Add(name);
                        parseState.Records.Push(name);
                    }

                    break;

                // Invalid, but seen from Family Origins, Family Tree Maker, Personal Ancestral File, and Legacy
                case "AKA":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomName name = new GedcomName();
                        name.Database = parseState.Database;
                        name.Level = level;
                        name.Name = lineValue;
                        name.Type = "aka";
                        name.PreferredName = individualRecord.Names.Count == 0;
                        individualRecord.Names.Add(name);
                    }

                    break;
                case "SEX":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        switch (lineValue)
                        {
                            case "M":
                                individualRecord.Sex = GedcomSex.Male;
                                break;
                            case "F":
                                individualRecord.Sex = GedcomSex.Female;
                                break;

                            // non standard
                            case "B":
                                individualRecord.Sex = GedcomSex.Both;
                                break;

                            // non standard
                            case "N":
                                individualRecord.Sex = GedcomSex.Neuter;
                                break;

                            // non standard
                            case "U":
                                individualRecord.Sex = GedcomSex.Undetermined;
                                break;

                            // GEDCOM 7.0 added X for an intersex person.
                            case "X" when Parser.IsGedcom7:
                                individualRecord.Sex = GedcomSex.Intersex;
                                break;
                            default:
                                KeepUnreadValue(individualRecord, "isn't a sex the library knows");
                                break;
                        }
                    }

                    break;
                case "SUBM":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        individualRecord.SubmitterRecords.Add(lineValue);
                        AddReference(lineValue);
                    }
                    else
                    {
                        individualRecord.SubmitterRecords.Add(AddSubmitterRecord(individualRecord));
                    }

                    break;
                case "ALIA":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        individualRecord.Alia.Add(lineValue);
                        AddReference(lineValue);
                    }
                    else if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Family Tree Maker doing this?
                        // ALIA is unsupported in gedcom 5.5 as a way of
                        // adding multiple names, the spec
                        // does say it should be a pointer to an individual
                        // though, not another name.
                        // spec allows multiple NAME though, so add one
                        // with this name
                        GedcomName name = new GedcomName();
                        name.Database = parseState.Database;
                        name.Level = level;
                        name.Name = lineValue;
                        name.Type = "aka";
                        name.PreferredName = individualRecord.Names.Count == 0;
                        individualRecord.Names.Add(name);
                    }

                    break;
                case "ANCI":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        individualRecord.Anci.Add(lineValue);
                        AddReference(lineValue);
                    }

                    break;
                case "DESI":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        individualRecord.Desi.Add(lineValue);
                        AddReference(lineValue);
                    }

                    break;
                case "RFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.PermanentRecordFileNumber = lineValue;
                    }

                    break;
                case "AFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.AncestralFileNumber = lineValue;
                    }

                    break;
                case "UID": // GEDCOM 7. The non-standard _UID is handled with the other custom tags.
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.UniqueIds.Add(lineValue);
                    }

                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    individualRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(individualRecord);
                    break;
                case "SOUR":
                    AddSourceCitation(individualRecord);
                    break;
                case "OBJE":
                    AddMultimediaRecord(individualRecord);
                    break;
                case "BIRT":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.Birth;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CHR":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CHR;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "DEAT":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.DEAT;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "BURI":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.BURI;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CREM":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CREM;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "ADOP":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.ADOP;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "BAPM":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.BAPM;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "BARM":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.BARM;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "BASM":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.BASM;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "BLES":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.BLES;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CHRA":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CHRA;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CONF":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CONF;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "FCOM":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.FCOM;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "ORDN":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.ORDN;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "NATU":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.NATU;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "EMIG":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.EMIG;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "IMMI":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.IMMI;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CENS":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CENS;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "PROB":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.PROB;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "WILL":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.WILL;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "GRAD":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.GRAD;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "RETI":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.RETI;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;
                    ReadEventPayload(individualEvent);

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "EVEN":

                    // event
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.GenericEvent;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    if (!string.IsNullOrEmpty(customToGenericClassification))
                    {
                        individualEvent.Classification = customToGenericClassification;

                        // So the file's own TYPE is kept as well, instead of replacing it.
                        pathsRead[individualEvent] = ["TYPE"];
                    }

                    individualRecord.Events.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "CAST":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.CASTFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "DSCR":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.DSCRFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "EDUC":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.EDUCFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "IDNO":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.IDNOFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "NATI":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.NATIFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "NCHI":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.NCHIFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "NMR":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.NMRFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "OCCU":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.OCCUFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "PROP":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.PROPFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "RELI":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.RELIFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "RESI":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.RESIFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "SSN":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.SSNFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "TITL":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.TITLFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;
                case "FACT":

                    // fact
                    individualEvent = new GedcomIndividualEvent();
                    individualEvent.EventType = GedcomEventType.GenericFact;
                    individualEvent.Level = level;
                    individualEvent.IndiRecord = individualRecord;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualEvent.EventName = lineValue;
                    }

                    if (!string.IsNullOrEmpty(customToGenericClassification))
                    {
                        individualEvent.Classification = customToGenericClassification;

                        // So the file's own TYPE is kept as well, instead of replacing it.
                        pathsRead[individualEvent] = ["TYPE"];
                    }

                    individualRecord.Attributes.Add(individualEvent);

                    parseState.Records.Push(individualEvent);

                    break;

                // Not according to the spec, but Family Tree Maker sticks
                // an address under an individual so we will support reading it
                case "ADDR":
                    // Each address is a residence of its own.
                    if (pathsRead[individualRecord].Contains(HeldAddress))
                    {
                        ReadAddressAsResidence(individualRecord);
                    }

                    pathsRead[individualRecord].Add(HeldAddress);

                    if (individualRecord.Address == null)
                    {
                        individualRecord.Address = new GedcomAddress();
                        individualRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        individualRecord.Address.AddressLine = lineValue;
                    }

                    break;
                case "PHON":
                    if (individualRecord.Address == null)
                    {
                        individualRecord.Address = new GedcomAddress();
                        individualRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(individualRecord.Address.Phone1))
                        {
                            individualRecord.Address.Phone1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Phone2))
                        {
                            individualRecord.Address.Phone2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Phone3))
                        {
                            individualRecord.Address.Phone3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 phone numbers are allowed
                        }
                    }

                    break;
                case "EMAIL":
                    if (individualRecord.Address == null)
                    {
                        individualRecord.Address = new GedcomAddress();
                        individualRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(individualRecord.Address.Email1))
                        {
                            individualRecord.Address.Email1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Email2))
                        {
                            individualRecord.Address.Email2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Email3))
                        {
                            individualRecord.Address.Email3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 emails are allowed
                        }
                    }

                    break;
                case "FAX":
                    if (individualRecord.Address == null)
                    {
                        individualRecord.Address = new GedcomAddress();
                        individualRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(individualRecord.Address.Fax1))
                        {
                            individualRecord.Address.Fax1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Fax2))
                        {
                            individualRecord.Address.Fax2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Fax3))
                        {
                            individualRecord.Address.Fax3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 fax numbers are allowed
                        }
                    }

                    break;
                case "WWW":
                    if (individualRecord.Address == null)
                    {
                        individualRecord.Address = new GedcomAddress();
                        individualRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(individualRecord.Address.Www1))
                        {
                            individualRecord.Address.Www1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Www2))
                        {
                            individualRecord.Address.Www2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(individualRecord.Address.Www3))
                        {
                            individualRecord.Address.Www3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 urls are allowed
                        }
                    }

                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                    level == parseState.PreviousLevel + 1)
        {
            string pTag = parseState.PreviousTag;

            if (pTag == "REFN" && tag == "TYPE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    individualRecord.UserReferenceType = lineValue;
                }
            }
            else if (!AddressParse(individualRecord.Address, tag, lineValue, lineValueType))
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadMultimediaRecord()
    {
        GedcomMultimediaRecord multimediaRecord;

        multimediaRecord = parseState.Records.Peek() as GedcomMultimediaRecord;

        if (level == multimediaRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "FORM":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomMultimediaFile file;
                        if (multimediaRecord.Files.Count > 0)
                        {
                            file = multimediaRecord.Files[multimediaRecord.Files.Count - 1];
                        }
                        else
                        {
                            file = new GedcomMultimediaFile();
                            file.Database = Database;
                            multimediaRecord.Files.Add(file);
                        }

                        file.Format = lineValue;
                    }

                    break;
                case "TITL":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        multimediaRecord.Title = lineValue;
                    }

                    break;
                case "_PRIM":
                    // A primary flag next to the file list applies to the file it follows. Any other value is kept as a custom
                    // tag.
                    if (IsPrimaryMark())
                    {
                        MarkPrimaryMultimedia(multimediaRecord);
                    }

                    break;

                case "FILE":
                    var lineFile = multimediaRecord.Files.LastOrDefault();

                    // A file read from a FORM before this line is this one. One that has a name, or lines under a FILE of
                    // its own, isn't, and gets none of the lines under this one.
                    if (lineFile == null || !string.IsNullOrEmpty(lineFile.Filename) || ReferenceEquals(lineFile, fileWithoutName))
                    {
                        lineFile = new GedcomMultimediaFile { Database = Database };
                        multimediaRecord.Files.Add(lineFile);
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        lineFile.Filename = lineValue;
                    }
                    else if (HasLinesUnderIt())
                    {
                        fileWithoutName = lineFile;
                    }

                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        multimediaRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        multimediaRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    multimediaRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(multimediaRecord);
                    break;
                case "SOUR":
                    AddSourceCitation(multimediaRecord);
                    break;
                case "RESN":
                    // GEDCOM 7.0 gives a multimedia record a restriction notice; 5.5.1 doesn't, but a 5.5.1 file's is kept.
                    ReadRestrictionNotice(multimediaRecord);
                    multimediaRecord.IsRestrictedInGedcom551 = !Parser.IsGedcom7;
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (parseState.PreviousTag != string.Empty)
        {
            if (level == multimediaRecord.ParsingLevel + 2)
            {
                // GEDCOM 5.5.1 puts TITL under FILE, beside FORM. It is not a child of FORM, so it arrives with the
                // previous tag still set to FORM and used to be dropped.
                if (tag == "TITL")
                {
                    if (lineValueType == GedcomLineValueType.DataType && multimediaRecord.Files.Count > 0)
                    {
                        multimediaRecord.Files[multimediaRecord.Files.Count - 1].Title = lineValue;
                    }
                }
                else if (tag == "_PRIM" && IsPrimaryMark())
                {
                    MarkPrimaryMultimedia(multimediaRecord);
                }
                else if (parseState.PreviousTag == "REFN" && tag == "TYPE")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        multimediaRecord.UserReferenceType = lineValue;
                    }
                }
                else if (parseState.PreviousTag == "FILE")
                {
                    switch (tag)
                    {
                        case "FORM":
                            if (lineValueType == GedcomLineValueType.DataType)
                            {
                                if (multimediaRecord.Files.Count > 0)
                                {
                                    multimediaRecord.Files[multimediaRecord.Files.Count - 1].Format = lineValue;
                                }
                                else
                                {
                                    GedcomMultimediaFile file = new GedcomMultimediaFile();
                                    file.Database = Database;
                                    file.Format = lineValue;
                                    multimediaRecord.Files.Add(file);
                                }
                            }

                            break;
                        default:
                            WarnUnknownTag();
                            break;
                    }
                }
                else if (parseState.PreviousTag == "FORM")
                {
                    if (tag == "MEDI")
                    {
                        // TODO: GedcomMultiMediaFile should use the enum?
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            multimediaRecord.Files[multimediaRecord.Files.Count - 1].SourceMediaType = lineValue;
                        }
                    }
                    else
                    {
                        WarnUnknownTag();
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else if (level == multimediaRecord.ParsingLevel + 3)
            {
                if (IsFileMedium() && multimediaRecord.Files.Count > 0)
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        multimediaRecord.Files[^1].SourceMediaType = lineValue;
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    // Whether a _PRIM line says yes.
    private bool IsPrimaryMark()
    {
        return lineValueType == GedcomLineValueType.DataType
            && (lineValue == "1" || lineValue.Equals("Y", StringComparison.OrdinalIgnoreCase) || lineValue.Equals("YES", StringComparison.OrdinalIgnoreCase));
    }

    // The text a CONT or CONC line adds to the text above it: CONT starts a new line.
    private string ContinuedText()
    {
        return (tag == "CONT" ? Environment.NewLine : string.Empty) + lineValue;
    }

    // Whether the line gives the medium of a multimedia file: 5.5.1's TYPE or 7.0's MEDI under FILE.FORM.
    private bool IsFileMedium()
    {
        return tag is "MEDI" or "TYPE"
            && parseState.PreviousTag == "FORM" && parseState.ParentTag(level - 1) == "FILE";
    }

    private void ReadNoteRecord()
    {
        GedcomNoteRecord noteRecord;

        noteRecord = parseState.Records.Peek() as GedcomNoteRecord;

        if (level == noteRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "CONT":
                    noteRecord.ParsedText.Append(Environment.NewLine);
                    noteRecord.ParsedText.Append(lineValue);
                    break;
                case "CONC":
                    noteRecord.ParsedText.Append(lineValue);
                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        noteRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        noteRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    noteRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "SOUR":
                    AddSourceCitation(noteRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                    parseState.PreviousTag == "REFN" &&
                    level == parseState.PreviousLevel + 1)
        {
            if (tag == "TYPE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    noteRecord.UserReferenceType = lineValue;
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadRepositoryRecord()
    {
        GedcomRepositoryRecord repositoryRecord;

        repositoryRecord = parseState.Records.Peek() as GedcomRepositoryRecord;

        if (tag.StartsWith("_"))
        {
            switch (tag)
            {
                default:
                    GedcomCustomRecord custom = new GedcomCustomRecord();
                    custom.Level = level;
                    custom.XRefID = xrefId;
                    custom.Tag = tag;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        custom.Classification = lineValue;
                    }

                    // TODO: may want to use customs at some point
                    parseState.Records.Push(custom);
                    break;
            }
        }

        if (level == repositoryRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "NAME":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        repositoryRecord.Name = lineValue;
                    }

                    break;
                case "ADDR":
                    if (repositoryRecord.Address == null)
                    {
                        repositoryRecord.Address = new GedcomAddress();
                        repositoryRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        repositoryRecord.Address.AddressLine = lineValue;
                    }

                    break;
                case "PHON":
                    if (repositoryRecord.Address == null)
                    {
                        repositoryRecord.Address = new GedcomAddress();
                        repositoryRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(repositoryRecord.Address.Phone1))
                        {
                            repositoryRecord.Address.Phone1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Phone2))
                        {
                            repositoryRecord.Address.Phone2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Phone3))
                        {
                            repositoryRecord.Address.Phone3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 phone numbers are allowed
                        }
                    }

                    break;
                case "EMAIL":
                    if (repositoryRecord.Address == null)
                    {
                        repositoryRecord.Address = new GedcomAddress();
                        repositoryRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(repositoryRecord.Address.Email1))
                        {
                            repositoryRecord.Address.Email1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Email2))
                        {
                            repositoryRecord.Address.Email2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Email3))
                        {
                            repositoryRecord.Address.Email3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 emails are allowed
                        }
                    }

                    break;
                case "FAX":
                    if (repositoryRecord.Address == null)
                    {
                        repositoryRecord.Address = new GedcomAddress();
                        repositoryRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(repositoryRecord.Address.Fax1))
                        {
                            repositoryRecord.Address.Fax1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Fax2))
                        {
                            repositoryRecord.Address.Fax2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Fax3))
                        {
                            repositoryRecord.Address.Fax3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 fax numbers are allowed
                        }
                    }

                    break;
                case "WWW":
                    if (repositoryRecord.Address == null)
                    {
                        repositoryRecord.Address = new GedcomAddress();
                        repositoryRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(repositoryRecord.Address.Www1))
                        {
                            repositoryRecord.Address.Www1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Www2))
                        {
                            repositoryRecord.Address.Www2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(repositoryRecord.Address.Www3))
                        {
                            repositoryRecord.Address.Www3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 urls are allowed
                        }
                    }

                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        repositoryRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        repositoryRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    repositoryRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(repositoryRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }

        // _ParseState.PreviousLevel + 2)
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) && level == repositoryRecord.ParsingLevel + 2)
        {
            if (parseState.PreviousTag == "REFN" && tag == "TYPE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    repositoryRecord.UserReferenceType = lineValue;
                }
            }
            else if (!AddressParse(repositoryRecord.Address, tag, lineValue, lineValueType))
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadSourceRecord()
    {
        GedcomSourceRecord sourceRecord;

        sourceRecord = parseState.Records.Peek() as GedcomSourceRecord;

        if (level == sourceRecord.ParsingLevel + 1)
        {
            // hack, at this level won't have CONT/CONC so end any building we
            // are doing
            if (sourceRecord.TitleText != null)
            {
                sourceRecord.Title = sourceRecord.TitleText.ToString();
                sourceRecord.TitleText = null;
            }
            else if (sourceRecord.OriginatorText != null)
            {
                sourceRecord.Originator = sourceRecord.OriginatorText.ToString();
                sourceRecord.OriginatorText = null;
            }
            else if (sourceRecord.PublicationText != null)
            {
                sourceRecord.PublicationFacts = sourceRecord.PublicationText.ToString();
                sourceRecord.PublicationText = null;
            }
            else if (sourceRecord.TextText != null)
            {
                sourceRecord.Text = sourceRecord.TextText.ToString();
                sourceRecord.TextText = null;
            }

            switch (tag)
            {
                case "DATA":
                    // info held in child nodes
                    break;
                case "AUTH":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.OriginatorText = new StringBuilder(lineValue);
                    }

                    break;
                case "TITL":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.TitleText = new StringBuilder(lineValue);
                    }

                    break;
                case "ABBR":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.FiledBy = lineValue;
                    }

                    break;
                case "PUBL":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.PublicationText = new StringBuilder(lineValue);
                    }

                    break;
                case "TEXT":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        int capacity = lineValue.Length;
                        if (!string.IsNullOrEmpty(sourceRecord.Text))
                        {
                            capacity += sourceRecord.Text.Length;
                            capacity += Environment.NewLine.Length;
                        }

                        sourceRecord.TextText = new StringBuilder(capacity);

                        if (string.IsNullOrEmpty(sourceRecord.Text))
                        {
                            sourceRecord.TextText.Append(lineValue);
                        }
                        else
                        {
                            sourceRecord.TextText.Append(sourceRecord.Text);
                            sourceRecord.TextText.Append(Environment.NewLine);
                            sourceRecord.TextText.Append(lineValue);
                        }
                    }

                    break;
                case "REPO":
                    GedcomRepositoryCitation citation = new GedcomRepositoryCitation();
                    citation.Level = level;
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        citation.Repository = lineValue;
                        AddReference(lineValue);
                    }

                    sourceRecord.RepositoryCitations.Add(citation);

                    parseState.Records.Push(citation);
                    break;
                case "REFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.UserReferenceNumber = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    sourceRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(sourceRecord);
                    break;
                case "OBJE":
                    AddMultimediaRecord(sourceRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) && level == sourceRecord.ParsingLevel + 2)
        {
            if (parseState.PreviousTag == "REFN" && tag == "TYPE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    sourceRecord.UserReferenceType = lineValue;
                }
            }
            else if (sourceRecord.OriginatorText != null)
            {
                switch (tag)
                {
                    case "CONT":
                        sourceRecord.OriginatorText.Append(Environment.NewLine);
                        sourceRecord.OriginatorText.Append(lineValue);
                        break;
                    case "CONC":
                        sourceRecord.OriginatorText.Append(lineValue);
                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }
            else if (sourceRecord.TitleText != null)
            {
                switch (tag)
                {
                    case "CONT":
                        sourceRecord.TitleText.Append(Environment.NewLine);
                        sourceRecord.TitleText.Append(lineValue);
                        sourceRecord.MoveLinesUnder("TITL", sourceRecord.TitleText.ToString());
                        break;
                    case "CONC":
                        sourceRecord.TitleText.Append(lineValue);
                        sourceRecord.MoveLinesUnder("TITL", sourceRecord.TitleText.ToString());
                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }
            else if (sourceRecord.PublicationText != null)
            {
                switch (tag)
                {
                    case "CONT":
                        sourceRecord.PublicationText.Append(Environment.NewLine);
                        sourceRecord.PublicationText.Append(lineValue);
                        break;
                    case "CONC":
                        sourceRecord.PublicationText.Append(lineValue);
                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }

            // (_ParseState.PreviousTag == "TEXT")
            else if (sourceRecord.TextText != null)
            {
                switch (tag)
                {
                    case "CONT":
                        sourceRecord.TextText.Append(Environment.NewLine);
                        sourceRecord.TextText.Append(lineValue);
                        break;
                    case "CONC":
                        sourceRecord.TextText.Append(lineValue);
                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }

            else if (parseState.PreviousTag != "DATA")
            {
                WarnUnknownTag();
            }
            else
            {
                switch (tag)
                {
                    case "AGNC":
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            sourceRecord.Agency = lineValue;
                        }

                        break;
                    case "EVEN":
                        GedcomRecordedEvent recordedEvent = new GedcomRecordedEvent();

                        sourceRecord.EventsRecorded.Add(recordedEvent);

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            string[] events = lineValue.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                            foreach (string e in events)
                            {
                                string ev = e.Trim();
                                GedcomEventType eventType;

                                if (ev == "EVEN")
                                {
                                    eventType = GedcomEventType.GenericEvent;
                                    recordedEvent.Types.Add(eventType);
                                }
                                else if (ev == "FACT")
                                {
                                    eventType = GedcomEventType.GenericFact;
                                    recordedEvent.Types.Add(eventType);
                                }
                                else
                                {
                                    try
                                    {
                                        eventType = EnumHelper.Parse<GedcomEventType>(ev, true);
                                        recordedEvent.Types.Add(eventType);
                                    }
                                    catch
                                    {
                                        try
                                        {
                                            eventType = EnumHelper.Parse<GedcomEventType>(ev + "Fact", true);
                                            recordedEvent.Types.Add(eventType);
                                        }
                                        catch
                                        {
                                            // A tag whose type is named otherwise, such as BIRT for Birth.
                                            if (GedcomEvent.TryTagToType(ev, out eventType))
                                            {
                                                recordedEvent.Types.Add(eventType);
                                            }
                                            else if (!Gedcom7Dates.IsExtensionTag(ev))
                                            {
                                                Warn(GedcomReaderWarningCode.InvalidValue, $"{ev} isn't an event tag, so it was kept as text in the events this source recorded.");
                                            }
                                        }
                                    }
                                }
                            }

                            // The list is kept as read when it is of tags, or has text with no event type, such as an extension tag.
                            // One that names every event, but some of them another way, such as Birth, is written with the tags.
                            if (recordedEvent.Types.Count < events.Length || events.All(e => GedcomEvent.TryTagToType(e.Trim(), out _)))
                            {
                                recordedEvent.KeepTypesAsRead(lineValue);
                            }
                        }

                        break;
                    case "NOTE":
                        string xref = AddNoteRecord(sourceRecord);

                        // belongs in data records, not top level record notes, which may have the same note
                        if (xref.Length > 0)
                        {
                            sourceRecord.Notes.RemoveAt(sourceRecord.Notes.Count - 1);
                            sourceRecord.DataNotes.Add(xref);
                        }

                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }
        }

        // _ParseState.PreviousLevel + 3)
        else if (parseState.PreviousTag == "EVEN" && level == sourceRecord.ParsingLevel + 3
            && parseState.ParentTag(level - 1) == "DATA" && sourceRecord.EventsRecorded.Count > 0)
        {
            GedcomRecordedEvent recordedEvent = sourceRecord.EventsRecorded[sourceRecord.EventsRecorded.Count - 1];
            switch (tag)
            {
                case "DATE":
                    GedcomDate date = new GedcomDate(Database);
                    date.Level = level;
                    parseState.Records.Push(date);
                    recordedEvent.Date = date;
                    level++;
                    ReadDateRecord();
                    level--;
                    parseState.Records.Pop();
                    break;
                case "PLAC":
                    GedcomPlace place = new GedcomPlace();
                    place.Level = level;

                    recordedEvent.Place = place;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        place.Name = Database.PlaceNameCollection[lineValue];
                    }
                    else
                    {
                        // invalid, provide a name anyway
                        place.Name = "Unknown";
                        Warn(GedcomReaderWarningCode.InvalidValue, "This place has no name, so it was named Unknown.");
                    }

                    parseState.Records.Push(place);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadSubmitterRecord()
    {
        GedcomSubmitterRecord submitterRecord;

        submitterRecord = parseState.Records.Peek() as GedcomSubmitterRecord;

        if (tag.StartsWith("_"))
        {
            switch (tag)
            {
                default:
                    GedcomCustomRecord custom = new GedcomCustomRecord();
                    custom.Level = level;
                    custom.XRefID = xrefId;
                    custom.Tag = tag;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        custom.Classification = lineValue;
                    }

                    // TODO: may want to use customs at some point
                    parseState.Records.Push(custom);
                    break;
            }
        }

        if (level == submitterRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "NAME":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submitterRecord.Name = lineValue;
                    }

                    break;
                case "ADDR":
                    if (submitterRecord.Address == null)
                    {
                        submitterRecord.Address = new GedcomAddress();
                        submitterRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submitterRecord.Address.AddressLine = lineValue;
                    }

                    break;
                case "PHON":
                    if (submitterRecord.Address == null)
                    {
                        submitterRecord.Address = new GedcomAddress();
                        submitterRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(submitterRecord.Address.Phone1))
                        {
                            submitterRecord.Address.Phone1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Phone2))
                        {
                            submitterRecord.Address.Phone2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Phone3))
                        {
                            submitterRecord.Address.Phone3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 phone numbers are allowed
                        }
                    }

                    break;
                case "EMAIL":
                    if (submitterRecord.Address == null)
                    {
                        submitterRecord.Address = new GedcomAddress();
                        submitterRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(submitterRecord.Address.Email1))
                        {
                            submitterRecord.Address.Email1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Email2))
                        {
                            submitterRecord.Address.Email2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Email3))
                        {
                            submitterRecord.Address.Email3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 emails are allowed
                        }
                    }

                    break;
                case "FAX":
                    if (submitterRecord.Address == null)
                    {
                        submitterRecord.Address = new GedcomAddress();
                        submitterRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(submitterRecord.Address.Fax1))
                        {
                            submitterRecord.Address.Fax1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Fax2))
                        {
                            submitterRecord.Address.Fax2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Fax3))
                        {
                            submitterRecord.Address.Fax3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 fax numbers are allowed
                        }
                    }

                    break;
                case "WWW":
                    if (submitterRecord.Address == null)
                    {
                        submitterRecord.Address = new GedcomAddress();
                        submitterRecord.Address.Database = Database;
                    }

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (string.IsNullOrEmpty(submitterRecord.Address.Www1))
                        {
                            submitterRecord.Address.Www1 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Www2))
                        {
                            submitterRecord.Address.Www2 = lineValue;
                        }
                        else if (string.IsNullOrEmpty(submitterRecord.Address.Www3))
                        {
                            submitterRecord.Address.Www3 = lineValue;
                        }
                        else
                        {
                            // should never occur only 3 urls are allowed
                        }
                    }

                    break;
                case "OBJE":
                    AddMultimediaRecord(submitterRecord);
                    break;
                case "LANG":
                    // 5.5.1 allows 3 and 7.0 any number; the 5.5.1 writer writes the first 3.
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submitterRecord.LanguagePreferences.Add(lineValue);
                    }

                    break;
                case "RFN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submitterRecord.RegisteredRFN = lineValue;
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submitterRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    submitterRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(submitterRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                    level == submitterRecord.ParsingLevel + 2)
        {
            if (!AddressParse(submitterRecord.Address, tag, lineValue, lineValueType))
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadSubmissionRecord()
    {
        GedcomSubmissionRecord submissionRecord;

        submissionRecord = parseState.Records.Peek() as GedcomSubmissionRecord;

        if (level == submissionRecord.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "SUBM":
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        submissionRecord.Submitter = lineValue;
                        AddReference(lineValue);
                    }
                    else
                    {
                        submissionRecord.Submitter = AddSubmitterRecord(submissionRecord);
                    }

                    break;
                case "FAMF":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submissionRecord.FamilyFile = lineValue;
                    }

                    break;
                case "TEMP":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submissionRecord.TempleCode = lineValue;
                    }

                    break;
                case "ANCE":
                    if (ReadGenerations() is { } generationsOfAncestors)
                    {
                        submissionRecord.GenerationsOfAncestors = generationsOfAncestors;
                    }

                    break;
                case "DESC":
                    if (ReadGenerations() is { } generationsOfDescendants)
                    {
                        submissionRecord.GenerationsOfDecendants = generationsOfDescendants;
                    }

                    break;
                case "ORDI":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        var isYes = lineValue.Trim().Equals("yes", StringComparison.OrdinalIgnoreCase);

                        if (isYes || lineValue.Trim().Equals("no", StringComparison.OrdinalIgnoreCase))
                        {
                            submissionRecord.OrdinanceProcessFlag = isYes;
                        }
                        else
                        {
                            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't yes or no, which ORDI has, so it was ignored.");
                        }
                    }

                    break;
                case "RIN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        submissionRecord.AutomatedRecordId = lineValue;
                    }

                    break;
                case "CHAN":
                    GedcomChangeDate date = new GedcomChangeDate(Database);
                    submissionRecord.ChangeDate = date;
                    date.Level = level;
                    parseState.Records.Push(date);
                    break;
                case "NOTE":
                    AddNoteRecord(submissionRecord);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    // Reads a submission record's number of generations, or returns null after reporting a value that isn't a number.
    private int? ReadGenerations()
    {
        if (lineValueType != GedcomLineValueType.DataType)
        {
            return null;
        }

        if (int.TryParse(lineValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var generations))
        {
            return generations;
        }

        Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a number of generations, so it was ignored.");
        return null;
    }

    private void ReadEventRecord()
    {
        GedcomEvent eventRecord;
        bool done = false;

        eventRecord = parseState.Records.Peek() as GedcomEvent;

        if (tag.StartsWith("_"))
        {
            switch (tag)
            {
                default:
                    GedcomCustomRecord custom = new GedcomCustomRecord();
                    custom.Level = level;
                    custom.XRefID = xrefId;
                    custom.Tag = tag;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        custom.Classification = lineValue;
                    }

                    eventRecord.Custom.Add(custom);
                    parseState.Records.Push(custom);
                    break;
            }
        }

        switch (eventRecord.RecordType)
        {
            case GedcomRecordType.FamilyEvent:
                GedcomFamilyEvent famEvent = eventRecord as GedcomFamilyEvent;
                if (level == eventRecord.ParsingLevel + 2 && tag == "AGE")
                {
                    if (parseState.PreviousTag == "HUSB")
                    {
                        GedcomAge age = GedcomAge.Parse(lineValue, Database);
                        famEvent.HusbandAge = age;
                        done = true;
                    }
                    else if (parseState.PreviousTag == "WIFE")
                    {
                        GedcomAge age = GedcomAge.Parse(lineValue, Database);
                        famEvent.WifeAge = age;
                        done = true;
                    }
                }
                else if (level == eventRecord.ParsingLevel + 1)
                {
                    done = tag == "HUSB" || tag == "WIFE";
                }

                break;
            case GedcomRecordType.IndividualEvent:
                GedcomIndividualEvent individualEvent = eventRecord as GedcomIndividualEvent;
                if (level == eventRecord.ParsingLevel + 1)
                {
                    if (tag == "AGE")
                    {
                        GedcomAge age = GedcomAge.Parse(lineValue, Database);
                        individualEvent.Age = age;
                        done = true;
                    }
                    else if (tag == "FAMC" &&
                               (eventRecord.EventType == GedcomEventType.Birth ||
                                 eventRecord.EventType == GedcomEventType.CHR ||
                                 eventRecord.EventType == GedcomEventType.ADOP))
                    {
                        if (lineValueType == GedcomLineValueType.PointerType)
                        {
                            individualEvent.Famc = lineValue;
                            AddReference(lineValue);
                        }

                        done = true;
                    }
                }
                else if (level == eventRecord.ParsingLevel + 2)
                {
                    if (tag == "ADOP" &&
                        eventRecord.EventType == GedcomEventType.ADOP)
                    {
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            if (lineValue == "HUSB")
                            {
                                individualEvent.AdoptedBy = GedcomAdoptionType.Husband;
                            }
                            else if (lineValue == "WIFE")
                            {
                                individualEvent.AdoptedBy = GedcomAdoptionType.Wife;
                            }
                            else if (lineValue == "BOTH")
                            {
                                individualEvent.AdoptedBy = GedcomAdoptionType.HusbandAndWife;
                            }
                            else
                            {
                                Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't an adopting parent the specification allows, so it was kept as text and the adopting parent is unset.");
                                KeepGedcom7Structure(individualEvent, individualEvent.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), individualEvent.AdoptedBy), isGedcom7Only: false);
                            }
                        }

                        done = true;
                    }
                }

                break;
        }

        if (!done)
        {
            if (level == eventRecord.ParsingLevel + 1)
            {
                switch (tag)
                {
                    case "CONT":
                    case "CONC":
                        // The event's own text continued, such as an OCCU's or a DSCR's.
                        eventRecord.EventName += ContinuedText();
                        break;
                    case "TYPE":
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            // if the event is generic, but the type
                            // can be mapped to an actual event type
                            // convert it.
                            bool convertedEventType = false;
                            if ((eventRecord.EventType == GedcomEventType.GenericEvent ||
                                 eventRecord.EventType == GedcomEventType.GenericFact)
                                && string.IsNullOrEmpty(eventRecord.EventName))
                            {
                                GedcomEventType type = GedcomEvent.ReadableToType(lineValue);
                                if (type != GedcomEventType.GenericEvent)
                                {
                                    eventRecord.EventType = type;
                                    convertedEventType = true;
                                }
                            }

                            if (!convertedEventType)
                            {
                                // in TGC551LF  (torture test gedcom file) TYPE is set
                                // to the same as the event tag name in some instances
                                // this is stupid, so if _lineValue is the same
                                // as the event tag, don't set it.
                                string eventTag = parseState.ParentTag(level);
                                if (lineValue != eventTag)
                                {
                                    eventRecord.Classification = lineValue;
                                }
                            }
                        }

                        break;
                    case "DATE":
                        GedcomDate date = new GedcomDate(Database);
                        date.Database = Database;
                        date.Level = level;
                        parseState.Records.Push(date);
                        eventRecord.Date = date;
                        level++;
                        ReadDateRecord();
                        level--;
                        parseState.Records.Pop();
                        break;
                    case "PLAC":
                        GedcomPlace place = new GedcomPlace();
                        place.Database = Database;
                        place.Level = level;

                        eventRecord.Place = place;

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            place.Name = lineValue;
                        }
                        else
                        {
                            // invalid, provide a name anyway
                            place.Name = string.Empty;
                            Warn(GedcomReaderWarningCode.InvalidValue, "This place has no name, so it was named Unknown.");
                        }

                        parseState.Records.Push(place);
                        break;
                    case "ADDR":
                        if (eventRecord.Address == null)
                        {
                            eventRecord.Address = new GedcomAddress();
                            eventRecord.Address.Database = Database;
                        }

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            eventRecord.Address.AddressLine = lineValue;
                        }

                        break;
                    case "PHON":
                        if (eventRecord.Address == null)
                        {
                            eventRecord.Address = new GedcomAddress();
                            eventRecord.Address.Database = Database;
                        }

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            if (string.IsNullOrEmpty(eventRecord.Address.Phone1))
                            {
                                eventRecord.Address.Phone1 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Phone2))
                            {
                                eventRecord.Address.Phone2 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Phone3))
                            {
                                eventRecord.Address.Phone3 = lineValue;
                            }
                            else
                            {
                                // should never occur only 3 phone numbers are allowed
                            }
                        }

                        break;
                    case "EMAIL":
                        if (eventRecord.Address == null)
                        {
                            eventRecord.Address = new GedcomAddress();
                            eventRecord.Address.Database = Database;
                        }

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            if (string.IsNullOrEmpty(eventRecord.Address.Email1))
                            {
                                eventRecord.Address.Email1 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Email2))
                            {
                                eventRecord.Address.Email2 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Email3))
                            {
                                eventRecord.Address.Email3 = lineValue;
                            }
                            else
                            {
                                // should never occur only 3 emails are allowed
                            }
                        }

                        break;
                    case "FAX":
                        if (eventRecord.Address == null)
                        {
                            eventRecord.Address = new GedcomAddress();
                            eventRecord.Address.Database = Database;
                        }

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            if (string.IsNullOrEmpty(eventRecord.Address.Fax1))
                            {
                                eventRecord.Address.Fax1 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Fax2))
                            {
                                eventRecord.Address.Fax2 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Fax3))
                            {
                                eventRecord.Address.Fax3 = lineValue;
                            }
                            else
                            {
                                // should never occur only 3 fax numbers are allowed
                            }
                        }

                        break;
                    case "WWW":
                        if (eventRecord.Address == null)
                        {
                            eventRecord.Address = new GedcomAddress();
                            eventRecord.Address.Database = Database;
                        }

                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            if (string.IsNullOrEmpty(eventRecord.Address.Www1))
                            {
                                eventRecord.Address.Www1 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Www2))
                            {
                                eventRecord.Address.Www2 = lineValue;
                            }
                            else if (string.IsNullOrEmpty(eventRecord.Address.Www3))
                            {
                                eventRecord.Address.Www3 = lineValue;
                            }
                            else
                            {
                                // should never occur only 3 urls are allowed
                            }
                        }

                        break;
                    case "AGNC":
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            eventRecord.ResponsibleAgency = lineValue;
                        }

                        break;
                    case "RELI":
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            eventRecord.ReligiousAffiliation = lineValue;
                        }

                        break;
                    case "CAUS":
                        if (lineValueType == GedcomLineValueType.DataType)
                        {
                            eventRecord.Cause = lineValue;
                        }

                        break;
                    case "RESN":
                        ReadRestrictionNotice(eventRecord);
                        break;
                    case "NOTE":
                        AddNoteRecord(eventRecord);
                        break;
                    case "SOUR":
                        AddSourceCitation(eventRecord);
                        break;
                    case "OBJE":
                        AddMultimediaRecord(eventRecord);
                        break;
                    case "QUAY":
                        eventRecord.Certainty = ReadCertainty() ?? eventRecord.Certainty;
                        break;
                    default:
                        WarnUnknownTag();
                        break;
                }
            }
            else if (level != eventRecord.ParsingLevel + 2 || !AddressParse(eventRecord.Address, tag, lineValue, lineValueType))
            {
                WarnUnknownTag();
            }
        }
    }

    // Keeps every line of a _LOC record as read, so the whole record is written back.
    private void ReadMultimediaLinkRecord()
    {
        var link = (GedcomMultimediaLink)parseState.Records.Peek();

        if (level == link.ParsingLevel + 1)
        {
            if (tag == "TITL")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    link.Title = lineValue;
                }
            }
            else if (tag == "CROP")
            {
                // GEDCOM 7, written by MyFamilyTree to mark a face in a photo (issue #112).
                link.Crop = new GedcomCrop();
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else if (level == link.ParsingLevel + 2 && parseState.PreviousTag == "CROP" && link.Crop != null)
        {
            var value = int.TryParse(lineValue, out var number) ? number : (int?)null;

            if (value == null && !string.IsNullOrWhiteSpace(lineValue))
            {
                Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a number of pixels, so it was ignored.");
            }

            switch (tag)
            {
                case "TOP":
                    link.Crop.Top = value;
                    break;
                case "LEFT":
                    link.Crop.Left = value;
                    break;
                case "HEIGHT":
                    link.Crop.Height = value;
                    break;
                case "WIDTH":
                    link.Crop.Width = value;
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            WarnUnknownTag();
        }
    }

    private void ReadLocationRecord()
    {
        var location = (GedcomLocationRecord)parseState.Records.Peek();
        var isPointer = lineValueType == GedcomLineValueType.PointerType;
        var value = lineValueType == GedcomLineValueType.NoType ? string.Empty : lineValue;

        if (isPointer && tag is "LATI" or "LONG" or "NAME")
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"This {tag} has a pointer where text belongs, so it was read as text.");
        }

        // A 7.0 SNOTE is kept as 5.5.1's NOTE, and any other tag as read.
        location.AddLine(new GedcomLocationLine(level - location.ParsingLevel, tag == "NOTE" ? tag : Parser.Tag, value ?? string.Empty, isPointer));
    }

    // The value on the line of a record that has none in either version, but may in a program's own.
    private string RecordValue()
    {
        if (lineValueType == GedcomLineValueType.PointerType && !IsVoidPointer())
        {
            AddReference(lineValue);
        }

        return lineValueType == GedcomLineValueType.NoType ? string.Empty : lineValue ?? string.Empty;
    }

    private void ReadPlaceRecord()
    {
        GedcomPlace place;

        place = parseState.Records.Peek() as GedcomPlace;

        if (level == place.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "FORM":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        place.Form = lineValue;
                    }

                    break;
                case "FONE":
                    if (lineValueType == GedcomLineValueType.DataType || HasLinesUnderIt())
                    {
                        GedcomVariation variation = new GedcomVariation();
                        variation.Database = Database;
                        variation.Value = lineValue ?? string.Empty;

                        place.PhoneticVariations.Add(variation);
                    }

                    break;
                case "ROMN":
                    if (lineValueType == GedcomLineValueType.DataType || HasLinesUnderIt())
                    {
                        GedcomVariation variation = new GedcomVariation();
                        variation.Database = Database;
                        variation.Value = lineValue ?? string.Empty;

                        place.RomanizedVariations.Add(variation);
                    }

                    break;
                case "MAP":
                    // map, longitude / latitude stored as child nodes
                    break;
                case "_LOC":
                    // A pointer to a stand-alone place (_LOC record), which may hold the coordinates.
                    if (lineValueType == GedcomLineValueType.PointerType)
                    {
                        place.LocationId = lineValue;
                    }

                    break;
                case "NOTE":
                    AddNoteRecord(place);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (parseState.PreviousTag != string.Empty && level == place.ParsingLevel + 2)
        {
            if (tag == "TYPE")
            {
                if (parseState.PreviousTag == "FONE")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomVariation variation = place.PhoneticVariations[place.PhoneticVariations.Count - 1];
                        variation.VariationType = lineValue;
                    }
                }
                else if (parseState.PreviousTag == "ROMN")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomVariation variation = place.RomanizedVariations[place.RomanizedVariations.Count - 1];
                        variation.VariationType = lineValue;
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else if (parseState.PreviousTag == "MAP")
            {
                if (tag == "LATI")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        place.Latitude = lineValue;
                    }
                }
                else if (tag == "LONG")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        place.Longitude = lineValue;
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadSourceCitationRecord()
    {
        GedcomSourceCitation sourceCitation;

        sourceCitation = parseState.Records.Peek() as GedcomSourceCitation;

        GedcomSourceRecord sourceRecord = null;

        if (parseState.Database.Contains(sourceCitation.Source))
        {
            sourceRecord = parseState.Database[sourceCitation.Source] as GedcomSourceRecord;
        }

        if (level == sourceCitation.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "PAGE":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceCitation.Page = lineValue;
                    }

                    break;
                case "CONT" when sourceRecord != null && ReferenceEquals(sourceCitation, citationOfInlineSource):
                case "CONC" when sourceRecord != null && ReferenceEquals(sourceCitation, citationOfInlineSource):
                    sourceRecord.Title += ContinuedText();
                    break;
                case "TEXT":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (sourceCitation.ParsedText == null)
                        {
                            int capacity = lineValue.Length;
                            if (!string.IsNullOrEmpty(sourceCitation.Text))
                            {
                                capacity += sourceCitation.Text.Length;
                                capacity += Environment.NewLine.Length;
                            }

                            sourceCitation.ParsedText = new StringBuilder(capacity);
                        }

                        if (!string.IsNullOrEmpty(sourceCitation.Text))
                        {
                            sourceCitation.ParsedText.Append(Environment.NewLine);
                        }

                        sourceCitation.ParsedText.Append(lineValue);
                    }

                    break;
                case "DATA":
                    // data tag, just contains child tags
                    break;
                case "EVEN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        sourceCitation.EventType = lineValue;
                    }

                    break;
                case "OBJE":
                    AddMultimediaRecord(sourceCitation);
                    break;
                case "NOTE":
                    AddNoteRecord(sourceCitation);
                    break;
                case "QUAY":
                    sourceCitation.Certainty = ReadCertainty() ?? sourceCitation.Certainty;
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (parseState.PreviousTag != string.Empty && level == sourceCitation.ParsingLevel + 2)
        {
            if (parseState.PreviousTag == "EVEN" && tag == "ROLE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    sourceCitation.Role = lineValue;
                }
            }
            else if (parseState.PreviousTag == "DATA" && tag == "WWW")
            {
                // Not in GEDCOM 5.5.1, but written by Ancestry.com (issue #153).
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    sourceCitation.WebAddresses.Add(lineValue);
                }
            }
            else
            {
                if (tag == "DATE" && parseState.PreviousTag == "DATA")
                {
                    GedcomDate date = new GedcomDate(Database);
                    date.Level = sourceCitation.Level + DataDateDepth;
                    date.ParsingLevel = level;
                    parseState.Records.Push(date);
                    sourceCitation.Date = date;
                    level++;
                    ReadDateRecord();
                    level--;
                    parseState.Records.Pop();
                }
                else if (tag == "TEXT" && parseState.PreviousTag == "DATA")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        if (sourceCitation.ParsedText == null)
                        {
                            int capacity = lineValue.Length;
                            if (!string.IsNullOrEmpty(sourceCitation.Text))
                            {
                                capacity += sourceCitation.Text.Length;
                                capacity += Environment.NewLine.Length;
                            }

                            sourceCitation.ParsedText = new StringBuilder(capacity);
                        }

                        if (!string.IsNullOrEmpty(sourceCitation.Text))
                        {
                            sourceCitation.ParsedText.Append(Environment.NewLine);
                        }

                        sourceCitation.ParsedText.Append(lineValue);
                    }
                }
                else if (tag is "CONT" or "CONC")
                {
                    if (parseState.PreviousTag is "TEXT" or "DATA")
                    {
                        sourceCitation.ParsedText ??= new StringBuilder();
                        sourceCitation.ParsedText.Append(ContinuedText());
                    }
                    else
                    {
                        Warn(GedcomReaderWarningCode.InvalidValue, $"This {tag} line can't continue the {parseState.PreviousTag} above it, so its text, {lineValue}, wasn't read.");
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
        }
        else if (parseState.PreviousTag != string.Empty && level == sourceCitation.ParsingLevel + 3)
        {
            if (parseState.PreviousTag == "WWW" && sourceCitation.WebAddresses.Count > 0)
            {
                // A long web address split over CONC lines.
                var last = sourceCitation.WebAddresses.Count - 1;

                if (tag == "CONC")
                {
                    sourceCitation.WebAddresses[last] += lineValue;
                }
                else if (tag == "CONT")
                {
                    sourceCitation.WebAddresses[last] += Environment.NewLine + lineValue;
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else if (parseState.PreviousTag == "TEXT" || parseState.PreviousTag == "CONC" || parseState.PreviousTag == "CONT")
            {
                if (tag == "CONC")
                {
                    if (sourceCitation.ParsedText == null)
                    {
                        sourceCitation.ParsedText = new StringBuilder(lineValue.Length);
                    }

                    sourceCitation.ParsedText.Append(lineValue);
                }
                else if (tag == "CONT")
                {
                    if (sourceCitation.ParsedText == null)
                    {
                        int capacity = lineValue.Length + Environment.NewLine.Length;
                        sourceCitation.ParsedText = new StringBuilder(capacity);
                    }

                    sourceCitation.ParsedText.Append(Environment.NewLine);
                    sourceCitation.ParsedText.Append(lineValue);
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadSpouseSealingRecord()
    {
        var record = parseState.Records.Peek() as GedcomSpouseSealingRecord;

        if (level == record.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "DATE":
                    GedcomDate date = new GedcomDate(Database);
                    date.Level = level;
                    parseState.Records.Push(date);
                    record.Date = date;
                    level++;
                    ReadDateRecord();
                    level--;
                    parseState.Records.Pop();
                    break;
                case "PLAC":
                    record.Place = new GedcomPlace();
                    record.Place.Database = Database;
                    record.Place.Level = level;

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        record.Place.Name = Database.PlaceNameCollection[lineValue];
                    }
                    else
                    {
                        // invalid, provide a name anyway
                        record.Place.Name = "Unknown";
                        Warn(GedcomReaderWarningCode.InvalidValue, "This place has no name, so it was named Unknown.");
                    }

                    parseState.Records.Push(record.Place);
                    break;
                case "NOTE":
                    AddNoteRecord(record);
                    break;
                case "SOUR":
                    AddSourceCitation(record);
                    break;
                case "STAT":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        try
                        {
                            var status = EnumHelper.Parse<SpouseSealingDateStatus>(lineValue, true);

                            if (!Parser.IsGedcom7 && GedcomSpouseSealingRecord.IsGedcom7Status(status))
                            {
                                KeepUnreadValue(record, "is a sealing status only GEDCOM 7.0 has");
                                status = SpouseSealingDateStatus.NotSet;
                            }

                            record.Status = status;
                        }
                        catch (ArgumentException)
                        {
                            KeepUnreadValue(record, "isn't a sealing status the specification allows");

                            record.Status = SpouseSealingDateStatus.NotSet;
                        }
                    }

                    break;
                case "TEMP":
                    record.TempleCode = lineValue;
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if ((!string.IsNullOrEmpty(parseState.PreviousTag)) &&
                    parseState.PreviousTag == "STAT" &&
                    level == parseState.PreviousLevel + 1)
        {
            if (tag == "DATE")
            {
                if (lineValueType == GedcomLineValueType.DataType)
                {
                    record.StatusChangeDate = new GedcomChangeDate(Database);
                    record.StatusChangeDate.ParseDateString(lineValue);
                    record.StatusChangeDate.Level = level;
                    parseState.Records.Push(record.StatusChangeDate);
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadFamilyLinkRecord()
    {
        GedcomFamilyLink childOf;

        childOf = parseState.Records.Peek() as GedcomFamilyLink;

        if (level == childOf.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "PEDI":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        PedigreeLinkageType? pedigree;

                        try
                        {
                            pedigree = EnumHelper.Parse<PedigreeLinkageType>(lineValue, true);
                        }
                        catch (ArgumentException)
                        {
                            pedigree = null;
                        }

                        // GEDCOM 7.0 added OTHER, which 5.5.1 doesn't allow.
                        if (pedigree == PedigreeLinkageType.Other && !Parser.IsGedcom7)
                        {
                            pedigree = null;
                        }

                        if (pedigree == null)
                        {
                            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a pedigree linkage type the specification allows, so it was read as unknown.");
                        }

                        childOf.Pedigree = pedigree ?? PedigreeLinkageType.Unknown;
                    }

                    break;
                case "STAT":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        try
                        {
                            childOf.Status = EnumHelper.Parse<ChildLinkageStatus>(lineValue, true);
                        }
                        catch
                        {
                            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a child linkage status the specification allows, so it was read as unknown.");

                            childOf.Status = ChildLinkageStatus.Unknown;
                        }
                    }

                    break;
                case "NOTE":
                    AddNoteRecord(childOf);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadAssociationRecord()
    {
        GedcomAssociation association;

        association = parseState.Records.Peek() as GedcomAssociation;

        if (level == association.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "RELA":
                case "ROLE" when Parser.IsGedcom7:
                    // 7.0's ROLE replaces 5.5.1's RELA, so it is written back as RELA, which the 7.0 writer
                    // migrates to ROLE.
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        association.Description = lineValue;
                    }

                    break;
                case "NOTE":
                    AddNoteRecord(association);
                    break;
                case "SOUR":
                    AddSourceCitation(association);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (Parser.IsGedcom7 && level == association.ParsingLevel + 2 && tag == "PHRASE" && parseState.PreviousTag == "ROLE")
        {
            // ROLE OTHER names its role in the PHRASE, which is then the description, as 5.5.1's RELA was. So does a ROLE
            // with no value, which both writers write as OTHER.
            // A PHRASE under any other role is kept by KeepGedcom7Line.
            if (lineValueType == GedcomLineValueType.DataType)
            {
                association.Description = lineValue;
                association.MoveLinesUnder("ROLE", association.Description);
            }
            else if (PeekContinuationLine(isAfterContinuation: false) != null)
            {
                // The phrase's first line is empty. The CONT lines after it are added to the description, which must not
                // still be OTHER then.
                association.Description = string.Empty;
                association.MoveLinesUnder("ROLE", association.Description);
            }
        }
        else if (Parser.IsGedcom7 && level == association.ParsingLevel + 3 && tag is "CONT" or "CONC" && parseState.PreviousTag == "PHRASE")
        {
            // The description in ROLE OTHER's PHRASE, continued.
            association.Description += ContinuedText();
            association.MoveLinesUnder("ROLE", association.Description);
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadNameRecord()
    {
        GedcomName name;

        name = parseState.Records.Peek() as GedcomName;

        // The pieces read from the lines under the NAME are the file's own, so the NAME value is still written as read.
        name.IsReadingPieceLines = true;

        try
        {
            ReadNameLine(name);
        }
        finally
        {
            name.IsReadingPieceLines = false;
        }
    }

    private void ReadNameLine(GedcomName name)
    {
        if (level == name.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "TYPE":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        name.Type = lineValue;
                    }

                    break;
                case "FONE":
                    if (lineValueType == GedcomLineValueType.DataType || HasLinesUnderIt())
                    {
                        GedcomVariation variation = new GedcomVariation();
                        variation.Database = Database;
                        variation.Value = lineValue ?? string.Empty;

                        name.PhoneticVariations.Add(variation);
                    }

                    break;
                case "ROMN":
                    if (lineValueType == GedcomLineValueType.DataType || HasLinesUnderIt())
                    {
                        GedcomVariation variation = new GedcomVariation();
                        variation.Database = Database;
                        variation.Value = lineValue ?? string.Empty;

                        name.RomanizedVariations.Add(variation);
                    }

                    break;
                case "NPFX":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Prefix from NAME has priority. Setting it again records that the file has the piece.
                        name.Prefix = string.IsNullOrEmpty(name.Prefix) ? lineValue : name.Prefix;

                        // A NAME of only a prefix, such as Dr //, was read as a given name, unless there is a GIVN too.
                        if (name.Given == lineValue && !pathsRead[name].Contains("GIVN"))
                        {
                            name.Given = string.Empty;
                        }
                    }

                    break;
                case "GIVN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Given name part has priority over parsed NAME tag if it is supplied.
                        if (!string.IsNullOrEmpty(lineValue))
                        {
                            name.Given = lineValue;
                        }
                    }

                    break;
                case "NICK":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Nickname part has priority over parsed NAME tag if it is supplied.
                        if (!string.IsNullOrEmpty(lineValue))
                        {
                            name.Nick = lineValue;
                        }
                    }

                    break;
                case "SPFX":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Surname prefix part has priority over parsed NAME tag if it is supplied.
                        if (!string.IsNullOrEmpty(lineValue))
                        {
                            name.SurnamePrefix = lineValue;
                            nameWithExplicitSurnamePrefix = name;
                        }
                    }

                    break;
                case "SURN":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Surname part has priority over parsed NAME tag if it is supplied.
                        if (!string.IsNullOrEmpty(lineValue))
                        {
                            // NAME "Hendrik /van Veen/" is split into prefix "van" and surname "Veen". If SURN
                            // then gives the whole "van Veen", the file keeps the surname in one part, so the
                            // prefix split from NAME is dropped rather than repeated (issue #103).
                            // A prefix set explicitly by SPFX is left alone. SURN "Hernandez, Martinez" lists, with
                            // 5.5.1 commas, the surname of NAME "Juan /Hernandez Martinez/", so NAME is kept as read.
                            if (!ReferenceEquals(name, nameWithExplicitSurnamePrefix)
                                && name.TrySetSurnameListedOnNameLine(lineValue))
                            {
                                break;
                            }

                            if (!ReferenceEquals(name, nameWithExplicitSurnamePrefix)
                                && !string.IsNullOrEmpty(name.SurnamePrefix)
                                && lineValue.StartsWith(name.SurnamePrefix + " ", StringComparison.OrdinalIgnoreCase))
                            {
                                name.SurnamePrefix = string.Empty;
                            }

                            name.Surname = lineValue;
                        }
                    }

                    break;
                case "NSFX":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        // Name suffix part has priority over parsed NAME tag if it is supplied.
                        if (!string.IsNullOrEmpty(lineValue))
                        {
                            name.Suffix = lineValue;
                        }
                    }

                    break;
                case "NOTE":
                    AddNoteRecord(name);
                    break;
                case "SOUR":
                    AddSourceCitation(name);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (parseState.PreviousTag != string.Empty && level == name.ParsingLevel + 2)
        {
            if (tag == "TYPE")
            {
                if (parseState.PreviousTag == "FONE")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomVariation variation = name.PhoneticVariations[name.PhoneticVariations.Count - 1];
                        variation.VariationType = lineValue;
                    }
                }
                else if (parseState.PreviousTag == "ROMN")
                {
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        GedcomVariation variation = name.RomanizedVariations[name.RomanizedVariations.Count - 1];
                        variation.VariationType = lineValue;
                    }
                }
                else
                {
                    WarnUnknownTag();
                }
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadDateRecord()
    {
        GedcomDate date;

        date = parseState.Records.Peek() as GedcomDate;

        if (level == date.ParsingLevel + 1)
        {
            switch (tag)
            {
                // Yes this does seem odd a DATE when we are already parsing
                //  a GedcomDateRecord.  The reason for this is that
                // we treat a CHAN as a GedcomDate as that is all it really is
                // and it contains the DATE as a child tag, so at level + 1
                case "DATE":
                    lastDateLine = (date, Parser.Level);

                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        DateParse(date, lineValue);
                    }

                    break;

                // Again, CHAN can have notes
                case "NOTE" when parseState.PreviousTag == "CHAN":
                    AddNoteRecord(date);
                    break;

                // for a normal DATE +1 is correct, for a CHAN, +2
                case "TIME":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        date.Time = lineValue;
                    }

                    break;

                // sources aren't allowed on change dates, however family tree maker
                // is known to put them in, we won't bother differentiating
                // dates and change dates so we will just allow on either
                case "SOUR" when parseState.PreviousTag == "CHAN":
                    AddSourceCitation(date);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (level == date.ParsingLevel + 2)
        {
            switch (tag)
            {
                // Time for a CHAN
                case "TIME":
                    if (lineValueType == GedcomLineValueType.DataType)
                    {
                        date.Time = lineValue;
                    }

                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void ReadRepositoryCitation()
    {
        GedcomRepositoryCitation citation;

        citation = parseState.Records.Peek() as GedcomRepositoryCitation;

        if (level == citation.ParsingLevel + 1)
        {
            switch (tag)
            {
                case "NOTE":
                    AddNoteRecord(citation);
                    break;
                case "CALN":
                    citation.CallNumbers.Add(lineValue);
                    citation.MediaTypes.Add(SourceMediaType.None);
                    break;
                default:
                    WarnUnknownTag();
                    break;
            }
        }
        else if (parseState.PreviousTag == "CALN" &&
                 level == citation.ParsingLevel + 2)
        {
            if (tag == "MEDI" && lineValueType != GedcomLineValueType.DataType)
            {
                return;
            }

            if (tag == "MEDI")
            {
                SourceMediaType sourceMediaType = SourceMediaType.None;
                try
                {
                    string val = lineValue.Replace(" ", "_");
                    sourceMediaType = EnumHelper.Parse<SourceMediaType>(val, true);

                    // Parsed as "Other" but the type isn't specified (see comment below)
                    if (sourceMediaType == SourceMediaType.Other)
                    {
                        citation.OtherMediaTypes.Add(lineValue);
                    }
                }
                catch
                {
                    // TGC551LF.GED has an invalid MEDI value
                    // "Book (or other description of this source)"
                    //
                    // Spec says:
                    //
                    // [ audio | book | card | electronic | fiche | film | magazine |
                    // manuscript | map | newspaper | photo | tombstone | video ]
                    // A code, selected from one of the media classifications choices above,
                    // that indicates the type of material in which the referenced source is stored.
                    //
                    // We support other types as well as defined by SourceMediaType,
                    // and other types should be added as needed.  This field is NOT for a
                    // description.
                    // Set to other and set other field for this media type to hold the
                    // value entered.
                    sourceMediaType = SourceMediaType.Other;
                    citation.OtherMediaTypes.Add(lineValue);
                }

                citation.MediaTypes[citation.MediaTypes.Count - 1] = sourceMediaType;
            }
            else
            {
                WarnUnknownTag();
            }
        }
        else
        {
            // shouldn't be here
            WarnUnknownTag();
        }
    }

    private void AddSourceCitation(GedcomRecord record)
    {
        GedcomSourceCitation sourceCitation = new GedcomSourceCitation();

        // An inline note or multimedia object is written as a record at level 0, so its citation is written one level
        // below the record, while the citation's lines are still read at the level they have in the file.
        sourceCitation.Level = record is GedcomNoteRecord or GedcomMultimediaRecord ? record.Level + 1 : level;
        sourceCitation.ParsingLevel = level;
        sourceCitation.Database = parseState.Database;

        if (lineValueType == GedcomLineValueType.PointerType)
        {
            sourceCitation.Source = lineValue;
            AddReference(lineValue);
        }
        else
        {
            GedcomSourceRecord source = new GedcomSourceRecord();
            source.Level = 0; // new top level source, always 0
            source.ParsingLevel = level;
            source.XRefID = Database.GenerateXref("SOUR");

            if (lineValue != string.Empty)
            {
                source.Title = lineValue;
            }

            sourceCitation.Source = source.XRefID;
            citationOfInlineSource = sourceCitation;

            parseState.Database.Add(source.XRefID, source);
        }

        record.Sources.Add(sourceCitation);
        parseState.Records.Push(sourceCitation);

        sourceCitations.Add(sourceCitation);
    }

    // A file that is only read partway was made by the program its header names too, so this doesn't depend on success.
    private static void FinishProgram(GedcomHeader header)
    {
        if (header == null)
        {
            return;
        }

        // Brother's Keeper doesn't output a source name, so the name is the id if it is empty.
        if (string.IsNullOrEmpty(header.ApplicationName) && !string.IsNullOrEmpty(header.ApplicationSystemId))
        {
            header.ApplicationName = header.ApplicationSystemId;
        }

        header.MarkProgramAsRead();
    }

    // The reader drops a note with no text along with the links to it (EmptyNoteDropped). A link read before the note
    // was known to be empty, such as the one to a note written in place, is removed here, so neither writer writes a
    // pointer to a note that isn't there. A source's DATA notes are kept apart from its other notes. A NAME with nothing
    // but such links is dropped too, as one with nothing under it is when it ends.
    private void RemoveLinksToRemovedNotes()
    {
        var emptyNames = new HashSet<GedcomRecord>(ReferenceEqualityComparer.Instance);

        foreach (var (holder, xref) in noteLinks.Where(link => removedNotes.Contains(link.Xref)))
        {
            holder.Notes.Remove(xref);
            (holder as GedcomSourceRecord)?.DataNotes.Remove(xref);

            if (holder is GedcomName { IsEmpty: true })
            {
                emptyNames.Add(holder);
            }
        }

        noteLinks = null;

        if (emptyNames.Count > 0)
        {
            RemoveNames(emptyNames);
        }
    }

    // The first name read is the preferred one, so when it is removed the next one is.
    private void RemoveNames(HashSet<GedcomRecord> namesToRemove)
    {
        foreach (var names in Database.Individuals.Select(individual => individual.Names))
        {
            var isPreferredRemoved = false;

            for (var i = names.Count - 1; i >= 0; i--)
            {
                if (namesToRemove.Contains(names[i]))
                {
                    isPreferredRemoved |= names[i].PreferredName;
                    names.RemoveAt(i);
                }
            }

            if (isPreferredRemoved && names.Count > 0)
            {
                names[0].PreferredName = true;
            }
        }
    }

    private string AddNoteRecord(GedcomRecord record)
    {
        string xref = string.Empty;

        if (lineValueType == GedcomLineValueType.PointerType)
        {
            if (!removedNotes.Contains(lineValue))
            {
                record.Notes.Add(lineValue);
                noteLinks.Add((record, lineValue));
                xref = lineValue;
                AddReference(lineValue);
            }
        }
        else
        {
            GedcomNoteRecord note = new GedcomNoteRecord();
            note.Level = 0; // new top level note, always 0 (not true, 1 in header, fixed up later)
            note.ParsingLevel = level;
            note.XRefID = Database.GenerateXref("NOTE");
            note.IsInsideCustomTag = customTagParents.Count > 0;
            note.IsInline = true;

            if (lineValue != string.Empty)
            {
                note.ParsedText.Append(lineValue);
            }

            parseState.Records.Push(note);
            topLevelRecordLines[note] = lineNumber;

            record.Notes.Add(note.XRefID);
            noteLinks.Add((record, note.XRefID));
            xref = note.XRefID;
        }

        return xref;
    }

    /// <summary>
    /// Reads an event's payload as its name, where an EVEN's text is read, so that both writers write it back: the Y
    /// that says an event happened though its date and place aren't known (5.5.1 on an individual's BIRT, CHR and
    /// DEAT and on every family event; 7.0 on every event), or a 7.0 family RESI's text.
    /// </summary>
    /// <param name="eventRecord">The event the current line starts.</param>
    private void ReadEventPayload(GedcomEvent eventRecord)
    {
        if (lineValueType == GedcomLineValueType.DataType)
        {
            eventRecord.EventName = lineValue;
        }
    }

    /// <summary>
    /// _PRIM Y (also YES or 1) marks the multimedia file it follows as the one to show first.
    /// When it appears before any FILE, it applies to the file that comes next.
    /// </summary>
    private void MarkPrimaryMultimedia(GedcomMultimediaRecord record)
    {
        if (record.Files.Count == 0)
        {
            record.Files.Add(new GedcomMultimediaFile
            {
                Database = Database,
                IsPrimary = true
            });
            return;
        }

        record.Files[record.Files.Count - 1].IsPrimary = true;
    }

    /// <summary>
    /// Works out a child's overall pedigree from their relationship to each parent, when the file gave
    /// only those. Family Tree Maker writes _FREL and _MREL on the CHIL line instead of PEDI (issue #43),
    /// so without this the overall pedigree stays unknown and isn't written when the file is saved.
    /// A pedigree the file gave directly, such as PEDI on the child's FAMC line, is kept.
    /// </summary>
    /// <param name="link">The child's link to the family.</param>
    private static void SetPedigreeFromParents(GedcomFamilyLink link)
    {
        if (link.Pedigree != PedigreeLinkageType.Unknown)
        {
            return;
        }

        var father = link.FatherPedigree;
        var mother = link.MotherPedigree;
        var pedigree = PedigreeLinkageType.Unknown;

        if (father == mother)
        {
            pedigree = father;
        }
        else if (father == PedigreeLinkageType.Adopted && mother == PedigreeLinkageType.Birth)
        {
            pedigree = PedigreeLinkageType.FatherAdopted;
        }
        else if (father == PedigreeLinkageType.Birth && mother == PedigreeLinkageType.Adopted)
        {
            pedigree = PedigreeLinkageType.MotherAdopted;
        }

        // Setting Pedigree also sets both parents' values, so put them back afterwards.
        link.Pedigree = pedigree;
        link.FatherPedigree = father;
        link.MotherPedigree = mother;
    }

    /// <summary>
    /// Moves the only spouse of a family into the husband or wife slot that matches their recorded sex.
    /// Some programs (MyFamilyTree, for example) write a father with no partner as WIFE (issue #115).
    /// The <see cref="GedcomIndividualRecord.Sex"/> setter makes the same correction, but it runs while
    /// the individual is read, which is usually before the family record exists.
    /// Families with two spouses, and a spouse whose sex isn't male or female, are left as written.
    /// </summary>
    /// <param name="family">The family to check.</param>
    private void MoveLoneSpouseToMatchSex(GedcomFamilyRecord family)
    {
        var hasHusband = !string.IsNullOrEmpty(family.Husband);
        var hasWife = !string.IsNullOrEmpty(family.Wife);

        if (hasHusband == hasWife)
        {
            return;
        }

        var spouseId = hasHusband ? family.Husband : family.Wife;

        if (Database[spouseId] is not GedcomIndividualRecord spouse)
        {
            return;
        }

        if ((hasWife && spouse.Sex == GedcomSex.Male) || (hasHusband && spouse.Sex == GedcomSex.Female))
        {
            family.MoveLonePartner(isHusband: hasWife);
        }
    }

    private void AddMultimediaRecord(GedcomRecord record)
    {
        if (lineValueType == GedcomLineValueType.PointerType)
        {
            record.Multimedia.Add(lineValue);
            AddReference(lineValue);

            // The link is read as a record of its own, so the lines under it, such as a crop, are kept (issue #112).
            var link = new GedcomMultimediaLink { Database = Database, Level = level, MultimediaId = lineValue };
            record.MultimediaLinks.Add(link);
            parseState.Records.Push(link);
        }
        else
        {
            GedcomMultimediaRecord multimedia = new GedcomMultimediaRecord();
            multimedia.Level = 0; // new top level multimedia, always 0
            multimedia.ParsingLevel = level;
            multimedia.XRefID = Database.GenerateXref("OBJE");
            multimedia.IsInsideCustomTag = customTagParents.Count > 0;

            record.Multimedia.Add(multimedia.XRefID);
            parseState.Records.Push(multimedia);
            topLevelRecordLines[multimedia] = lineNumber;
        }
    }

    private string AddSubmitterRecord(GedcomRecord record)
    {
        string xref;

        if (lineValueType == GedcomLineValueType.PointerType)
        {
            xref = lineValue;
            AddReference(xref);
        }
        else
        {
            GedcomSubmitterRecord submitter = new GedcomSubmitterRecord();
            submitter.Level = 0; // always level 0
            submitter.ParsingLevel = level;
            submitter.XRefID = Database.GenerateXref("S");

            if (lineValueType == GedcomLineValueType.DataType)
            {
                submitter.Name = lineValue;
            }

            parseState.Records.Push(submitter);

            xref = submitter.XRefID;
        }

        return xref;
    }

    /// <summary>
    /// Keeps custom tags the library doesn't model, with every line under them, on the record they belong
    /// to, so they can be read and are written back (issue #166). The line is still read as usual too.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>
    /// True if the line is under a kept custom tag that belongs to <paramref name="current"/>, so the
    /// record's reader should leave it alone. Lines under a custom tag that the reader made a
    /// <see cref="GedcomCustomRecord"/> for are still read into that record.
    /// </returns>
    private bool KeepCustomTagLine(GedcomRecord current)
    {
        while (customTagParents.Count > 0 && customTagParents.Peek().Level >= level)
        {
            customTagParents.Pop();
        }

        if (customTagParents.Count > 0)
        {
            var child = NewCustomTag();

            if (isKeepingGedcom7Structure)
            {
                KeepGedcom7LineUnderStructure(child);
            }

            customTagParents.Peek().Children.Add(child);
            customTagParents.Push((level, child.Children));
            return current == customTagOwner;
        }

        // A custom tag under a source's DATA.EVEN, such as the official extensions.ged's _CREATOR, is kept with the
        // recorded events.
        if (current is GedcomSourceRecord source && IsCustomTagUnderRecordedEvents(source))
        {
            var recordedEventTag = NewCustomTag();
            source.EventsRecorded[^1].CustomTags.Add(recordedEventTag);
            customTagParents.Push((level, recordedEventTag.Children));
            customTagOwner = current;
            isKeepingGedcom7Structure = false;
            return true;
        }

        if (IsCustomTagToKeep(current))
        {
            StartCustomTag(current);
            return IsDefinedBySchema(Parser.Tag);
        }

        return false;
    }

    /// <summary>
    /// Keeps or reports a line the library has no place for where it is, so that it isn't lost without a warning and
    /// doesn't replace another: a second one where the library holds one, such as a person's second SEX, text where it
    /// reads a pointer, such as <c>HUSB John</c>, and a pointer where it reads text. Directly under a record the line is
    /// kept, with those under it, like an unknown tag; deeper down it is dropped.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept or dropped, so the record's reader should leave it alone.</returns>
    private bool KeepLineWithoutPlace(GedcomRecord current)
    {
        if (current is null or GedcomLocationRecord or GedcomUserDefinedRecord || customTagParents.Count > 0
            || (unknownTagLevel >= 0 && level > unknownTagLevel))
        {
            return false;
        }

        if (current is GedcomCustomRecord)
        {
            // Under a custom tag that the library reads into a value of its own, such as _UID.
            WarnDroppedTag();
            return true;
        }

        if (tag is "CONT" or "CONC")
        {
            return false;
        }

        if (!pathsRead.TryGetValue(current, out var paths))
        {
            pathsRead[current] = paths = [];
        }

        var path = PathUnder(current);
        var hasText = lineValueType == GedcomLineValueType.DataType && !string.IsNullOrWhiteSpace(lineValue);
        var isPointer = lineValueType == GedcomLineValueType.PointerType;
        var isPointerOnly = GedcomLineRules.IsPointerOnly(current, path);
        var isEventOfRecord = current is GedcomIndividualRecord or GedcomFamilyRecord && level == current.ParsingLevel + 1
            && GedcomEvent.TryTagToType(tag, out _);

        // The reader has a tag of its own for some programs' tags, such as _MILT, and there a pointer would be text.
        if (isPointer && Parser.Tag.StartsWith('_') && Parser.Tag != "_LOC" && level == current.ParsingLevel + 1 && CanKeepTagOn(current))
        {
            StartCustomTag(current);
            return true;
        }

        var isRepeated = paths.Contains(path) && GedcomLineRules.IsSingle(current, path);
        var isTextForPointer = isPointerOnly && hasText;
        var isWithoutValue = !isPointer && !hasText
            && ((GedcomLineRules.NeedsValue(current, path) && HasLinesUnderIt()) || (GedcomLineRules.IsLeftOutWithoutValue(current, path) && HasKeptLineUnderIt(current)));

        var reason = isRepeated || IsOtherFormat(current, path) ? $"The library holds one {tag} here"
            : isTextForPointer ? $"This {tag} has text where a pointer belongs"
            : isWithoutValue ? $"This {tag} has no value"
            : isPointer && GedcomLineRules.IsKnownTag(tag) && !GedcomLineRules.AllowsPointer(tag) && !GedcomLineRules.HasNoValue(current, path) && !isEventOfRecord ? $"This {tag} has a pointer where text belongs"
            : null;

        if (reason != null)
        {
            KeepOrDrop(current, reason, isUnknownToGedcom7: isTextForPointer);
            return true;
        }

        if ((isPointer && isEventOfRecord) || (hasText && tag == "OBJE") || ((hasText || isPointer) && GedcomLineRules.HasNoValue(current, path)))
        {
            unreadValue = ($"A {tag} has no {(isPointer ? "pointer" : "value")} here, so {lineValue} wasn't read.", warnings.Count);
        }

        // The lines under one of several with this tag are read apart from those under the one before, but a citation's or
        // source's DATA may come in parts.
        if (tag != "DATA")
        {
            paths.RemoveWhere(pathRead => pathRead.StartsWith($"{path}.", StringComparison.Ordinal));
        }

        if (hasText || isPointer)
        {
            paths.Add(path);
        }
        else
        {
            emptyPathRead = (paths, path, level);
        }

        return false;
    }

    // A multimedia file's FORM is under its FILE in 5.5.1 and beside it in 5.5, and some files have both.
    private bool IsOtherFormat(GedcomRecord current, string path)
    {
        return current is GedcomMultimediaRecord { Files: [.., { Format.Length: > 0 } file] } && lineValueType == GedcomLineValueType.DataType
            && (path == "FORM" || (path == "FILE.FORM" && pathsRead[current].Contains("FORM")))
            && !file.Format.Equals(lineValue, StringComparison.OrdinalIgnoreCase);
    }

    // Keeps the current line with those under it, as its value isn't one the library has a place for.
    private void KeepUnreadValue(GedcomRecord current, string reason)
    {
        Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} {reason}, so it was kept as text.");
        StartLineWrittenLast(current);

        // A later line may still have a value that is.
        pathsRead[current].Remove(PathUnder(current));
    }

    // Keeps the current line, with those under it, as one the record has no place for beside the value it holds.
    private void StartLineWrittenLast(GedcomRecord current)
    {
        StartCustomTag(current);
        current.CustomTags[^1].IsWrittenLast = true;
        linesBesideValues.Add((current, current.CustomTags[^1]));
    }

    private void KeepOrDrop(GedcomRecord current, string reason, bool isUnknownToGedcom7)
    {
        if (!CanKeepTagOn(current))
        {
            unknownTagLevel = level;
            Warn(GedcomReaderWarningCode.UnknownTag, $"{reason}, so this one and the lines under it were dropped.");
            return;
        }

        StartLineWrittenLast(current);
        current.CustomTags[^1].IsUnknownToGedcom7 = isUnknownToGedcom7;
        current.CustomTags[^1].IsGedcom7Only |= Parser.IsGedcom7 && GedcomLineRules.HasOtherFormInGedcom7(current, tag);
        Warn(GedcomReaderWarningCode.UnknownTagKept, $"{reason}, so this one and the lines under it were kept as they are.");
    }

    // The tags from the line directly under the record down to the current one, such as FILE.FORM.
    private string PathUnder(GedcomRecord current)
    {
        return level == current.ParsingLevel + 1
            ? tag
            : string.Join('.', parseState.PreviousTags.Where(previous => previous.Level > current.ParsingLevel).Reverse().Select(previous => previous.Name).Append(tag));
    }

    // An empty line, such as an event's HUSB, counts as read once there is a line under it.
    private void FollowPathsRead()
    {
        if (level == 0)
        {
            pathsRead.Clear();
        }
        else if (level > emptyPathRead.Level)
        {
            emptyPathRead.Paths?.Add(emptyPathRead.Path);
        }

        emptyPathRead = default;
    }

    // A custom tag that TagMap gives a standard tag, such as _URL, keeps its own where the reader doesn't read that tag.
    private void UseTagAsWrittenWhereUnread(GedcomRecord current)
    {
        var isDirectlyUnder = level == current?.ParsingLevel + 1;
        var isRead = tag switch
        {
            "AKA" => isDirectlyUnder && current is GedcomIndividualRecord,
            "EMAIL" or "WWW" => (isDirectlyUnder && current is GedcomEvent or GedcomIndividualRecord or GedcomRepositoryRecord or GedcomSubmitterRecord)
                || (current is GedcomHeader && parseState.PreviousTag == "CORP") || (current is GedcomSourceCitation && parseState.PreviousTag == "DATA"),
            _ => true,
        };

        if (Parser.Tag.StartsWith('_') && !isRead)
        {
            tag = Parser.Tag;
        }
    }

    // Keeps the current line, which gives a child's pedigree with one parent, until the whole file is read.
    private void ReadParentPedigreeLine(GedcomFamilyRecord family)
    {
        if (!family.ParentPedigreeLines.TryGetValue(family.Children[^1], out var lines))
        {
            family.ParentPedigreeLines[family.Children[^1]] = lines = [];
        }

        KeepGedcom7Structure(family, lines, isGedcom7Only: false);
        isKeepingGedcom7Structure = false;
    }

    // Once a child's pedigree is known, the lines that gave it for each parent are only needed if the pedigree the writer
    // writes doesn't say the same, as when a file gives the father's alone.
    private static void SettleParentPedigree(GedcomFamilyRecord family, string child, GedcomFamilyLink link)
    {
        if (!family.ParentPedigreeLines.Remove(child, out var lines))
        {
            return;
        }

        var isWritten = link.Pedigree is PedigreeLinkageType.FatherAdopted or PedigreeLinkageType.MotherAdopted
            || (link.Pedigree != PedigreeLinkageType.Unknown && link.Pedigree == link.FatherPedigree && link.Pedigree == link.MotherPedigree);
        var isRead = lines.TrueForAll(line => line.Children.Count == 0 && line.Value is "" or "Adopted" or "BOTH" or "HUSB" or "Natural" or "WIFE");

        if (!isWritten || !isRead)
        {
            family.Gedcom7LinesUnder(GedcomFamilyRecord.ParentPedigreeName(child), link.ParentPedigrees).AddRange(lines);
        }
    }

    // Keeps the current line as a custom tag on the record, and the lines that follow under it.
    private void StartCustomTag(GedcomRecord owner)
    {
        var customTag = NewCustomTag();
        owner.CustomTags.Add(customTag);
        customTagParents.Push((level, customTag.Children));
        customTagOwner = owner;
        isKeepingGedcom7Structure = false;
    }

    /// <summary>
    /// Keeps a GEDCOM 7.0 file's standard structure that the library has no property for, such as EXID or a
    /// PHRASE, with every line under it, so it is written back. Lines under it are then kept by
    /// <see cref="KeepCustomTagLine"/>.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the record's reader should leave it alone.</returns>
    private bool KeepGedcom7Line(GedcomRecord current)
    {
        if (!Parser.IsGedcom7 || current == null || customTagParents.Count > 0)
        {
            return false;
        }

        WarnVoidPointerBesideAnother(current);

        var depth = level - current.ParsingLevel;
        var parentTag = parseState.PreviousTag;
        var isEmpty = string.IsNullOrEmpty(lineValue) || lineValueType == GedcomLineValueType.NoType;

        // Where the line is kept, and whether only GEDCOM 7.0 has it there. A line under a value the library has a
        // property for, such as a PHRASE under a family's HUSB pointer, is kept with the value as read, so it is
        // written only while the value is unchanged.
        (List<GedcomCustomTag> Lines, bool IsGedcom7Only) keep = (current, depth, tag) switch
        {
            // A pointer to nothing, such as FAMC @VOID@, makes no link, but is written back with the lines under it.
            // A location record keeps all its lines itself, and a change date writes its own beside its DATE.
            (GedcomChangeDate, 1, not ("NOTE" or "SOUR")) when IsVoidPointer() => (current.Gedcom7LinesUnder("CHAN", null), true),
            (not (GedcomHeader or GedcomLocationRecord), 1, _) when IsVoidPointer() => (current.CustomTags, true),

            // The extension schema, which the 7.0 writer writes back for the extension tags in its output.
            (GedcomHeader, 1, "SCHMA") => (current.CustomTags, true),

            // An extension value in an enumeration whose property has no value for it, which 7.0 allows in every
            // enumeration. 5.5.1's enumerations have none, and these structures may be left out of 5.5.1.
            (GedcomIndividualRecord individual, 1, "SEX") when IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), individual.Sex), true),
            (GedcomFamilyLink link, 1, "PEDI") when IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), link.Pedigree), true),
            (GedcomFamilyLink link, 1, "STAT") when IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), link.Status), true),
            (GedcomSourceCitation citation, 1, "QUAY") when IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), citation.Certainty), true),
            (GedcomSpouseSealingRecord sealing, 1, "STAT") when IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), sealing.Status), true),

            (GedcomIndividualEvent adoption, 2, "ADOP") when parentTag == "FAMC" && IsExtensionValue()
                => (current.Gedcom7LinesUnder(GedcomRecord.ExtensionValueName(tag), adoption.AdoptedBy), true),
            (GedcomIndividualEvent adoption, 3, "PHRASE") when parentTag == "ADOP"
                => (current.Gedcom7LinesUnder(parentTag, adoption.AdoptedBy), true),

            // The product the file was written for and the default form of the file's places, which 5.5.1's header can
            // hold too.
            (GedcomHeader, 1, "DEST" or "PLAC") => (current.CustomTags, false),
            (GedcomIndividualRecord, 1, "BAPL" or "CONL" or "ENDL" or "SLGC") => (current.CustomTags, false),
            (GedcomIndividualRecord, 1, "INIL") => (current.CustomTags, true),
            (GedcomIndividualRecord or GedcomFamilyRecord, 1, "NO") => (current.CustomTags, true),
            (GedcomIndividualRecord or GedcomFamilyRecord or GedcomMultimediaRecord or GedcomNoteRecord
                or GedcomRepositoryRecord or GedcomSourceRecord or GedcomSubmitterRecord, 1, "EXID" or "CREA") => (current.CustomTags, true),
            (GedcomPlace, 1, "EXID") => (current.CustomTags, true),

            // 7.0 gives a place name its language and translations, which 5.5.1 doesn't have. They are of the name as
            // read, so they are kept with it.
            (GedcomPlace place, 1, "LANG" or "TRAN") => (current.Gedcom7LinesUnder("PLAC", place.Name), true),

            // 7.0's sort date, which 5.5.1's EVENT_DETAIL doesn't have.
            (GedcomEvent, 1, "SDATE") => (current.CustomTags, true),

            // 7.0 gives an event associated people, which 5.5.1 gives only a person.
            (GedcomEvent, 1, "ASSO") => (current.CustomTags, true),

            // 7.0 gives a submitter user reference numbers, which 5.5.1's SUBMITTER_RECORD doesn't have.
            (GedcomSubmitterRecord, 1, "REFN") => (current.CustomTags, true),
            // A note's media type, language and translations are of its text as read, which 7.0's CONT lines have
            // finished by then, so they are kept with it.
            (GedcomNoteRecord note, 1, "TRAN" or "MIME" or "LANG")
                => (current.Gedcom7LinesUnder("NOTE", note.ParsedText?.ToString() ?? note.Text), true),
            // A name's translation, with its LANG and name pieces; 5.5.1's ROMN and FONE hold a romanised or phonetic
            // form with a type rather than a language. It translates the NAME value as read, so it is kept with it.
            (GedcomName name, 1, "TRAN") => (current.Gedcom7LinesUnder("NAME", name.WrittenName), true),
            (GedcomName name, 2, "PHRASE") when parentTag == "TYPE" => (current.Gedcom7LinesUnder("TYPE", name.Type), true),
            // A family's NCHI is a family attribute in 7.0, with a TYPE, the spouses' ages, a DATE and the rest of
            // FAMILY_EVENT_DETAIL under it, where 5.5.1 gives it no lines; the library reads only the number.
            (GedcomFamilyRecord family, 2, _) when parentTag == "NCHI"
                =>(current.Gedcom7LinesUnder("NCHI", family.NumberOfChildren), true),
            (GedcomFamilyRecord family, 2, "PHRASE") when parentTag is "HUSB" or "WIFE"
                => (current.Gedcom7LinesUnder(parentTag, parentTag == "HUSB" ? family.Husband : family.Wife), true),
            (GedcomFamilyRecord family, 2, "PHRASE") when parentTag == "CHIL" && family.Children.Count > 0
                => (current.Gedcom7LinesUnder(GedcomRecord.RepeatedValueName(parentTag, family.Children, family.Children.Count - 1), family.Children[^1]), true),
            (GedcomSourceRecord source, 2, "MIME" or "LANG") when parentTag == "TEXT" && source.TextText != null
                => (current.Gedcom7LinesUnder("TEXT", source.TextText.ToString()), true),
            (GedcomSourceCitation citation, 3, "MIME" or "LANG") when parentTag == "TEXT" && citation.ParsedText != null
                => (current.Gedcom7LinesUnder("TEXT", citation.ParsedText.ToString()), true),
            (GedcomSourceCitation citation, 2, "PHRASE") when parentTag == "EVEN" && citation.EventType != null
                => (current.Gedcom7LinesUnder("EVEN", citation.EventType), true),
            (GedcomSourceCitation citation, 3, "PHRASE") when parentTag == "ROLE" && citation.Role != null
                => (current.Gedcom7LinesUnder("ROLE", citation.Role), true),
            (GedcomIndividualRecord individual, 2, "PHRASE") when parentTag == "ALIA" && individual.Alia.Count > 0
                => (current.Gedcom7LinesUnder(GedcomRecord.RepeatedValueName(parentTag, individual.Alia, individual.Alia.Count - 1), individual.Alia[^1]), true),
            (GedcomFamilyLink link, 2, "PHRASE") when parentTag is "PEDI" or "STAT"
                => (current.Gedcom7LinesUnder(parentTag, parentTag == "PEDI" ? link.Pedigree : link.Status), true),
            (GedcomRepositoryCitation citation, 3, "PHRASE") when parentTag == "MEDI" && citation.CallNumbers.Count > 0
                => (current.Gedcom7LinesUnder($"MEDI {citation.CallNumbers[^1]}", citation.MediaTypes[^1]), true),

            // A multimedia file's MEDI PHRASE, and its TRAN, another form of the file with its own FORM, which 5.5.1
            // doesn't have. They are kept with the file they were read under, by its name.
            (GedcomMultimediaRecord media, 4, "PHRASE") when parentTag == "MEDI" && media.Files.Count > 0
                => (current.Gedcom7LinesUnder($"MEDI {media.Files[^1].Filename}", media.Files[^1].SourceMediaType), true),
            (GedcomMultimediaRecord media, 2, "TRAN") when parentTag == "FILE" && media.Files.Count > 0
                => (current.Gedcom7LinesUnder($"FILE {media.Files[^1].Filename}", media.Files[^1].Filename), true),
            (GedcomIndividualEvent individualEvent, 2, "PHRASE") when parentTag == "AGE" && individualEvent.Age != null
                => (individualEvent.Age.Gedcom7Lines, true),
            (GedcomIndividualEvent, 1, "AGE") when isEmpty => (current.Gedcom7LinesUnder("AGE", null), true),
            (GedcomFamilyEvent, 2, "AGE") when isEmpty && parentTag is "HUSB" or "WIFE" => (current.Gedcom7LinesUnder(parentTag, null), true),
            (GedcomFamilyEvent familyEvent, 3, "PHRASE") when parentTag == "AGE"
                => (parseState.ParentTag(level - 1) switch
                {
                    "HUSB" => familyEvent.HusbandAge?.Gedcom7Lines,
                    "WIFE" => familyEvent.WifeAge?.Gedcom7Lines,
                    _ => null,
                }, true),

            // 7.0 allows TIME under any DATE. A change date and the header's own date read theirs.
            (not GedcomDate, _, "TIME") when (current is not GedcomHeader || depth == HeaderSourceDateDepth + 1) && parentTag == "DATE" && lastDateLine.Date != null
                && level == lastDateLine.Level + 1
                => (lastDateLine.Date.Gedcom7LinesUnder("DATE", lastDateLine.Date.Period), true),
            (GedcomAssociation, 1, "PHRASE") => (current.CustomTags, true),
            (GedcomAssociation association, 2, "PHRASE") when parentTag == "ROLE" && association.Description is not (null or "OTHER")
                => (current.Gedcom7LinesUnder("ROLE", association.Description), true),
            _ => (null, false),
        };

        if (keep.Lines == null)
        {
            return false;
        }

        KeepGedcom7Structure(current, keep.Lines, keep.IsGedcom7Only);

        if (depth == 1 && IsVoidPointer())
        {
            keptGedcom7Structure.Structure.SameTagPosition = VoidPointerPosition(current);
            linesBesideValues.Add((current, keptGedcom7Structure.Structure));
        }

        return true;
    }

    /// <summary>
    /// Keeps a GEDCOM 5.5.1 file's individual LDS ordinance, BAPL, CONL, ENDL or SLGC, with every line under it, as
    /// a 7.0 file's is kept, so both writers write it back. WAC, the initiatory that 5.5.1 doesn't have but some 5.5.1
    /// files still give (migration guide, WAC), is kept too, and the 7.0 writer writes it as INIL.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the record's reader should leave it alone.</returns>
    private bool KeepGedcom551Ordinance(GedcomRecord current)
    {
        if (Parser.IsGedcom7 || current is not GedcomIndividualRecord || customTagParents.Count > 0
            || level != current.ParsingLevel + 1 || tag is not ("BAPL" or "CONL" or "ENDL" or "SLGC" or "WAC"))
        {
            return false;
        }

        var ordinance = NewCustomTag();
        current.CustomTags.Add(ordinance);
        customTagParents.Push((level, ordinance.Children));
        customTagOwner = current;
        isKeepingGedcom7Structure = false;
        return true;
    }

    /// <summary>
    /// Keeps an extension structure, or custom tag, such as <c>_X</c>, under a line the library reads into a property,
    /// such as a family's CHIL or a source's TITL, with every line under it, so it is written back. It is kept with the
    /// value as read and written after the value while the value is unchanged, to 7.0 and to 5.5.1, which allows
    /// user-defined tags there too.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the record's reader should leave it alone.</returns>
    private bool KeepExtensionUnderValue(GedcomRecord current)
    {
        // Not one that TagMap gives a standard tag, such as _URL.
        if (current == null || customTagParents.Count > 0 || !Parser.Tag.StartsWith('_') || !tag.StartsWith('_') || IsReadUnderValue(current))
        {
            return false;
        }

        var depth = level - current.ParsingLevel;
        var parentTag = parseState.PreviousTag;
        var grandparentTag = parseState.ParentTag(level - 1);

        var lines = (current, depth, parentTag) switch
        {
            (GedcomFamilyRecord family, 2, "HUSB") => current.Gedcom7LinesUnder("HUSB", family.Husband),
            (GedcomFamilyRecord family, 2, "WIFE") => current.Gedcom7LinesUnder("WIFE", family.Wife),
            (GedcomFamilyRecord family, 2, "CHIL") when family.Children.Count > 0
                => current.Gedcom7LinesUnder(GedcomRecord.RepeatedValueName(parentTag, family.Children, family.Children.Count - 1), family.Children[^1]),

            // A source's title is built from its CONT lines while the record is read, which come straight after TITL.
            (GedcomSourceRecord source, 2, "TITL") => current.Gedcom7LinesUnder("TITL", source.TitleText?.ToString()),
            (GedcomSourceRecord, 2, "DATA") => current.Gedcom7LinesUnder("DATA", null),
            (GedcomSourceRecord source, 3, "AGNC") when grandparentTag == "DATA" => current.Gedcom7LinesUnder("AGNC", source.Agency),
            (GedcomName name, 2, _) when GedcomName.IsPieceTag(parentTag)
                => current.Gedcom7LinesUnder(parentTag, name.PieceValue(parentTag)),
            (GedcomName name, 2, "TYPE") => current.Gedcom7LinesUnder("TYPE", name.Type),
            (GedcomAssociation association, 2, "RELA" or "ROLE") when !string.IsNullOrEmpty(association.Description) => current.Gedcom7LinesUnder("ROLE", association.Description),
            (GedcomFamilyLink link, 2, "PEDI") => current.Gedcom7LinesUnder("PEDI", link.Pedigree),
            (GedcomFamilyLink link, 2, "STAT") => current.Gedcom7LinesUnder("STAT", link.Status),
            (GedcomSourceCitation, 2, "DATA") => current.Gedcom7LinesUnder("DATA", null),
            (GedcomSourceCitation citation, 2, "EVEN") => current.Gedcom7LinesUnder("EVEN", citation.EventType),
            (GedcomSourceCitation citation, 3, "ROLE") when grandparentTag == "EVEN" => current.Gedcom7LinesUnder("ROLE", citation.Role),

            // Any DATE the library reads, a change date's included, but not the header's own, which a saved file has afresh.
            (_, _, "DATE") when (current is not GedcomHeader || depth == HeaderSourceDateDepth + 1) && lastDateLine.Date != null && level == lastDateLine.Level + 1
                => lastDateLine.Date.Gedcom7LinesUnder("DATE", lastDateLine.Date.Period),
            (GedcomChangeDate, 1, "CHAN") => current.Gedcom7LinesUnder("CHAN", null),
            (GedcomPlace, 2, "MAP") => current.Gedcom7LinesUnder("MAP", null),
            (GedcomIndividualEvent individualEvent, 2, "AGE") => individualEvent.Age?.Gedcom7Lines,
            (GedcomIndividualEvent individualEvent, 2, "FAMC") => current.Gedcom7LinesUnder("FAMC", individualEvent.Famc),
            (GedcomIndividualEvent individualEvent, 3, "ADOP") when grandparentTag == "FAMC"
                => current.Gedcom7LinesUnder("ADOP", individualEvent.AdoptedBy),
            (GedcomFamilyEvent familyEvent, 3, "AGE") => grandparentTag switch
            {
                "HUSB" => familyEvent.HusbandAge?.Gedcom7Lines,
                "WIFE" => familyEvent.WifeAge?.Gedcom7Lines,
                _ => null,
            },
            (GedcomSourceCitation citation, 2, "PAGE") => current.Gedcom7LinesUnder("PAGE", citation.Page),
            (GedcomMultimediaRecord media, 2, "FILE") when media.Files.Count > 0
                => current.Gedcom7LinesUnder($"FILE {media.Files[^1].Filename}", media.Files[^1].Filename),
            (GedcomMultimediaRecord media, 3, "FORM") when grandparentTag == "FILE" && media.Files.Count > 0
                => current.Gedcom7LinesUnder($"FORM {media.Files[^1].Filename}", media.Files[^1].Format),
            _ => AddressLinesUnder(current, depth, parentTag, grandparentTag),
        };

        if (lines == null)
        {
            return false;
        }

        // The lines under an extension structure are kept as read, as a custom tag's are.
        KeepGedcom7Structure(current, lines, isGedcom7Only: false);
        isKeepingGedcom7Structure = false;
        return true;
    }

    // The list for an extension structure under an address's ADDR or one of its parts, such as CITY, or null if the
    // line isn't under one.
    private List<GedcomCustomTag> AddressLinesUnder(GedcomRecord current, int depth, string parentTag, string grandparentTag)
    {
        var (address, addressDepth) = AddressOf(current);

        if (address == null)
        {
            return null;
        }

        if (depth == addressDepth + 1 && parentTag == "ADDR")
        {
            return address.LinesUnder("ADDR", address.AddressLine);
        }

        if (depth != addressDepth + 2 || grandparentTag != "ADDR")
        {
            return null;
        }

        return parentTag switch
        {
            "ADR1" => address.LinesUnder(parentTag, address.AddressLine1),
            "ADR2" => address.LinesUnder(parentTag, address.AddressLine2),
            "ADR3" => address.LinesUnder(parentTag, address.AddressLine3),
            "CITY" => address.LinesUnder(parentTag, address.City),
            "STAE" => address.LinesUnder(parentTag, address.State),
            "POST" => address.LinesUnder(parentTag, address.PostCode),
            "CTRY" => address.LinesUnder(parentTag, address.Country),
            _ => null,
        };
    }

    // A record's address and how far below the record its ADDR, PHON, EMAIL, FAX and WWW lines are: the header's is
    // its CORP's, under SOUR.
    private static (GedcomAddress Address, int Depth) AddressOf(GedcomRecord current)
    {
        const int CorporationAddressDepth = 3;

        return current switch
        {
            GedcomHeader header => (header.CorporationAddress, CorporationAddressDepth),
            GedcomEvent addressEvent => (addressEvent.Address, 1),
            GedcomIndividualRecord individual => (individual.Address, 1),
            GedcomRepositoryRecord repository => (repository.Address, 1),
            GedcomSubmitterRecord submitter => (submitter.Address, 1),
            _ => (null, 0),
        };
    }

    /// <summary>
    /// Keeps a GEDCOM 7.0 file's second and later NPFX, GIVN, NICK, SPFX, SURN or NSFX under a NAME, which 7.0 allows
    /// any number of. The first is read into the name's property, and the others are kept with its value, to be
    /// written after it to 7.0 and listed with it, with commas, in the one piece 5.5.1 allows.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the name's reader should leave it alone.</returns>
    private bool KeepRepeatedNamePiece(GedcomRecord current)
    {
        if (!Parser.IsGedcom7 || current is not GedcomName name || customTagParents.Count > 0
            || level != name.ParsingLevel + 1 || !GedcomName.IsPieceTag(tag) || (lineValueType != GedcomLineValueType.DataType && !HasLinesUnderIt()))
        {
            return false;
        }

        // An empty piece says nothing of the name, but the lines under it are kept.
        if (lineValueType != GedcomLineValueType.DataType)
        {
            StartLineWrittenLast(name);
            return true;
        }

        if (!ReferenceEquals(namePieceLines.Name, name))
        {
            namePieceLines = (name, []);
        }

        if (namePieceLines.Tags.Add(tag))
        {
            return false;
        }

        KeepGedcom7Structure(name, name.Gedcom7LinesUnder(GedcomName.RepeatedPieceName(tag), name.PieceValue(tag)), isGedcom7Only: true);
        return true;
    }

    /// <summary>
    /// Keeps a PHON, EMAIL, FAX or WWW after the three of each that an address has properties for. 7.0 allows any number
    /// of each and 5.5.1 three, so a 7.0 file's further ones are written to 7.0 only. A 5.5.1 file that has more anyway
    /// has them written back.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the record's reader should leave it alone.</returns>
    private bool KeepFurtherContact(GedcomRecord current)
    {
        if (current == null || customTagParents.Count > 0 || tag is not ("PHON" or "EMAIL" or "FAX" or "WWW"))
        {
            return false;
        }

        var (address, addressDepth) = AddressOf(current);

        if (address == null || level - current.ParsingLevel != addressDepth || (current is GedcomHeader && parseState.PreviousTag != "CORP"))
        {
            return false;
        }

        var lastSlot = tag switch
        {
            "PHON" => address.Phone3,
            "EMAIL" => address.Email3,
            "FAX" => address.Fax3,
            _ => address.Www3,
        };

        if (string.IsNullOrEmpty(lastSlot))
        {
            return false;
        }

        KeepGedcom7Structure(current, address.FurtherContacts, isGedcom7Only: Parser.IsGedcom7);
        return true;
    }

    // 7.0 has one HUSB, WIFE or FAMC of an event, so beside a pointer to a record one to nothing is an extension structure.
    private void WarnVoidPointerBesideAnother(GedcomRecord current)
    {
        if (level != current.ParsingLevel + 1 || lineValueType != GedcomLineValueType.PointerType
            || !GedcomLineRules.IsPointerOnly(current, tag) || !GedcomLineRules.IsSingle(current, tag))
        {
            return;
        }

        var isBesideVoid = current.CustomTags.Exists(line => line.Tag == tag && line.IsPointer && line.Value == GedcomParser.VoidXref);
        var isBesideAnother = isBesideVoid || (IsVoidPointer() && pathsRead.TryGetValue(current, out var paths) && paths.Contains(tag));

        if (isBesideAnother)
        {
            Warn(GedcomReaderWarningCode.UnknownTagKept, $"GEDCOM 7.0 has one {tag} here, so the one that points to nothing was kept as an extension, _{tag}.");
        }
    }

    // Where a void pointer goes among the values its record writes with the same tag: the number of them read before
    // it. Null where the record doesn't write it among them, so it's written with the record's custom tags.
    private int? VoidPointerPosition(GedcomRecord current)
    {
        return (current, tag) switch
        {
            (GedcomFamilyRecord family, "CHIL") => family.Children.Count,
            (GedcomFamilyRecord family, "ASSO") => family.Associations.Count,
            (GedcomFamilyRecord family, "SUBM") => family.SubmitterRecords.Count,
            (GedcomIndividualRecord individual, "ALIA") => individual.Alia.Count,
            (GedcomIndividualRecord individual, "ANCI") => individual.Anci.Count,
            (GedcomIndividualRecord individual, "ASSO") => individual.Associations.Count,
            (GedcomIndividualRecord individual, "DESI") => individual.Desi.Count,
            (GedcomIndividualRecord individual, "FAMC") => individual.ChildIn.Count,
            (GedcomIndividualRecord individual, "FAMS") => individual.SpouseIn.Count,
            (GedcomIndividualRecord individual, "SUBM") => individual.SubmitterRecords.Count,
            (GedcomSourceRecord source, "REPO") => source.RepositoryCitations.Count,
            (_, "NOTE") when WritesStandardLines(current) || current is GedcomFamilyLink => current.Notes.Count,
            (_, "OBJE") when WritesStandardLines(current) => current.Multimedia.Count,
            (_, "SOUR") when WritesStandardLines(current) => current.Sources.Count,
            _ => null,
        };
    }

    // Whether a record writes its notes, citations and multimedia links with GedcomRecord.OutputStandard, which writes
    // void pointers among them.
    private static bool WritesStandardLines(GedcomRecord record)
    {
        return record is not (GedcomCustomRecord or GedcomFamilyLink or GedcomLocationRecord or GedcomMultimediaLink
            or GedcomSubmissionRecord or GedcomUserDefinedRecord);
    }

    /// <summary>
    /// Reads a QUAY, the certainty assessment, a number from 0 to 3. A number outside that is read as unreliable. A
    /// value that isn't a number, such as <c>high</c>, is reported and left out, so one bad value doesn't stop the
    /// file loading. A 7.0 citation's extension value, such as <c>_HIGH</c>, is kept by <see cref="KeepGedcom7Line"/>
    /// before this is reached.
    /// </summary>
    /// <returns>The certainty, or null when the line has none that can be read.</returns>
    private GedcomCertainty? ReadCertainty()
    {
        if (lineValueType != GedcomLineValueType.DataType)
        {
            return null;
        }

        if (!int.TryParse(lineValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var certainty))
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a certainty assessment the specification allows, so it was ignored.");
            return null;
        }

        if (certainty is < (int)GedcomCertainty.Unreliable or > (int)GedcomCertainty.Primary)
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a certainty assessment from 0 to 3, so it was read as 0, unreliable.");
            return GedcomCertainty.Unreliable;
        }

        return (GedcomCertainty)certainty;
    }

    /// <summary>
    /// Reads a RESN onto a record. 7.0 makes RESN a list, such as <c>CONFIDENTIAL, LOCKED</c> (type-List#Enum), and
    /// <see cref="GedcomRecord.RestrictionNotice"/> holds one value, so it gets the first, and a list is kept as read
    /// for the 7.0 writer. 7.0 also allows an extension value, such as <c>_SECRET</c>, which the library has no
    /// restriction for, so it is kept in the list as read and the record gets the list's first restriction, or is
    /// marked confidential when there is none. Any other value that isn't a restriction marks the record
    /// confidential, to protect privacy.
    /// </summary>
    /// <param name="record">The record the RESN is under.</param>
    private void ReadRestrictionNotice(GedcomRecord record)
    {
        if (lineValueType != GedcomLineValueType.DataType)
        {
            return;
        }

        var items = lineValue.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var restrictionItems = Parser.IsGedcom7 ? items.Where(item => !Gedcom7Enumerations.IsExtensionValue(item)).ToArray() : items;
        var hasExtensionValue = restrictionItems.Length < items.Length;

        try
        {
            var restrictions = restrictionItems.Select(item => EnumHelper.Parse<GedcomRestrictionNotice>(item, true)).ToList();
            record.RestrictionNotice = restrictions.Count == 0 && hasExtensionValue ? GedcomRestrictionNotice.Confidential : restrictions[0];

            if (restrictions.Count > 1 || hasExtensionValue)
            {
                record.KeepRestrictionNoticeList(lineValue);
            }
        }
        catch (ArgumentException)
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a restriction notice the specification allows, so the record was marked confidential.");
            record.RestrictionNotice = GedcomRestrictionNotice.Confidential;
        }
    }

    /// <summary>
    /// Keeps a record's second and later REFN, with the TYPE under it, as a custom tag, because the record has a
    /// property for only one. GEDCOM 5.5.1 and 7.0 both allow a record any number of them (REFN {0:M}).
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the record's reader should leave it alone.</returns>
    private bool KeepFurtherUserReference(GedcomRecord current)
    {
        var isFurtherReference = tag == "REFN" && current != null && customTagParents.Count == 0
            && level == current.ParsingLevel + 1 && !string.IsNullOrEmpty(current.UserReferenceNumber);

        if (isFurtherReference)
        {
            KeepGedcom7Structure(current, current.CustomTags, isGedcom7Only: false);
        }

        return isFurtherReference;
    }

    /// <summary>
    /// Keeps a source citation's second and later TEXT, with the lines under it, because
    /// <see cref="GedcomSourceCitation.Text"/> holds one. GEDCOM 5.5.1 and 7.0 both allow any number of them under the
    /// citation's DATA, and 5.5.1 also directly under a source described in place (TEXT_FROM_SOURCE {0:M}).
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the citation's reader should leave it alone.</returns>
    private bool KeepFurtherCitationText(GedcomRecord current)
    {
        if (tag != "TEXT" || current is not GedcomSourceCitation { ParsedText: not null } citation
            || customTagParents.Count > 0
            || !(level == citation.ParsingLevel + 1 || (level == citation.ParsingLevel + 2 && parseState.PreviousTag == "DATA")))
        {
            return false;
        }

        KeepGedcom7Structure(current, citation.FurtherTexts, isGedcom7Only: false);
        return true;
    }

    /// <summary>
    /// Keeps a DATE or TEXT that is under a source citation's EVEN or PAGE, where GEDCOM has it under DATA, so that it isn't
    /// taken for the citation's own. It is written back with the value it is under.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the citation's reader should leave it alone.</returns>
    private bool KeepDateOrTextUnderCitationValue(GedcomRecord current)
    {
        var parentTag = parseState.PreviousTag;

        if (tag is not ("DATE" or "TEXT") || parentTag is not ("EVEN" or "PAGE") || current is not GedcomSourceCitation citation
            || customTagParents.Count > 0 || level != citation.ParsingLevel + 2 || (unknownTagLevel >= 0 && level > unknownTagLevel))
        {
            return false;
        }

        var value = parentTag == "EVEN" ? citation.EventType : citation.Page;
        KeepGedcom7Structure(citation, citation.Gedcom7LinesUnder(parentTag, value), isGedcom7Only: false);
        isKeepingGedcom7Structure = false;
        Warn(GedcomReaderWarningCode.UnknownTagKept, $"A {tag} doesn't belong under {parentTag}, so it and the lines under it were kept as they are.");
        return true;
    }

    /// <summary>
    /// Keeps an NCHI that <see cref="GedcomFamilyRecord.NumberOfChildren"/> can't hold, with the lines under it. The
    /// property holds the first number above 0. The others are those after it, of which 7.0 allows any number, one of 0,
    /// which is how the property says there is none, and one that isn't a number.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the family's reader should leave it alone.</returns>
    private bool KeepNumberOfChildren(GedcomRecord current)
    {
        if (tag != "NCHI" || current is not GedcomFamilyRecord family || lineValueType != GedcomLineValueType.DataType
            || customTagParents.Count > 0 || level != family.ParsingLevel + 1)
        {
            return false;
        }

        const string Unread = GedcomFamilyRecord.UnreadNumberOfChildren;
        var isUnset = family.NumberOfChildren == 0;
        var isNumber = int.TryParse(lineValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 0;

        if (isUnset && isNumber && number > 0)
        {
            // The ones read before it stay before it, for as long as the number is the one read.
            var unread = family.KeptLinesUnder(Unread, family.NumberOfChildren);

            if (unread != null)
            {
                family.Gedcom7LinesUnder(Unread, number).AddRange(unread);
            }

            return false;
        }

        if (!isNumber)
        {
            Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't a number, so it was kept as text and doesn't set the number of children.");
        }

        var lines = isUnset ? family.Gedcom7LinesUnder(Unread, family.NumberOfChildren) : family.FurtherNumbersOfChildren;
        KeepGedcom7Structure(family, lines, isGedcom7Only: false);
        return true;
    }

    /// <summary>
    /// Keeps an AGE that isn't written the way GEDCOM allows, such as <c>25</c> or <c>about 20</c>, with the lines under
    /// it, because <see cref="GedcomAge"/> can't hold its text. It is written back while the age is still unset.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was kept, so the event's reader should leave it alone.</returns>
    private bool KeepUnreadAge(GedcomRecord current)
    {
        if (tag != "AGE" || lineValueType != GedcomLineValueType.DataType || string.IsNullOrWhiteSpace(lineValue) || customTagParents.Count > 0)
        {
            return false;
        }

        var depth = level - current?.ParsingLevel;
        var name = (current, depth, parseState.PreviousTag) switch
        {
            (GedcomIndividualEvent, 1, _) => "AGE",
            (GedcomFamilyEvent, 2, "HUSB" or "WIFE") => parseState.PreviousTag,
            _ => null,
        };

        if (name == null || GedcomAge.Parse(lineValue, Database) != null)
        {
            return false;
        }

        Warn(GedcomReaderWarningCode.InvalidValue, $"{lineValue} isn't an age the specification allows, so it was kept as text and the age is unset.");
        KeepGedcom7Structure(current, current.Gedcom7LinesUnder(name, null), isGedcom7Only: false);
        return true;
    }

    /// <summary>
    /// Reads a GEDCOM 7.0 file's UID on a record other than a person, which reads its own, or on an event, onto the
    /// record or event.
    /// </summary>
    /// <param name="current">The record the line belongs to, after the stack has been popped to its level.</param>
    /// <returns>True if the line was read, so the record's reader should leave it alone.</returns>
    private bool ReadGedcom7UniqueId(GedcomRecord current)
    {
        var isRecordUid = Parser.IsGedcom7 && tag == "UID" && customTagParents.Count == 0
            && current is (GedcomFamilyRecord or GedcomMultimediaRecord or GedcomRepositoryRecord or GedcomNoteRecord
                or GedcomSourceRecord or GedcomSubmitterRecord or GedcomEvent)
            && level == current.ParsingLevel + 1 && lineValueType == GedcomLineValueType.DataType;

        if (isRecordUid)
        {
            ReadContinuationLines();
            current.UniqueIds.Add(lineValue);
        }

        return isRecordUid;
    }

    // Keeps the current line in the given list, to be written where the list is written, and the lines under it
    // with it.
    private void KeepGedcom7Structure(GedcomRecord current, List<GedcomCustomTag> lines, bool isGedcom7Only)
    {
        var structure = NewCustomTag();
        structure.IsGedcom7Only = isGedcom7Only;
        lines.Add(structure);
        customTagParents.Push((level, structure.Children));
        customTagOwner = current;
        isKeepingGedcom7Structure = true;
        keptGedcom7Structure = (structure, level);
    }

    // A kept 7.0 structure is written to 5.5.1 if 5.5.1 has it, such as BAPL, so the lines under it are kept in the
    // form 5.5.1 gives them, which the 7.0 writer migrates back. Lines that 5.5.1 doesn't have there are written to
    // 7.0 only.
    private void KeepGedcom7LineUnderStructure(GedcomCustomTag line)
    {
        // Under an extension structure, tags mean what the extension defines, so none is known to be 7.0's own.
        if (Enumerable.Range(keptGedcom7Structure.Level + 1, level - keptGedcom7Structure.Level).Any(below => parseState.ParentTag(below).StartsWith('_')))
        {
            return;
        }

        var parentTag = parseState.PreviousTag;

        // 5.5.1's ordinance has only the name of its place, and a pointer to a multimedia record has nothing under it. The
        // header's PLAC, which 5.5.1 has too, is kept as a structure of its own. A family's NCHI has nothing under it
        // either. CONT and CONC are part of the line above them.
        var isDirectlyUnderKept = level == keptGedcom7Structure.Level + 1;

        // 5.5.1 has the lines under a name's further pieces under its one piece, and they are written there as those under
        // the first piece are, even one that points to nothing.
        if (isDirectlyUnderKept && customTagOwner is GedcomName && GedcomName.IsPieceTag(parentTag) && line.Tag.StartsWith('_'))
        {
            line.IsGedcom7Only = false;
        }

        var isUnderPlaceOrMultimedia = parentTag is "PLAC" or "OBJE" && !isDirectlyUnderKept;
        var isUnderNumberOfChildren = parentTag == "NCHI" && isDirectlyUnderKept;
        line.IsGedcom7Only |= Parser.IsGedcom7 && !Parser.Tag.StartsWith('_') && tag is not ("CONT" or "CONC")
            && (isUnderPlaceOrMultimedia || isUnderNumberOfChildren || tag == "EXID");
        line.IsGedcom7Role = Parser.IsGedcom7 && tag == "ROLE";

        line.IsGedcom7Only |= Parser.IsGedcom7
            && (tag == "PHRASE"
                || (tag == "TIME" && parentTag == "DATE")
                || (tag is "TRAN" or "MIME" or "LANG" && parentTag == "NOTE")
                || (tag is "MIME" or "LANG" && parentTag == "TEXT"));

        // 7.0 renamed two ordinance statuses (migration guide, LDS ordinance status).
        if (tag == "STAT" && parentTag is "BAPL" or "CONL" or "ENDL" or "INIL" or "SLGC")
        {
            line.Value = line.Value switch
            {
                "PRE_1970" => "PRE-1970",
                "DNS_CAN" => "DNS/CAN",
                _ => line.Value,
            };
        }

        // 5.5.1 requires FAMC under SLGC, so a sealing to no family can't be written to it.
        if (tag == "FAMC" && IsVoidPointer() && level == keptGedcom7Structure.Level + 1 && keptGedcom7Structure.Structure.Tag == "SLGC")
        {
            keptGedcom7Structure.Structure.IsGedcom7Only = true;
        }
    }

    private GedcomCustomTag NewCustomTag()
    {
        var isPointer = lineValueType == GedcomLineValueType.PointerType;
        var isVoid = IsVoidPointer();

        if (isPointer && !isVoid)
        {
            AddReference(lineValue);
        }

        return new GedcomCustomTag
        {
            IsPointer = isPointer,

            // 5.5.1 has no pointer to nothing.
            IsGedcom7Only = isVoid,

            // A kept line is written in 5.5.1 form, which the 7.0 writer migrates, so a 7.0 SNOTE is kept as NOTE.
            Tag = tag == "NOTE" ? tag : Parser.Tag,
            Value = lineValueType == GedcomLineValueType.NoType ? string.Empty : lineValue ?? string.Empty,
        };
    }

    // Whether the current line's value is an extension tag in a GEDCOM 7.0 file, such as SEX _Q.
    private bool IsExtensionValue()
    {
        return Parser.IsGedcom7 && lineValueType == GedcomLineValueType.DataType && Gedcom7Enumerations.IsExtensionValue(lineValue);
    }

    // Whether the current line is a GEDCOM 7.0 void pointer, @VOID@, which points to no record.
    private bool IsVoidPointer()
    {
        return Parser.IsGedcom7 && lineValueType == GedcomLineValueType.PointerType && lineValue == GedcomParser.VoidXref;
    }

    // Whether the line is a custom tag directly under a source's DATA.EVEN, the one read last.
    private bool IsCustomTagUnderRecordedEvents(GedcomSourceRecord source)
    {
        return Parser.Tag.StartsWith('_') && level == source.ParsingLevel + GedcomSourceRecord.DataEventLineDepth
            && parseState.ParentTag(level) == "EVEN" && parseState.ParentTag(level - 1) == "DATA"
            && source.EventsRecorded.Count > 0;
    }

    private bool IsCustomTagToKeep(GedcomRecord current)
    {
        if (!Parser.Tag.StartsWith('_') || !CanKeepTagOn(current))
        {
            return false;
        }

        if (IsDefinedBySchema(Parser.Tag))
        {
            return true;
        }

        // Custom tags the library already reads and writes, which would otherwise be written twice.
        return Parser.Tag switch
        {
            "_AKA" or "_EMAIL" or "_URL" => tag == Parser.Tag, // Not where the reader reads it as AKA, EMAIL or WWW.
            "_UID" or "_MILT" or "_MDCL" or "_HEIG" or "_WEIG" => current is not GedcomIndividualRecord,
            "_MSTAT" => current is not GedcomFamilyRecord,
            "_LOC" => current is not GedcomPlace || lineValueType != GedcomLineValueType.PointerType,
            "_PRIM" => current is not GedcomMultimediaRecord || !IsPrimaryMark(),
            _ => true,
        };
    }

    // Whether a 7.0 file's SCHMA defines a tag that the library reads as a 5.5.1 program's, such as _URL. The tag then means
    // what the file says, so it is an extension structure like any other.
    private bool IsDefinedBySchema(string tagAsWritten)
    {
        return tagAsWritten is "_AKA" or "_EMAIL" or "_HEIG" or "_MDCL" or "_MILT" or "_MSTAT" or "_UID" or "_URL" or "_WEIG"
            && tagsDefinedBySchema.Contains(tagAsWritten);
    }

    // Whether a tag the library doesn't model can be kept on the record, because the line is directly under
    // it and the record writes its custom tags back.
    private bool CanKeepTagOn(GedcomRecord current)
    {
        if (current == null || level != current.ParsingLevel + 1)
        {
            return false;
        }

        // Records that keep every line themselves, or whose lines the library writes afresh.
        return current is not (GedcomDate or GedcomCustomRecord or GedcomLocationRecord or GedcomUserDefinedRecord);
    }

    // tag mapping for broken GEDCOM, if it is just
    // a matter of the tag name not being valid we can
    // map to the correct one (or the one we support)
    private string TagMap(string tag)
    {
        string ret = tag;
        switch (tag)
        {
            // we convert _AKA to the admittedly invalid AKA, but we deal
            // with that as a valid tag as it is known to occur in some
            // files.  Ends up adding a name with a type of aka
            case var _ when IsDefinedBySchema(tag):
                break;

            case "_AKA":
                ret = "AKA";
                break;

            case "_EMAIL":
            case "EMAL": // seen from Generations
                ret = "EMAIL";
                break;
            case "_URL":
            case "URL":
                ret = "WWW";
                break;

            // GEDCOM 7.0 writes a note record and a pointer to one as SNOTE, where 5.5.1 wrote NOTE.
            case "SNOTE" when Parser.IsGedcom7:
                ret = "NOTE";
                break;
        }

        return ret;
    }
}