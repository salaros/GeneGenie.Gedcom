// <copyright file="GedcomAssociation.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>
// <author> Copyright (C) 2007 David A Knight david@ritter.demon.co.uk </author>
// <author> Copyright (C) 2016 Ryan O'Neill r@genegenie.com </author>

namespace GeneGenie.Gedcom;

/// <summary>
/// How the given individual is associated to another.
/// Each GedcomIndividual contains a list of these.
/// </summary>

public class GedcomAssociation : GedcomRecord, IComparable, IComparable<GedcomAssociation>, IEquatable<GedcomAssociation>
{
    // The longest RELATION_IS_DESCRIPTOR 5.5.1 allows (ged551.pdf, size 1:25).
    private const int MaxRelationLength = 25;

    // GEDCOM 7.0's role for one its enumeration doesn't have.
    private const string OtherRole = "OTHER";

    private string description;

    private string individual;

    /// <summary>
    /// Initializes a new instance of the <see cref="GedcomAssociation"/> class.
    /// </summary>
    public GedcomAssociation()
    {
    }

    /// <summary>
    /// Gets the record type for an association.
    /// </summary>
    public override GedcomRecordType RecordType
    {
        get { return GedcomRecordType.Association; }
    }

    /// <summary>
    /// Gets the GEDCOM tag for an association.
    /// </summary>
    public override string GedcomTag
    {
        get { return "ASSO"; }
    }

    /// <summary>
    /// Gets or sets the description for this association.
    /// </summary>
    public string Description
    {
        get
        {
            return description;
        }

        set
        {
            if (value != description)
            {
                description = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Gets or sets the individual for this association.
    /// </summary>
    public string Individual
    {
        get
        {
            return individual;
        }

        set
        {
            if (value != individual)
            {
                individual = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Outputs a GEDCOM format version of this instance.
    /// </summary>
    /// <param name="tw">The writer to output to.</param>
    public override void Output(TextWriter tw)
    {
        tw.Write(Environment.NewLine);
        tw.Write(Level.ToString());
        tw.Write(" ASSO ");
        tw.Write("@");
        tw.Write(Individual);
        tw.Write("@");

        // 5.5.1 requires a RELA, which is free text, so a GEDCOM 7.0 file's role is written in words, and an
        // association without one as Other, as the 7.0 writer gives it ROLE OTHER.
        var description = IsGedcom7DataForGedcom551(tw)
            ? Parser.Gedcom7Enumerations.RoleInWords(string.IsNullOrEmpty(Description) ? OtherRole : Description) ?? Description
            : Description;

        if (!string.IsNullOrEmpty(description))
        {
            string levelPlusOne = (Level + 1).ToString();

            tw.Write(Environment.NewLine);
            tw.Write(levelPlusOne);
            tw.Write(" RELA ");

            // 5.5.1 allows 25 characters; 7.0's PHRASE, which the 7.0 writer makes of RELA, has no limit. Longer
            // text is split over CONC lines, which keep every character, and a line break is written as a CONT line.
            var maxLength = tw is Parser.GedcomStreamWriter { IsForGedcom7Writer: true } ? int.MaxValue : MaxRelationLength;
            Util.SplitLineText(tw, description, Level + 1, maxLength);

            OutputGedcom7LinesUnder(tw, "ROLE", Description, Level + 2);
        }

        OutputStandard(tw);

        OutputLinesWrittenLast(tw, Level + 1);
    }

    /// <summary>
    /// Compare the user-entered data against the passed instance for similarity.
    /// </summary>
    /// <param name="obj">The object to compare this instance against.</param>
    /// <returns>
    /// True if instance matches user data, otherwise false.
    /// </returns>
    public override bool IsEquivalentTo(object obj)
    {
        return CompareTo(obj as GedcomAssociation) == 0;
    }

    /// <summary>
    /// Compares the current and passed-in object to see if they are the same.
    /// </summary>
    /// <param name="obj">The object to compare the current instance against.</param>
    /// <returns>
    /// A 32-bit signed integer that indicates whether this instance precedes, follows, or appears in the same position in the sort order as the value parameter.
    /// </returns>
    public int CompareTo(object obj)
    {
        return CompareTo(obj as GedcomAssociation);
    }

    /// <summary>
    /// Compares the current and passed-in association to see if they are the same.
    /// </summary>
    /// <param name="other">The association to compare the current instance against.</param>
    /// <returns>
    /// A 32-bit signed integer that indicates whether this instance precedes, follows, or appears in the same position in the sort order as the value parameter.
    /// </returns>
    public int CompareTo(GedcomAssociation other)
    {
        if (other == null)
        {
            return 1;
        }

        var compare = string.Compare(Description, other.Description);
        if (compare != 0)
        {
            return compare;
        }

        compare = string.Compare(Individual, other.Individual);
        if (compare != 0)
        {
            return compare;
        }

        return compare;
    }

    /// <summary>
    /// Compares the current and passed-in association to see if they are the same.
    /// </summary>
    /// <param name="other">The association to compare the current instance against.</param>
    /// <returns>
    /// True if they match, False otherwise.
    /// </returns>
    public bool Equals(GedcomAssociation other)
    {
        return CompareTo(other) == 0;
    }

    /// <summary>
    /// Compares the current and passed-in object to see if they are the same.
    /// </summary>
    /// <param name="obj">The object to compare the current instance against.</param>
    /// <returns>True if they match, False otherwise.</returns>
    public override bool Equals(object obj)
    {
        return Equals(obj as GedcomAssociation);
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return new
        {
            Description,
            Individual,
        }.GetHashCode();
    }
}
