# GEDCOM 7.0 in this library

The library models GEDCOM 5.5.1. It reads 7.0 files into that model and writes the model out as 7.0,
following FamilySearch's 7.0.18 specification and its guide to migrating from 5.5.1
(<https://gedcom.io/migrate/>). This page says where each part lives. `TODO.md` lists what is still
open.

## Reading 7.0

- `GedcomRecordReader` reads ahead to `HEAD.GEDC.VERS` (`HeaderSaysGedcom7`) before parsing, and sets
  `GedcomParser.IsGedcom7`, which switches the line grammar: no level or id length limits, and
  `@VOID@` pointers. `GedcomDatabase.IsReadFromGedcom7` keeps the answer for the writers.
- 7.0 behaviour inside the reader is guarded by `Parser.IsGedcom7`; search for it to find the
  differences. A few 7.0 tags are read from a file of either version, without the check: a person's
  `UID`, the `PHRASE` under a date, the `MEDI` of a multimedia file and the `CROP` of a link to one.
- A line the library has no property for should be kept and written back, or reported with a warning, and
  never dropped in silence. `TODO.md` lists the lines known to break that. `GedcomLineRules` says which
  lines the library can hold one or many of, and what kind of value they take. `Gedcom7UnreadTags` lists
  the 7.0 tags that a 5.5.1 file's unknown tag can be, so any other gets an underscore in 7.0.
  `UnreadableBytesFallback` reads bytes that the file's character set doesn't have.
- A 7.0 structure the model has no property for, such as EXID or PHRASE, is kept with its lines as a
  `GedcomCustomTag` with `IsGedcom7Only` set (`KeepGedcom7Line`). Lines under a value that does have a
  property, such as the PHRASE under a family's HUSB, are kept with that value through
  `GedcomRecord.Gedcom7LinesUnder` and written back only while the value is unchanged.
  `GedcomRecord.ExtensionValueName` does the same for an enumeration line holding an extension tag,
  such as `SEX _Q`.

## Writing 7.0

`Gedcom7RecordWriter.WriteGedcom` doesn't write the model directly. It renders 5.5.1 first and
migrates the lines:

```text
Gedcom7RecordWriter.WriteGedcom
  GedcomHeader.ForSaving                        the header with the time of saving and the saving program
  GedcomRecordWriter.OutputGedcomForMigration   5.5.1 text, GedcomStreamWriter.IsForGedcom7Writer set,
                                                so 7.0-only lines are written and derived name pieces aren't
  Gedcom551Lines.Parse                          text -> Gedcom7Node trees
  Gedcom7Notes.PutInPlace                       a note record with one pointer -> a NOTE in its place
  Gedcom7Xrefs.RenameVoidRecord                 a 5.5.1 record named VOID, before @VOID@ means nothing
  Gedcom7Migration.MigrateHeader / Migrate      the migration guide's steps, record by record:
    Gedcom7RequiredStructures                     structures 7.0 requires
    Gedcom7Coordinates                            LATI and LONG values, such as 18.15N -> N18.15
    Gedcom7Dates, Gedcom7Times                    calendars, phrases, ranges, TIME under DATE
    Gedcom7Calendars                              day numbers, to compare dates in two calendars
    Gedcom7Enumerations                           enumeration values, PHRASE for the rest
    Gedcom7Language                               LANG names -> BCP 47 tags
    Gedcom7MultimediaFiles                        FILE paths -> URIs, FORM -> media types
  Gedcom7Xrefs.VoidMissing                      @VOID@ for missing targets
  Gedcom7Grammar.MakeValid                      what 7.0 has no place for -> extension structures
  Gedcom7Xrefs.MakeValid                        ids 7.0 allows
  Gedcom7LineWriter                             the 7.0 file: BOM, HEAD.GEDC.VERS 7.0, SCHMA, records
```

Both writers get the saving program from `GedcomFileWriter`, their base class.

To change how a 5.5.1 structure comes out in 7.0, change the migration step, not the 5.5.1 writer;
the 5.5.1 writer only decides what reaches the migration.

Writing a 7.0 file's database with the 5.5.1 `GedcomRecordWriter` gives 5.5.1 back: the 7.0-only lines
are left out and required 5.5.1 structures, such as HEAD.SUBM, are added.

## Tests

- `GeneGenie.Gedcom.Tests/Gedcom7SpecTests/` holds a test class per 7.0 rule that starts from a 7.0
  file: mostly the reader, plus round trips and 5.5.1 output (`Gedcom7InGedcom551Test`). `Gedcom7Files` builds a 7.0 file's lines and `TempGedcomFiles` writes them to a temporary file the
  reader can open.
- `GeneGenie.Gedcom.Tests/Gedcom7Writer/` holds the 7.0 writer's tests, a class per kind of structure
  or migration step; add a writer test there. `Gedcom7Output` reads a 5.5.1 file and writes it as
  7.0, for a test to compare with the migration guide's 7.0.
- `Gedcom7OfficialTables` checks a 7.0 file against FamilySearch's tables in
  `GeneGenie.Gedcom.Tests/Data/Gedcom70Tables/`. `Gedcom7SampleTest` does so for every 5.5.1 sample file
  written as 7.0, and `Gedcom7ChangedLineTest` for files with one line of each kind changed.
- `GedcomSampleLossTest` and `GedcomChangedLineLossTest`, in `RecordReaderTests/`, read files, write them
  as 5.5.1, and fail when a value is neither in the new file nor in a warning.
- `Gedcom7MapTest` fails when a `Gedcom7*` class in the parser's folder isn't on this page.
- `Gedcom7OfficialFileTest` reads each of FamilySearch's official 7.0 test files in
  `GeneGenie.Gedcom.Tests/Data/Gedcom70/`, writes it with `Gedcom7RecordWriter`, and expects the same
  GEDCOM back, as `Gedcom7TreeComparer` judges it. The folder's README says where the files come from.

To run only some test classes, name them, with a `*` for the namespace:
`dotnet test --project GeneGenie.Gedcom.Tests --filter-class "*Gedcom7GrammarTest" --filter-class "*TodoFileTest"`.

## Tools

- `tools/show-lines.ps1` shows what a few lines become, with the reader's warnings, as 7.0 and as 5.5.1:
  `pwsh tools/show-lines.ps1 '0 @I1@ INDI|1 SEX X'`. Try a line there before writing a test for it.
- `tools/GeneGenie.Gedcom.Convert` reads one file and writes it as 7.0 or 5.5.1, printing the reader's
  warnings: `dotnet run --project tools/GeneGenie.Gedcom.Convert -- <file> [--to 7|551] [--check]`.
  Run it with no arguments for every option.
- `tools/compare-output.ps1` writes every `.ged` under `GeneGenie.Gedcom.Tests/Data` with the library
  at two git refs and lists the files whose output or warnings changed, and any that crashed the
  converter. Run it before committing a change to the reader or a writer.
- `tools/get-spec.ps1` downloads the 7.0.18 specification (HTML, PDF, ABNF grammar and the TSV tables
  of structures, cardinalities and enumerations) and the 5.5.1 PDF into `.spec/`, which git ignores.
  Search the TSV files there to check a structure's allowed substructures or an enumeration's values
  rather than reading the whole specification.
