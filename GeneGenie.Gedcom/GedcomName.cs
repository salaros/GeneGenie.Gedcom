// <copyright file="GedcomName.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// A name for a given individual, allowing different variations to be
/// stored.
/// </summary>

public class GedcomName : GedcomRecord, IComparable<GedcomName>, IComparable, IEquatable<GedcomName>
{
    private string type;

    // name pieces
    private string prefix;
    private string given; // not same as firstname, includes middle etc.
    private string surnamePrefix;

    // already got surname
    private string suffix;
    private string nick;

    private GedcomRecordList<GedcomVariation> phoneticVariations;
    private GedcomRecordList<GedcomVariation> romanizedVariations;

    // cached surname / firstname split, this is expensive
    // when trying to filter a list of individuals, so do it
    // upon setting the name
    private string surname;

    // The surname text between the NAME slashes, kept as read when SURN lists the same surname with commas.
    private string surnameAsNameText;

    private string surnameSoundex;
    private string firstnameSoundex;

    private StringBuilder builtName;

    // The name pieces that were given, by a piece line in the file or by calling code, rather than derived from
    // the NAME value; one bit for each piece, as the *Piece constants below. Assigning a new Name makes every
    // piece it derives again a derived one, even if the file or calling code gave that piece before.
    private int givenPieces;

    // True while the Name setter derives the pieces from the NAME value.
    private bool derivingPieces;

    // The NAME value as it was read or set, which is written as it is, since the pieces may not hold all of its text,
    // such as a nickname in quotes or the lack of a surname. Null once calling code changes a piece, so the value
    // written is then built from the pieces.
    private string nameAsSet;

    private const int PrefixPiece = 1;
    private const int GivenPiece = 2;
    private const int NickPiece = 4;
    private const int SurnamePrefixPiece = 8;
    private const int SurnamePiece = 16;
    private const int SuffixPiece = 32;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomName"/> class.
    /// </summary>
    public GedcomName()
    {
        prefix = string.Empty;
        given = string.Empty;
        surnamePrefix = string.Empty;
        suffix = string.Empty;
        nick = string.Empty;
        surname = string.Empty;
        surnameSoundex = string.Empty;
        firstnameSoundex = string.Empty;
    }

    /// <summary>
    /// Gets the type of the record.
    /// </summary>
    /// <value>
    /// The type of the record.
    /// </value>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Name; }
    }

    /// <summary>
    /// Gets the GEDCOM tag.
    /// </summary>
    /// <value>
    /// The GEDCOM tag.
    /// </value>
    public override string GedcomTag
    {
        get { return "NAME"; }
    }

    /// <summary>
    /// Gets or sets the name as a NAME line gives it, with the surname between slashes. Setting it splits it into the
    /// pieces, such as <see cref="Given"/> and <see cref="Surname"/>; getting it builds it from them.
    /// </summary>
    /// <value>
    /// The name built from its pieces.
    /// </value>
    /// <remarks>
    /// A NAME value can hold text the pieces don't, such as a nickname in quotes, or no slashes when there is no
    /// surname. So the NAME line is written with the value as it was read or set, until a piece is changed in code;
    /// it is then written with the value built from the pieces.
    /// </remarks>
    public string Name
    {
        get
        {
            if (builtName == null)
            {
                builtName = BuildName();
            }

            return builtName.ToString();
        }

        set
        {
            // check to see if a name has been set before
            // checking if it has changed, otherwise
            // we end up building a name string up twice
            // while loading.  IsSet is true if any name
            // parts are non null
            if ((!IsSet && !string.IsNullOrEmpty(value)) || (value != Name))
            {
                derivingPieces = true;

                try
                {
                    string name = value;

                    name = name is null ? string.Empty : name.Trim();

                    int surnameStartPos = name.IndexOf("/");
                    int surnameLength = 0;
                    if (surnameStartPos == -1)
                    {
                        // GEDCOM marks the surname with slashes, so a name without them has none and is all given
                        // name. Taking the last word as the surname split names such as Dukak Bey (issue #142).
                        Surname = string.Empty;
                        surnameStartPos = name.Length;
                    }
                    else
                    {
                        int surnameEndPos = name.IndexOf("/", surnameStartPos + 1);
                        if (surnameEndPos == -1)
                        {
                            surnameLength = name.Length - surnameStartPos - 1;
                            Surname = Database.NameCollection[name, surnameStartPos + 1, surnameLength];
                        }
                        else
                        {
                            surnameLength = surnameEndPos - surnameStartPos - 1;
                            Surname = Database.NameCollection[name, surnameStartPos + 1, surnameLength];
                        }
                    }

                    if (surnameStartPos != -1)
                    {
                        // given is everything up to the surname, not right
                        // but will do for now
                        Given = Database.NameCollection[name, 0, surnameStartPos];

                        // prefix is foo.  e.g.  Prof.  Dr.  Lt. Cmd.
                        // strip it from the given name
                        // prefix must be > 2 chars so we avoid initials
                        // being treated as prefixes
                        int l = given.IndexOf(".");
                        int n = given.IndexOf(" ");
                        if (l > 2)
                        {
                            if (n != -1 && l < n)
                            {
                                int o = l;
                                int p = n;

                                do
                                {
                                    l = o;
                                    n = p;

                                    o = given.IndexOf(".", o + 1);
                                    p = given.IndexOf(" ", p + 1);
                                }
                                while (o != -1 && (p != -1 && o < p));

                                Prefix = Database.NameCollection[given, 0, l + 1];
                                Given = Database.NameCollection[given, l + 1, given.Length - l - 1];
                            }
                        }

                        // get surname prefix, everything before the last space
                        // is part of the surname prefix
                        int m = surname.LastIndexOf(" ");
                        if (m != -1)
                        {
                            SurnamePrefix = Database.NameCollection[surname, 0, m];
                            Surname = Database.NameCollection[surname, m + 1, surname.Length - m - 1];
                        }
                        else
                        {
                            SurnamePrefix = string.Empty;
                        }

                        // TODO: anything after surname is suffix, again not right
                        // but works for now. The surname's length already counts its prefix.
                        int offset = surnameStartPos + 1 + surnameLength + 1;

                        if (offset < name.Length)
                        {
                            Suffix = Database.NameCollection[name, offset, name.Length - offset];
                        }
                        else
                        {
                            Suffix = string.Empty;
                        }
                    }
                }
                finally
                {
                    derivingPieces = false;
                }
            }

            nameAsSet = value;
        }
    }

    /// <summary>
    /// Gets or sets the type.
    /// </summary>
    /// <value>
    /// The type.
    /// </value>
    public string Type
    {
        get
        {
            return type;
        }

        set
        {
            if (value != type)
            {
                type = value;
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
    /// Gets or sets the surname.
    /// </summary>
    /// <value>
    /// The surname.
    /// </value>
    public string Surname
    {
        get
        {
            return surname;
        }

        set
        {
            NotePieceSource(SurnamePiece);

            if (surname != value)
            {
                surname = value;
                ForgetNameAsSet();
                surnameAsNameText = null;
                surnameSoundex = Util.GenerateSoundex(surname);
                builtName = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets the surname soundex.
    /// </summary>
    /// <value>
    /// The surname soundex.
    /// </value>
    public string SurnameSoundex
    {
        get { return surnameSoundex; }
    }

    /// <summary>
    /// Gets the firstname soundex.
    /// </summary>
    /// <value>
    /// The firstname soundex.
    /// </value>
    public string FirstnameSoundex
    {
        get { return firstnameSoundex; }
    }

    /// <summary>
    /// Gets or sets the prefix.
    /// </summary>
    /// <value>
    /// The prefix.
    /// </value>
    public string Prefix
    {
        get
        {
            return prefix;
        }

        set
        {
            NotePieceSource(PrefixPiece);

            if (prefix != value)
            {
                prefix = value;
                ForgetNameAsSet();
                builtName = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the given.
    /// </summary>
    /// <value>
    /// The given.
    /// </value>
    public string Given
    {
        get
        {
            return given;
        }

        set
        {
            NotePieceSource(GivenPiece);

            if (given != value)
            {
                given = value;
                ForgetNameAsSet();
                firstnameSoundex = Util.GenerateSoundex(given);
                builtName = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the surname prefix.
    /// </summary>
    /// <value>
    /// The surname prefix.
    /// </value>
    public string SurnamePrefix
    {
        get
        {
            return surnamePrefix;
        }

        set
        {
            NotePieceSource(SurnamePrefixPiece);

            if (surnamePrefix != value)
            {
                surnamePrefix = value;
                ForgetNameAsSet();
                surnameAsNameText = null;
                builtName = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the suffix.
    /// </summary>
    /// <value>
    /// The suffix.
    /// </value>
    public string Suffix
    {
        get
        {
            return suffix;
        }

        set
        {
            NotePieceSource(SuffixPiece);

            if (suffix != value)
            {
                suffix = value;
                ForgetNameAsSet();
                builtName = null;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the nick.
    /// </summary>
    /// <value>
    /// The nick.
    /// </value>
    public string Nick
    {
        get
        {
            return nick;
        }

        set
        {
            NotePieceSource(NickPiece);

            if (value != nick)
            {
                nick = value;
                ForgetNameAsSet();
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
    /// Gets or sets a value indicating whether the reader is setting the pieces a file gives on the lines under the
    /// NAME, which don't change the NAME value read.
    /// </summary>
    internal bool IsReadingPieceLines { get; set; }

    /// <summary>
    /// Gets a value indicating whether the name has no value, no piece and nothing under it, so it says nothing.
    /// </summary>
    internal bool IsEmpty => string.IsNullOrEmpty(nameAsSet)
        && string.IsNullOrEmpty(prefix + given + nick + surnamePrefix + surname + suffix + type)
        && phoneticVariations is not { Count: > 0 }
        && romanizedVariations is not { Count: > 0 }
        && !HasSubstructures;

    /// <summary>
    /// Gets the NAME value as it is written: the value read or set, until a piece is changed in code, and then the
    /// value built from the pieces. The lines kept under the NAME, such as a 7.0 TRAN, are kept with it.
    /// </summary>
    internal string WrittenName => string.IsNullOrEmpty(nameAsSet) ? Name : nameAsSet;

    /// <summary>
    /// Gets whether a tag is one of a name's pieces, such as GIVN.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <returns>True for NPFX, GIVN, NICK, SPFX, SURN and NSFX.</returns>
    internal static bool IsPieceTag(string tag)
    {
        return tag is "NPFX" or "GIVN" or "NICK" or "SPFX" or "SURN" or "NSFX";
    }

    /// <summary>
    /// Names, for <see cref="GedcomRecord.Gedcom7LinesUnder"/>, the second and later lines of a name piece, such as
    /// a second GIVN, which GEDCOM 7.0 allows. They are kept with the first piece's value.
    /// </summary>
    /// <param name="tag">The piece's tag, such as GIVN.</param>
    /// <returns>The name.</returns>
    internal static string RepeatedPieceName(string tag)
    {
        return $"{tag} repeated";
    }

    /// <summary>
    /// Gets the value of a name piece by its tag.
    /// </summary>
    /// <param name="tag">The piece's tag, such as GIVN.</param>
    /// <returns>The piece's value, or null if the tag isn't a piece's.</returns>
    internal string PieceValue(string tag)
    {
        return tag switch
        {
            "NPFX" => Prefix,
            "GIVN" => Given,
            "NICK" => Nick,
            "SPFX" => SurnamePrefix,
            "SURN" => Surname,
            "NSFX" => Suffix,
            _ => null,
        };
    }

    /// <summary>
    /// Gets or sets a value indicating whether this is the individuals preferred name.
    /// </summary>
    /// <value>
    ///   <c>true</c> if [preferred name]; otherwise, <c>false</c>.
    /// </value>
    public bool PreferredName { get; set; }

    private bool IsSet
    {
        get
        {
            return (!string.IsNullOrEmpty(prefix)) ||
                    (!string.IsNullOrEmpty(given)) ||
                    (!string.IsNullOrEmpty(nick)) ||
                    (!string.IsNullOrEmpty(surnamePrefix)) ||
                    (!string.IsNullOrEmpty(surname)) ||
                    (!string.IsNullOrEmpty(suffix));
        }
    }

    /// <summary>
    /// Compares two GedcomName instances by using the full name.
    /// </summary>
    /// <param name="other">The name to compare against this instance.</param>
    /// <returns>An integer specifying the relative sort order.</returns>
    public int CompareTo(GedcomName other)
    {
        if (other == null)
        {
            return 1;
        }

        var compare = string.Compare(Type, other.Type);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericListComparer.CompareListOrder(PhoneticVariations, other.PhoneticVariations);
        if (compare != 0)
        {
            return compare;
        }

        compare = GedcomGenericListComparer.CompareListOrder(RomanizedVariations, other.RomanizedVariations);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Surname, other.Surname);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Prefix, other.Prefix);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Given, other.Given);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(SurnamePrefix, other.SurnamePrefix);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Suffix, other.Suffix);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Nick, other.Nick);
        if (compare != 0)
        {
            return compare;
        }

        compare = PreferredName.CompareTo(other.PreferredName);
        if (compare != 0)
        {
            return compare;
        }

        return compare;
    }

    /// <summary>
    /// Compares two GedcomName instances by using the full name.
    /// </summary>
    /// <param name="obj">The name to compare against this instance.</param>
    /// <returns>An integer specifying the relative sort order.</returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomName);
    }

    /// <summary>
    /// Compare the user-entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="other">The GedcomName to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise False.
    /// </returns>
    public bool Equals(GedcomName other)
    {
        return CompareTo(other) == 0;
    }

    /// <summary>
    /// Compare the user-entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The object to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise False.
    /// </returns>
    public override bool IsEquivalentTo(object obj)
    {
        return CompareTo(obj as GedcomName) == 0;
    }

    /// <summary>
    /// Returns a percentage based score on how similar the passed record is to the current instance.
    /// </summary>
    /// <param name="name">The event to compare against this instance.</param>
    /// <returns>A score from 0 to 100 representing the percentage match.</returns>
    public decimal CalculateSimilarityScore(GedcomName name)
    {
        var match = decimal.Zero;

        int parts = 0;

        // TODO: perform soundex check as well?
        // how would that effect returning a % match?
        var matches = decimal.Zero;

        bool surnameMatched = false;

        if (!(string.IsNullOrEmpty(name.Prefix) && string.IsNullOrEmpty(prefix)))
        {
            parts++;
            if (name.Prefix == prefix)
            {
                matches++;
            }
        }

        if (!(string.IsNullOrEmpty(name.Given) && string.IsNullOrEmpty(given)))
        {
            parts++;
            if (name.Given == given)
            {
                matches++;
            }
        }

        if (!(string.IsNullOrEmpty(name.Surname) && string.IsNullOrEmpty(surname)))
        {
            if ((name.Surname == "?" && surname == "?") ||
                ((string.Compare(name.Surname, "unknown", true) == 0) &&
                 (string.Compare(surname, "unknown", true) == 0)))
            {
                // not really matched, surname isn't known,
                // don't count as part being checked, and don't penalize
                surnameMatched = true;
            }
            else
            {
                parts++;
                if (name.Surname == surname)
                {
                    matches++;
                    surnameMatched = true;
                }
            }
        }
        else
        {
            // pretend the surname matches
            surnameMatched = true;
        }

        if (!(string.IsNullOrEmpty(name.SurnamePrefix) && string.IsNullOrEmpty(surnamePrefix)))
        {
            parts++;
            if (name.SurnamePrefix == surnamePrefix)
            {
                matches++;
            }
        }

        if (!(string.IsNullOrEmpty(name.Suffix) && string.IsNullOrEmpty(suffix)))
        {
            parts++;
            if (name.Suffix == suffix)
            {
                matches++;
            }
        }

        if (!(string.IsNullOrEmpty(name.Nick) && string.IsNullOrEmpty(nick)))
        {
            parts++;
            if (name.Nick == nick)
            {
                matches++;
            }
        }

        match = (matches / parts) * 100m;

        // TODO: heavily penalise the surname not matching
        // for this to work correctly better matching needs to be
        // performed, not just string comparison
        if (!surnameMatched)
        {
            match *= 0.25m;
        }

        return match;
    }

    /// <summary>
    /// Outputs this instance as a GEDCOM record.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    public override void Output(TextWriter sw)
    {
        sw.Write(Environment.NewLine);
        sw.Write(Level.ToString());
        sw.Write(" NAME ");
        sw.Write(WrittenName.Replace("@", "@@"));

        string levelPlusOne = null;
        string levelPlusTwo = null;

        if (!string.IsNullOrEmpty(Type))
        {
            if (levelPlusOne == null)
            {
                levelPlusOne = (Level + 1).ToString();
            }

            sw.Write(Environment.NewLine);
            sw.Write(levelPlusOne);
            sw.Write(" TYPE ");
            string line = Util.LineText(Type, Level + 1);
            sw.Write(line);
            OutputGedcom7LinesUnder(sw, "TYPE", Type, Level + 2);
        }

        // Gedcom 5.5.5 spec says to always output these fields, even if blank. The GEDCOM 7.0 writer migrates
        // only the pieces that were given, not those derived from the NAME value.
        var onlyGivenPieces = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };
        OutputNamePart(sw, "NPFX", Prefix, Level + 1, onlyGivenPieces, PrefixPiece);
        OutputNamePart(sw, "GIVN", Given, Level + 1, onlyGivenPieces, GivenPiece);
        OutputNamePart(sw, "NICK", Nick, Level + 1, onlyGivenPieces, NickPiece);
        OutputNamePart(sw, "SPFX", SurnamePrefix, Level + 1, onlyGivenPieces, SurnamePrefixPiece);
        OutputNamePart(sw, "SURN", Surname, Level + 1, onlyGivenPieces, SurnamePiece);
        OutputNamePart(sw, "NSFX", Suffix, Level + 1, onlyGivenPieces, SuffixPiece);

        OutputStandard(sw);

        // A 7.0 TRAN, with its LANG, translates the NAME value as read, so it is written only while that is unchanged.
        OutputGedcom7LinesUnder(sw, "NAME", WrittenName, Level + 1);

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

        OutputLinesWrittenLast(sw, Level + 1);
    }

    private void OutputNamePart(TextWriter sw, string tagName, string tagValue, int level, bool onlyGivenPieces, int piece)
    {
        // An empty piece with lines under it wasn't given a value either, and is written for the lines.
        var isGiven = (givenPieces & piece) != 0;

        if (onlyGivenPieces && !isGiven && !(KeptLinesUnder(tagName, tagValue)?.Count > 0))
        {
            return;
        }

        // A 7.0 file's further pieces with the tag, such as a second GIVN, follow the first in 7.0. 5.5.1 allows one
        // of each piece, which lists the parts with commas.
        var repeatedName = RepeatedPieceName(tagName);
        var repeated = KeptLinesUnder(repeatedName, tagValue);
        var isForGedcom7Writer = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };
        var value = repeated?.Count > 0 && !isForGedcom7Writer ? string.Join(", ", [tagValue, .. repeated.Select(piece => piece.Text)])
            : onlyGivenPieces && !isGiven ? string.Empty
            : tagValue;

        sw.Write(Environment.NewLine);
        sw.Write(level.ToString());
        sw.Write(" " + tagName + " ");
        var line = Util.LineText(value, level);
        sw.Write(line);

        OutputGedcom7LinesUnder(sw, tagName, tagValue, level + 1);

        if (isForGedcom7Writer)
        {
            OutputGedcom7LinesUnder(sw, repeatedName, tagValue, level);
            return;
        }

        // The further pieces' text is in 5.5.1's one piece, CONT lines included, so the lines under them follow it.
        var linesUnderRepeated = (repeated ?? []).SelectMany(piece => piece.Children)
            .SelectMany(under => under.Tag is "CONT" or "CONC" ? under.Children : [under]);

        foreach (var lineUnder in linesUnderRepeated)
        {
            lineUnder.Output(sw, level + 1);
        }
    }

    // A piece changed by calling code no longer matches the NAME value read or set, so the value is built from the
    // pieces from then on.
    private void ForgetNameAsSet()
    {
        if (!derivingPieces && !IsReadingPieceLines)
        {
            nameAsSet = null;
        }
    }

    // A piece set while the Name setter derives the pieces is derived; one set at any other time, by the reader
    // from a piece line or by calling code, is given, even when it has the value the NAME value gave it.
    private void NotePieceSource(int piece)
    {
        if (derivingPieces)
        {
            givenPieces &= ~piece;
        }
        else
        {
            givenPieces |= piece;
        }
    }

    private StringBuilder BuildName()
    {
        int capacity = 0;
        if (!string.IsNullOrEmpty(prefix))
        {
            capacity += prefix.Length;
        }

        if (!string.IsNullOrEmpty(given))
        {
            capacity += given.Length;
        }

        if (!string.IsNullOrEmpty(surnamePrefix))
        {
            capacity += surnamePrefix.Length;
        }

        if (!string.IsNullOrEmpty(surname))
        {
            capacity += surname.Length;
        }

        if (!string.IsNullOrEmpty(suffix))
        {
            capacity += suffix.Length;
        }

        // for the // surrounding surname + potential spaces
        capacity += 4;

        StringBuilder name = new StringBuilder(capacity);

        if (!string.IsNullOrEmpty(prefix))
        {
            name.Append(prefix);
        }

        if (!string.IsNullOrEmpty(given))
        {
            if (name.Length != 0)
            {
                name.Append(" ");
            }

            name.Append(given);
        }

        // ALWAYS output a surname, even if it is empty
        if (name.Length != 0)
        {
            name.Append(" ");
        }

        name.Append("/");
        if (surnameAsNameText != null)
        {
            name.Append(surnameAsNameText);
        }
        else
        {
            if (!string.IsNullOrEmpty(surnamePrefix))
            {
                name.Append(surnamePrefix);
                name.Append(" ");
            }

            if (!string.IsNullOrEmpty(surname))
            {
                name.Append(surname);
            }
        }

        name.Append("/");

        if (!string.IsNullOrEmpty(suffix))
        {
            // some data in test set has ,foobar on the end,
            // in this instance don't append a space.
            if (!suffix.StartsWith(","))
            {
                if (name.Length != 0)
                {
                    name.Append(" ");
                }
            }

            name.Append(suffix);
        }

        return name;
    }

    /// <summary>
    /// Takes a SURN piece that lists, with commas, the same surname the NAME line shows. GEDCOM 5.5.1 separates
    /// the parts of a name piece with commas, so SURN "Hernandez, Martinez" is the surname of NAME
    /// "Juan /Hernandez Martinez/". The SURN list becomes the surname, no part of it is kept as a surname prefix,
    /// and the NAME line keeps the surname text as it was read.
    /// </summary>
    /// <param name="surnamePiece">The SURN value.</param>
    /// <returns><c>true</c> if the SURN value lists the NAME surname and was taken; otherwise <c>false</c>.</returns>
    internal bool TrySetSurnameListedOnNameLine(string surnamePiece)
    {
        if (string.IsNullOrEmpty(surnamePiece) || !surnamePiece.Contains(','))
        {
            return false;
        }

        var nameText = string.IsNullOrEmpty(surnamePrefix) ? surname : surnamePrefix + " " + surname;

        if (!NameParts(surnamePiece).SequenceEqual(NameParts(nameText), StringComparer.Ordinal))
        {
            return false;
        }

        SurnamePrefix = string.Empty;
        Surname = surnamePiece;
        surnameAsNameText = nameText;
        builtName = null;
        return true;
    }

    private static string[] NameParts(string text)
    {
        return (text ?? string.Empty).Split([',', ' '], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    }
}
