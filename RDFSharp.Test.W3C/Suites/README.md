# W3C test suites

Verbatim copies of the official W3C test suites that `RDFSharp.Test.W3C` runs. Do not edit these files: update them by copying a newer commit of the sources below.

| Folder | Source | Commit |
|---|---|---|
| `rdf11/rdf-n-triples`, `rdf11/rdf-n-quads`, `rdf11/rdf-turtle`, `rdf11/rdf-trig`, `rdf11/rdf-xml` | [w3c/rdf-tests](https://github.com/w3c/rdf-tests) `rdf/rdf11` | `c68f23406f98e880073304552177a43836735e63` (2026-12-01) |
| `sparql10`, `sparql11` | [w3c/rdf-tests](https://github.com/w3c/rdf-tests) `sparql/sparql10`, `sparql/sparql11` | `c68f23406f98e880073304552177a43836735e63` (2026-12-01) |
| `shacl` | [w3c/data-shapes](https://github.com/w3c/data-shapes) `data-shapes-test-suite/tests` | `0d4b2d0bb12fffa152a47f3a052dbef683768038` (2026-12-01) |

W3C maintains these suites on GitHub: the RDF & SPARQL Working Group took custody of them and the archives under `www.w3.org/2013/*Tests` and `www.w3.org/2009/sparql/docs/tests` are snapshots of 2012-2014 without the later errata.

A test resolves relative IRIs against the base its manifest declares with `mf:assumedTestBase` (for example `https://w3c.github.io/rdf-tests/rdf/rdf11/rdf-turtle/`), or else against the published URL of its file: the runner reads the files from these folders and passes that base IRI to the parsers, so nothing is downloaded at run time.

Left out of the copy: `rdf11/rdf-mt` (RDF entailment, which RDFSharp does not implement), the `TESTS.zip`/`TESTS.tar.gz` archives, the `reports` folders with other implementations' EARL reports, `.html` pages, `.jsonld` manifest renderings and `.haml` templates.

`.gitattributes` keeps every file byte for byte: several tests are about CR and LF.

Licenses: [LICENSE-rdf-tests.md](LICENSE-rdf-tests.md) (W3C test suite licenses) and [LICENSE-data-shapes.md](LICENSE-data-shapes.md) (W3C Software and Document License).
