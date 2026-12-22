# FamilySearch's GEDCOM 7.0 test files

The `.ged` files in this folder are FamilySearch's official GEDCOM 7.0 test files, from
<https://gedcom.io/tools/> (the FamilySearch/GEDCOM.io repository on GitHub). They are copied here
byte for byte, as FamilySearch publishes them: every file ends its lines with LF alone, and all but
`extensions.ged`, `long-url.ged`, `minimal70.ged` and `warnings70.ged` start with a UTF-8
byte-order mark. `.gitattributes` in this folder marks them `-text`, so git never changes their
line endings or anything else in them.

`Gedcom7OfficialFileTest` reads each file in the folder and writes it with `Gedcom7RecordWriter`,
and expects the same GEDCOM back.

## Licence

We found no licence for these files: neither the page above nor the FamilySearch/GEDCOM.io
repository states one. We assume they are under a Creative Commons licence or another very
permissive one, since FamilySearch publishes them for testing GEDCOM programs. That is our
assumption, not something FamilySearch has said. The specification itself, in FamilySearch/GEDCOM,
is under Apache-2.0. This repository's AGPL-3.0 licence does not cover them.
