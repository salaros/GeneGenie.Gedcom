// <copyright file="SpecLineParser.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Runs text through a <see cref="GedcomParser"/> set up the way <see cref="GedcomRecordReader"/> sets its
/// own parser up, so the tests see the lines as a file being read would. The parser first reads the header
/// of a 7.0 file, so it applies the 7.0 rules, and only the lines of the given text are reported.
/// </summary>
public sealed class SpecLineParser
{
    private readonly List<ParsedLine> lines = [];

    /// <summary>
    /// Gets the error the parser finished with.
    /// </summary>
    public GedcomErrorState Error { get; private set; }

    /// <summary>
    /// Gets the lines the parser reported, in order.
    /// </summary>
    public IReadOnlyList<ParsedLine> Lines => lines;

    /// <summary>
    /// Parses GEDCOM text.
    /// </summary>
    /// <param name="text">One or more lines, each ending in a line terminator.</param>
    /// <returns>The lines found and the error state.</returns>
    public static SpecLineParser Parse(string text)
    {
        var result = new SpecLineParser();
        var parser = new GedcomParser
        {
            AllowHyphenOrUnderscoreInTag = true,
            AllowInformationSeparatorOne = true,
            AllowLineTabs = true,
            AllowTabs = true,
            ApplyConcContOnNewLineHack = true,
            IgnoreInvalidDelim = true,
            IgnoreMissingTerms = true,
        };
        parser.GedcomParse("0 HEAD\n1 GEDC\n2 VERS 7.0\n");
        parser.TagFound += (_, _) => result.lines.Add(new ParsedLine(parser.Level, parser.XrefID, parser.Tag, parser.LineValue, parser.LineValueType));

        result.Error = parser.GedcomParse(text);

        return result;
    }
}
