// <copyright file="Gedcom7LineGrammarTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Checks the line parser against the line grammar of FamilySearch GEDCOM 7.0.18 (grammar.abnf, and chapter 1
/// of the specification, "Hierarchical container format").
/// </summary>
public class Gedcom7LineGrammarTest
{
    /// <summary>
    /// The grammar is <c>Line = Level D [Xref D] Tag [D LineVal] EOL</c>, and each part must come back as written.
    /// </summary>
    [Fact]
    public void Line_is_split_into_level_xref_tag_and_value()
    {
        var parsed = SpecLineParser.Parse("0 @I1@ INDI\n1 NAME John /Smith/\n");

        Assert.Equal([new ParsedLine(0, "I1", "INDI", string.Empty, GedcomLineValueType.NoType), new ParsedLine(1, string.Empty, "NAME", "John /Smith/", GedcomLineValueType.DataType)], parsed.Lines);
    }

    /// <summary>
    /// <c>EOL = %x0D [%x0A] / %x0A</c>: a file may end its lines with CR LF, CR or LF.
    /// </summary>
    /// <param name="terminator">The line terminator.</param>
    [Theory]
    [InlineData("\r\n")]
    [InlineData("\r")]
    [InlineData("\n")]
    public void Every_line_terminator_the_grammar_allows_ends_a_line(string terminator)
    {
        var parsed = SpecLineParser.Parse($"0 HEAD{terminator}1 GEDC{terminator}2 VERS 7.0{terminator}");

        Assert.Equal(["HEAD", "GEDC", "VERS"], parsed.Lines.Select(line => line.Tag));
    }

    /// <summary>
    /// <c>Xref = atsign 1*tagchar atsign</c>, where a tagchar is an upper case letter, a digit or an underscore.
    /// </summary>
    [Fact]
    public void Xref_may_hold_upper_case_letters_digits_and_underscores()
    {
        var parsed = SpecLineParser.Parse("0 @A_B_9@ INDI\n");

        Assert.Equal("A_B_9", parsed.Lines.Single().Xref);
    }

    /// <summary>
    /// 7.0 removed every length limit, so a cross-reference identifier longer than the 22 characters of 5.5.1 is valid.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "The parser still applies the 5.5.1 limit of 22 characters and reports XrefIDTooLong.")]
    public void Xref_longer_than_the_old_limit_is_accepted()
    {
        var parsed = SpecLineParser.Parse("0 @ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789@ INDI\n");

        Assert.Equal(GedcomErrorState.NoError, parsed.Error);
    }

    /// <summary>
    /// 7.0 removed the 99 level limit: <c>Level = "0" / nonzero *DIGIT</c> has no upper bound.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "The parser still applies the 5.5.1 limit of 99 levels and reports LevelInvalid.")]
    public void Level_above_ninety_nine_is_accepted()
    {
        var parsed = SpecLineParser.Parse("100 NOTE deep\n");

        Assert.Equal(GedcomErrorState.NoError, parsed.Error);
    }

    /// <summary>
    /// 7.0 removed the line length limit, so a payload far longer than 255 characters is one line.
    /// </summary>
    [Fact]
    public void Line_longer_than_the_old_limit_keeps_its_whole_value()
    {
        var value = new string('x', 2000);

        var parsed = SpecLineParser.Parse($"1 NOTE {value}\n");

        Assert.Equal(value, parsed.Lines.Single().Value);
    }

    /// <summary>
    /// <c>extTag = underscore 1*tagchar</c>: an extension tag may hold further underscores and digits.
    /// </summary>
    [Fact]
    public void Extension_tag_may_hold_underscores_and_digits()
    {
        var parsed = SpecLineParser.Parse("1 _MY_TAG2 value\n");

        Assert.Equal("_MY_TAG2", parsed.Lines.Single().Tag);
    }

    /// <summary>
    /// <c>pointer = voidPtr / Xref</c>: <c>@VOID@</c> is a pointer that points to nothing, not text.
    /// </summary>
    [Fact]
    public void Void_pointer_is_a_pointer()
    {
        var parsed = SpecLineParser.Parse("1 FAMC @VOID@\n");

        Assert.Equal(GedcomLineValueType.PointerType, parsed.Lines.Single().ValueType);
    }

    /// <summary>
    /// <c>lineStr = (nonAt / atsign atsign) *nonEOL</c>: a text payload that starts with an at sign has it
    /// doubled in the file, and the payload is the text with the doubling removed.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "The parser reports LineValueInvalid for a payload that starts with a doubled at sign, and the line is lost.")]
    public void Leading_doubled_at_sign_is_read_as_one()
    {
        var parsed = SpecLineParser.Parse("1 NOTE @@me on social media\n");

        Assert.Equal("@me on social media", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// Only a leading at sign is doubled in 7.0, so one inside the text is an ordinary character.
    /// </summary>
    [Fact]
    public void Single_at_sign_inside_text_is_kept()
    {
        var parsed = SpecLineParser.Parse("1 EMAIL me@example.com\n");

        Assert.Equal("me@example.com", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// Only a leading at sign is doubled in 7.0, so two at signs inside the text are two characters. In 5.5.1
    /// the same bytes meant one at sign, which is why this depends on the version in the header.
    /// </summary>
    [Fact(Skip = Gedcom7Gap.Prefix + "The parser always applies the 5.5.1 rule and reads a doubled at sign inside the text as one.")]
    public void Doubled_at_sign_inside_text_stays_doubled()
    {
        var parsed = SpecLineParser.Parse("1 NOTE one @@ two\n");

        Assert.Equal("one @@ two", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// <c>nonEOL = %x09 / %x20-10FFFF</c>: a tab is an ordinary character of a payload.
    /// </summary>
    [Fact]
    public void Tab_inside_text_is_kept()
    {
        var parsed = SpecLineParser.Parse("1 NOTE left\tright\n");

        Assert.Equal("left\tright", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// The space after the tag is the delimiter and every character after it is payload, so a payload may
    /// start with a space ("1 NOTE  x" is the payload " x").
    /// </summary>
    [Fact]
    public void Leading_space_of_a_payload_is_kept()
    {
        var parsed = SpecLineParser.Parse("1 NOTE  indented\n");

        Assert.Equal(" indented", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// A payload may end in spaces, and they are part of it.
    /// </summary>
    [Fact]
    public void Trailing_space_of_a_payload_is_kept()
    {
        var parsed = SpecLineParser.Parse("1 NOTE trailing  \n");

        Assert.Equal("trailing  ", parsed.Lines.Single().Value);
    }

    /// <summary>
    /// "CONT may have an empty payload": it is how a blank line inside a multi-line text is written.
    /// </summary>
    [Fact]
    public void Continuation_line_without_a_payload_is_accepted()
    {
        var parsed = SpecLineParser.Parse("1 NOTE first\n2 CONT\n2 CONT third\n");

        Assert.Equal(GedcomErrorState.NoError, parsed.Error);
    }
}
