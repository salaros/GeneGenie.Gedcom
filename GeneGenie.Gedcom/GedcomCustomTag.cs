// <copyright file="GedcomCustomTag.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom;

/// <summary>
/// A custom tag, one starting with an underscore that a program added and the library doesn't model, kept
/// with every line under it so it can be read and is written back when the file is saved (issue #166).
/// Tags without an underscore that the reader doesn't read where they are, such as MacFamilyTree's DEED on
/// a person, are kept in the same way (issue #188).
/// Find them in <see cref="GedcomRecord.CustomTags"/> and, for top-level records, in
/// <see cref="GedcomDatabase.UserDefinedRecords"/>.
/// </summary>
/// <remarks>
/// <para>
/// The lines under a custom tag are kept as read, whether or not their own tags are custom. A long value
/// may be split over CONC and CONT lines, which stay in <see cref="Children"/>; <see cref="Text"/> joins
/// them back together.
/// </para>
/// <para>
/// A GEDCOM 7.0 file's standard structures that the library has no property for, such as EXID, NO, CREA, the
/// individual LDS ordinances and the header's SCHMA, are kept the same way, so they are written back too. GEDCOM
/// 5.5.1 can't hold some of them, such as EXID, and those are left out when the file is saved as 5.5.1.
/// </para>
/// </remarks>
public class GedcomCustomTag
{
    /// <summary>
    /// Gets the lines under this one, in the order read, each with the lines under it.
    /// </summary>
    public List<GedcomCustomTag> Children { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Value"/> is a pointer to another record, written
    /// as @XREF@ in the file. The reader updates pointers to match the records' new XRefIDs.
    /// </summary>
    public bool IsPointer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only GEDCOM 7.0 has this line where it is, such as a PHRASE or an
    /// EXID read from a 7.0 file. It and the lines under it are written only for the GEDCOM 7.0 writer, as GEDCOM
    /// 5.5.1 can't hold them.
    /// </summary>
    internal bool IsGedcom7Only { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the reader kept this line without knowing its tag, and GEDCOM 7.0 doesn't
    /// have the tag there either, such as MacFamilyTree's DEED on a person. The GEDCOM 7.0 writer writes it as an
    /// extension tag, _DEED, because 7.0 allows no other tag it doesn't define.
    /// </summary>
    internal bool IsUnknownToGedcom7 { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this is a citation's ROLE from a GEDCOM 7.0 file, which is written to
    /// GEDCOM 5.5.1 as a role it has or else in brackets.
    /// </summary>
    internal bool IsGedcom7Role { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this is a line the record has no place for although it knows the tag, such as
    /// a person's second SEX. It is written after the record's own lines, so that the first is still the first when the file
    /// is read again.
    /// </summary>
    internal bool IsWrittenLast { get; set; }

    /// <summary>
    /// Gets a value indicating whether the line was read beside the value the record holds for its tag, which is then
    /// <see cref="ValueReadBeside"/>.
    /// </summary>
    internal bool IsReadBesideValue { get; private set; }

    /// <summary>
    /// Gets the value the record held for the tag once the file was read, such as the sex of a person whose second SEX this
    /// is. Once code changes that value, this line would contradict it, so it isn't written.
    /// </summary>
    internal object ValueReadBeside { get; private set; }

    /// <summary>
    /// Gets or sets, for a RIN beside the one its record holds, the program whose number it is, as the file's HEAD.SOUR
    /// names it, which 7.0 says in the TYPE of an EXID. Null for any other line.
    /// </summary>
    internal string RecordNumberSystemId { get; set; }

    /// <summary>
    /// Gets or sets, for a GEDCOM 7.0 void pointer such as <c>CHIL @VOID@</c>, how many of its record's values with
    /// the same tag, such as the family's children, were read before it, so the record writes it in that place among
    /// them, as 7.0 keeps the order of structures with the same tag. Null for a line written with the record's other
    /// custom tags.
    /// </summary>
    internal int? SameTagPosition { get; set; }

    /// <summary>
    /// Gets or sets the tag, such as _APID, or EXID for a structure kept from a GEDCOM 7.0 file.
    /// </summary>
    public string Tag { get; set; }

    /// <summary>
    /// Gets the value with the CONC and CONT lines directly under it joined on, CONT starting a new line.
    /// </summary>
    public string Text
    {
        get
        {
            var text = new StringBuilder(Value);

            foreach (var child in Children)
            {
                if (child.Tag == "CONC")
                {
                    text.Append(child.Value);
                }
                else if (child.Tag == "CONT")
                {
                    text.Append(Environment.NewLine);
                    text.Append(child.Value);
                }
            }

            return text.ToString();
        }
    }

    /// <summary>
    /// Gets or sets the value on the tag's own line, or the XRefID it points to when
    /// <see cref="IsPointer"/> is set. Empty when the line has no value.
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Ties the line to the value the record holds for its tag.
    /// </summary>
    /// <param name="value">The value, or null if there is none.</param>
    internal void ReadBeside(object value)
    {
        IsReadBesideValue = true;
        ValueReadBeside = value;
    }

    /// <summary>
    /// Writes this line and the lines under it.
    /// </summary>
    /// <param name="sw">The writer to output to.</param>
    /// <param name="level">The level to write this line at.</param>
    internal void Output(TextWriter sw, int level)
    {
        var isForGedcom7Writer = sw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true };

        if (IsGedcom7Only && !isForGedcom7Writer)
        {
            return;
        }

        var isExternalId = isForGedcom7Writer && RecordNumberSystemId != null && !string.IsNullOrWhiteSpace(Value);

        sw.Write(Environment.NewLine);
        sw.Write(level.ToString());
        sw.Write(" ");
        sw.Write(isExternalId ? "EXID" : isForGedcom7Writer && IsUnknownToGedcom7 ? ExtensionTag(Tag) : Tag);

        if (IsPointer && isExternalId)
        {
            // An EXID is text, whatever it looks like.
            sw.Write($" @@{Value}@@");
        }
        else if (IsPointer)
        {
            sw.Write(" @");
            sw.Write(Value);
            sw.Write("@");
        }
        else if (IsGedcom7Role && !isForGedcom7Writer)
        {
            sw.Write($" {Util.LineText(GedcomSourceCitation.Gedcom551Role(Value, Children), level)}");
        }
        else if (!string.IsNullOrEmpty(Value))
        {
            // A date kept as read, such as one under a 5.5.1 BAPL, keeps its calendar escape, @#DJULIAN@ for example.
            sw.Write(" ");
            sw.Write(Tag == "DATE" ? GedcomDate.EscapeAtSigns(Value) : Util.LineText(Value, level));
        }

        if (isExternalId)
        {
            sw.Write(Environment.NewLine);
            sw.Write($"{level + 1} TYPE {Util.LineText(Parser.Gedcom7Migration.RecordNumberType(RecordNumberSystemId), level + 1)}");
        }

        foreach (var child in Children)
        {
            child.Output(sw, level + 1);
        }
    }

    /// <summary>
    /// Gives a tag the underscore that GEDCOM calls for in a tag it doesn't define, unless it has one.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The tag, starting with an underscore.</returns>
    internal static string ExtensionTag(string tag)
    {
        return tag.StartsWith('_') ? tag : $"_{tag}";
    }

    /// <summary>
    /// Checks whether another custom tag holds the same tag, value and lines. Pointers are left out,
    /// because the reader renumbers records.
    /// </summary>
    /// <param name="other">The custom tag to compare with.</param>
    /// <returns>True if they hold the same content, otherwise false.</returns>
    internal bool HasSameContent(GedcomCustomTag other)
    {
        if (other == null || Tag != other.Tag || IsPointer != other.IsPointer)
        {
            return false;
        }

        if (!IsPointer && Value != other.Value)
        {
            return false;
        }

        if (Children.Count != other.Children.Count)
        {
            return false;
        }

        return Children.Zip(other.Children).All(pair => pair.First.HasSameContent(pair.Second));
    }
}
