// <copyright file="GedcomSavedHeaderTest.cs" company="GeneGenie.com">
// Copyright (c) GeneGenie.com. All Rights Reserved.
// Licensed under the GNU Affero General Public License v3.0. See LICENSE in the project root for license information.
// </copyright>

namespace GeneGenie.Gedcom.Tests;

/// <summary>
/// Tests that a saved file's header says when the file was saved and by which program, not when and by which the file
/// that was read was made.
/// </summary>
public sealed class GedcomSavedHeaderTest : IDisposable
{
    private const string LibrarySource = "1 SOUR GeneGenie.Gedcom";

    // The header of a file another program made.
    private static readonly string[] OtherProgramsHeader =
    [
        "1 SOUR OtherApp", "2 NAME Other App", "2 VERS 9", "2 CORP Other Corp", "3 ADDR Other Street", "2 DATA Census", "3 COPR Crown", "1 DATE 1 JAN 2000", "2 TIME 10:00",
    ];

    private readonly TempGedcomFiles files = new();

    /// <inheritdoc/>
    public void Dispose()
    {
        files.Dispose();
    }

    /// <summary>
    /// 5.5.1's TIME has no time zone, so the date and time are local.
    /// </summary>
    [Fact]
    public void Gedcom551_header_has_the_local_date_and_time_of_saving()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom551(database, new GedcomRecordWriter { Clock = new FixedClock() });

        Assert.Equal(["1 DATE 4 DEC 2026", "2 TIME 01:05:09"], Dates(lines));
    }

    /// <summary>
    /// 7.0 recommends UTC for a time under an exact date and shows it with a Z (gedcom-2-data-types.md, Time).
    /// </summary>
    [Fact]
    public void Gedcom7_header_has_the_utc_date_and_time_of_saving()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { Clock = new FixedClock() });

        Assert.Equal(["1 DATE 3 DEC 2026", "2 TIME 23:05:09Z"], Dates(lines));
    }

    /// <summary>
    /// A database made in code has no header, and its file still says when it was saved.
    /// </summary>
    [Fact]
    public void File_of_a_new_database_has_the_date_of_saving()
    {
        var lines = WriteGedcom551(new GedcomDatabase(), new GedcomRecordWriter { Clock = new FixedClock() });

        Assert.Equal(["1 DATE 4 DEC 2026", "2 TIME 01:05:09"], Dates(lines));
    }

    /// <summary>
    /// Saving doesn't change the database, so its header still has the date that was read.
    /// </summary>
    [Fact]
    public void Header_in_memory_keeps_the_date_that_was_read()
    {
        var database = ReadOtherProgramsFile();

        WriteGedcom551(database, new GedcomRecordWriter { ApplicationName = "My Tree" });

        Assert.Equal(("1 JAN 2000 10:00", "OtherApp"), (database.Header.TransmissionDate.DateString, database.Header.ApplicationSystemId));
    }

    /// <summary>
    /// The 5.5.1 header names the program set on the writer, with nothing left of the program that made the file read.
    /// The data that program took the records from is still where they are from, so DATA stays.
    /// </summary>
    [Fact]
    public void Gedcom551_header_names_the_program_set_on_the_writer()
    {
        var database = ReadOtherProgramsFile();
        var writer = new GedcomRecordWriter
        {
            ApplicationSystemId = "MYTREE",
            ApplicationName = "My Tree",
            ApplicationVersion = "1.2",
            Corporation = "My Corp",
            CorporationAddress = new GedcomAddress { AddressLine = "My Street" },
        };

        var lines = WriteGedcom551(database, writer);

        Assert.Equal(
            ["1 SOUR MYTREE", "2 NAME My Tree", "2 VERS 1.2", "2 CORP My Corp", "3 ADDR My Street", "2 DATA Census", "3 COPR Crown"],
            Gedcom7Output.Structure(lines, "1 SOUR MYTREE"));
    }

    /// <summary>
    /// The 7.0 header names the program set on the writer in the same way.
    /// </summary>
    [Fact]
    public void Gedcom7_header_names_the_program_set_on_the_writer()
    {
        var database = ReadOtherProgramsFile();
        var writer = new Gedcom7RecordWriter
        {
            ApplicationSystemId = "https://example.com/mytree",
            ApplicationName = "My Tree",
            ApplicationVersion = "1.2",
            Corporation = "My Corp",
            CorporationAddress = new GedcomAddress { AddressLine = "My Street" },
        };

        var lines = WriteGedcom7(database, writer);

        Assert.Equal(
            ["1 SOUR https://example.com/mytree", "2 NAME My Tree", "2 VERS 1.2", "2 CORP My Corp", "3 ADDR My Street", "2 DATA Census", "3 COPR Crown"],
            Gedcom7Output.Structure(lines, "1 SOUR https://example.com/mytree"));
    }

    /// <summary>
    /// HEAD.SOUR needs an id, which is the program's name if only that is set. An @ in it is doubled, as in other text.
    /// </summary>
    [Fact]
    public void Program_with_only_a_name_has_it_as_its_id()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom551(database, new GedcomRecordWriter { ApplicationName = "Tree@Home" });

        Assert.Equal(["1 SOUR Tree@@Home", "2 NAME Tree@@Home", "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, "1 SOUR Tree@@Home"));
    }

    /// <summary>
    /// Without a program set, the 5.5.1 header names this library, which made the file, and not the program that made
    /// the file read.
    /// </summary>
    [Fact]
    public void Gedcom551_header_names_the_library_when_no_program_is_set()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal([LibrarySource, "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, LibrarySource));
    }

    /// <summary>
    /// The 7.0 header names the library in the same way.
    /// </summary>
    [Fact]
    public void Gedcom7_header_names_the_library_when_no_program_is_set()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter());

        Assert.Equal([LibrarySource, "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, LibrarySource));
    }

    /// <summary>
    /// A program that names itself on the header of the database it read is named, as it is on one it made. The name may
    /// be the one that was read, when the program saves a file of its own again.
    /// </summary>
    /// <param name="systemId">The id set after reading.</param>
    [Theory]
    [InlineData("MYTREE")]
    [InlineData("OtherApp")]
    public void Program_set_on_the_header_after_reading_is_named(string systemId)
    {
        var database = ReadOtherProgramsFile();
        database.Header.ApplicationSystemId = systemId;

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Contains($"1 SOUR {systemId}", lines);
    }

    /// <summary>
    /// A program that names itself on the header of a file it read has nothing left there of the program that made the
    /// file, whichever of the two properties it names itself with.
    /// </summary>
    /// <param name="property">The property set after reading.</param>
    /// <param name="programLines">The header's lines about the program, separated by a bar.</param>
    [Theory]
    [InlineData("id", "1 SOUR My Tree")]
    [InlineData("name", "1 SOUR My Tree|2 NAME My Tree")]
    public void Program_set_on_the_header_after_reading_leaves_nothing_of_the_other(string property, string programLines)
    {
        var database = ReadOtherProgramsFile();
        SetProgram(database.Header, property, "My Tree");

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal([.. programLines.Split('|'), "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, "1 SOUR My Tree"));
    }

    /// <summary>
    /// A program may change the address that was read instead of setting a new one, so that is its own too.
    /// </summary>
    [Fact]
    public void Address_changed_on_the_header_after_reading_is_written()
    {
        var database = ReadOtherProgramsFile();
        (database.Header.ApplicationSystemId, database.Header.Corporation) = ("MYTREE", "My Corp");
        database.Header.CorporationAddress.AddressLine = "My Street";

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal(["2 CORP My Corp", "3 ADDR My Street"], Gedcom7Output.Structure(lines, "2 CORP My Corp"));
    }

    /// <summary>
    /// A program that saves a file of its own again finds its own address there, so setting the same company keeps it.
    /// </summary>
    [Fact]
    public void Address_that_was_read_is_written_for_the_same_company()
    {
        var database = ReadOtherProgramsFile();
        (database.Header.ApplicationSystemId, database.Header.Corporation) = ("OtherApp", "Other Corp");

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal(["2 CORP Other Corp", "3 ADDR Other Street"], Gedcom7Output.Structure(lines, "2 CORP Other Corp"));
    }

    /// <summary>
    /// The address of the company that made the file isn't that of the company set since.
    /// </summary>
    [Fact]
    public void Address_that_was_read_is_not_written_for_another_company()
    {
        var database = ReadOtherProgramsFile();
        (database.Header.ApplicationSystemId, database.Header.Corporation) = ("MYTREE", "My Corp");

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal(["2 CORP My Corp"], Gedcom7Output.Structure(lines, "2 CORP My Corp"));
    }

    /// <summary>
    /// A version or company alone doesn't say which program it is of, so the file names the library, as it does when
    /// only those are set on the writer.
    /// </summary>
    [Fact]
    public void Version_set_on_the_header_after_reading_does_not_name_a_program()
    {
        var database = ReadOtherProgramsFile();
        database.Header.ApplicationVersion = "2";

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal([LibrarySource, "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, LibrarySource));
    }

    /// <summary>
    /// HEAD.SOUR needs an id, so a header in code with none names its program by its name, or else the library.
    /// </summary>
    /// <param name="name">The program's name.</param>
    /// <param name="expected">The SOUR line.</param>
    [Theory]
    [InlineData("My Tree", "1 SOUR My Tree")]
    [InlineData(null, LibrarySource)]
    public void Header_without_a_program_id_has_a_source(string name, string expected)
    {
        var database = new GedcomDatabase();
        _ = new GedcomHeader { ApplicationSystemId = null, ApplicationName = name, Database = database };

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Contains(expected, lines);
    }

    /// <summary>
    /// The id a new header starts with is the library's, which isn't that of a program the header only gives a name.
    /// </summary>
    [Fact]
    public void Program_with_only_a_name_on_a_new_header_has_it_as_its_id()
    {
        var database = new GedcomDatabase();
        _ = new GedcomHeader { ApplicationName = "My Tree", ApplicationVersion = "2", Database = database };

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal(["1 SOUR My Tree", "2 NAME My Tree", "2 VERS 2"], Gedcom7Output.Structure(lines, "1 SOUR My Tree"));
    }

    /// <summary>
    /// ADDR belongs to CORP, so without a company there is nowhere to write its address.
    /// </summary>
    [Fact]
    public void Gedcom551_header_has_no_address_without_a_company()
    {
        var writer = new GedcomRecordWriter { ApplicationSystemId = "MYTREE", CorporationAddress = new GedcomAddress { AddressLine = "My Street" } };

        var lines = WriteGedcom551(new GedcomDatabase(), writer);

        Assert.Equal(["1 SOUR MYTREE"], Gedcom7Output.Structure(lines, "1 SOUR MYTREE"));
    }

    /// <summary>
    /// The 7.0 header has no address without a company either.
    /// </summary>
    [Fact]
    public void Gedcom7_header_has_no_address_without_a_company()
    {
        var writer = new Gedcom7RecordWriter { ApplicationSystemId = "MYTREE", CorporationAddress = new GedcomAddress { AddressLine = "My Street" } };

        var lines = WriteGedcom7(new GedcomDatabase(), writer);

        Assert.Equal(["1 SOUR MYTREE"], Gedcom7Output.Structure(lines, "1 SOUR MYTREE"));
    }

    /// <summary>
    /// A file the reader only read part of, because of a line it can't parse, was made by the other program all the
    /// same.
    /// </summary>
    [Fact]
    public void File_that_fails_to_load_is_not_saved_under_the_program_that_made_it()
    {
        var database = ReadOtherProgramsFile($"0 @{new string('I', 30)}@ INDI");

        var lines = WriteGedcom551(database, new GedcomRecordWriter());

        Assert.Equal([LibrarySource, "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, LibrarySource));
    }

    /// <summary>
    /// A caller that saves what was read before the reader threw, here because of a second header, doesn't name the other
    /// program either.
    /// </summary>
    [Fact]
    public void File_whose_reading_throws_is_not_saved_under_the_program_that_made_it()
    {
        string[] file = ["0 HEAD", .. OtherProgramsHeader, "0 @I1@ INDI", "0 HEAD", "0 TRLR"];
        var reader = new GedcomRecordReader();
        _ = Record.Exception(() => reader.ReadGedcom(files.Write(file)));

        var lines = WriteGedcom551(reader.Database, new GedcomRecordWriter());

        Assert.Equal([LibrarySource, "2 DATA Census", "3 COPR Crown"], Gedcom7Output.Structure(lines, LibrarySource));
    }

    /// <summary>
    /// A file that can't be opened leaves the database read before it as it is, with the program set on it, whether on the
    /// header that was read or on a new one.
    /// </summary>
    /// <param name="isNewHeader">Whether the header is a new one.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Program_set_after_reading_stays_when_the_next_file_cannot_be_opened(bool isNewHeader)
    {
        string[] file = ["0 HEAD", .. OtherProgramsHeader, "0 TRLR"];
        var reader = GedcomRecordReader.CreateReader(files.Write(file));

        if (isNewHeader)
        {
            reader.Database.Header = null;
            reader.Database.Header = new GedcomHeader { Database = reader.Database };
        }

        reader.Database.Header.ApplicationSystemId = "MYTREE";
        var lockedPath = files.Write(file);

        using (File.Open(lockedPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            _ = Record.Exception(() => reader.ReadGedcom(lockedPath));
        }

        var lines = WriteGedcom551(reader.Database, new GedcomRecordWriter());

        Assert.Contains("1 SOUR MYTREE", lines);
    }

    /// <summary>
    /// A new reader has no database yet, so a file that can't be opened gives the error that says so.
    /// </summary>
    [Fact]
    public void New_reader_says_why_a_file_cannot_be_opened()
    {
        var lockedPath = files.Write(["0 HEAD", "0 TRLR"]);
        using var otherProgram = File.Open(lockedPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var exception = Record.Exception(() => new GedcomRecordReader().ReadGedcom(lockedPath));

        Assert.IsType<IOException>(exception);
    }

    /// <summary>
    /// The program set on the writer goes before the one on the header.
    /// </summary>
    [Fact]
    public void Program_set_on_the_writer_goes_before_the_headers()
    {
        var database = new GedcomDatabase();
        _ = new GedcomHeader { ApplicationSystemId = "HEADER", ApplicationVersion = "1", Database = database };

        var lines = WriteGedcom551(database, new GedcomRecordWriter { ApplicationSystemId = "WRITER" });

        Assert.Equal(["1 SOUR WRITER"], Gedcom7Output.Structure(lines, "1 SOUR WRITER"));
    }

    /// <summary>
    /// A 5.5.1 RIN is the record's number in the program that made the file, which 7.0 names in the EXID's TYPE
    /// (migrate.md, AFN, RFN, RIN), so that stays the program that was read.
    /// </summary>
    [Fact]
    public void Record_number_still_names_the_program_that_gave_it()
    {
        var database = ReadOtherProgramsFile();

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { ApplicationSystemId = "MYTREE" });

        Assert.Equal(["1 EXID 9", "2 TYPE https://gedcom.io/terms/v7/RIN#OtherApp"], Gedcom7Output.Structure(lines, "1 EXID 9"));
    }

    /// <summary>
    /// It stays the program that was read when the one that saves names itself on the header too.
    /// </summary>
    [Fact]
    public void Record_number_still_names_the_program_that_gave_it_when_the_header_is_changed()
    {
        var database = ReadOtherProgramsFile();
        database.Header.ApplicationSystemId = "MYTREE";

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter());

        Assert.Equal(["1 EXID 9", "2 TYPE https://gedcom.io/terms/v7/RIN#OtherApp"], Gedcom7Output.Structure(lines, "1 EXID 9"));
    }

    /// <summary>
    /// A file that doesn't say which program made it doesn't say whose number a RIN is, so the EXID's TYPE names no
    /// program rather than one that didn't give the number.
    /// </summary>
    /// <param name="fileLines">The start of the file, lines separated by a bar.</param>
    [Theory]
    [InlineData("0 HEAD|1 GEDC|2 VERS 5.5.1")]
    [InlineData("0 HEAD|1 SOUR|1 GEDC|2 VERS 5.5.1")]
    [InlineData("0 HEAD|1 SOUR   |1 GEDC|2 VERS 5.5.1")]
    [InlineData("0 @I2@ INDI")]
    public void Record_number_from_an_unknown_program_names_none(string fileLines)
    {
        var path = files.Write([.. fileLines.Split('|'), "0 @I1@ INDI", "1 RIN 9", "0 TRLR"]);
        var database = GedcomRecordReader.CreateReader(path, replaceXRefs: false).Database;

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { ApplicationName = "My Tree" });

        Assert.Equal(["1 EXID 9", "2 TYPE https://gedcom.io/terms/v7/RIN"], Gedcom7Output.Structure(lines, "1 EXID 9"));
    }

    /// <summary>
    /// A RIN with nothing but spaces is no number, so there is no EXID for it.
    /// </summary>
    [Fact]
    public void Blank_record_number_is_left_out_of_gedcom7()
    {
        var written = Gedcom7Output.FromGedcom551(files, "0 @I1@ INDI", "1 RIN   ", "1 SEX M");

        Assert.Equal(["0 @I1@ INDI", "1 SEX M"], Gedcom7Output.Structure(written, "0 @I1@ INDI"));
    }

    /// <summary>
    /// A number given in code to a record of a file that was read is the saving program's, though the others in the file
    /// aren't.
    /// </summary>
    [Fact]
    public void Record_number_added_to_a_file_that_was_read_names_the_program_that_saves()
    {
        var database = ReadOtherProgramsFile();
        _ = new GedcomIndividualRecord(database) { AutomatedRecordId = "77" };

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { ApplicationSystemId = "MYTREE" });

        Assert.Equal(["1 EXID 77", "2 TYPE https://gedcom.io/terms/v7/RIN#MYTREE"], Gedcom7Output.Structure(lines, "1 EXID 77"));
    }

    /// <summary>
    /// A record keeps the program that gave its number when it moves to another database.
    /// </summary>
    [Fact]
    public void Record_number_still_names_the_program_that_gave_it_in_another_database()
    {
        var database = new GedcomDatabase();
        database.Combine(ReadOtherProgramsFile());

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { ApplicationSystemId = "MYTREE" });

        Assert.Equal(["1 EXID 9", "2 TYPE https://gedcom.io/terms/v7/RIN#OtherApp"], Gedcom7Output.Structure(lines, "1 EXID 9"));
    }

    /// <summary>
    /// A record number given in code is the number in the program that saves the file.
    /// </summary>
    [Fact]
    public void Record_number_made_in_code_names_the_program_that_saves()
    {
        var database = new GedcomDatabase();
        _ = new GedcomIndividualRecord(database) { AutomatedRecordId = "9" };

        var lines = WriteGedcom7(database, new Gedcom7RecordWriter { ApplicationSystemId = "MYTREE" });

        Assert.Contains("2 TYPE https://gedcom.io/terms/v7/RIN#MYTREE", lines);
    }

    private static string[] Dates(string[] lines)
    {
        return lines.Where(line => line.StartsWith("1 DATE", StringComparison.Ordinal)).SelectMany(line => Gedcom7Output.Structure(lines, line)).ToArray();
    }

    private static void SetProgram(GedcomHeader header, string property, string value)
    {
        if (property == "id")
        {
            header.ApplicationSystemId = value;
        }
        else
        {
            header.ApplicationName = value;
        }
    }

    private GedcomDatabase ReadOtherProgramsFile(string lastLine = "0 TRLR")
    {
        string[] file = ["0 HEAD", .. OtherProgramsHeader, "1 GEDC", "2 VERS 5.5.1", "2 FORM LINEAGE-LINKED", "1 CHAR UTF-8", "0 @I1@ INDI", "1 RIN 9", lastLine];

        return GedcomRecordReader.CreateReader(files.Write(file), replaceXRefs: false).Database;
    }

    private string[] WriteGedcom551(GedcomDatabase database, GedcomRecordWriter writer)
    {
        var output = files.NewPath();
        writer.WriteGedcom(database, output);
        return File.ReadAllLines(output);
    }

    private string[] WriteGedcom7(GedcomDatabase database, Gedcom7RecordWriter writer)
    {
        var output = files.NewPath();
        writer.WriteGedcom(database, output);
        return File.ReadAllLines(output);
    }
}
