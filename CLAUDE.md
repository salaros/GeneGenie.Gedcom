# GeneGenie.Gedcom

- Before writing code or tests, read `docs/coding-conventions.md`: one assertion per test, global
  usings only in `Usings.cs`, and the build must stay at 0 warnings.
- Before touching GEDCOM 7.0 reading or writing, or checking a structure against the specification,
  read `docs/gedcom7.md`. It maps the 7.0 pipeline and the tools that convert a file, compare output
  between two commits, and download the specification.
- `TODO.md` holds the open questions, assumptions and deferred work. `TodoFileTest` checks its format:
  a code source names the member it is about, `(path/File.cs#Member)`, or only the file, and no line number.
