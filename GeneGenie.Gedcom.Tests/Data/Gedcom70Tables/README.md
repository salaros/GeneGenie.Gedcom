# FamilySearch's GEDCOM 7.0.18 tables

`substructures.tsv`, `cardinalities.tsv`, `payloads.tsv`, `enumerations.tsv` and `enumerationsets.tsv` are
copied byte for byte from the `extracted-files` folder of <https://github.com/FamilySearch/GEDCOM> at tag
`v7.0.18`. They say which structures GEDCOM 7.0 has under which, how many, what each holds, and the values
of those that hold one of a set. `Gedcom7GrammarTest` checks the
table in `Gedcom7Grammar.cs` against them, and `Gedcom7ChangedLineTest` checks written files.

They are under the Apache License 2.0, in `LICENSE` in this folder, not under this repository's
AGPL-3.0 licence.
