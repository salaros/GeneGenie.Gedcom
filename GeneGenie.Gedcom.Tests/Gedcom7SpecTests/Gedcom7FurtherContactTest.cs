// <copyright file="Gedcom7FurtherContactTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads GEDCOM 7.0.18 structures with more than three PHON, EMAIL, FAX or WWW lines, which 7.0 allows: <c>n PHON
/// &lt;Special&gt; {0:M}</c>, and the same for EMAIL, FAX and WWW (gedcom-3-structures-1-organization.md, for
/// example EVENT_DETAIL, REPOSITORY_RECORD and SUBMITTER_RECORD). GEDCOM 5.5.1 allows three of each:
/// <c>n PHON &lt;PHONE_NUMBER&gt; {0:3}</c> (ged551.pdf, ADDRESS_STRUCTURE).
/// </summary>
public sealed class Gedcom7FurtherContactTest : IDisposable
{
    private const string FourEach = "|2 PHON +1|2 PHON +2|2 PHON +3|2 PHON +4|2 EMAIL a1@x.org|2 EMAIL a2@x.org"
        + "|2 EMAIL a3@x.org|2 EMAIL a4@x.org|2 FAX +5|2 FAX +6|2 FAX +7|2 FAX +8|2 WWW http://x.org/1"
        + "|2 WWW http://x.org/2|2 WWW http://x.org/3|2 WWW http://x.org/4";

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 7.0 file read and written again keeps the fourth of each under an event.
    /// </summary>
    /// <param name="contactLine">The fourth line with its tag.</param>
    [Theory]
    [InlineData("2 PHON +4")]
    [InlineData("2 EMAIL a4@x.org")]
    [InlineData("2 FAX +8")]
    [InlineData("2 WWW http://x.org/4")]
    public void Fourth_contact_under_an_event_is_written_back_to_gedcom7(string contactLine)
    {
        var database = Read("0 @I1@ INDI|1 RESI" + FourEach);

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains(contactLine, Gedcom7Output.Structure(written, "1 RESI"));
    }

    /// <summary>
    /// A 7.0 file read and written again keeps the fourth phone number of a repository and of a submitter.
    /// </summary>
    /// <param name="recordLine">The record's first line.</param>
    [Theory]
    [InlineData("0 @R1@ REPO|1 NAME Archive")]
    [InlineData("0 @U1@ SUBM|1 NAME Ann")]
    public void Fourth_phone_of_a_record_is_written_back_to_gedcom7(string recordLine)
    {
        var database = Read(recordLine + "|1 PHON +1|1 PHON +2|1 PHON +3|1 PHON +4");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 PHON +4", Gedcom7Output.Structure(written, Gedcom7Files.Lines(recordLine)[0]));
    }

    /// <summary>
    /// A program that saves a file of its own again, and so names itself and its corporation on the header, keeps the
    /// corporation's fourth phone number.
    /// </summary>
    [Fact]
    public void Fourth_phone_of_the_header_corporation_is_written_back_to_gedcom7()
    {
        string[] headerLines = ["1 SOUR Product", "2 CORP Maker", "3 PHON +1", "3 PHON +2", "3 PHON +3", "3 PHON +4"];
        var database = GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.WithHeader(headerLines, [])), replaceXRefs: false).Database;
        (database.Header.ApplicationSystemId, database.Header.Corporation) = ("Product", "Maker");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("3 PHON +4", Gedcom7Output.Structure(written, "2 CORP Maker"));
    }

    /// <summary>
    /// 5.5.1 allows three of each, so a 7.0 file written as 5.5.1 has the first three.
    /// </summary>
    [Fact]
    public void Gedcom551_has_the_first_three_phone_numbers()
    {
        var database = Read("0 @I1@ INDI|1 RESI" + FourEach);

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Equal(["2 PHON +1", "2 PHON +2", "2 PHON +3"], written.Where(line => line.StartsWith("2 PHON", StringComparison.Ordinal)));
    }

    private GedcomDatabase Read(string recordLines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(recordLines))), replaceXRefs: false).Database;
    }
}
