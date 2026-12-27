// <copyright file="Gedcom7TreeTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// <see cref="Gedcom7Tree"/> is what <see cref="Gedcom7TreeComparer"/> compares, so it must decode a payload the way
/// GEDCOM 7.0.18's line grammar says, or the comparer judges the wrong text.
/// </summary>
public sealed class Gedcom7TreeTest
{
    /// <summary>
    /// CONT lines encode line breaks in a payload, so a structure's CONT lines are its payload, not substructures.
    /// </summary>
    [Fact]
    public void Continuation_lines_are_one_payload_with_line_breaks()
    {
        var text = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT", "2 CONT Third");

        var tree = Gedcom7Tree.Parse(text);

        Assert.Equal("First\n\nThird", tree.Records.Single(record => record.Tag == "INDI").Children.Single().Payload);
    }

    /// <summary>
    /// A line string that starts with @ is written with the @ doubled, so the payload starts with one @.
    /// </summary>
    [Fact]
    public void Leading_doubled_at_sign_is_decoded()
    {
        var text = Text("0 @I1@ INDI", "1 NOTE @@me", "2 CONT @@you");

        var tree = Gedcom7Tree.Parse(text);

        Assert.Equal("@me\n@you", tree.Records.Single(record => record.Tag == "INDI").Children.Single().Payload);
    }

    private static string Text(params string[] recordLines)
    {
        return string.Join("\n", Gedcom7SpecTests.Gedcom7Files.Gedcom7(recordLines)) + "\n";
    }
}
