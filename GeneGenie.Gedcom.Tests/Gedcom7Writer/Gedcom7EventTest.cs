// <copyright file="Gedcom7EventTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Tests that <see cref="Gedcom7RecordWriter"/> writes an event's payload as GEDCOM 7.0 allows it: Y or nothing
/// (payloads.tsv: Y|&lt;NULL&gt; for every event of an individual or a family).
/// </summary>
public sealed class Gedcom7EventTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 5.5.1 y in lower case still says the event happened, so it is written as 7.0's Y.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The event's line as the 7.0 file should have it.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEAT y", "1 DEAT Y")]
    [InlineData("0 @F1@ FAM|1 MARR y", "1 MARR Y")]
    public void Event_y_in_lower_case_is_written_as_y(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// Text other than Y after an event's tag, which neither version allows there, is kept in a NOTE under the event,
    /// so it isn't lost and the event's payload is one 7.0 allows.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The event as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 DEAT Deceased|2 PLAC Paris", "1 DEAT|2 NOTE Deceased|2 PLAC Paris")]
    [InlineData("0 @F1@ FAM|1 DIV Yes", "1 DIV|2 NOTE Yes")]
    public void Event_text_that_is_not_y_is_written_in_a_note(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }

    /// <summary>
    /// 7.0 allows QUAY only under a source citation (substructures.tsv), but 5.5.1 files often have one directly under
    /// an event or attribute, which the library reads into its Certainty. It is kept in a NOTE under the event, as 5.5.1
    /// names QUAY, rather than moved into a citation, which the event may not have and which would then claim it.
    /// </summary>
    /// <param name="recordLines">5.5.1 records, lines separated by a bar.</param>
    /// <param name="expected">The event as the 7.0 file should have it, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 @I1@ INDI|1 BIRT|2 DATE 1576|2 QUAY 2", "1 BIRT|2 DATE 1576|2 NOTE Quality of data: 2")]
    [InlineData("0 @F1@ FAM|1 MARR|2 QUAY 3", "1 MARR|2 NOTE Quality of data: 3")]
    [InlineData("0 @I1@ INDI|1 OCCU Farmer|2 QUAY 0", "1 OCCU Farmer|2 NOTE Quality of data: 0")]
    public void Event_quality_of_data_is_written_in_a_note(string recordLines, string expected)
    {
        var lines = Gedcom7Output.FromGedcom551(files, recordLines.Split('|'));

        Assert.Equal(expected.Split('|'), Gedcom7Output.Structure(lines, expected.Split('|')[0]));
    }
}
