# FamilySearch's GEDCOM 7.0 test files

The `.ged` files in this folder are FamilySearch's official GEDCOM 7.0 test files, from
<https://gedcom.io/tools/> (the FamilySearch/GEDCOM.io repository on GitHub). They are copied here
byte for byte, as FamilySearch publishes them: every file ends its lines with LF alone, and all but
`extensions.ged`, `long-url.ged`, `minimal70.ged` and `warnings70.ged` start with a UTF-8
byte-order mark. `.gitattributes` in this folder marks them `-text`, so git never changes their
line endings or anything else in them.

`Gedcom7OfficialFileTest` reads each file in the folder and writes it with `Gedcom7RecordWriter`,
and expects the same GEDCOM back. The files are published with no licence; see TODO.md.
