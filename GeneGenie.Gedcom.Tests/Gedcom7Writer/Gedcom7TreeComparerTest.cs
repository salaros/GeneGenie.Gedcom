// <copyright file="Gedcom7TreeComparerTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// <see cref="Gedcom7TreeComparer"/> decides whether an official 7.0 file comes back from the writer unchanged, so it
/// must let through exactly what GEDCOM 7.0.18 makes equal and report everything else.
/// </summary>
public sealed class Gedcom7TreeComparerTest
{
    /// <summary>
    /// 7.0.18 lets substructures with different tags be reordered.
    /// </summary>
    [Fact]
    public void Reordered_siblings_with_different_tags_are_equal()
    {
        var expected = Text("0 @I1@ INDI", "1 SEX F", "1 NAME Ann /Lee/");
        var actual = Text("0 @I1@ INDI", "1 NAME Ann /Lee/", "1 SEX F");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// The order of substructures with the same tag is the user's preference, so changing it is a difference.
    /// </summary>
    [Fact]
    public void Reordered_siblings_with_the_same_tag_differ()
    {
        var expected = Text("0 @I1@ INDI", "1 NAME Ann /Lee/", "1 NAME Anna /Lee/");
        var actual = Text("0 @I1@ INDI", "1 NAME Anna /Lee/", "1 NAME Ann /Lee/");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > NAME[0]: expected 'Ann /Lee/', got 'Anna /Lee/'", "INDI @I1@ > NAME[1]: expected 'Anna /Lee/', got 'Ann /Lee/'"], differences);
    }

    /// <summary>
    /// Records with different tags may be written in another order, as substructures may.
    /// </summary>
    [Fact]
    public void Reordered_records_with_different_tags_are_equal()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "0 @I1@ INDI", "1 FAMS @F1@");
        var actual = Text("0 @I1@ INDI", "1 FAMS @F1@", "0 @F1@ FAM", "1 HUSB @I1@");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// 7.0.18 gives order a meaning only among substructures, and records aren't substructures, so records with the
    /// same tag may be written in another order too.
    /// </summary>
    [Fact]
    public void Reordered_records_with_the_same_tag_are_equal()
    {
        var expected = Text("0 @I1@ INDI", "1 SEX F", "0 @I2@ INDI", "1 SEX M");
        var actual = Text("0 @I2@ INDI", "1 SEX M", "0 @I1@ INDI", "1 SEX F");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Records that hold the same lines but point to different records pair by what they point to, so a reordering
    /// isn't taken for changed pointers.
    /// </summary>
    [Fact]
    public void Reordered_records_that_differ_only_in_their_pointers_pair_by_their_targets()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "0 @F2@ FAM", "1 HUSB @I2@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX X");
        var actual = Text("0 @F2@ FAM", "1 HUSB @I2@", "0 @F1@ FAM", "1 HUSB @I1@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX X");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Records that are alike in everything but their ids may pair either way, as long as the records they point to
    /// pair the same way, so a writer that renames and reorders them isn't reported.
    /// </summary>
    [Fact]
    public void Reordered_records_that_differ_only_in_their_ids_pair_with_their_targets()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "0 @F2@ FAM", "1 HUSB @I2@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX M");
        var actual = Text("0 @F2@ FAM", "1 HUSB @I2@", "0 @F1@ FAM", "1 HUSB @I1@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX M");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Spouses alike in everything but being the husband or the wife pair by that, so renaming and reordering them
    /// isn't taken for swapped spouses.
    /// </summary>
    [Fact]
    public void Spouses_alike_but_for_their_place_in_the_family_pair_by_it()
    {
        var expected = Text("0 @I1@ INDI", "1 FAMS @F1@", "0 @I2@ INDI", "1 FAMS @F1@", "0 @F1@ FAM", "1 HUSB @I1@", "1 WIFE @I2@");
        var actual = Text("0 @B@ INDI", "1 FAMS @Z@", "0 @A@ INDI", "1 FAMS @Z@", "0 @Z@ FAM", "1 HUSB @A@", "1 WIFE @B@");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Shared notes alike in everything pair by the individuals that point to them, so pointers that follow the notes
    /// aren't reported.
    /// </summary>
    [Fact]
    public void Alike_shared_notes_pair_by_the_records_that_point_to_them()
    {
        var expected = Text("0 @N1@ SNOTE Same", "0 @N2@ SNOTE Same", "0 @I1@ INDI", "1 SNOTE @N1@", "1 SEX M", "0 @I2@ INDI", "1 SNOTE @N2@", "1 SEX F");
        var actual = Text("0 @N1@ SNOTE Same", "0 @N2@ SNOTE Same", "0 @I1@ INDI", "1 SNOTE @N2@", "1 SEX M", "0 @I2@ INDI", "1 SNOTE @N1@", "1 SEX F");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Individuals alike in everything pair by the families that point to them, so pointers that follow the
    /// individuals aren't reported.
    /// </summary>
    [Fact]
    public void Alike_individuals_pair_by_the_records_that_point_to_them()
    {
        var expected = Text("0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX M", "0 @F1@ FAM", "1 HUSB @I1@", "1 NOTE First", "0 @F2@ FAM", "1 HUSB @I2@", "1 NOTE Second");
        var actual = Text("0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX M", "0 @F1@ FAM", "1 HUSB @I2@", "1 NOTE First", "0 @F2@ FAM", "1 HUSB @I1@", "1 NOTE Second");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// 7.0.18 says every dataset begins with the header, which the order of records otherwise doesn't change.
    /// </summary>
    [Fact]
    public void Output_that_does_not_begin_with_the_header_differs()
    {
        var expected = Text("0 @I1@ INDI");
        var actual = Lines("0 @I1@ INDI", "0 HEAD", "1 GEDC", "2 VERS 7.0", "0 TRLR");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output's first record is INDI (line 1), not HEAD"], differences);
    }

    /// <summary>
    /// 7.0.18 says every dataset ends with the trailer, which the order of records otherwise doesn't change.
    /// </summary>
    [Fact]
    public void Output_that_does_not_end_with_the_trailer_differs()
    {
        var expected = Text("0 @I1@ INDI");
        var actual = Lines("0 HEAD", "1 GEDC", "2 VERS 7.0", "0 TRLR", "0 @I1@ INDI");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output's last record is INDI (line 5), not TRLR"], differences);
    }

    /// <summary>
    /// A trailer first and a header last are both reported, though the records are all there.
    /// </summary>
    [Fact]
    public void Output_with_the_trailer_first_and_the_header_last_differs()
    {
        var expected = Text("0 @I1@ INDI");
        var actual = Lines("0 TRLR", "0 @I1@ INDI", "0 HEAD", "1 GEDC", "2 VERS 7.0");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output's first record is TRLR (line 1), not HEAD", "output's last record is HEAD (line 3), not TRLR"], differences);
    }

    /// <summary>
    /// A record that isn't written back is reported as missing, and the records after it still pair with their own
    /// counterparts.
    /// </summary>
    [Fact]
    public void Dropped_record_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 SEX F", "0 @I2@ INDI", "1 SEX M", "0 @I3@ INDI", "1 SEX X");
        var actual = Text("0 @I1@ INDI", "1 SEX F", "0 @I3@ INDI", "1 SEX X");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I2@: missing; expected @I2@ INDI with 1 structure(s) under it (line 6)"], differences);
    }

    /// <summary>
    /// Ids aren't kept between files, so a writer may rename them as long as every pointer follows.
    /// </summary>
    [Fact]
    public void Renamed_id_with_consistent_pointers_is_equal()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "0 @I1@ INDI", "1 FAMS @F1@");
        var actual = Text("0 @X7@ FAM", "1 HUSB @X3@", "0 @X3@ INDI", "1 FAMS @X7@");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A pointer that names a record other than the one it pointed to is a difference, even though its id exists. The
    /// two records differ, as two records alike in everything could be either one.
    /// </summary>
    [Fact]
    public void Pointer_to_the_wrong_record_differs()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "1 WIFE @I2@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX F");
        var actual = Text("0 @F1@ FAM", "1 HUSB @I2@", "1 WIFE @I1@", "0 @I1@ INDI", "1 SEX M", "0 @I2@ INDI", "1 SEX F");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["FAM @F1@ > HUSB: expected pointer @I1@, to the record written as @I1@, got pointer @I2@", "FAM @F1@ > WIFE: expected pointer @I2@, to the record written as @I2@, got pointer @I1@"], differences);
    }

    /// <summary>
    /// A pointer to an id the output doesn't have is a difference.
    /// </summary>
    [Fact]
    public void Dangling_pointer_differs()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I1@", "0 @I1@ INDI");
        var actual = Text("0 @F1@ FAM", "1 HUSB @I9@", "0 @I1@ INDI");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["FAM @F1@ > HUSB: expected pointer @I1@, to the record written as @I1@, got pointer @I9@"], differences);
    }

    /// <summary>
    /// A pointer to an id that no record has may come back pointing to another such id, as ids aren't kept.
    /// </summary>
    [Fact]
    public void Pointer_to_no_record_renamed_the_same_everywhere_is_equal()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I8@", "1 WIFE @I9@", "1 CHIL @I8@");
        var actual = Text("0 @F1@ FAM", "1 HUSB @X1@", "1 WIFE @X2@", "1 CHIL @X1@");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// Two pointers to one id that no record has must not come back pointing to two ids.
    /// </summary>
    [Fact]
    public void Pointer_to_no_record_renamed_two_ways_differs()
    {
        var expected = Text("0 @F1@ FAM", "1 HUSB @I8@", "1 CHIL @I8@");
        var actual = Text("0 @F1@ FAM", "1 HUSB @X1@", "1 CHIL @X2@");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["FAM @F1@ > CHIL: expected pointer @I8@, to no record, got pointer @X2@"], differences);
    }

    /// <summary>
    /// A record with no id may come back with one, as long as nothing points to it.
    /// </summary>
    [Fact]
    public void Record_without_an_id_matches_a_record_nothing_points_to()
    {
        var expected = Text("0 SNOTE Shared text");
        var actual = Text("0 @N1@ SNOTE Shared text");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A record with no id that comes back with one that a structure points to has gained a pointer.
    /// </summary>
    [Fact]
    public void Record_without_an_id_does_not_match_a_record_something_points_to()
    {
        var expected = Text("0 @I1@ INDI", "0 SNOTE Shared text");
        var actual = Text("0 @I1@ INDI", "1 SNOTE @N1@", "0 @N1@ SNOTE Shared text");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > SNOTE: not expected; got SNOTE pointer @N1@ (line 5)"], differences);
    }

    /// <summary>
    /// A line that isn't written back is a difference.
    /// </summary>
    [Fact]
    public void Dropped_line_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 BIRT", "2 DATE 1 JAN 1900");
        var actual = Text("0 @I1@ INDI", "1 BIRT");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > BIRT > DATE: missing; expected DATE '1 JAN 1900' (line 6)"], differences);
    }

    /// <summary>
    /// A payload that changes, even by a trailing space, is a difference: 7.0.18 says every character of a payload is
    /// kept.
    /// </summary>
    [Fact]
    public void Changed_payload_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 BIRT", "2 DATE 1 JAN 1900");
        var actual = Text("0 @I1@ INDI", "1 BIRT", "2 DATE 1 JAN 1900 ");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > BIRT > DATE: expected '1 JAN 1900', got '1 JAN 1900 '"], differences);
    }

    /// <summary>
    /// The case of a payload is kept, so a change of case is a difference.
    /// </summary>
    [Fact]
    public void Payload_in_another_case_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 NAME Ann /Lee/");
        var actual = Text("0 @I1@ INDI", "1 NAME ANN /LEE/");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > NAME: expected 'Ann /Lee/', got 'ANN /LEE/'"], differences);
    }

    /// <summary>
    /// A structure with no payload is written with no space after its tag, so a trailing space breaks the grammar,
    /// though the structure still means the same.
    /// </summary>
    [Fact]
    public void Space_after_a_tag_with_no_payload_is_a_grammar_error()
    {
        var expected = Text("0 @I1@ INDI", "1 EVEN", "2 TYPE Party");
        var actual = Text("0 @I1@ INDI", "1 EVEN ", "2 TYPE Party");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output line 5 has a space after its tag but no line value: '1 EVEN '"], differences);
    }

    /// <summary>
    /// A CONT line with a space after its tag breaks the grammar, though it still means an empty line.
    /// </summary>
    [Fact]
    public void Space_after_a_continuation_tag_is_a_grammar_error()
    {
        var expected = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT", "2 CONT Third");
        var actual = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT ", "2 CONT Third");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output line 6 has a space after its tag but no line value: '2 CONT '"], differences);
    }

    /// <summary>
    /// CONT lines aren't substructures, so they stay with their structure when the substructures around it are
    /// reordered.
    /// </summary>
    [Fact]
    public void Continuation_lines_stay_with_their_structure_when_siblings_are_reordered()
    {
        var expected = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT Second", "1 SEX F");
        var actual = Text("0 @I1@ INDI", "1 SEX F", "1 NOTE First", "2 CONT Second");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A payload whose line break is moved compares unequal.
    /// </summary>
    [Fact]
    public void Continuation_line_split_elsewhere_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT Second");
        var actual = Text("0 @I1@ INDI", "1 NOTE First Second");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["INDI @I1@ > NOTE: expected 'First\\nSecond', got 'First Second'"], differences);
    }

    /// <summary>
    /// 7.0.18 lets a file end its lines with CR LF, CR or LF.
    /// </summary>
    [Fact]
    public void Line_terminators_are_equivalent()
    {
        var expected = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT Second").Replace("\n", "\r\n", StringComparison.Ordinal);
        var actual = Text("0 @I1@ INDI", "1 NOTE First", "2 CONT Second").Replace('\n', '\r');

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A byte-order mark at the start has no meaning in 7.0.18.
    /// </summary>
    [Fact]
    public void Leading_byte_order_mark_is_ignored()
    {
        var expected = "\uFEFF" + Text("0 @I1@ INDI");
        var actual = Text("0 @I1@ INDI");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A text payload that starts with a single @ isn't a pointer, so it breaks the 7.0 grammar.
    /// </summary>
    [Fact]
    public void Leading_single_at_sign_in_text_differs()
    {
        var expected = Text("0 @I1@ INDI", "1 NOTE @@me and @you");
        var actual = Text("0 @I1@ INDI", "1 NOTE @me and @you");

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["output line 5 has a line value that starts with a single @ but isn't a pointer: '1 NOTE @me and @you'"], differences);
    }

    /// <summary>
    /// The writer writes its own HEAD.SOUR and HEAD.DATE, so they aren't compared.
    /// </summary>
    [Fact]
    public void Header_source_and_date_are_ignored()
    {
        var expected = WithHeader(["1 SOUR Other", "2 VERS 1", "1 DATE 1 JAN 2000"]);
        var actual = WithHeader(["1 SOUR GeneGenie", "1 DATE 2 FEB 2026", "2 TIME 10:00"]);

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// The rest of the header describes the data, so it is compared.
    /// </summary>
    [Fact]
    public void Header_note_is_compared()
    {
        var expected = WithHeader(["1 NOTE About this file", "2 LANG en"]);
        var actual = WithHeader(["1 NOTE About this file"]);

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["HEAD > NOTE > LANG: missing; expected LANG 'en' (line 5)"], differences);
    }

    /// <summary>
    /// A file read as 7.0 may be written as the 7.0.x the writer follows.
    /// </summary>
    [Fact]
    public void Version_written_as_a_later_7_0_patch_is_equal()
    {
        var expected = Text("0 @I1@ INDI");
        var actual = Text("0 @I1@ INDI").Replace("2 VERS 7.0", "2 VERS 7.0.18", StringComparison.Ordinal);

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A version other than 7.0.x is compared.
    /// </summary>
    [Fact]
    public void Version_written_as_5_5_1_differs()
    {
        var expected = Text("0 @I1@ INDI");
        var actual = Text("0 @I1@ INDI").Replace("2 VERS 7.0", "2 VERS 5.5.1", StringComparison.Ordinal);

        var differences = Gedcom7TreeComparer.Compare(expected, actual);

        Assert.Equal(["HEAD > GEDC > VERS: expected '7.0', got '5.5.1'"], differences);
    }

    private static string Lines(params string[] lines)
    {
        return string.Join("\n", lines) + "\n";
    }

    private static string Text(params string[] recordLines)
    {
        return WithHeader([], recordLines);
    }

    private static string WithHeader(string[] headerLines, params string[] recordLines)
    {
        return string.Join("\n", Gedcom7SpecTests.Gedcom7Files.WithHeader(headerLines, recordLines)) + "\n";
    }
}
