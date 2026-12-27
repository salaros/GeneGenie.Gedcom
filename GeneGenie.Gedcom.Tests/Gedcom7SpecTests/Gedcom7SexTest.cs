// <copyright file="Gedcom7SexTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7SpecTests;

/// <summary>
/// Reads the FamilySearch GEDCOM 7.0.18 SEX value X, for an intersex person, and writes it again. 7.0's SEX values
/// are M, F, X and U (enumerations.tsv, enumset-SEX); the 5.5.1 enumeration has only M, F and U.
/// </summary>
public sealed class Gedcom7SexTest : IDisposable
{
    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// SEX X is read as intersex.
    /// </summary>
    [Fact]
    public void Intersex_is_read_as_intersex()
    {
        var path = files.Write(Gedcom7Files.Gedcom7("0 @I1@ INDI", "1 SEX X"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(GedcomSex.Intersex, reader.Database.Individuals.Single().Sex);
    }

    /// <summary>
    /// SEX X comes back as X when the file is written as 7.0.
    /// </summary>
    [Fact]
    public void Intersex_is_written_back_to_gedcom7()
    {
        var database = Read("0 @I1@ INDI|1 SEX X");

        var written = Gedcom7Output.FromDatabase(files, database);

        Assert.Contains("1 SEX X", Gedcom7Output.Structure(written, "0 @I1@ INDI"));
    }

    /// <summary>
    /// The 5.5.1 enumeration has no X, so an intersex person is written to 5.5.1 as U, unknown, the value
    /// 5.5.1 has for a sex it doesn't name.
    /// </summary>
    [Fact]
    public void Intersex_is_written_to_gedcom551_as_unknown()
    {
        var database = Read("0 @I1@ INDI|1 SEX X");

        var written = Gedcom7Files.WriteGedcom551(files, database);

        Assert.Contains("1 SEX U", written);
    }

    /// <summary>
    /// X is read only from a file whose header says 7.0. A 5.5.1 file that uses it is read as before, with no
    /// sex set.
    /// </summary>
    [Fact]
    public void Intersex_in_a_gedcom551_file_is_read_as_before()
    {
        var path = files.Write(TempGedcomFiles.Gedcom("UTF-8", "0 @I1@ INDI", "1 SEX X"));

        var reader = GedcomRecordReader.CreateReader(path);

        Assert.Equal(GedcomSex.NotSet, reader.Database.Individuals.Single().Sex);
    }

    private GedcomDatabase Read(string lines)
    {
        return GedcomRecordReader.CreateReader(files.Write(Gedcom7Files.Gedcom7(Gedcom7Files.Lines(lines))), replaceXRefs: false).Database;
    }
}
