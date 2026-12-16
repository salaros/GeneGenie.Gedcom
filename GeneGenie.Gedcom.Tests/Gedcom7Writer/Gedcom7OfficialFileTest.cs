// <copyright file="Gedcom7OfficialFileTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests.Gedcom7Writer;

/// <summary>
/// Reads each of FamilySearch's official GEDCOM 7.0 test files, from Data/Gedcom70, the way a library user would, writes
/// it with <see cref="Gedcom7RecordWriter"/>, and expects the same GEDCOM back, as <see cref="Gedcom7TreeComparer"/>
/// judges it.
/// </summary>
/// <param name="output">Where the full list of differences is written when a file doesn't come back unchanged.</param>
public sealed class Gedcom7OfficialFileTest(ITestOutputHelper output) : IDisposable
{
    private const string OfficialFilePattern = "*.ged";
    private const string ProjectFileName = "GeneGenie.Gedcom.Tests.csproj";

    // The official files' folder, under the test project's folder and under the tests' own folder.
    private static readonly string DataFolder = Path.Combine("Data", "Gedcom70");

    // The folder the official files are copied to with the tests, found from the tests' own folder so that it doesn't
    // depend on the folder the tests are run from.
    private static readonly string OfficialFileFolder = Path.Combine(AppContext.BaseDirectory, DataFolder);

    // The byte-order marks of UTF-16 (FF FE and FE FF, which also start UTF-32 little-endian's) and of UTF-32
    // big-endian. 7.0.18 1 Characters allows only UTF-8.
    private static readonly byte[][] OtherByteOrderMarks = [[0xFF, 0xFE], [0xFE, 0xFF], [0x00, 0x00, 0xFE, 0xFF]];

    // Why each official file that doesn't come back unchanged yet is skipped. A file in the folder that isn't here is
    // expected to come back unchanged.
    private static readonly Dictionary<string, string> SkipReasons = new(StringComparer.Ordinal)
    {
        ["age.ged"] = "Ages in weeks come back in days (3w as 21d, 0w as 0d), and ages whose every number is 0 as STILLBORN; see TODO.md",
        ["date.ged"] = "GREGORIAN before a single date is dropped (GREGORIAN 1601 as 1601); BET dates with the later date first are swapped; see TODO.md",
        ["extensions.ged"] = "SCHMA loses the unused _STRUCT; SOUR.DATA.EVEN loses _CHILD and the _CREATOR under it; see TODO.md",
        ["lang.ged"] = "SCHMA, whose only tag is unused, is dropped; a submitter keeps only 3 of its LANG; see TODO.md",
        ["long-url.ged"] = "WWW is cut to 120 characters, and an empty ADDR is added under SUBM; see TODO.md",
        ["maximal70-lds.ged"] = "MARR Y loses its Y; CHIL @VOID@ moves; only the last SLGS is kept; NAMEs are rebuilt (jr. becomes ., // is added); see TODO.md",
        ["maximal70-memories1.ged"] = "MARR Y loses its Y; CHIL @VOID@ moves; NAMEs are rebuilt (jr. becomes ., // is added); see TODO.md",
        ["maximal70-memories2.ged"] = "MARR Y loses its Y; CHIL @VOID@ moves; NAMEs are rebuilt (jr. becomes ., // is added); see TODO.md",
        ["maximal70-tree1.ged"] = "MARR Y loses its Y; CHIL @VOID@ moves; NAMEs are rebuilt (jr. becomes ., // is added); see TODO.md",
        ["maximal70-tree2.ged"] = "Family events and BAPM lose their Y, RESI its text and NCHI its TYPE; CHIL @VOID@ moves; NAMEs are rebuilt (jr. becomes ., // is added); see TODO.md",
        ["maximal70.ged"] = "Lost or changed: header NOTE substructures, DEST and PLAC, unused SCHMA tags, RESN lists, event payloads, NCHI TYPE, TIME beside a PHRASE, SDATE, event UID and ASSO, @VOID@ order, all but the last SLGS (an earlier one's NOTE comes back as a SNOTE record nothing points to), all but one REFN, NAME text and TRAN, PHRASE under NAME.TYPE, ALIA and a citation's EVEN, MEDI, FILE.TRAN, OBJE.RESN, TEXT's MIME and LANG, two DATA.TEXT joined into one, PLAC's LANG and TRAN, DATA.EVEN lists; see TODO.md",
        ["obje-1.ged"] = "FILE.FORM.MEDI is dropped; see TODO.md",
        ["warnings70.ged"] = "Only the last of a family's four SLGS is kept; see TODO.md",
    };

    // UTF-8 that throws on bytes that aren't UTF-8, and leaves a byte-order mark in the text, for Gedcom7Tree to read.
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private readonly TempGedcomFiles files = new();

    /// <summary>
    /// Gets one row for each official file in the folder, so that a file added to it is tested, skipped with the reason
    /// when the file doesn't come back unchanged yet.
    /// </summary>
    public static IEnumerable<TheoryDataRow<string>> OfficialFiles =>
        OfficialFileNames().Select(fileName => new TheoryDataRow<string>(fileName) { Skip = SkipReasons.GetValueOrDefault(fileName) }).ToList();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// A 7.0 file read and written again must hold what it held, or a user who opens and saves a file loses data.
    /// </summary>
    /// <param name="fileName">The official file's name in Data/Gedcom70.</param>
    [Theory]
    [MemberData(nameof(OfficialFiles))]
    public void Official_gedcom7_file_is_written_back_unchanged(string fileName)
    {
        var path = Path.Combine(OfficialFileFolder, fileName);

        var differences = DifferencesAfterReadingAndWriting(path);

        Assert.Empty(differences);
    }

    /// <summary>
    /// A skip reason for a file that isn't in the folder is never used, so it can't say why a file is skipped.
    /// </summary>
    [Fact]
    public void Every_skip_reason_names_an_official_file()
    {
        var fileNames = OfficialFileNames();

        var unknownFileNames = SkipReasons.Keys.Except(fileNames, StringComparer.Ordinal);

        Assert.Empty(unknownFileNames);
    }

    /// <summary>
    /// The rows come from the copies next to the tests, and a file deleted from Data/Gedcom70 stays there until a clean
    /// build, so the copies must be the files in the source.
    /// </summary>
    [Fact]
    public void Copied_official_files_are_the_files_in_the_source()
    {
        var sourceFolder = SourceFolder();
        Assert.SkipWhen(sourceFolder == null, $"The tests aren't under the folder of {ProjectFileName}, so Data/Gedcom70 can't be found");

        var sourceFileNames = FileNames(sourceFolder);

        Assert.Equal(sourceFileNames, OfficialFileNames());
    }

    private static List<string> FileNames(string folder)
    {
        return Directory.GetFiles(folder, OfficialFilePattern)
            .Select(Path.GetFileName)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static List<string> OfficialFileNames()
    {
        return FileNames(OfficialFileFolder);
    }

    /// <summary>
    /// Finds Data/Gedcom70 in the source, in the first folder above the tests' own that holds the test project.
    /// </summary>
    /// <returns>The folder, or null when the tests run away from the source.</returns>
    private static string SourceFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, ProjectFileName)))
            {
                return Path.Combine(folder.FullName, DataFolder);
            }
        }

        return null;
    }

    /// <summary>
    /// Reads a file as 7.0.18 1 Characters says, as UTF-8 only. A UTF-8 byte-order mark is left in the text, for
    /// <see cref="Gedcom7Tree"/> to read as the specification says.
    /// </summary>
    private static string ReadUtf8(string path)
    {
        var bytes = File.ReadAllBytes(path);

        if (OtherByteOrderMarks.Any(mark => bytes.AsSpan().StartsWith(mark)))
        {
            throw new InvalidDataException($"{path} starts with a UTF-16 or UTF-32 byte-order mark, but GEDCOM 7.0 is UTF-8 only");
        }

        return StrictUtf8.GetString(bytes);
    }

    private IReadOnlyList<string> DifferencesAfterReadingAndWriting(string path)
    {
        var database = GedcomRecordReader.CreateReader(path).Database;
        var written = files.NewPath();
        Gedcom7RecordWriter.OutputGedcom(database, written);

        var differences = Gedcom7TreeComparer.Compare(ReadUtf8(path), ReadUtf8(written));

        foreach (var difference in differences)
        {
            output.WriteLine(difference);
        }

        return differences;
    }
}
