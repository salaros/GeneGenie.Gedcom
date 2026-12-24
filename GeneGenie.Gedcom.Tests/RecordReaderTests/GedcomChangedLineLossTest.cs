// <copyright file="GedcomChangedLineLossTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.RecordReaderTests;

/// <summary>
/// Changes the sample files with the most kinds of line in ways that real files differ from the specification, such as a line
/// that is there twice, and expects no value to be lost without a warning, nor anything to change when the file that was
/// written is read and written again.
/// </summary>
/// <param name="output">Where the values that were lost are listed.</param>
public sealed class GedcomChangedLineLossTest(ITestOutputHelper output) : IDisposable
{
    // The lines the reader reads that the sample files don't have.
    internal static readonly string[] OtherLines =
    [
        "0 HEAD", "1 SOUR MyApp", "2 CORP Us", "3 ADDR Here", "4 CITY Rome", "3 PHON 1", "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "1 SUBM @U1@",
        "0 @F1@ FAM", "1 HUSB @I1@", "1 WIFE @I2@", "1 CHIL @I3@", "2 _FREL Adopted", "2 _MREL Natural", "1 NCHI 3", "1 RESN locked", "1 RIN 7", "1 SUBM @U1@", "1 _MSTAT Married",
        "1 SLGS", "2 DATE 2 JAN 1900", "2 TEMP SLAKE", "2 PLAC Salt Lake City", "2 STAT COMPLETED", "3 DATE 1 JAN 1900", "2 NOTE @N1@", "2 SOUR @S1@",
        "0 @I1@ INDI", "1 NAME Ann /Smith/", "2 TYPE birth", "2 NPFX Dr", "2 FONE Un /Smit/", "3 TYPE user defined", "2 ROMN An /Smith/", "3 TYPE romaji", "1 SEX F", "1 RESN privacy", "1 AFN 1", "1 RFN 2", "1 RIN 3",
        "1 _UID 1234", "1 _MILT Navy", "2 TYPE Own", "2 DATE 1940", "1 _DEG PhD", "2 PLAC Oxford", "1 _MDCL Flu", "1 _HEIG 180", "1 _WEIG 80", "1 _WLNK", "2 URL http://a",
        "1 BIRT Y", "2 TYPE Normal", "2 DATE 1 MAR 1900", "2 AGNC Office", "2 RELI Quaker", "2 CAUS Luck", "2 RESN locked", "2 AGE 0y", "2 FAMC @F1@", "2 ADDR Hospital", "3 ADR1 Room 1", "3 CITY Leeds",
        "2 PHON 1", "2 EMAIL a@@b.c", "2 FAX 2", "2 WWW http://b", "2 PLAC Leeds, England", "3 FORM City, Country", "3 FONE Lids", "4 TYPE hangul", "3 ROMN Leeds", "4 TYPE pinyin", "3 MAP", "4 LATI N50.1", "4 LONG W0.1",
        "3 _LOC @L1@", "2 OBJE @M1@", "3 _POSITION 1", "2 SOUR @S1@", "3 PAGE 4", "3 EVEN BIRT", "4 ROLE CHIL", "3 DATA", "4 DATE 1901", "4 TEXT Text", "4 WWW http://c", "3 QUAY 2",
        "1 ADOP Y", "2 FAMC @F1@", "3 ADOP HUSB", "1 ASSO @I2@", "2 RELA Friend", "2 NOTE @N1@", "2 SOUR @S1@", "1 FAMC @F1@", "2 PEDI adopted", "2 STAT proven", "2 NOTE @N1@", "1 FAMS @F1@", "2 NOTE @N1@",
        "1 ANCI @U1@", "1 DESI @U1@", "1 ALIA @I2@", "1 SUBM @U1@", "1 BAPL", "2 STAT COMPLETED", "3 DATE 1 JAN 1950", "2 TEMP SLAKE", "1 SLGC", "2 DATE 3 JAN 1950", "2 TEMP SLAKE", "2 FAMC @F1@", "2 SOUR @S1@", "3 QUAY 1",
        "0 @I2@ INDI", "0 @I3@ INDI", "1 FAMC @F1@", "0 @L1@ _LOC", "1 NAME Leeds", "0 @N1@ NOTE Text",
        "0 @M1@ OBJE", "1 FILE a.jpg", "2 FORM jpg", "3 TYPE photo", "2 TITL Us", "2 _PRIM Y", "1 RIN 9", "1 REFN 5", "2 TYPE Mine",
        "0 @R1@ REPO", "1 NAME Archive", "1 ADDR Street", "2 POST 1234", "1 PHON 1", "1 RIN 6",
        "0 @S1@ SOUR", "1 TITL Census", "1 AUTH Crown", "1 PUBL London", "1 ABBR Cns", "1 TEXT All", "1 DATA", "2 EVEN BIRT, DEAT", "3 DATE FROM 1800 TO 1810", "3 PLAC London", "2 AGNC Office", "2 NOTE @N1@",
        "1 REPO @R1@", "2 CALN 12", "3 MEDI book", "2 NOTE @N1@", "1 REFN 8", "2 TYPE Mine",
        "0 @U1@ SUBM", "1 NAME Bob", "1 ADDR Road", "2 CTRY UK", "1 LANG English", "1 RFN 4", "1 RIN 5",
        "0 TRLR",
    ];

    private static readonly string SampleFolder = Path.Combine(AppContext.BaseDirectory, "Data");

    private readonly TempGedcomFiles files = new();

    /// <summary>
    /// Gets each way to change a line.
    /// </summary>
    public static TheoryData<GedcomLineChange> Changes => [.. Enum.GetValues<GedcomLineChange>()];

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// One line of each kind is changed at a time.
    /// </summary>
    /// <param name="change">What is done to the line.</param>
    [Theory]
    [MemberData(nameof(Changes))]
    public void No_value_is_lost_when_a_line_is_changed(GedcomLineChange change)
    {
        string[][] samples = [OtherLines, SampleLines("allged.ged"), SampleLines("TortureTests/TGC551.ged")];
        var cases = samples.SelectMany(lines => GedcomLineChanger.ChangedFiles(lines, change)).DistinctBy(file => file.Path);
        using var paths = new ThreadLocal<(string Changed, string Written, string WrittenAgain)>(NewPaths);

        var lost = cases.AsParallel().AsOrdered().SelectMany(file => LostLines(file, paths.Value)).ToList();

        lost.ForEach(output.WriteLine);
        Assert.Empty(lost);
    }

    private (string Changed, string Written, string WrittenAgain) NewPaths()
    {
        lock (files)
        {
            return (files.NewPath(), files.NewPath(), files.NewPath());
        }
    }

    private static IEnumerable<string> LostLines((string Path, string[] Lines) file, (string Changed, string Written, string WrittenAgain) paths)
    {
        File.WriteAllLines(paths.Changed, file.Lines, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        var reader = GedcomRecordReader.CreateReader(paths.Changed, replaceXRefs: false);
        GedcomRecordWriter.OutputGedcom(reader.Database, paths.Written);
        var readerAgain = GedcomRecordReader.CreateReader(paths.Written, replaceXRefs: false);
        GedcomRecordWriter.OutputGedcom(readerAgain.Database, paths.WrittenAgain);

        var (read, written) = GedcomSampleLine.ReadBoth(paths.Changed, paths.Written);
        var lost = GedcomLossFinder.LostLines(read, written, reader.Warnings).Select(line => $"{file.Path} lost {line}");

        var firstSave = SortedRecords(paths.Written);
        var secondSave = SortedRecords(paths.WrittenAgain);
        var changed = firstSave.Except(secondSave).Take(1);

        return lost.Concat(changed.Select(record => $"{file.Path} changed {record.Replace(Environment.NewLine, "|")} to {string.Join("; ", secondSave.Except(firstSave)).Replace(Environment.NewLine, "|")}"));
    }

    // The writer may put the records and the lines in them in another order, and says in the header when it saved the file.
    private static List<string> SortedRecords(string path)
    {
        var text = Regex.Replace(File.ReadAllText(path), @"1 DATE .*\s+2 TIME .*\s+(?=1)", string.Empty);
        var records = Regex.Split(text, @"\s+(?=0 )").Select(record => string.Join(Environment.NewLine, record.Split(Environment.NewLine).Order(StringComparer.Ordinal)));
        return [.. records.Order(StringComparer.Ordinal)];
    }

    private static string[] SampleLines(string sampleFile)
    {
        return GedcomSampleLine.RawLines(Path.Combine(SampleFolder, sampleFile)).Lines;
    }
}
