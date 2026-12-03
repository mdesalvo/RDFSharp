# RDFSharp: conformità alle suite W3C

Dec 3, 2026 · @Marco De Salvo

## RDF 1.1

Su 993 test RDF 1.1, RDFSharp ne passa 796 (80%) e 197 sono in baseline come fallimenti noti. Esecuzione del 3 dicembre 2026 su `v4.1`, suite w3c/rdf-tests al commit c68f2340. In ogni tabella i test in baseline vengono prima, raggruppati per codice di causa.

| Suite | Test | Passano | In baseline |
| --- | --- | --- | --- |
| N-Triples | 70 | 62 | 8 |
| N-Quads | 87 | 73 | 14 |
| Turtle | 313 | 282 | 31 |
| TriG | 357 | 295 | 62 |
| RDF/XML | 166 | 84 | 82 |
| Totale | 993 | 796 | 197 |

### N-Triples

| Test | Status | Causa |
| --- | --- | --- |
| nt-syntax-bad-bnode-01 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-bnode-02 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-01 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-02 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-03 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-string-05 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-uri-09 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| comment\_following\_triple | In baseline | N2 a comment right after a statement is refused |
| langtagged\_string | Passa |  |
| lantag\_with\_subtag | Passa |  |
| literal | Passa |  |
| literal\_all\_controls | Passa |  |
| literal\_all\_punctuation | Passa |  |
| literal\_ascii\_boundaries | Passa |  |
| literal\_with\_2\_dquotes | Passa |  |
| literal\_with\_2\_squotes | Passa |  |
| literal\_with\_BACKSPACE | Passa |  |
| literal\_with\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_dquote | Passa |  |
| literal\_with\_FORM\_FEED | Passa |  |
| literal\_with\_LINE\_FEED | Passa |  |
| literal\_with\_numeric\_escape4 | Passa |  |
| literal\_with\_numeric\_escape8 | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS2 | Passa |  |
| literal\_with\_squote | Passa |  |
| literal\_with\_UTF8\_boundaries | Passa |  |
| minimal\_whitespace | Passa |  |
| nt-syntax-bad-base-01 | Passa |  |
| nt-syntax-bad-lang-01 | Passa |  |
| nt-syntax-bad-num-01 | Passa |  |
| nt-syntax-bad-num-02 | Passa |  |
| nt-syntax-bad-num-03 | Passa |  |
| nt-syntax-bad-prefix-01 | Passa |  |
| nt-syntax-bad-string-01 | Passa |  |
| nt-syntax-bad-string-02 | Passa |  |
| nt-syntax-bad-string-03 | Passa |  |
| nt-syntax-bad-string-04 | Passa |  |
| nt-syntax-bad-string-06 | Passa |  |
| nt-syntax-bad-string-07 | Passa |  |
| nt-syntax-bad-struct-01 | Passa |  |
| nt-syntax-bad-struct-02 | Passa |  |
| nt-syntax-bad-uri-01 | Passa |  |
| nt-syntax-bad-uri-02 | Passa |  |
| nt-syntax-bad-uri-03 | Passa |  |
| nt-syntax-bad-uri-04 | Passa |  |
| nt-syntax-bad-uri-05 | Passa |  |
| nt-syntax-bad-uri-06 | Passa |  |
| nt-syntax-bad-uri-07 | Passa |  |
| nt-syntax-bad-uri-08 | Passa |  |
| nt-syntax-bnode-01 | Passa |  |
| nt-syntax-bnode-02 | Passa |  |
| nt-syntax-bnode-03 | Passa |  |
| nt-syntax-datatypes-01 | Passa |  |
| nt-syntax-datatypes-02 | Passa |  |
| nt-syntax-file-01 | Passa |  |
| nt-syntax-file-02 | Passa |  |
| nt-syntax-file-03 | Passa |  |
| nt-syntax-str-esc-01 | Passa |  |
| nt-syntax-str-esc-02 | Passa |  |
| nt-syntax-str-esc-03 | Passa |  |
| nt-syntax-string-01 | Passa |  |
| nt-syntax-string-02 | Passa |  |
| nt-syntax-string-03 | Passa |  |
| nt-syntax-subm-01 | Passa |  |
| nt-syntax-uri-01 | Passa |  |
| nt-syntax-uri-02 | Passa |  |
| nt-syntax-uri-03 | Passa |  |
| nt-syntax-uri-04 | Passa |  |

### N-Quads

| Test | Status | Causa |
| --- | --- | --- |
| nt-syntax-bad-bnode-01 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-bnode-02 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-01 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-02 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-esc-03 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-string-05 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| nt-syntax-bad-uri-09 | In baseline | N1 N-Triples/N-Quads accept malformed escapes, labels and IRIs |
| comment\_following\_triple | In baseline | N2 a comment right after a statement is refused |
| nq-syntax-bnode-01 | In baseline | S1 blank node graph names are refused |
| nq-syntax-bnode-02 | In baseline | S1 blank node graph names are refused |
| nq-syntax-bnode-03 | In baseline | S1 blank node graph names are refused |
| nq-syntax-bnode-04 | In baseline | S1 blank node graph names are refused |
| nq-syntax-bnode-05 | In baseline | S1 blank node graph names are refused |
| nq-syntax-bnode-06 | In baseline | S1 blank node graph names are refused |
| langtagged\_string | Passa |  |
| lantag\_with\_subtag | Passa |  |
| literal | Passa |  |
| literal\_all\_controls | Passa |  |
| literal\_all\_punctuation | Passa |  |
| literal\_ascii\_boundaries | Passa |  |
| literal\_with\_2\_dquotes | Passa |  |
| literal\_with\_2\_squotes | Passa |  |
| literal\_with\_BACKSPACE | Passa |  |
| literal\_with\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_dquote | Passa |  |
| literal\_with\_FORM\_FEED | Passa |  |
| literal\_with\_LINE\_FEED | Passa |  |
| literal\_with\_numeric\_escape4 | Passa |  |
| literal\_with\_numeric\_escape8 | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS2 | Passa |  |
| literal\_with\_squote | Passa |  |
| literal\_with\_UTF8\_boundaries | Passa |  |
| minimal\_whitespace | Passa |  |
| nq-syntax-bad-literal-01 | Passa |  |
| nq-syntax-bad-literal-02 | Passa |  |
| nq-syntax-bad-literal-03 | Passa |  |
| nq-syntax-bad-quint-01 | Passa |  |
| nq-syntax-bad-uri-01 | Passa |  |
| nq-syntax-uri-01 | Passa |  |
| nq-syntax-uri-02 | Passa |  |
| nq-syntax-uri-03 | Passa |  |
| nq-syntax-uri-04 | Passa |  |
| nq-syntax-uri-05 | Passa |  |
| nq-syntax-uri-06 | Passa |  |
| nt-syntax-bad-base-01 | Passa |  |
| nt-syntax-bad-lang-01 | Passa |  |
| nt-syntax-bad-num-01 | Passa |  |
| nt-syntax-bad-num-02 | Passa |  |
| nt-syntax-bad-num-03 | Passa |  |
| nt-syntax-bad-prefix-01 | Passa |  |
| nt-syntax-bad-string-01 | Passa |  |
| nt-syntax-bad-string-02 | Passa |  |
| nt-syntax-bad-string-03 | Passa |  |
| nt-syntax-bad-string-04 | Passa |  |
| nt-syntax-bad-string-06 | Passa |  |
| nt-syntax-bad-string-07 | Passa |  |
| nt-syntax-bad-struct-01 | Passa |  |
| nt-syntax-bad-struct-02 | Passa |  |
| nt-syntax-bad-uri-01 | Passa |  |
| nt-syntax-bad-uri-02 | Passa |  |
| nt-syntax-bad-uri-03 | Passa |  |
| nt-syntax-bad-uri-04 | Passa |  |
| nt-syntax-bad-uri-05 | Passa |  |
| nt-syntax-bad-uri-06 | Passa |  |
| nt-syntax-bad-uri-07 | Passa |  |
| nt-syntax-bad-uri-08 | Passa |  |
| nt-syntax-bnode-01 | Passa |  |
| nt-syntax-bnode-02 | Passa |  |
| nt-syntax-bnode-03 | Passa |  |
| nt-syntax-datatypes-01 | Passa |  |
| nt-syntax-datatypes-02 | Passa |  |
| nt-syntax-file-01 | Passa |  |
| nt-syntax-file-02 | Passa |  |
| nt-syntax-file-03 | Passa |  |
| nt-syntax-str-esc-01 | Passa |  |
| nt-syntax-str-esc-02 | Passa |  |
| nt-syntax-str-esc-03 | Passa |  |
| nt-syntax-string-01 | Passa |  |
| nt-syntax-string-02 | Passa |  |
| nt-syntax-string-03 | Passa |  |
| nt-syntax-subm-01 | Passa |  |
| nt-syntax-uri-01 | Passa |  |
| nt-syntax-uri-02 | Passa |  |
| nt-syntax-uri-03 | Passa |  |
| nt-syntax-uri-04 | Passa |  |

### Turtle

| Test | Status | Causa |
| --- | --- | --- |
| turtle-syntax-bad-numeric-escape-01 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-02 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-03 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-04 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-05 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-06 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-07 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-08 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-09 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-numeric-escape-10 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| turtle-syntax-bad-prefix-01 | In baseline | T3 Turtle/TriG accept undeclared prefixes (resolved to the default namespace) |
| turtle-syntax-bad-prefix-02 | In baseline | T3 Turtle/TriG accept undeclared prefixes (resolved to the default namespace) |
| turtle-syntax-bad-base-02 | In baseline | T4 Turtle/TriG accept @BASE in upper case |
| blankNodePropertyList\_containing\_collection | In baseline | T6 collections get extra rdf:type rdf:List triples |
| collection\_object | In baseline | T6 collections get extra rdf:type rdf:List triples |
| collection\_subject | In baseline | T6 collections get extra rdf:type rdf:List triples |
| first | In baseline | T6 collections get extra rdf:type rdf:List triples |
| last | In baseline | T6 collections get extra rdf:type rdf:List triples |
| nested\_collection | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-eval-lists-02 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-eval-lists-03 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-eval-lists-04 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-eval-lists-05 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-eval-lists-06 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| turtle-subm-08 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| prefix\_with\_non\_leading\_extras | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| prefix\_with\_PN\_CHARS\_BASE\_character\_boundaries | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| turtle-syntax-ns-dots | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| IRI-resolution-01 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| IRI-resolution-02 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| IRI-resolution-07 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| anonymous\_blank\_node\_object | Passa |  |
| anonymous\_blank\_node\_subject | Passa |  |
| bareword\_a\_predicate | Passa |  |
| bareword\_decimal | Passa |  |
| bareword\_double | Passa |  |
| bareword\_integer | Passa |  |
| blankNodePropertyList\_as\_object | Passa |  |
| blankNodePropertyList\_as\_object\_containing\_objectList | Passa |  |
| blankNodePropertyList\_as\_object\_containing\_objectList\_of\_two\_objects | Passa |  |
| blankNodePropertyList\_as\_subject | Passa |  |
| blankNodePropertyList\_with\_multiple\_triples | Passa |  |
| comment\_following\_localName | Passa |  |
| comment\_following\_PNAME\_NS | Passa |  |
| default\_namespace\_IRI | Passa |  |
| double\_lower\_case\_e | Passa |  |
| empty\_collection | Passa |  |
| HYPHEN\_MINUS\_in\_localName | Passa |  |
| IRI-resolution-08 | Passa |  |
| IRI\_subject | Passa |  |
| IRI\_with\_all\_punctuation | Passa |  |
| IRI\_with\_eight\_digit\_numeric\_escape | Passa |  |
| IRI\_with\_four\_digit\_numeric\_escape | Passa |  |
| IRIREF\_datatype | Passa |  |
| labeled\_blank\_node\_object | Passa |  |
| labeled\_blank\_node\_subject | Passa |  |
| labeled\_blank\_node\_with\_leading\_digit | Passa |  |
| labeled\_blank\_node\_with\_leading\_underscore | Passa |  |
| labeled\_blank\_node\_with\_non\_leading\_extras | Passa |  |
| labeled\_blank\_node\_with\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| langtagged\_LONG | Passa |  |
| langtagged\_LONG\_with\_subtag | Passa |  |
| langtagged\_non\_LONG | Passa |  |
| lantag\_with\_subtag | Passa |  |
| LITERAL1 | Passa |  |
| LITERAL1\_all\_controls | Passa |  |
| LITERAL1\_all\_punctuation | Passa |  |
| LITERAL1\_ascii\_boundaries | Passa |  |
| LITERAL1\_with\_UTF8\_boundaries | Passa |  |
| LITERAL2 | Passa |  |
| LITERAL2\_ascii\_boundaries | Passa |  |
| LITERAL2\_with\_UTF8\_boundaries | Passa |  |
| literal\_false | Passa |  |
| LITERAL\_LONG1 | Passa |  |
| LITERAL\_LONG1\_ascii\_boundaries | Passa |  |
| LITERAL\_LONG1\_with\_1\_squote | Passa |  |
| LITERAL\_LONG1\_with\_2\_squotes | Passa |  |
| LITERAL\_LONG1\_with\_UTF8\_boundaries | Passa |  |
| LITERAL\_LONG2 | Passa |  |
| LITERAL\_LONG2\_ascii\_boundaries | Passa |  |
| LITERAL\_LONG2\_with\_1\_squote | Passa |  |
| LITERAL\_LONG2\_with\_2\_squotes | Passa |  |
| LITERAL\_LONG2\_with\_REVERSE\_SOLIDUS | Passa |  |
| LITERAL\_LONG2\_with\_UTF8\_boundaries | Passa |  |
| literal\_true | Passa |  |
| literal\_with\_BACKSPACE | Passa |  |
| literal\_with\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_escaped\_BACKSPACE | Passa |  |
| literal\_with\_escaped\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_escaped\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_escaped\_FORM\_FEED | Passa |  |
| literal\_with\_escaped\_LINE\_FEED | Passa |  |
| literal\_with\_FORM\_FEED | Passa |  |
| literal\_with\_LINE\_FEED | Passa |  |
| literal\_with\_numeric\_escape4 | Passa |  |
| literal\_with\_numeric\_escape8 | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS | Passa |  |
| localName\_with\_assigned\_nfc\_bmp\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| localName\_with\_assigned\_nfc\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| localname\_with\_COLON | Passa |  |
| localName\_with\_leading\_digit | Passa |  |
| localName\_with\_leading\_underscore | Passa |  |
| localName\_with\_nfc\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| localName\_with\_non\_leading\_extras | Passa |  |
| negative\_numeric | Passa |  |
| nested\_blankNodePropertyLists | Passa |  |
| number\_sign\_following\_localName | Passa |  |
| number\_sign\_following\_PNAME\_NS | Passa |  |
| numeric\_with\_leading\_0 | Passa |  |
| objectList\_with\_two\_objects | Passa |  |
| old\_style\_base | Passa |  |
| old\_style\_prefix | Passa |  |
| percent\_escaped\_localName | Passa |  |
| positive\_numeric | Passa |  |
| predicateObjectList\_with\_blankNodePropertyList\_as\_object | Passa |  |
| predicateObjectList\_with\_two\_objectLists | Passa |  |
| prefix\_only\_IRI | Passa |  |
| prefix\_reassigned\_and\_used | Passa |  |
| prefixed\_IRI\_object | Passa |  |
| prefixed\_IRI\_predicate | Passa |  |
| prefixed\_name\_datatype | Passa |  |
| repeated\_semis\_at\_end | Passa |  |
| repeated\_semis\_not\_at\_end | Passa |  |
| reserved\_escaped\_localName | Passa |  |
| sole\_blankNodePropertyList | Passa |  |
| SPARQL\_style\_base | Passa |  |
| SPARQL\_style\_prefix | Passa |  |
| turtle-eval-lists-01 | Passa |  |
| turtle-eval-struct-01 | Passa |  |
| turtle-eval-struct-02 | Passa |  |
| turtle-subm-01 | Passa |  |
| turtle-subm-02 | Passa |  |
| turtle-subm-03 | Passa |  |
| turtle-subm-04 | Passa |  |
| turtle-subm-05 | Passa |  |
| turtle-subm-06 | Passa |  |
| turtle-subm-07 | Passa |  |
| turtle-subm-09 | Passa |  |
| turtle-subm-10 | Passa |  |
| turtle-subm-11 | Passa |  |
| turtle-subm-12 | Passa |  |
| turtle-subm-13 | Passa |  |
| turtle-subm-14 | Passa |  |
| turtle-subm-15 | Passa |  |
| turtle-subm-16 | Passa |  |
| turtle-subm-17 | Passa |  |
| turtle-subm-18 | Passa |  |
| turtle-subm-19 | Passa |  |
| turtle-subm-20 | Passa |  |
| turtle-subm-21 | Passa |  |
| turtle-subm-22 | Passa |  |
| turtle-subm-23 | Passa |  |
| turtle-subm-24 | Passa |  |
| turtle-subm-25 | Passa |  |
| turtle-subm-26 | Passa |  |
| turtle-subm-27 | Passa |  |
| turtle-syntax-bad-base-01 | Passa |  |
| turtle-syntax-bad-base-03 | Passa |  |
| turtle-syntax-bad-blank-label-dot-end | Passa |  |
| turtle-syntax-bad-bnode-01 | Passa |  |
| turtle-syntax-bad-bnode-02 | Passa |  |
| turtle-syntax-bad-esc-01 | Passa |  |
| turtle-syntax-bad-esc-02 | Passa |  |
| turtle-syntax-bad-esc-03 | Passa |  |
| turtle-syntax-bad-esc-04 | Passa |  |
| turtle-syntax-bad-kw-01 | Passa |  |
| turtle-syntax-bad-kw-02 | Passa |  |
| turtle-syntax-bad-kw-03 | Passa |  |
| turtle-syntax-bad-kw-04 | Passa |  |
| turtle-syntax-bad-kw-05 | Passa |  |
| turtle-syntax-bad-lang-01 | Passa |  |
| turtle-syntax-bad-LITERAL2\_with\_langtag\_and\_datatype (turtle-syntax-bad-num-05) | Passa |  |
| turtle-syntax-bad-ln-dash-start | Passa |  |
| turtle-syntax-bad-ln-escape | Passa |  |
| turtle-syntax-bad-ln-escape-start | Passa |  |
| turtle-syntax-bad-missing-ns-dot-end | Passa |  |
| turtle-syntax-bad-missing-ns-dot-start | Passa |  |
| turtle-syntax-bad-n3-extras-01 | Passa |  |
| turtle-syntax-bad-n3-extras-02 | Passa |  |
| turtle-syntax-bad-n3-extras-03 | Passa |  |
| turtle-syntax-bad-n3-extras-04 | Passa |  |
| turtle-syntax-bad-n3-extras-05 | Passa |  |
| turtle-syntax-bad-n3-extras-06 | Passa |  |
| turtle-syntax-bad-n3-extras-07 | Passa |  |
| turtle-syntax-bad-n3-extras-08 | Passa |  |
| turtle-syntax-bad-n3-extras-09 | Passa |  |
| turtle-syntax-bad-n3-extras-10 | Passa |  |
| turtle-syntax-bad-n3-extras-11 | Passa |  |
| turtle-syntax-bad-n3-extras-12 | Passa |  |
| turtle-syntax-bad-n3-extras-13 | Passa |  |
| turtle-syntax-bad-ns-dot-end | Passa |  |
| turtle-syntax-bad-ns-dot-start | Passa |  |
| turtle-syntax-bad-num-01 | Passa |  |
| turtle-syntax-bad-num-02 | Passa |  |
| turtle-syntax-bad-num-03 | Passa |  |
| turtle-syntax-bad-num-04 | Passa |  |
| turtle-syntax-bad-num-05 | Passa |  |
| turtle-syntax-bad-number-dot-in-anon | Passa |  |
| turtle-syntax-bad-pname-01 | Passa |  |
| turtle-syntax-bad-pname-02 | Passa |  |
| turtle-syntax-bad-pname-03 | Passa |  |
| turtle-syntax-bad-prefix-03 | Passa |  |
| turtle-syntax-bad-prefix-04 | Passa |  |
| turtle-syntax-bad-prefix-05 | Passa |  |
| turtle-syntax-bad-string-01 | Passa |  |
| turtle-syntax-bad-string-02 | Passa |  |
| turtle-syntax-bad-string-03 | Passa |  |
| turtle-syntax-bad-string-04 | Passa |  |
| turtle-syntax-bad-string-05 | Passa |  |
| turtle-syntax-bad-string-06 | Passa |  |
| turtle-syntax-bad-string-07 | Passa |  |
| turtle-syntax-bad-struct-01 | Passa |  |
| turtle-syntax-bad-struct-02 | Passa |  |
| turtle-syntax-bad-struct-03 | Passa |  |
| turtle-syntax-bad-struct-04 | Passa |  |
| turtle-syntax-bad-struct-05 | Passa |  |
| turtle-syntax-bad-struct-06 | Passa |  |
| turtle-syntax-bad-struct-07 | Passa |  |
| turtle-syntax-bad-struct-08 | Passa |  |
| turtle-syntax-bad-struct-09 | Passa |  |
| turtle-syntax-bad-struct-10 | Passa |  |
| turtle-syntax-bad-struct-11 | Passa |  |
| turtle-syntax-bad-struct-12 | Passa |  |
| turtle-syntax-bad-struct-13 | Passa |  |
| turtle-syntax-bad-struct-14 | Passa |  |
| turtle-syntax-bad-struct-15 | Passa |  |
| turtle-syntax-bad-struct-16 | Passa |  |
| turtle-syntax-bad-struct-17 | Passa |  |
| turtle-syntax-bad-uri-01 | Passa |  |
| turtle-syntax-bad-uri-02 | Passa |  |
| turtle-syntax-bad-uri-03 | Passa |  |
| turtle-syntax-bad-uri-04 | Passa |  |
| turtle-syntax-bad-uri-05 | Passa |  |
| turtle-syntax-bad-uri-escape-01 | Passa |  |
| turtle-syntax-bad-uri-escape-02 | Passa |  |
| turtle-syntax-bad-uri-escape-03 | Passa |  |
| turtle-syntax-bad-uri-escape-04 | Passa |  |
| turtle-syntax-base-01 | Passa |  |
| turtle-syntax-base-02 | Passa |  |
| turtle-syntax-base-03 | Passa |  |
| turtle-syntax-base-04 | Passa |  |
| turtle-syntax-blank-label | Passa |  |
| turtle-syntax-bnode-01 | Passa |  |
| turtle-syntax-bnode-02 | Passa |  |
| turtle-syntax-bnode-03 | Passa |  |
| turtle-syntax-bnode-04 | Passa |  |
| turtle-syntax-bnode-05 | Passa |  |
| turtle-syntax-bnode-06 | Passa |  |
| turtle-syntax-bnode-07 | Passa |  |
| turtle-syntax-bnode-08 | Passa |  |
| turtle-syntax-bnode-09 | Passa |  |
| turtle-syntax-bnode-10 | Passa |  |
| turtle-syntax-datatypes-01 | Passa |  |
| turtle-syntax-datatypes-02 | Passa |  |
| turtle-syntax-file-01 | Passa |  |
| turtle-syntax-file-02 | Passa |  |
| turtle-syntax-file-03 | Passa |  |
| turtle-syntax-kw-01 | Passa |  |
| turtle-syntax-kw-02 | Passa |  |
| turtle-syntax-kw-03 | Passa |  |
| turtle-syntax-ln-colons | Passa |  |
| turtle-syntax-ln-dots | Passa |  |
| turtle-syntax-number-01 | Passa |  |
| turtle-syntax-number-02 | Passa |  |
| turtle-syntax-number-03 | Passa |  |
| turtle-syntax-number-04 | Passa |  |
| turtle-syntax-number-05 | Passa |  |
| turtle-syntax-number-06 | Passa |  |
| turtle-syntax-number-07 | Passa |  |
| turtle-syntax-number-08 | Passa |  |
| turtle-syntax-number-09 | Passa |  |
| turtle-syntax-number-10 | Passa |  |
| turtle-syntax-number-11 | Passa |  |
| turtle-syntax-number-12 | Passa |  |
| turtle-syntax-number-13 | Passa |  |
| turtle-syntax-pname-esc-01 | Passa |  |
| turtle-syntax-pname-esc-02 | Passa |  |
| turtle-syntax-pname-esc-03 | Passa |  |
| turtle-syntax-prefix-01 | Passa |  |
| turtle-syntax-prefix-02 | Passa |  |
| turtle-syntax-prefix-03 | Passa |  |
| turtle-syntax-prefix-04 | Passa |  |
| turtle-syntax-prefix-05 | Passa |  |
| turtle-syntax-prefix-06 | Passa |  |
| turtle-syntax-prefix-07 | Passa |  |
| turtle-syntax-prefix-08 | Passa |  |
| turtle-syntax-prefix-09 | Passa |  |
| turtle-syntax-str-esc-01 | Passa |  |
| turtle-syntax-str-esc-02 | Passa |  |
| turtle-syntax-str-esc-03 | Passa |  |
| turtle-syntax-string-01 | Passa |  |
| turtle-syntax-string-02 | Passa |  |
| turtle-syntax-string-03 | Passa |  |
| turtle-syntax-string-04 | Passa |  |
| turtle-syntax-string-05 | Passa |  |
| turtle-syntax-string-06 | Passa |  |
| turtle-syntax-string-07 | Passa |  |
| turtle-syntax-string-08 | Passa |  |
| turtle-syntax-string-09 | Passa |  |
| turtle-syntax-string-10 | Passa |  |
| turtle-syntax-string-11 | Passa |  |
| turtle-syntax-struct-01 | Passa |  |
| turtle-syntax-struct-02 | Passa |  |
| turtle-syntax-struct-03 | Passa |  |
| turtle-syntax-struct-04 | Passa |  |
| turtle-syntax-struct-05 | Passa |  |
| turtle-syntax-uri-01 | Passa |  |
| turtle-syntax-uri-02 | Passa |  |
| turtle-syntax-uri-03 | Passa |  |
| turtle-syntax-uri-04 | Passa |  |
| two\_LITERAL\_LONG2s | Passa |  |
| underscore\_in\_localName | Passa |  |

### TriG

| Test | Status | Causa |
| --- | --- | --- |
| alternating\_bnode\_graphs | In baseline | S1 blank node graph names are refused |
| anonymous\_blank\_node\_graph | In baseline | S1 blank node graph names are refused |
| labeled\_blank\_node\_graph | In baseline | S1 blank node graph names are refused |
| trig-kw-graph-06 | In baseline | S1 blank node graph names are refused |
| alternating\_iri\_graphs | In baseline | S2 TriG puts default graph triples in a named graph |
| default\_namespace\_IRI | In baseline | S2 TriG puts default graph triples in a named graph |
| IRI-resolution-08 | In baseline | S2 TriG puts default graph triples in a named graph |
| langtagged\_LONG\_with\_subtag | In baseline | S2 TriG puts default graph triples in a named graph |
| LITERAL\_LONG2\_with\_REVERSE\_SOLIDUS | In baseline | S2 TriG puts default graph triples in a named graph |
| localName\_with\_non\_leading\_extras | In baseline | S2 TriG puts default graph triples in a named graph |
| old\_style\_base | In baseline | S2 TriG puts default graph triples in a named graph |
| SPARQL\_style\_base | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-01 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-02 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-03 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-04 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-05 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-06 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-07 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-09 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-13 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-14 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-15 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-16 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-17 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-18 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-19 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-20 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-21 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-22 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-23 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-24 | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-subm-27 | In baseline | S2 TriG puts default graph triples in a named graph |
| two\_LITERAL\_LONG2s | In baseline | S2 TriG puts default graph triples in a named graph |
| trig-syntax-bad-numeric-escape-01 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-02 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-03 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-04 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-05 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-06 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-07 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-08 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-09 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-numeric-escape-10 | In baseline | T1 Turtle/TriG accept lone surrogate escapes |
| trig-syntax-bad-prefix-01 | In baseline | T3 Turtle/TriG accept undeclared prefixes (resolved to the default namespace) |
| trig-syntax-bad-prefix-02 | In baseline | T3 Turtle/TriG accept undeclared prefixes (resolved to the default namespace) |
| trig-syntax-bad-base-02 | In baseline | T4 Turtle/TriG accept @BASE in upper case |
| trig-turtle-bad-01 | In baseline | T5 TriG accepts other invalid documents |
| blankNodePropertyList\_containing\_collection | In baseline | T6 collections get extra rdf:type rdf:List triples |
| collection\_object | In baseline | T6 collections get extra rdf:type rdf:List triples |
| collection\_subject | In baseline | T6 collections get extra rdf:type rdf:List triples |
| first | In baseline | T6 collections get extra rdf:type rdf:List triples |
| last | In baseline | T6 collections get extra rdf:type rdf:List triples |
| nested\_collection | In baseline | T6 collections get extra rdf:type rdf:List triples |
| trig-subm-08 | In baseline | T6 collections get extra rdf:type rdf:List triples |
| prefix\_with\_non\_leading\_extras | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| prefix\_with\_PN\_CHARS\_BASE\_character\_boundaries | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| trig-syntax-ns-dots | In baseline | T7 prefix names with dots or non-ASCII letters are refused |
| IRI-resolution-01 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| IRI-resolution-02 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| IRI-resolution-07 | In baseline | T8 relative IRI resolution (RFC 3986) fails |
| trig-syntax-minimal-whitespace-01 | In baseline | T9 TriG refuses statements without whitespace between terms |
| anonymous\_blank\_node\_object | Passa |  |
| anonymous\_blank\_node\_subject | Passa |  |
| bareword\_a\_predicate | Passa |  |
| bareword\_decimal | Passa |  |
| bareword\_double | Passa |  |
| bareword\_integer | Passa |  |
| blankNodePropertyList\_as\_object | Passa |  |
| blankNodePropertyList\_as\_object\_containing\_objectList | Passa |  |
| blankNodePropertyList\_as\_object\_containing\_objectList\_of\_two\_objects | Passa |  |
| blankNodePropertyList\_as\_subject | Passa |  |
| blankNodePropertyList\_with\_multiple\_triples | Passa |  |
| comment\_following\_localName | Passa |  |
| comment\_following\_PNAME\_NS | Passa |  |
| double\_lower\_case\_e | Passa |  |
| empty\_collection | Passa |  |
| HYPHEN\_MINUS\_in\_localName | Passa |  |
| IRI\_subject | Passa |  |
| IRI\_with\_all\_punctuation | Passa |  |
| IRI\_with\_eight\_digit\_numeric\_escape | Passa |  |
| IRI\_with\_four\_digit\_numeric\_escape | Passa |  |
| IRIREF\_datatype | Passa |  |
| labeled\_blank\_node\_object | Passa |  |
| labeled\_blank\_node\_subject | Passa |  |
| labeled\_blank\_node\_with\_leading\_digit | Passa |  |
| labeled\_blank\_node\_with\_leading\_underscore | Passa |  |
| labeled\_blank\_node\_with\_non\_leading\_extras | Passa |  |
| labeled\_blank\_node\_with\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| langtagged\_LONG | Passa |  |
| langtagged\_non\_LONG | Passa |  |
| lantag\_with\_subtag | Passa |  |
| LITERAL1 | Passa |  |
| LITERAL1\_all\_controls | Passa |  |
| LITERAL1\_all\_punctuation | Passa |  |
| LITERAL1\_ascii\_boundaries | Passa |  |
| LITERAL1\_with\_UTF8\_boundaries | Passa |  |
| LITERAL2 | Passa |  |
| LITERAL2\_ascii\_boundaries | Passa |  |
| LITERAL2\_with\_UTF8\_boundaries | Passa |  |
| literal\_false | Passa |  |
| LITERAL\_LONG1 | Passa |  |
| LITERAL\_LONG1\_ascii\_boundaries | Passa |  |
| LITERAL\_LONG1\_with\_1\_squote | Passa |  |
| LITERAL\_LONG1\_with\_2\_squotes | Passa |  |
| LITERAL\_LONG1\_with\_UTF8\_boundaries | Passa |  |
| LITERAL\_LONG2 | Passa |  |
| LITERAL\_LONG2\_ascii\_boundaries | Passa |  |
| LITERAL\_LONG2\_with\_1\_squote | Passa |  |
| LITERAL\_LONG2\_with\_2\_squotes | Passa |  |
| LITERAL\_LONG2\_with\_UTF8\_boundaries | Passa |  |
| literal\_true | Passa |  |
| literal\_with\_BACKSPACE | Passa |  |
| literal\_with\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_escaped\_BACKSPACE | Passa |  |
| literal\_with\_escaped\_CARRIAGE\_RETURN | Passa |  |
| literal\_with\_escaped\_CHARACTER\_TABULATION | Passa |  |
| literal\_with\_escaped\_FORM\_FEED | Passa |  |
| literal\_with\_escaped\_LINE\_FEED | Passa |  |
| literal\_with\_FORM\_FEED | Passa |  |
| literal\_with\_LINE\_FEED | Passa |  |
| literal\_with\_numeric\_escape4 | Passa |  |
| literal\_with\_numeric\_escape8 | Passa |  |
| literal\_with\_REVERSE\_SOLIDUS | Passa |  |
| localName\_with\_assigned\_nfc\_bmp\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| localName\_with\_assigned\_nfc\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| localname\_with\_COLON | Passa |  |
| localName\_with\_leading\_digit | Passa |  |
| localName\_with\_leading\_underscore | Passa |  |
| localName\_with\_nfc\_PN\_CHARS\_BASE\_character\_boundaries | Passa |  |
| negative\_numeric | Passa |  |
| nested\_blankNodePropertyLists | Passa |  |
| number\_sign\_following\_localName | Passa |  |
| number\_sign\_following\_PNAME\_NS | Passa |  |
| numeric\_with\_leading\_0 | Passa |  |
| objectList\_with\_two\_objects | Passa |  |
| old\_style\_prefix | Passa |  |
| percent\_escaped\_localName | Passa |  |
| positive\_numeric | Passa |  |
| predicateObjectList\_with\_blankNodePropertyList\_as\_object | Passa |  |
| predicateObjectList\_with\_two\_objectLists | Passa |  |
| prefix\_only\_IRI | Passa |  |
| prefix\_reassigned\_and\_used | Passa |  |
| prefixed\_IRI\_object | Passa |  |
| prefixed\_IRI\_predicate | Passa |  |
| prefixed\_name\_datatype | Passa |  |
| repeated\_semis\_at\_end | Passa |  |
| repeated\_semis\_not\_at\_end | Passa |  |
| reserved\_escaped\_localName | Passa |  |
| sole\_blankNodePropertyList | Passa |  |
| SPARQL\_style\_prefix | Passa |  |
| trig-bnodeplist-graph-01 (trig-bnodeplist-graph-bad-01) | Passa |  |
| trig-collection-graph-01 (trig-collection-graph-bad-01) | Passa |  |
| trig-collection-graph-02 (trig-collection-graph-bad-02) | Passa |  |
| trig-eval-struct-01 | Passa |  |
| trig-eval-struct-02 | Passa |  |
| trig-graph-bad-01 | Passa |  |
| trig-graph-bad-02 | Passa |  |
| trig-graph-bad-03 | Passa |  |
| trig-graph-bad-04 | Passa |  |
| trig-graph-bad-05 | Passa |  |
| trig-graph-bad-06 | Passa |  |
| trig-graph-bad-07 | Passa |  |
| trig-graph-bad-08 | Passa |  |
| trig-graph-bad-09 | Passa |  |
| trig-graph-bad-10 | Passa |  |
| trig-graph-bad-11 | Passa |  |
| trig-kw-graph-01 | Passa |  |
| trig-kw-graph-02 | Passa |  |
| trig-kw-graph-03 | Passa |  |
| trig-kw-graph-04 | Passa |  |
| trig-kw-graph-05 | Passa |  |
| trig-kw-graph-07 | Passa |  |
| trig-kw-graph-08 | Passa |  |
| trig-kw-graph-09 | Passa |  |
| trig-kw-graph-10 | Passa |  |
| trig-kw-graph-11 | Passa |  |
| trig-subm-10 | Passa |  |
| trig-subm-11 | Passa |  |
| trig-subm-12 | Passa |  |
| trig-subm-25 | Passa |  |
| trig-subm-26 | Passa |  |
| trig-syntax-bad-base-01 | Passa |  |
| trig-syntax-bad-base-03 | Passa |  |
| trig-syntax-bad-base-04 | Passa |  |
| trig-syntax-bad-base-05 | Passa |  |
| trig-syntax-bad-blank-label-dot-end | Passa |  |
| trig-syntax-bad-bnode-01 | Passa |  |
| trig-syntax-bad-bnode-02 | Passa |  |
| trig-syntax-bad-esc-01 | Passa |  |
| trig-syntax-bad-esc-02 | Passa |  |
| trig-syntax-bad-esc-03 | Passa |  |
| trig-syntax-bad-esc-04 | Passa |  |
| trig-syntax-bad-kw-01 | Passa |  |
| trig-syntax-bad-kw-02 | Passa |  |
| trig-syntax-bad-kw-03 | Passa |  |
| trig-syntax-bad-kw-04 | Passa |  |
| trig-syntax-bad-kw-05 | Passa |  |
| trig-syntax-bad-lang-01 | Passa |  |
| trig-syntax-bad-list-01 | Passa |  |
| trig-syntax-bad-list-02 | Passa |  |
| trig-syntax-bad-list-03 | Passa |  |
| trig-syntax-bad-list-04 | Passa |  |
| trig-syntax-bad-LITERAL2\_with\_langtag\_and\_datatype (trig-syntax-bad-num-05) | Passa |  |
| trig-syntax-bad-ln-dash-start | Passa |  |
| trig-syntax-bad-ln-escape | Passa |  |
| trig-syntax-bad-ln-escape-start | Passa |  |
| trig-syntax-bad-missing-ns-dot-end | Passa |  |
| trig-syntax-bad-missing-ns-dot-start | Passa |  |
| trig-syntax-bad-n3-extras-01 | Passa |  |
| trig-syntax-bad-n3-extras-02 | Passa |  |
| trig-syntax-bad-n3-extras-03 | Passa |  |
| trig-syntax-bad-n3-extras-04 | Passa |  |
| trig-syntax-bad-n3-extras-05 | Passa |  |
| trig-syntax-bad-n3-extras-06 | Passa |  |
| trig-syntax-bad-n3-extras-07 | Passa |  |
| trig-syntax-bad-n3-extras-08 | Passa |  |
| trig-syntax-bad-n3-extras-09 | Passa |  |
| trig-syntax-bad-n3-extras-10 | Passa |  |
| trig-syntax-bad-n3-extras-11 | Passa |  |
| trig-syntax-bad-n3-extras-12 | Passa |  |
| trig-syntax-bad-n3-extras-13 | Passa |  |
| trig-syntax-bad-ns-dot-end | Passa |  |
| trig-syntax-bad-ns-dot-start | Passa |  |
| trig-syntax-bad-num-01 | Passa |  |
| trig-syntax-bad-num-02 | Passa |  |
| trig-syntax-bad-num-03 | Passa |  |
| trig-syntax-bad-num-04 | Passa |  |
| trig-syntax-bad-num-05 | Passa |  |
| trig-syntax-bad-number-dot-in-anon | Passa |  |
| trig-syntax-bad-pname-01 | Passa |  |
| trig-syntax-bad-pname-02 | Passa |  |
| trig-syntax-bad-pname-03 | Passa |  |
| trig-syntax-bad-prefix-03 | Passa |  |
| trig-syntax-bad-prefix-04 | Passa |  |
| trig-syntax-bad-prefix-05 | Passa |  |
| trig-syntax-bad-prefix-06 | Passa |  |
| trig-syntax-bad-prefix-07 | Passa |  |
| trig-syntax-bad-string-01 | Passa |  |
| trig-syntax-bad-string-02 | Passa |  |
| trig-syntax-bad-string-03 | Passa |  |
| trig-syntax-bad-string-04 | Passa |  |
| trig-syntax-bad-string-05 | Passa |  |
| trig-syntax-bad-string-06 | Passa |  |
| trig-syntax-bad-string-07 | Passa |  |
| trig-syntax-bad-struct-02 | Passa |  |
| trig-syntax-bad-struct-03 | Passa |  |
| trig-syntax-bad-struct-04 | Passa |  |
| trig-syntax-bad-struct-05 | Passa |  |
| trig-syntax-bad-struct-06 | Passa |  |
| trig-syntax-bad-struct-07 | Passa |  |
| trig-syntax-bad-struct-09 | Passa |  |
| trig-syntax-bad-struct-10 | Passa |  |
| trig-syntax-bad-struct-12 | Passa |  |
| trig-syntax-bad-struct-13 | Passa |  |
| trig-syntax-bad-struct-14 | Passa |  |
| trig-syntax-bad-struct-15 | Passa |  |
| trig-syntax-bad-struct-16 | Passa |  |
| trig-syntax-bad-struct-17 | Passa |  |
| trig-syntax-bad-uri-01 | Passa |  |
| trig-syntax-bad-uri-02 | Passa |  |
| trig-syntax-bad-uri-03 | Passa |  |
| trig-syntax-bad-uri-04 | Passa |  |
| trig-syntax-bad-uri-05 | Passa |  |
| trig-syntax-bad-uri-escape-01 | Passa |  |
| trig-syntax-bad-uri-escape-02 | Passa |  |
| trig-syntax-bad-uri-escape-03 | Passa |  |
| trig-syntax-bad-uri-escape-04 | Passa |  |
| trig-syntax-base-01 | Passa |  |
| trig-syntax-base-02 | Passa |  |
| trig-syntax-base-03 | Passa |  |
| trig-syntax-base-04 | Passa |  |
| trig-syntax-blank-label | Passa |  |
| trig-syntax-bnode-01 | Passa |  |
| trig-syntax-bnode-02 | Passa |  |
| trig-syntax-bnode-03 | Passa |  |
| trig-syntax-bnode-04 | Passa |  |
| trig-syntax-bnode-05 | Passa |  |
| trig-syntax-bnode-06 | Passa |  |
| trig-syntax-bnode-07 | Passa |  |
| trig-syntax-bnode-08 | Passa |  |
| trig-syntax-bnode-09 | Passa |  |
| trig-syntax-bnode-10 | Passa |  |
| trig-syntax-datatypes-01 | Passa |  |
| trig-syntax-datatypes-02 | Passa |  |
| trig-syntax-file-01 | Passa |  |
| trig-syntax-file-02 | Passa |  |
| trig-syntax-file-03 | Passa |  |
| trig-syntax-kw-01 | Passa |  |
| trig-syntax-kw-02 | Passa |  |
| trig-syntax-kw-03 | Passa |  |
| trig-syntax-lists-01 | Passa |  |
| trig-syntax-lists-02 | Passa |  |
| trig-syntax-lists-03 | Passa |  |
| trig-syntax-lists-04 | Passa |  |
| trig-syntax-lists-05 | Passa |  |
| trig-syntax-ln-colons | Passa |  |
| trig-syntax-ln-dots | Passa |  |
| trig-syntax-number-01 | Passa |  |
| trig-syntax-number-02 | Passa |  |
| trig-syntax-number-03 | Passa |  |
| trig-syntax-number-04 | Passa |  |
| trig-syntax-number-05 | Passa |  |
| trig-syntax-number-06 | Passa |  |
| trig-syntax-number-07 | Passa |  |
| trig-syntax-number-08 | Passa |  |
| trig-syntax-number-09 | Passa |  |
| trig-syntax-number-10 | Passa |  |
| trig-syntax-number-11 | Passa |  |
| trig-syntax-number-12 | Passa |  |
| trig-syntax-number-13 | Passa |  |
| trig-syntax-pname-esc-01 | Passa |  |
| trig-syntax-pname-esc-02 | Passa |  |
| trig-syntax-pname-esc-03 | Passa |  |
| trig-syntax-prefix-01 | Passa |  |
| trig-syntax-prefix-02 | Passa |  |
| trig-syntax-prefix-03 | Passa |  |
| trig-syntax-prefix-04 | Passa |  |
| trig-syntax-prefix-05 | Passa |  |
| trig-syntax-prefix-06 | Passa |  |
| trig-syntax-prefix-07 | Passa |  |
| trig-syntax-prefix-08 | Passa |  |
| trig-syntax-prefix-09 | Passa |  |
| trig-syntax-str-esc-01 | Passa |  |
| trig-syntax-str-esc-02 | Passa |  |
| trig-syntax-str-esc-03 | Passa |  |
| trig-syntax-string-01 | Passa |  |
| trig-syntax-string-02 | Passa |  |
| trig-syntax-string-03 | Passa |  |
| trig-syntax-string-04 | Passa |  |
| trig-syntax-string-05 | Passa |  |
| trig-syntax-string-06 | Passa |  |
| trig-syntax-string-07 | Passa |  |
| trig-syntax-string-08 | Passa |  |
| trig-syntax-string-09 | Passa |  |
| trig-syntax-string-10 | Passa |  |
| trig-syntax-string-11 | Passa |  |
| trig-syntax-struct-01 | Passa |  |
| trig-syntax-struct-02 | Passa |  |
| trig-syntax-struct-03 | Passa |  |
| trig-syntax-struct-04 | Passa |  |
| trig-syntax-struct-05 | Passa |  |
| trig-syntax-struct-06 | Passa |  |
| trig-syntax-struct-07 | Passa |  |
| trig-syntax-uri-01 | Passa |  |
| trig-syntax-uri-02 | Passa |  |
| trig-syntax-uri-03 | Passa |  |
| trig-syntax-uri-04 | Passa |  |
| trig-turtle-01 | Passa |  |
| trig-turtle-02 | Passa |  |
| trig-turtle-03 | Passa |  |
| trig-turtle-04 | Passa |  |
| trig-turtle-05 | Passa |  |
| trig-turtle-06 | Passa |  |
| trig-turtle-bad-02 | Passa |  |
| underscore\_in\_localName | Passa |  |

### RDF/XML

| Test | Status | Causa |
| --- | --- | --- |
| rdf-containers-syntax-vs-schema-error001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdf-containers-syntax-vs-schema-error002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-abouteach-error001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-abouteach-error002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-difference-between-ID-and-about-error1 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-empty-property-elements-error001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-empty-property-elements-error002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error004 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error005 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error006 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-id-error007 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-003 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-004 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-005 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-006 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-007 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-008 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-009 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-010 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-011 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-012 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-013 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-014 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-015 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-016 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-017 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-018 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-019 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-rdf-names-use-error-020 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error001 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error002 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error003 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error004 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error005 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| rdfms-syntax-incomplete-error006 | In baseline | X1 RDF/XML accepts forbidden rdf: names and rdf:ID misuse |
| xmlbase-test002 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test003 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test004 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test006 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test007 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test009 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test010 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test013 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| xmlbase-test014 | In baseline | X2 RDF/XML xml:base resolution is wrong |
| rdfms-empty-property-elements-test005 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| rdfms-empty-property-elements-test006 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| rdfms-empty-property-elements-test011 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| rdfms-empty-property-elements-test012 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| rdfms-not-id-and-resource-attr-test001 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| rdfms-reification-required-test002 | In baseline | X3 RDF/XML rdf:ID on property elements (reification) unsupported |
| datatypes-test002 | In baseline | X4 RDF/XML refuses ill-typed literals (legal in RDF) |
| rdf-containers-syntax-vs-schema-test004 | In baseline | X4 RDF/XML refuses ill-typed literals (legal in RDF) |
| rdf-charmod-literals-test001 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-containers-syntax-vs-schema-test001 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-containers-syntax-vs-schema-test002 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-containers-syntax-vs-schema-test003 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-containers-syntax-vs-schema-test007 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-containers-syntax-vs-schema-test008 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-element-not-mandatory-test001 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-ns-prefix-confusion-test0011 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-ns-prefix-confusion-test0012 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-ns-prefix-confusion-test0013 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdf-ns-prefix-confusion-test0014 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-empty-property-elements-test002 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-empty-property-elements-test008 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-empty-property-elements-test013 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-empty-property-elements-test014 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-empty-property-elements-test015 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-identity-anon-resources-test004 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-not-id-and-resource-attr-test002 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-not-id-and-resource-attr-test004 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-not-id-and-resource-attr-test005 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-rdf-names-use-test-031 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-seq-representation-test001 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-seq-representation-test002 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| rdfms-syntax-incomplete-test004 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| xml-canon-test001 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| xml-canon-test002 | In baseline | X5 RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) |
| amp-in-url-test001 | Passa |  |
| datatypes-test001 | Passa |  |
| rdf-charmod-uris-test001 | Passa |  |
| rdf-charmod-uris-test002 | Passa |  |
| rdf-containers-syntax-vs-schema-test006 | Passa |  |
| rdf-node-element-test001 | Passa |  |
| rdf-ns-prefix-confusion-test0001 | Passa |  |
| rdf-ns-prefix-confusion-test0003 | Passa |  |
| rdf-ns-prefix-confusion-test0004 | Passa |  |
| rdf-ns-prefix-confusion-test0005 | Passa |  |
| rdf-ns-prefix-confusion-test0006 | Passa |  |
| rdf-ns-prefix-confusion-test0009 | Passa |  |
| rdf-ns-prefix-confusion-test0010 | Passa |  |
| rdfms-difference-between-ID-and-about-test1 | Passa |  |
| rdfms-difference-between-ID-and-about-test2 | Passa |  |
| rdfms-difference-between-ID-and-about-test3 | Passa |  |
| rdfms-duplicate-member-props-test001 | Passa |  |
| rdfms-empty-property-elements-test001 | Passa |  |
| rdfms-empty-property-elements-test004 | Passa |  |
| rdfms-empty-property-elements-test007 | Passa |  |
| rdfms-empty-property-elements-test010 | Passa |  |
| rdfms-empty-property-elements-test016 | Passa |  |
| rdfms-empty-property-elements-test017 | Passa |  |
| rdfms-identity-anon-resources-test001 | Passa |  |
| rdfms-identity-anon-resources-test002 | Passa |  |
| rdfms-identity-anon-resources-test003 | Passa |  |
| rdfms-identity-anon-resources-test005 | Passa |  |
| rdfms-para196-test001 | Passa |  |
| rdfms-rdf-id-error003 | Passa |  |
| rdfms-rdf-names-use-test-001 | Passa |  |
| rdfms-rdf-names-use-test-002 | Passa |  |
| rdfms-rdf-names-use-test-003 | Passa |  |
| rdfms-rdf-names-use-test-004 | Passa |  |
| rdfms-rdf-names-use-test-005 | Passa |  |
| rdfms-rdf-names-use-test-006 | Passa |  |
| rdfms-rdf-names-use-test-007 | Passa |  |
| rdfms-rdf-names-use-test-008 | Passa |  |
| rdfms-rdf-names-use-test-009 | Passa |  |
| rdfms-rdf-names-use-test-010 | Passa |  |
| rdfms-rdf-names-use-test-011 | Passa |  |
| rdfms-rdf-names-use-test-012 | Passa |  |
| rdfms-rdf-names-use-test-013 | Passa |  |
| rdfms-rdf-names-use-test-014 | Passa |  |
| rdfms-rdf-names-use-test-015 | Passa |  |
| rdfms-rdf-names-use-test-016 | Passa |  |
| rdfms-rdf-names-use-test-017 | Passa |  |
| rdfms-rdf-names-use-test-018 | Passa |  |
| rdfms-rdf-names-use-test-019 | Passa |  |
| rdfms-rdf-names-use-test-020 | Passa |  |
| rdfms-rdf-names-use-test-021 | Passa |  |
| rdfms-rdf-names-use-test-022 | Passa |  |
| rdfms-rdf-names-use-test-023 | Passa |  |
| rdfms-rdf-names-use-test-024 | Passa |  |
| rdfms-rdf-names-use-test-025 | Passa |  |
| rdfms-rdf-names-use-test-026 | Passa |  |
| rdfms-rdf-names-use-test-027 | Passa |  |
| rdfms-rdf-names-use-test-028 | Passa |  |
| rdfms-rdf-names-use-test-029 | Passa |  |
| rdfms-rdf-names-use-test-030 | Passa |  |
| rdfms-rdf-names-use-test-032 | Passa |  |
| rdfms-rdf-names-use-test-033 | Passa |  |
| rdfms-rdf-names-use-test-034 | Passa |  |
| rdfms-rdf-names-use-test-035 | Passa |  |
| rdfms-rdf-names-use-test-036 | Passa |  |
| rdfms-rdf-names-use-test-037 | Passa |  |
| rdfms-rdf-names-use-warn-001 | Passa |  |
| rdfms-rdf-names-use-warn-002 | Passa |  |
| rdfms-rdf-names-use-warn-003 | Passa |  |
| rdfms-reification-required-test001 | Passa |  |
| rdfms-syntax-incomplete-test001 | Passa |  |
| rdfms-syntax-incomplete-test002 | Passa |  |
| rdfms-syntax-incomplete-test003 | Passa |  |
| rdfms-uri-substructure-test001 | Passa |  |
| rdfms-xmllang-test003 | Passa |  |
| rdfms-xmllang-test004 | Passa |  |
| rdfms-xmllang-test005 | Passa |  |
| rdfms-xmllang-test006 | Passa |  |
| rdfs-domain-and-range-test001 | Passa |  |
| rdfs-domain-and-range-test002 | Passa |  |
| unrecognised-xml-attributes-test001 | Passa |  |
| unrecognised-xml-attributes-test002 | Passa |  |
| xmlbase-test001 | Passa |  |
| xmlbase-test008 | Passa |  |
| xmlbase-test011 | Passa |  |

## SPARQL 1.1

Su 524 test SPARQL 1.1, RDFSharp ne passa 385 (73%) e 139 sono in baseline. Esecuzione del 3 dicembre 2026 su `v4.1`, suite w3c/rdf-tests al commit c68f2340. Dei 139, 41 non dipendono dal motore: 23 usano FROM, WITH o USING, rifiutati per scelta di progetto, 14 hanno risultati in formati senza lettore o writer e 4 cadono sul lettore SRX. Restano fuori dal runner service, protocol, graph-store-protocol, service-description ed entailment, che misurano server HTTP, endpoint remoti o reasoner.

| Cartella | Tipo | Test | Passano | In baseline |
| --- | --- | --- | --- | --- |
| aggregates | Query | 47 | 25 | 22 |
| bind | Query | 10 | 10 | 0 |
| bindings | Query | 30 | 21 | 9 |
| cast | Query | 6 | 0 | 6 |
| construct | Query | 7 | 5 | 2 |
| csv-tsv-res | Query | 7 | 0 | 7 |
| exists | Query | 6 | 5 | 1 |
| functions | Query | 76 | 49 | 27 |
| grouping | Query | 6 | 3 | 3 |
| json-res | Query | 4 | 0 | 4 |
| negation | Query | 12 | 8 | 4 |
| project-expression | Query | 7 | 6 | 1 |
| property-path | Query | 33 | 25 | 8 |
| subquery | Query | 16 | 12 | 4 |
| syntax-fed | Query | 3 | 3 | 0 |
| syntax-query | Query | 97 | 83 | 14 |
| add | Update | 8 | 8 | 0 |
| basic-update | Update | 13 | 7 | 6 |
| clear | Update | 4 | 4 | 0 |
| copy | Update | 6 | 6 | 0 |
| delete | Update | 19 | 7 | 12 |
| delete-data | Update | 6 | 6 | 0 |
| delete-insert | Update | 17 | 17 | 0 |
| delete-where | Update | 6 | 6 | 0 |
| drop | Update | 4 | 4 | 0 |
| move | Update | 6 | 6 | 0 |
| syntax-update-1 | Update | 54 | 45 | 9 |
| syntax-update-2 | Update | 1 | 1 | 0 |
| update-silent | Update | 13 | 13 | 0 |
| Totale |  | 524 | 385 | 139 |

Le tabelle dei test riportano solo il codice di causa. Il significato di ogni codice è qui sotto.

| Codice | Causa | Test |
| --- | --- | --- |
| Q1 | FROM e FROM NAMED rifiutati per scelta di progetto (il dataset lo fornisce il chiamante) | 5 |
| Q2 | WITH e USING rifiutati per scelta di progetto (il dataset lo fornisce il chiamante) | 18 |
| Q3 | Pattern GRAPH vuoto rifiutato | 7 |
| Q4 | Funzioni costruttore XSD (cast) non supportate | 8 |
| Q5 | CONCAT e COALESCE con meno di 2 argomenti rifiutati | 4 |
| Q6 | Blank node nei template di INSERT DATA rifiutati | 2 |
| Q7 | Altra sintassi valida rifiutata (path in una collection, + davanti a una variabile, richiesta vuota) | 5 |
| Q8 | Query e update non validi accettati | 20 |
| R1 | Il lettore SRX rifiuta i binding con blank node | 4 |
| R2 | Risultati attesi in un formato che RDFSharp non legge (SRJ, TSV, grafo result-set) | 10 |
| R3 | Nessun writer di risultati CSV o TSV | 4 |
| N1 | Risultati numerici in forma lessicale non canonica (il valore è giusto) | 11 |
| D1 | Date e orari perdono il fuso orario | 4 |
| U1 | Le funzioni sulle stringhe contano unità UTF-16 invece dei caratteri | 3 |
| L1 | Le funzioni sulle stringhe perdono il tag di lingua | 5 |
| E1 | Funzioni che restituiscono un valore dove SPARQL richiede un errore di tipo | 6 |
| F1 | IRI()/URI() e il flag i di REPLACE danno risultati sbagliati | 2 |
| A1 | Aggregati su un insieme vuoto senza GROUP BY non danno righe | 2 |
| A2 | GROUP BY (espressione AS ?var) lascia la variabile non legata | 1 |
| M1 | MINUS sbaglia su soluzioni legate in parte | 2 |
| G1 | Risultati sbagliati su dataset con grafi nominati | 5 |
| P1 | Property path con risultati sbagliati (duplicati, alternative in sequenza, inizio costante) | 4 |
| V1 | VALUES dopo la query con GROUP BY dà risultati sbagliati | 4 |
| C1 | Template CONSTRUCT con collection non producono triple | 1 |
| B1 | I blank node di due INSERT WHERE nella stessa richiesta vengono fusi | 2 |

### Query

| Test | Cartella | Status | Causa |
| --- | --- | --- | --- |
| graph-from-named-1 (VALUES inside GRAPH binding the graph name variable, with FROM NAMED) | bindings | In baseline | Q1 |
| graph-from-named-2 (Graph name variable bound outside GRAPH to graphs outside the dataset, with FROM NAMED) | bindings | In baseline | Q1 |
| graph-from-named-3 (GRAPH with a fixed IRI outside the dataset around VALUES, with FROM NAMED) | bindings | In baseline | Q1 |
| constructwhere04 (constructwhere04 - CONSTRUCT WHERE) | construct | In baseline | Q1 |
| test\_42 (syntax-construct-where-02.rq) | syntax-query | In baseline | Q1 |
| graph (VALUES inside GRAPH binding the same variable as the graph name) | bindings | In baseline | Q3 |
| graph-no-var (VALUES inside GRAPH not mentioning the graph name variable) | bindings | In baseline | Q3 |
| pp06 ((pp06) Path with two graphs) | property-path | In baseline | Q3 |
| pp07 ((pp07) Path with one graph) | property-path | In baseline | Q3 |
| pp34 ((pp34) Named Graph 1) | property-path | In baseline | Q3 |
| pp35 ((pp35) Named Graph 2) | property-path | In baseline | Q3 |
| subquery15 (sq15 - Subquery with OFFSET/LIMIT over VALUES inside GRAPH) | subquery | In baseline | Q3 |
| agg-err-02 (Protect from error in AVG) | aggregates | In baseline | Q4 |
| agg-group-fn (GROUP BY with a function) | aggregates | In baseline | Q4 |
| cast-bool (xsd:boolean cast) | cast | In baseline | Q4 |
| cast-decimal (xsd:decimal cast) | cast | In baseline | Q4 |
| cast-double (xsd:double cast) | cast | In baseline | Q4 |
| cast-float (xsd:float cast) | cast | In baseline | Q4 |
| cast-int (xsd:integer cast) | cast | In baseline | Q4 |
| cast-string (xsd:string cast) | cast | In baseline | Q4 |
| coalesce-empty (COALESCE() without arguments) | functions | In baseline | Q5 |
| coalesce01 (COALESCE()) | functions | In baseline | Q5 |
| concat-empty (CONCAT() without parameter) | functions | In baseline | Q5 |
| concat-single (CONCAT() with a single parameter) | functions | In baseline | Q5 |
| test\_4 (syntax-select-expr-04.rq) | syntax-query | In baseline | Q7 |
| test\_pp\_coll (syn-pp-in-collection) | syntax-query | In baseline | Q7 |
| agg08 (COUNT 8) | aggregates | In baseline | Q8 |
| agg09 (COUNT 9) | aggregates | In baseline | Q8 |
| agg10 (COUNT 10) | aggregates | In baseline | Q8 |
| agg11 (COUNT 11) | aggregates | In baseline | Q8 |
| agg12 (COUNT 12) | aggregates | In baseline | Q8 |
| group06 (Group-6) | grouping | In baseline | Q8 |
| group07 (Group-7) | grouping | In baseline | Q8 |
| test\_43 (syn-bad-01.rq) | syntax-query | In baseline | Q8 |
| test\_44 (syn-bad-02.rq) | syntax-query | In baseline | Q8 |
| test\_45 (syn-bad-03.rq) | syntax-query | In baseline | Q8 |
| test\_49 (syn-bad-07.rq) | syntax-query | In baseline | Q8 |
| test\_50 (syn-bad-08.rq) | syntax-query | In baseline | Q8 |
| test\_51 (syntax-bindings-09.rq) | syntax-query | In baseline | Q8 |
| test\_65 (syntax-SELECTscope2) | syntax-query | In baseline | Q8 |
| test\_codepoint\_invalid\_escaped\_bad\_06 (\\u unicode codepoint escaping in literal using partial surrogate pair) | syntax-query | In baseline | Q8 |
| test\_group\_by\_values\_scope\_03 (GROUP BY with trailing VALUES variable reassigned by SELECT expression) | syntax-query | In baseline | Q8 |
| test\_pn\_bad\_05 (syn-bad-pname-05) | syntax-query | In baseline | Q8 |
| test\_pn\_bad\_07 (syn-bad-pname-07) | syntax-query | In baseline | Q8 |
| bnode01 (BNODE(str)) | functions | In baseline | R1 |
| bnode02 (BNODE()) | functions | In baseline | R1 |
| plus-1-corrected | functions | In baseline | R1 |
| plus-2-corrected | functions | In baseline | R1 |
| agg-empty-group-count-1 (COUNT: no match, with group) | aggregates | In baseline | R2 |
| agg-empty-group-count-2 (COUNT: no match, no group) | aggregates | In baseline | R2 |
| agg-empty-group-count-graph (COUNT: no GROUP BY inside of GRAPH) | aggregates | In baseline | R2 |
| tsv01 (tsv01 - TSV Result Format) | csv-tsv-res | In baseline | R2 |
| tsv02 (tsv02 - TSV Result Format) | csv-tsv-res | In baseline | R2 |
| tsv03 (tsv03 - TSV Result Format) | csv-tsv-res | In baseline | R2 |
| jsonres01 (jsonres01 - JSON Result Format) | json-res | In baseline | R2 |
| jsonres02 (jsonres02 - JSON Result Format) | json-res | In baseline | R2 |
| jsonres03 (jsonres03 - JSON Result Format) | json-res | In baseline | R2 |
| jsonres04 (jsonres04 - JSON Result Format) | json-res | In baseline | R2 |
| csv01 (csv01 - CSV Result Format) | csv-tsv-res | In baseline | R3 |
| csv02 (cvs02 - CSV Result Format) | csv-tsv-res | In baseline | R3 |
| csv03 (csv03 - CSV Result Format) | csv-tsv-res | In baseline | R3 |
| csv04 (csv04 - CSV Result Format with CRLF line endings) | csv-tsv-res | In baseline | R3 |
| agg-avg-02 (AVG with GROUP BY) | aggregates | In baseline | N1 |
| agg-max-01 (MAX) | aggregates | In baseline | N1 |
| agg-max-02 (MAX with GROUP BY) | aggregates | In baseline | N1 |
| agg-max-distinct (MAX DISTINCT with GROUP BY) | aggregates | In baseline | N1 |
| agg-min-02 (MIN with GROUP BY) | aggregates | In baseline | N1 |
| agg-min-distinct (MIN DISTINCT with GROUP BY) | aggregates | In baseline | N1 |
| agg-sum-02 (SUM with GROUP BY) | aggregates | In baseline | N1 |
| ceil01 (CEIL()) | functions | In baseline | N1 |
| floor01 (FLOOR()) | functions | In baseline | N1 |
| round01 (ROUND()) | functions | In baseline | N1 |
| seconds (SECONDS()) | functions | In baseline | N1 |
| hours (HOURS()) | functions | In baseline | D1 |
| timezone (TIMEZONE()) | functions | In baseline | D1 |
| tz (TZ()) | functions | In baseline | D1 |
| temporal-proximity-by-exclusion-nex-1 (Medical, temporal proximity by exclusion (NOT EXISTS)) | negation | In baseline | D1 |
| length01-non-bmp (STRLEN() on non-BMP unicode strings) | functions | In baseline | U1 |
| substring01-non-bmp (SUBSTR() (3-argument) on non-BMP unicode strings) | functions | In baseline | U1 |
| substring02-non-bmp (SUBSTR() (2-argument) on non-BMP unicode strings) | functions | In baseline | U1 |
| agg-groupconcat-04 (GROUP\_CONCAT with same language tag) | aggregates | In baseline | L1 |
| agg-groupconcat-05 (GROUP\_CONCAT with different language tags) | aggregates | In baseline | L1 |
| agg-groupconcat-06 (GROUP\_CONCAT with one element) | aggregates | In baseline | L1 |
| concat02 (CONCAT() 2) | functions | In baseline | L1 |
| replace01 (REPLACE()) | functions | In baseline | L1 |
| if01 (IF()) | functions | In baseline | E1 |
| strafter02 (STRAFTER() datatyping) | functions | In baseline | E1 |
| strbefore02 (STRBEFORE() datatyping) | functions | In baseline | E1 |
| strdt01 (STRDT()) | functions | In baseline | E1 |
| strdt03-rdf11 (STRDT() TypeErrors (updated for RDF 1.1)) | functions | In baseline | E1 |
| projexp07 (Expression has variable that may be unbound) | project-expression | In baseline | E1 |
| iri01 (IRI()/URI()) | functions | In baseline | F1 |
| replace-case-insensitive (REPLACE() with the 'i' option) | functions | In baseline | F1 |
| agg-avg-03 (AVG with empty group (value defined to be 0)) | aggregates | In baseline | A1 |
| agg-empty-group-max-2 (agg on empty set, no grouping) | aggregates | In baseline | A1 |
| group04 (Group-4) | grouping | In baseline | A2 |
| full-minuend (Subtraction with MINUS from a fully bound minuend) | negation | In baseline | M1 |
| partial-minuend (Subtraction with MINUS from a partially bound minuend) | negation | In baseline | M1 |
| exists-graph-variable (GRAPH variable inside of EXISTS is bound to external variable) | exists | In baseline | G1 |
| graph-minus (outer GRAPH operator does not affect MINUS disjointness) | negation | In baseline | G1 |
| subquery03 (sq03 - Subquery within graph pattern, graph variable is not bound) | subquery | In baseline | G1 |
| subquery04 (sq04 - Subquery within graph pattern, default graph does not apply) | subquery | In baseline | G1 |
| subquery16 (sq16 - Subquery with ORDER BY/OFFSET/LIMIT inside GRAPH) | subquery | In baseline | G1 |
| pp11 ((pp11) Simple path and two paths to same target node) | property-path | In baseline | P1 |
| pp31 ((pp31) Operator precedence 2) | property-path | In baseline | P1 |
| zero\_or\_more\_set\_start (\* with start being a constant on the empty dataset) | property-path | In baseline | P1 |
| zero\_or\_one\_set\_start (? with start being a constant on the empty dataset) | property-path | In baseline | P1 |
| values-construct-group-by (Post-query VALUES with CONSTRUCT and GROUP BY) | bindings | In baseline | V1 |
| values-group-by-projection (Post-query VALUES with GROUP BY and projected VALUES variable) | bindings | In baseline | V1 |
| values-group-by-select-expression (Post-query VALUES with GROUP BY and VALUES variable in SELECT expression) | bindings | In baseline | V1 |
| values-group-order-by (Post-query VALUES with GROUP BY and ORDER BY) | bindings | In baseline | V1 |
| constructlist (CONSTRUCT list) | construct | In baseline | C1 |
| agg-avg-01 (AVG) | aggregates | Passa |  |
| agg-avg-distinct (AVG DISTINCT with GROUP BY) | aggregates | Passa |  |
| agg-count-distinct (COUNT DISTINCT with GROUP BY) | aggregates | Passa |  |
| agg-count-rows-distinct (COUNT(DISTINCT \*) with GROUP BY) | aggregates | Passa |  |
| agg-empty-group-max-1 (agg on empty set, explicit grouping) | aggregates | Passa |  |
| agg-err-01 (Error in AVG) | aggregates | Passa |  |
| agg-group-builtin (GROUP BY with a built-in function) | aggregates | Passa |  |
| agg-groupconcat-01 (GROUP\_CONCAT 1) | aggregates | Passa |  |
| agg-groupconcat-02 (GROUP\_CONCAT 2) | aggregates | Passa |  |
| agg-groupconcat-03 (GROUP\_CONCAT with SEPARATOR) | aggregates | Passa |  |
| agg-groupconcat-distinct (GROUP\_CONCAT DISTINCT) | aggregates | Passa |  |
| agg-min-01 (MIN) | aggregates | Passa |  |
| agg-multiple-having (HAVING: multiple conditions) | aggregates | Passa |  |
| agg-sample-01 (SAMPLE) | aggregates | Passa |  |
| agg-sample-distinct (SAMPLE DISTINCT) | aggregates | Passa |  |
| agg-sum-01 (SUM) | aggregates | Passa |  |
| agg-sum-distinct (SUM DISTINCT with GROUP BY) | aggregates | Passa |  |
| agg01 (COUNT 1) | aggregates | Passa |  |
| agg02 (COUNT 2) | aggregates | Passa |  |
| agg03 (COUNT 3) | aggregates | Passa |  |
| agg04 (COUNT 4) | aggregates | Passa |  |
| agg05 (COUNT 5) | aggregates | Passa |  |
| agg06 (COUNT 6) | aggregates | Passa |  |
| agg07 (COUNT 7) | aggregates | Passa |  |
| agg08b (COUNT 8b) | aggregates | Passa |  |
| bind01 (bind01 - BIND) | bind | Passa |  |
| bind02 (bind02 - BIND) | bind | Passa |  |
| bind03 (bind03 - BIND) | bind | Passa |  |
| bind04 (bind04 - BIND) | bind | Passa |  |
| bind05 (bind05 - BIND) | bind | Passa |  |
| bind06 (bind06 - BIND) | bind | Passa |  |
| bind07 (bind07 - BIND) | bind | Passa |  |
| bind08 (bind08 - BIND) | bind | Passa |  |
| bind10 (bind10 - BIND scoping - Variable in filter not in scope) | bind | Passa |  |
| bind11 (bind11 - BIND scoping - Variable in filter in scope) | bind | Passa |  |
| inline1 (Inline VALUES graph pattern) | bindings | Passa |  |
| inline2 (Post-subquery VALUES) | bindings | Passa |  |
| values-ask (Post-query VALUES with ASK) | bindings | Passa |  |
| values-construct (Post-query VALUES with CONSTRUCT) | bindings | Passa |  |
| values-construct-limit (Post-query VALUES with CONSTRUCT and LIMIT) | bindings | Passa |  |
| values-distinct (Post-query VALUES with DISTINCT) | bindings | Passa |  |
| values-group-by-join (Post-query VALUES with GROUP BY joined on the grouping variable) | bindings | Passa |  |
| values-no-vars-no-rows (Post-query VALUES without variables and without rows) | bindings | Passa |  |
| values-no-vars-two-rows (Post-query VALUES without variables and with two rows) | bindings | Passa |  |
| values-offset-limit (Post-query VALUES with OFFSET and LIMIT) | bindings | Passa |  |
| values-order-by (Post-query VALUES with ORDER BY) | bindings | Passa |  |
| values-select-star (Post-query VALUES with SELECT \*) | bindings | Passa |  |
| values-subquery-offset-limit (Post-subquery VALUES with OFFSET and LIMIT) | bindings | Passa |  |
| values1 (Post-query VALUES with subj-var, 1 row) | bindings | Passa |  |
| values2 (Post-query VALUES with obj-var, 1 row) | bindings | Passa |  |
| values3 (Post-query VALUES with 2 obj-vars, 1 row) | bindings | Passa |  |
| values4 (Post-query VALUES with 2 obj-vars, 1 row with UNDEF) | bindings | Passa |  |
| values5 (Post-query VALUES with 2 obj-vars, 2 rows with UNDEF) | bindings | Passa |  |
| values6 (Post-query VALUES with pred-var, 1 row) | bindings | Passa |  |
| values7 (Post-query VALUES with (OPTIONAL) obj-var, 1 row) | bindings | Passa |  |
| values8 (Post-query VALUES with subj/obj-vars, 2 rows with UNDEF) | bindings | Passa |  |
| constructwhere01 (constructwhere01 - CONSTRUCT WHERE) | construct | Passa |  |
| constructwhere02 (constructwhere02 - CONSTRUCT WHERE) | construct | Passa |  |
| constructwhere03 (constructwhere03 - CONSTRUCT WHERE) | construct | Passa |  |
| constructwhere05 (constructwhere05 - CONSTRUCT WHERE) | construct | Passa |  |
| constructwhere06 (constructwhere06 - CONSTRUCT WHERE) | construct | Passa |  |
| exists01 (Exists with one constant) | exists | Passa |  |
| exists02 (Exists with ground triple) | exists | Passa |  |
| exists03 (Exists within graph pattern) | exists | Passa |  |
| exists04 (Nested positive exists) | exists | Passa |  |
| exists05 (Nested negative exists in positive exists) | exists | Passa |  |
| abs01 (ABS()) | functions | Passa |  |
| concat01 (CONCAT()) | functions | Passa |  |
| contains01 (CONTAINS()) | functions | Passa |  |
| day (DAY()) | functions | Passa |  |
| encode01 (ENCODE\_FOR\_URI()) | functions | Passa |  |
| encode01-non-bmp (ENCODE\_FOR\_URI() on non-BMP unicode strings) | functions | Passa |  |
| ends01 (STRENDS()) | functions | Passa |  |
| if02 (IF() error propogation) | functions | Passa |  |
| in01 (IN 1) | functions | Passa |  |
| in02 (IN 2) | functions | Passa |  |
| iri02 (IRI()/URI() when the input is an IRI) | functions | Passa |  |
| isnumeric01 (isNumeric()) | functions | Passa |  |
| lcase01 (LCASE()) | functions | Passa |  |
| lcase01-non-bmp (LCASE() on non-BMP unicode strings) | functions | Passa |  |
| length01 (STRLEN()) | functions | Passa |  |
| md5-01 (MD5()) | functions | Passa |  |
| md5-02 (MD5() over Unicode data) | functions | Passa |  |
| minutes (MINUTES()) | functions | Passa |  |
| month (MONTH()) | functions | Passa |  |
| notin01 (NOT IN 1) | functions | Passa |  |
| notin02 (NOT IN 2) | functions | Passa |  |
| now01 (NOW()) | functions | Passa |  |
| rand01 (RAND()) | functions | Passa |  |
| replace02 (REPLACE() with overlapping pattern) | functions | Passa |  |
| replace03 (REPLACE() with captured substring) | functions | Passa |  |
| sha1-01 (SHA1()) | functions | Passa |  |
| sha1-02 (SHA1() on Unicode data) | functions | Passa |  |
| sha256-01 (SHA256()) | functions | Passa |  |
| sha256-02 (SHA256() on Unicode data) | functions | Passa |  |
| sha384-01 (SHA384()) | functions | Passa |  |
| sha384-02 (SHA384() on Unicode data) | functions | Passa |  |
| sha512-01 (SHA512()) | functions | Passa |  |
| sha512-02 (SHA512() on Unicode data) | functions | Passa |  |
| starts01 (STRSTARTS()) | functions | Passa |  |
| strafter01a (STRAFTER()) | functions | Passa |  |
| strbefore01a (STRBEFORE()) | functions | Passa |  |
| strdt02 (STRDT(STR())) | functions | Passa |  |
| strlang01 (STRLANG()) | functions | Passa |  |
| strlang02 (STRLANG(STR())) | functions | Passa |  |
| strlang03-rdf11 (STRLANG() TypeErrors (updated for RDF 1.1)) | functions | Passa |  |
| strlang04 (STRLANG() with language tags differing in case) | functions | Passa |  |
| struuid01 (STRUUID() pattern match) | functions | Passa |  |
| substring01 (SUBSTR() (3-argument)) | functions | Passa |  |
| substring02 (SUBSTR() (2-argument)) | functions | Passa |  |
| ucase01 (UCASE()) | functions | Passa |  |
| ucase01-non-bmp (UCASE() on non-BMP unicode strings) | functions | Passa |  |
| uuid01 (UUID() pattern match) | functions | Passa |  |
| uuid02 (UUID() per binding) | functions | Passa |  |
| year (YEAR()) | functions | Passa |  |
| group01 (Group-1) | grouping | Passa |  |
| group03 (Group-3) | grouping | Passa |  |
| group05 (Group-5) | grouping | Passa |  |
| exists-01 (Positive EXISTS 1) | negation | Passa |  |
| exists-02 (Positive EXISTS 2) | negation | Passa |  |
| set-equals-1 (Calculate which sets have the same elements) | negation | Passa |  |
| subset-01 (Calculate which sets are subsets of others (include A subsetOf A)) | negation | Passa |  |
| subset-02 (Calculate which sets are subsets of others (exclude A subsetOf A)) | negation | Passa |  |
| subset-03 (Calculate proper subset) | negation | Passa |  |
| subset-by-exclusion-minus-1 (Subsets by exclusion (MINUS)) | negation | Passa |  |
| subset-by-exclusion-nex-1 (Subsets by exclusion (NOT EXISTS)) | negation | Passa |  |
| projexp01 (Expression is equality) | project-expression | Passa |  |
| projexp02 (Expression raise an error) | project-expression | Passa |  |
| projexp03 (Reuse a project expression variable in select) | project-expression | Passa |  |
| projexp04 (Reuse a project expression variable in order by) | project-expression | Passa |  |
| projexp05 (Expression may return no value) | project-expression | Passa |  |
| projexp06 (Expression has undefined variable) | project-expression | Passa |  |
| nps\_a (Negated Property Set with the rdf:type property written using 'a') | property-path | Passa |  |
| nps\_a\_inverse (Negated Property Set with the inverse rdf:type property written using '^a') | property-path | Passa |  |
| nps\_direct\_and\_inverse (Negated Property Set with both direct and inverse properties) | property-path | Passa |  |
| nps\_inverse (Negated Property Set with inverse properties) | property-path | Passa |  |
| pp01 ((pp01) Simple path) | property-path | Passa |  |
| pp02 ((pp02) Star path) | property-path | Passa |  |
| pp03 ((pp03) Simple path with loop) | property-path | Passa |  |
| pp08 ((pp08) Reverse path) | property-path | Passa |  |
| pp09 ((pp09) Reverse sequence path) | property-path | Passa |  |
| pp10 ((pp10) Path with negation) | property-path | Passa |  |
| pp12 ((pp12) Variable length path and two paths to same target node) | property-path | Passa |  |
| pp14 ((pp14) Star path over foaf:knows) | property-path | Passa |  |
| pp16 ((pp16) Duplicate paths and cycles through foaf:knows\*) | property-path | Passa |  |
| pp21 ((pp21) Diamond -- :p+) | property-path | Passa |  |
| pp23 ((pp23) Diamond, with tail -- :p+) | property-path | Passa |  |
| pp25 ((pp25) Diamond, with loop -- :p+) | property-path | Passa |  |
| pp28a ((pp28a) Diamond, with loop -- (:p/:p)?) | property-path | Passa |  |
| pp30 ((pp30) Operator precedence 1) | property-path | Passa |  |
| pp32 ((pp32) Operator precedence 3) | property-path | Passa |  |
| pp33 ((pp33) Operator precedence 4) | property-path | Passa |  |
| pp36 ((pp36) Arbitrary path with bound endpoints) | property-path | Passa |  |
| pp37 ((pp37) Nested (*)*) | property-path | Passa |  |
| values\_and\_path (ZeroOrX property paths should only return terms in the graph and not also terms defined in the query) | property-path | Passa |  |
| zero\_or\_more\_set\_end (\* with end being a constant on the empty dataset) | property-path | Passa |  |
| zero\_or\_one\_set\_end (? with end being a constant on the empty dataset) | property-path | Passa |  |
| subquery01 (sq01 - Subquery within graph pattern) | subquery | Passa |  |
| subquery02 (sq02 - Subquery within graph pattern, graph variable is bound) | subquery | Passa |  |
| subquery05 (sq05 - Subquery within graph pattern, from named applies) | subquery | Passa |  |
| subquery06 (sq06 - Subquery with graph pattern, from named applies) | subquery | Passa |  |
| subquery07 (sq07 - Subquery with from ) | subquery | Passa |  |
| subquery08 (sq08 - Subquery with aggregate) | subquery | Passa |  |
| subquery09 (sq09 - Nested Subqueries) | subquery | Passa |  |
| subquery10 (sq10 - Subquery with exists) | subquery | Passa |  |
| subquery11 (sq11 - Subquery limit per resource) | subquery | Passa |  |
| subquery12 (sq12 - Subquery in CONSTRUCT with built-ins) | subquery | Passa |  |
| subquery13 (sq13 - Subqueries don't inject bindings) | subquery | Passa |  |
| subquery14 (sq14 - limit by resource) | subquery | Passa |  |
| test\_1 (syntax-service-01.rq) | syntax-fed | Passa |  |
| test\_2 (syntax-service-02.rq) | syntax-fed | Passa |  |
| test\_3 (syntax-service-03.rq) | syntax-fed | Passa |  |
| test\_1 (syntax-select-expr-01.rq) | syntax-query | Passa |  |
| test\_10 (syntax-aggregate-05.rq) | syntax-query | Passa |  |
| test\_11 (syntax-aggregate-06.rq) | syntax-query | Passa |  |
| test\_12 (syntax-aggregate-07.rq) | syntax-query | Passa |  |
| test\_13 (syntax-aggregate-08.rq) | syntax-query | Passa |  |
| test\_14 (syntax-aggregate-09.rq) | syntax-query | Passa |  |
| test\_15 (syntax-aggregate-10.rq) | syntax-query | Passa |  |
| test\_16 (syntax-aggregate-11.rq) | syntax-query | Passa |  |
| test\_17 (syntax-aggregate-12.rq) | syntax-query | Passa |  |
| test\_18 (syntax-aggregate-13.rq) | syntax-query | Passa |  |
| test\_19 (syntax-aggregate-14.rq) | syntax-query | Passa |  |
| test\_2 (syntax-select-expr-02.rq) | syntax-query | Passa |  |
| test\_20 (syntax-aggregate-15.rq) | syntax-query | Passa |  |
| test\_21 (syntax-subquery-01.rq) | syntax-query | Passa |  |
| test\_22 (syntax-subquery-02.rq) | syntax-query | Passa |  |
| test\_23 (syntax-subquery-03.rq) | syntax-query | Passa |  |
| test\_24 (syntax-not-exists-01.rq) | syntax-query | Passa |  |
| test\_25 (syntax-not-exists-02.rq) | syntax-query | Passa |  |
| test\_26 (syntax-not-exists-03.rq) | syntax-query | Passa |  |
| test\_27 (syntax-exists-01.rq) | syntax-query | Passa |  |
| test\_28 (syntax-exists-02.rq) | syntax-query | Passa |  |
| test\_29 (syntax-exists-03.rq) | syntax-query | Passa |  |
| test\_3 (syntax-select-expr-03.rq) | syntax-query | Passa |  |
| test\_30 (syntax-minus-01.rq) | syntax-query | Passa |  |
| test\_31 (syntax-oneof-01.rq) | syntax-query | Passa |  |
| test\_32 (syntax-oneof-02.rq) | syntax-query | Passa |  |
| test\_33 (syntax-oneof-03.rq) | syntax-query | Passa |  |
| test\_34 (syntax-bindingBINDscopes-01.rq) | syntax-query | Passa |  |
| test\_35a (syntax-bindings-02a.rq with VALUES clause) | syntax-query | Passa |  |
| test\_36a (syntax-bindings-03a.rq with VALUES clause) | syntax-query | Passa |  |
| test\_38a (syntax-bindings-05a.rq with VALUES clause) | syntax-query | Passa |  |
| test\_40 (syntax-bind-02.rq) | syntax-query | Passa |  |
| test\_41 (syntax-construct-where-01.rq) | syntax-query | Passa |  |
| test\_46 (syn-bad-04.rq) | syntax-query | Passa |  |
| test\_47 (syn-bad-05.rq) | syntax-query | Passa |  |
| test\_48 (syn-bad-06.rq) | syntax-query | Passa |  |
| test\_5 (syntax-select-expr-05.rq) | syntax-query | Passa |  |
| test\_53 (PrefixName with hex-encoded colons) | syntax-query | Passa |  |
| test\_54 (PrefixName with unescaped colons) | syntax-query | Passa |  |
| test\_55 (syntax-BINDscope1.rq) | syntax-query | Passa |  |
| test\_56 (syntax-BINDscope2.rq) | syntax-query | Passa |  |
| test\_57 (syntax-BINDscope3.rq) | syntax-query | Passa |  |
| test\_58 (syntax-BINDscope4.rq) | syntax-query | Passa |  |
| test\_59 (syntax-BINDscope5.rq) | syntax-query | Passa |  |
| test\_6 (syntax-aggregate-01.rq) | syntax-query | Passa |  |
| test\_60 (syntax-BINDscope6.rq) | syntax-query | Passa |  |
| test\_61a (syntax-BINDscope7.rq) | syntax-query | Passa |  |
| test\_62a (syntax-BINDscope8.rq) | syntax-query | Passa |  |
| test\_63 (syntax-propertyPaths-01.rq) | syntax-query | Passa |  |
| test\_64 (syntax-SELECTscope1.rq) | syntax-query | Passa |  |
| test\_66 (syntax-SELECTscope3.rq) | syntax-query | Passa |  |
| test\_7 (syntax-aggregate-02.rq) | syntax-query | Passa |  |
| test\_8 (syntax-aggregate-03.rq) | syntax-query | Passa |  |
| test\_9 (syntax-aggregate-04.rq) | syntax-query | Passa |  |
| test\_bad\_values\_too\_few (Too few values in a VALUE clause compared to the number of variables) | syntax-query | Passa |  |
| test\_bad\_values\_too\_many (Too many values in a VALUE clause compared to the number of variables) | syntax-query | Passa |  |
| test\_codepoint\_boundaries\_04 (utf8 literal using codepoints at notable unicode boundaries) | syntax-query | Passa |  |
| test\_codepoint\_boundaries\_escaped\_05 (\\U and \\u unicode codepoint escaping in literal using codepoints at notable unicode boundaries) | syntax-query | Passa |  |
| test\_codepoint\_escape\_01 (\\U unicode codepoint escaping in literal) | syntax-query | Passa |  |
| test\_codepoint\_escape\_bad\_02 (Invalid multi-pass codepoint escaping (\\u then \\U)) | syntax-query | Passa |  |
| test\_codepoint\_escape\_bad\_03 (Invalid multi-pass codepoint escaping (\\U then \\u)) | syntax-query | Passa |  |
| test\_group\_by\_values\_scope\_01 (GROUP BY with trailing VALUES variable in projection) | syntax-query | Passa |  |
| test\_group\_by\_values\_scope\_02 (GROUP BY with trailing VALUES variable in SELECT expression) | syntax-query | Passa |  |
| test\_pn\_01 (syn-pname-01) | syntax-query | Passa |  |
| test\_pn\_02 (syn-pname-02) | syntax-query | Passa |  |
| test\_pn\_03 (syn-pname-03) | syntax-query | Passa |  |
| test\_pn\_04 (syn-pname-04) | syntax-query | Passa |  |
| test\_pn\_05 (syn-pname-05) | syntax-query | Passa |  |
| test\_pn\_06 (syn-pname-06) | syntax-query | Passa |  |
| test\_pn\_07 (syn-pname-07) | syntax-query | Passa |  |
| test\_pn\_08 (syn-pname-08) | syntax-query | Passa |  |
| test\_pn\_09 (syn-pname-09) | syntax-query | Passa |  |
| test\_pn\_bad\_01 (syn-bad-pname-01) | syntax-query | Passa |  |
| test\_pn\_bad\_02 (syn-bad-pname-02) | syntax-query | Passa |  |
| test\_pn\_bad\_03 (syn-bad-pname-03) | syntax-query | Passa |  |
| test\_pn\_bad\_04 (syn-bad-pname-04) | syntax-query | Passa |  |
| test\_pn\_bad\_06 (syn-bad-pname-06) | syntax-query | Passa |  |
| test\_pn\_bad\_08 (syn-bad-pname-08) | syntax-query | Passa |  |
| test\_pn\_bad\_09 (syn-bad-pname-09) | syntax-query | Passa |  |
| test\_pn\_bad\_10 (syn-bad-pname-10) | syntax-query | Passa |  |
| test\_pn\_bad\_11 (syn-bad-pname-11) | syntax-query | Passa |  |
| test\_pn\_bad\_12 (syn-bad-pname-12) | syntax-query | Passa |  |
| test\_pn\_bad\_13 (syn-bad-pname-13) | syntax-query | Passa |  |

### Update

| Test | Cartella | Status | Causa |
| --- | --- | --- | --- |
| insert-using-01 (INSERT USING 01) | basic-update | In baseline | Q2 |
| insert-where-03 (INSERT 03) | basic-update | In baseline | Q2 |
| insert-where-04 (INSERT 04) | basic-update | In baseline | Q2 |
| dawg-delete-using-01 (Simple DELETE 1 (USING)) | delete | In baseline | Q2 |
| dawg-delete-using-02a (Simple DELETE 2 (USING)) | delete | In baseline | Q2 |
| dawg-delete-using-03 (Simple DELETE 3 (USING)) | delete | In baseline | Q2 |
| dawg-delete-using-04 (Simple DELETE 4 (USING)) | delete | In baseline | Q2 |
| dawg-delete-using-05 (Graph-specific DELETE 1 (USING)) | delete | In baseline | Q2 |
| dawg-delete-using-06a (Graph-specific DELETE 2 (USING)) | delete | In baseline | Q2 |
| dawg-delete-with-01 (Simple DELETE 1 (WITH)) | delete | In baseline | Q2 |
| dawg-delete-with-02 (Simple DELETE 2 (WITH)) | delete | In baseline | Q2 |
| dawg-delete-with-03 (Simple DELETE 3 (WITH)) | delete | In baseline | Q2 |
| dawg-delete-with-04 (Simple DELETE 4 (WITH)) | delete | In baseline | Q2 |
| dawg-delete-with-05 (Graph-specific DELETE 1 (WITH)) | delete | In baseline | Q2 |
| dawg-delete-with-06 (Graph-specific DELETE 2 (WITH)) | delete | In baseline | Q2 |
| test\_32 (syntax-update-32.ru) | syntax-update-1 | In baseline | Q2 |
| test\_33 (syntax-update-33.ru) | syntax-update-1 | In baseline | Q2 |
| test\_34 (syntax-update-34.ru) | syntax-update-1 | In baseline | Q2 |
| insert-data-same-bnode (INSERTing the same bnode with INSERT DATA into two different Graphs is the same bnode) | basic-update | In baseline | Q6 |
| test\_53 (syntax-update-53.ru) | syntax-update-1 | In baseline | Q6 |
| test\_38 (syntax-update-38.ru) | syntax-update-1 | In baseline | Q7 |
| test\_39 (syntax-update-39.ru) | syntax-update-1 | In baseline | Q7 |
| test\_40 (syntax-update-40.ru) | syntax-update-1 | In baseline | Q7 |
| test\_50 (syntax-update-bad-10.ru) | syntax-update-1 | In baseline | Q8 |
| test\_51 (syntax-update-bad-11.ru) | syntax-update-1 | In baseline | Q8 |
| insert-where-same-bnode (INSERTing the same bnode with two INSERT WHERE statement within one request is NOT the same bnode) | basic-update | In baseline | B1 |
| insert-where-same-bnode2 (INSERTing the same bnode with two INSERT WHERE statement within one request is NOT the same bnode even if both WHERE clauses have the empty solution mapping as the only solution.) | basic-update | In baseline | B1 |
| add01 (ADD 1) | add | Passa |  |
| add02 (ADD 2) | add | Passa |  |
| add03 (ADD 3) | add | Passa |  |
| add04 (ADD 4) | add | Passa |  |
| add05 (ADD 5) | add | Passa |  |
| add06 (ADD 6) | add | Passa |  |
| add07 (ADD 7) | add | Passa |  |
| add08 (ADD 8) | add | Passa |  |
| insert-05a (INSERT same bnode twice) | basic-update | Passa |  |
| insert-data-spo-named1 (Simple insert data named 1) | basic-update | Passa |  |
| insert-data-spo-named2 (Simple insert data named 2) | basic-update | Passa |  |
| insert-data-spo-named3 (Simple insert data named 3) | basic-update | Passa |  |
| insert-data-spo1 (Simple insert data 1) | basic-update | Passa |  |
| insert-where-01 (INSERT 01) | basic-update | Passa |  |
| insert-where-02 (INSERT 02) | basic-update | Passa |  |
| dawg-clear-all-01 (CLEAR ALL) | clear | Passa |  |
| dawg-clear-default-01 (CLEAR DEFAULT) | clear | Passa |  |
| dawg-clear-graph-01 (CLEAR GRAPH) | clear | Passa |  |
| dawg-clear-named-01 (CLEAR NAMED) | clear | Passa |  |
| copy01 (COPY 1) | copy | Passa |  |
| copy02 (COPY 2) | copy | Passa |  |
| copy03 (COPY 3) | copy | Passa |  |
| copy04 (COPY 4) | copy | Passa |  |
| copy06 (COPY 6) | copy | Passa |  |
| copy07 (COPY 7) | copy | Passa |  |
| dawg-delete-01 (Simple DELETE 1) | delete | Passa |  |
| dawg-delete-02 (Simple DELETE 2) | delete | Passa |  |
| dawg-delete-03 (Simple DELETE 3) | delete | Passa |  |
| dawg-delete-04 (Simple DELETE 4) | delete | Passa |  |
| dawg-delete-05 (Graph-specific DELETE 1) | delete | Passa |  |
| dawg-delete-06 (Graph-specific DELETE 2) | delete | Passa |  |
| dawg-delete-07 (Simple DELETE 7) | delete | Passa |  |
| dawg-delete-data-01 (Simple DELETE DATA 1) | delete-data | Passa |  |
| dawg-delete-data-02 (Simple DELETE DATA 2) | delete-data | Passa |  |
| dawg-delete-data-03 (Simple DELETE DATA 3) | delete-data | Passa |  |
| dawg-delete-data-04 (Simple DELETE DATA 4) | delete-data | Passa |  |
| dawg-delete-data-05 (Graph-specific DELETE DATA 1) | delete-data | Passa |  |
| dawg-delete-data-06 (Graph-specific DELETE DATA 2) | delete-data | Passa |  |
| dawg-delete-insert-01 (DELETE INSERT 1) | delete-insert | Passa |  |
| dawg-delete-insert-01b (DELETE INSERT 1b) | delete-insert | Passa |  |
| dawg-delete-insert-01c (DELETE INSERT 1c) | delete-insert | Passa |  |
| dawg-delete-insert-02 (DELETE INSERT 2) | delete-insert | Passa |  |
| dawg-delete-insert-03 (DELETE INSERT 3) | delete-insert | Passa |  |
| dawg-delete-insert-03b (DELETE INSERT 3b) | delete-insert | Passa |  |
| dawg-delete-insert-04 (DELETE INSERT 4) | delete-insert | Passa |  |
| dawg-delete-insert-04b (DELETE INSERT 4b) | delete-insert | Passa |  |
| dawg-delete-insert-05 (DELETE INSERT 5) | delete-insert | Passa |  |
| dawg-delete-insert-05b (DELETE INSERT 5b) | delete-insert | Passa |  |
| dawg-delete-insert-06 (DELETE INSERT 6) | delete-insert | Passa |  |
| dawg-delete-insert-06b (DELETE INSERT 6b) | delete-insert | Passa |  |
| dawg-delete-insert-07 (DELETE INSERT 7) | delete-insert | Passa |  |
| dawg-delete-insert-07b (DELETE INSERT 7b) | delete-insert | Passa |  |
| dawg-delete-insert-08 (DELETE INSERT 8) | delete-insert | Passa |  |
| dawg-delete-insert-09 (DELETE INSERT 9) | delete-insert | Passa |  |
| delete-insert-halloween-problem (Halloween Problem: A delete/insert operation should not be able to read its own writes) | delete-insert | Passa |  |
| dawg-delete-where-01 (Simple DELETE WHERE 1) | delete-where | Passa |  |
| dawg-delete-where-02 (Simple DELETE WHERE 2) | delete-where | Passa |  |
| dawg-delete-where-03 (Simple DELETE WHERE 3) | delete-where | Passa |  |
| dawg-delete-where-04 (Simple DELETE WHERE 4) | delete-where | Passa |  |
| dawg-delete-where-05 (Graph-specific DELETE WHERE 1) | delete-where | Passa |  |
| dawg-delete-where-06 (Graph-specific DELETE WHERE 2) | delete-where | Passa |  |
| dawg-drop-all-01 (DROP ALL) | drop | Passa |  |
| dawg-drop-default-01 (DROP DEFAULT) | drop | Passa |  |
| dawg-drop-graph-01 (DROP GRAPH) | drop | Passa |  |
| dawg-drop-named-01 (DROP NAMED) | drop | Passa |  |
| move01 (MOVE 1) | move | Passa |  |
| move02 (MOVE 2) | move | Passa |  |
| move03 (MOVE 3) | move | Passa |  |
| move04 (MOVE 4) | move | Passa |  |
| move06 (MOVE 6) | move | Passa |  |
| move07 (MOVE 7) | move | Passa |  |
| test\_1 (syntax-update-01.ru) | syntax-update-1 | Passa |  |
| test\_10 (syntax-update-10.ru) | syntax-update-1 | Passa |  |
| test\_11 (syntax-update-11.ru) | syntax-update-1 | Passa |  |
| test\_12 (syntax-update-12.ru) | syntax-update-1 | Passa |  |
| test\_13 (syntax-update-13.ru) | syntax-update-1 | Passa |  |
| test\_14 (syntax-update-14.ru) | syntax-update-1 | Passa |  |
| test\_15 (syntax-update-15.ru) | syntax-update-1 | Passa |  |
| test\_16 (syntax-update-16.ru) | syntax-update-1 | Passa |  |
| test\_17 (syntax-update-17.ru) | syntax-update-1 | Passa |  |
| test\_18 (syntax-update-18.ru) | syntax-update-1 | Passa |  |
| test\_19 (syntax-update-19.ru) | syntax-update-1 | Passa |  |
| test\_2 (syntax-update-02.ru) | syntax-update-1 | Passa |  |
| test\_20 (syntax-update-20.ru) | syntax-update-1 | Passa |  |
| test\_21 (syntax-update-21.ru) | syntax-update-1 | Passa |  |
| test\_22 (syntax-update-22.ru) | syntax-update-1 | Passa |  |
| test\_23 (syntax-update-23.ru) | syntax-update-1 | Passa |  |
| test\_24 (syntax-update-24.ru) | syntax-update-1 | Passa |  |
| test\_25 (syntax-update-25.ru) | syntax-update-1 | Passa |  |
| test\_26 (syntax-update-26.ru) | syntax-update-1 | Passa |  |
| test\_27 (syntax-update-27.ru) | syntax-update-1 | Passa |  |
| test\_28 (syntax-update-28.ru) | syntax-update-1 | Passa |  |
| test\_29 (syntax-update-29.ru) | syntax-update-1 | Passa |  |
| test\_3 (syntax-update-03.ru) | syntax-update-1 | Passa |  |
| test\_30 (syntax-update-30.ru) | syntax-update-1 | Passa |  |
| test\_31 (syntax-update-31.ru) | syntax-update-1 | Passa |  |
| test\_35 (syntax-update-35.ru) | syntax-update-1 | Passa |  |
| test\_36 (syntax-update-36.ru) | syntax-update-1 | Passa |  |
| test\_37 (syntax-update-37.ru) | syntax-update-1 | Passa |  |
| test\_4 (syntax-update-04.ru) | syntax-update-1 | Passa |  |
| test\_41 (syntax-update-bad-01.ru) | syntax-update-1 | Passa |  |
| test\_42 (syntax-update-bad-02.ru) | syntax-update-1 | Passa |  |
| test\_43 (syntax-update-bad-03.ru) | syntax-update-1 | Passa |  |
| test\_44 (syntax-update-bad-04.ru) | syntax-update-1 | Passa |  |
| test\_45 (syntax-update-bad-05.ru) | syntax-update-1 | Passa |  |
| test\_46 (syntax-update-bad-06.ru) | syntax-update-1 | Passa |  |
| test\_47 (syntax-update-bad-07.ru) | syntax-update-1 | Passa |  |
| test\_48 (syntax-update-bad-08.ru) | syntax-update-1 | Passa |  |
| test\_49 (syntax-update-bad-09.ru) | syntax-update-1 | Passa |  |
| test\_5 (syntax-update-05.ru) | syntax-update-1 | Passa |  |
| test\_52 (syntax-update-bad-12.ru) | syntax-update-1 | Passa |  |
| test\_54 (syntax-update-54.ru) | syntax-update-1 | Passa |  |
| test\_6 (syntax-update-06.ru) | syntax-update-1 | Passa |  |
| test\_7 (syntax-update-07.ru) | syntax-update-1 | Passa |  |
| test\_8 (syntax-update-08.ru) | syntax-update-1 | Passa |  |
| test\_9 (syntax-update-09.ru) | syntax-update-1 | Passa |  |
| syntax-update-other-01 | syntax-update-2 | Passa |  |
| add-silent (ADD SILENT) | update-silent | Passa |  |
| add-to-default-silent (ADD SILENT TO DEFAULT) | update-silent | Passa |  |
| clear-default-silent (CLEAR SILENT DEFAULT) | update-silent | Passa |  |
| clear-silent (CLEAR SILENT GRAPH iri) | update-silent | Passa |  |
| copy-silent (COPY SILENT) | update-silent | Passa |  |
| copy-to-default-silent (COPY SILENT TO DEFAULT) | update-silent | Passa |  |
| create-silent (CREATE SILENT iri) | update-silent | Passa |  |
| drop-default-silent (DROP SILENT DEFAULT) | update-silent | Passa |  |
| drop-silent (DROP SILENT GRAPH iri) | update-silent | Passa |  |
| load-into-silent (LOAD SILENT INTO) | update-silent | Passa |  |
| load-silent (LOAD SILENT) | update-silent | Passa |  |
| move-silent (MOVE SILENT) | update-silent | Passa |  |
| move-to-default-silent (MOVE SILENT TO DEFAULT) | update-silent | Passa |  |

## SHACL

Il perimetro SHACL comprende 120 dei 121 test: resta fuori solo sparql/component/nodeValidator-001, l'unico ancora sht:proposed. Il runner non è ancora scritto, quindi nessun test è stato eseguito. Ci sono 98 test SHACL Core e 23 SHACL-SPARQL, dalla suite w3c/data-shapes al commit 0d4b2d0b. Ogni test è un file, indicato con il suo percorso.

Regole del runner, prese dalla [pagina W3C della test suite](https://w3c.github.io/data-shapes/data-shapes-test-suite/):

- Il grafo delle shape e il grafo dei dati sono i file di sht:shapesGraph e sht:dataGraph, letti con l'URL pubblicato come base. Quando entrambi valgono `<>`, è lo stesso file del test.
- Se il test attende un report, quello prodotto deve essere isomorfo a quello atteso, cioè al sottografo di mf:result. Del report prodotto si tengono solo sh:conforms, sh:result, i tipi di report e risultato, sh:focusNode, sh:resultPath con i nodi del path, sh:resultSeverity, sh:sourceConstraint, sh:sourceConstraintComponent, sh:sourceShape e sh:value. sh:resultMessage resta solo se il test lo attende. È la conformità piena, non il solo sh:conforms.
- Se il test attende sht:Failure, passa quando RDFSharp segnala un errore invece di produrre un report.
- Le parti di SHACL-SPARQL che RDFSharp non implementa restano nel perimetro e andranno in baseline, come FROM e WITH per SPARQL. Sono i componenti SPARQL con sh:validator (4 test nel perimetro) e sh:prefixes con sh:declare (15 test nel perimetro).

| Test | Parte | Atteso | Perimetro | Note |
| --- | --- | --- | --- | --- |
| core/complex/personexample | Core | Report | Dentro |  |
| core/complex/shacl-shacl | Core | Report | Dentro | dati in un file separato |
| core/misc/deactivated-001 | Core | Report | Dentro |  |
| core/misc/deactivated-002 | Core | Report | Dentro |  |
| core/misc/message-001 | Core | Report | Dentro |  |
| core/misc/severity-001 | Core | Report | Dentro |  |
| core/misc/severity-002 | Core | Report | Dentro |  |
| core/node/and-001 | Core | Report | Dentro |  |
| core/node/and-002 | Core | Report | Dentro |  |
| core/node/class-001 | Core | Report | Dentro |  |
| core/node/class-002 | Core | Report | Dentro |  |
| core/node/class-003 | Core | Report | Dentro |  |
| core/node/closed-001 | Core | Report | Dentro |  |
| core/node/closed-002 | Core | Report | Dentro |  |
| core/node/datatype-001 | Core | Report | Dentro |  |
| core/node/datatype-002 | Core | Report | Dentro |  |
| core/node/disjoint-001 | Core | Report | Dentro |  |
| core/node/equals-001 | Core | Report | Dentro |  |
| core/node/hasValue-001 | Core | Report | Dentro |  |
| core/node/in-001 | Core | Report | Dentro |  |
| core/node/languageIn-001 | Core | Report | Dentro |  |
| core/node/maxExclusive-001 | Core | Report | Dentro |  |
| core/node/maxInclusive-001 | Core | Report | Dentro |  |
| core/node/maxLength-001 | Core | Report | Dentro |  |
| core/node/minExclusive-001 | Core | Report | Dentro |  |
| core/node/minInclusive-001 | Core | Report | Dentro |  |
| core/node/minInclusive-002 | Core | Report | Dentro |  |
| core/node/minInclusive-003 | Core | Report | Dentro |  |
| core/node/minLength-001 | Core | Report | Dentro |  |
| core/node/node-001 | Core | Report | Dentro |  |
| core/node/nodeKind-001 | Core | Report | Dentro |  |
| core/node/not-001 | Core | Report | Dentro |  |
| core/node/not-002 | Core | Report | Dentro |  |
| core/node/or-001 | Core | Report | Dentro |  |
| core/node/pattern-001 | Core | Report | Dentro |  |
| core/node/pattern-002 | Core | Report | Dentro |  |
| core/node/qualified-001 | Core | Report | Dentro | dati in un file separato |
| core/node/xone-001 | Core | Report | Dentro |  |
| core/node/xone-duplicate | Core | Report | Dentro | dati in un file separato |
| core/path/path-alternative-001 | Core | Report | Dentro |  |
| core/path/path-complex-001 | Core | Report | Dentro |  |
| core/path/path-complex-002 | Core | Report | Dentro | dati in un file separato |
| core/path/path-inverse-001 | Core | Report | Dentro |  |
| core/path/path-oneOrMore-001 | Core | Report | Dentro |  |
| core/path/path-sequence-001 | Core | Report | Dentro |  |
| core/path/path-sequence-002 | Core | Report | Dentro |  |
| core/path/path-sequence-duplicate-001 | Core | Report | Dentro |  |
| core/path/path-strange-001 | Core | Report | Dentro |  |
| core/path/path-strange-002 | Core | Report | Dentro |  |
| core/path/path-unused-001 | Core | Report | Dentro | dati in un file separato |
| core/path/path-zeroOrMore-001 | Core | Report | Dentro |  |
| core/path/path-zeroOrOne-001 | Core | Report | Dentro |  |
| core/property/and-001 | Core | Report | Dentro |  |
| core/property/class-001 | Core | Report | Dentro |  |
| core/property/datatype-001 | Core | Report | Dentro |  |
| core/property/datatype-002 | Core | Report | Dentro |  |
| core/property/datatype-003 | Core | Report | Dentro |  |
| core/property/datatype-ill-formed | Core | Report | Dentro | dati in un file separato |
| core/property/disjoint-001 | Core | Report | Dentro |  |
| core/property/equals-001 | Core | Report | Dentro |  |
| core/property/hasValue-001 | Core | Report | Dentro |  |
| core/property/in-001 | Core | Report | Dentro |  |
| core/property/languageIn-001 | Core | Report | Dentro |  |
| core/property/lessThan-001 | Core | Report | Dentro |  |
| core/property/lessThan-002 | Core | Report | Dentro |  |
| core/property/lessThanOrEquals-001 | Core | Report | Dentro |  |
| core/property/maxCount-001 | Core | Report | Dentro |  |
| core/property/maxCount-002 | Core | Report | Dentro |  |
| core/property/maxExclusive-001 | Core | Report | Dentro |  |
| core/property/maxInclusive-001 | Core | Report | Dentro |  |
| core/property/maxLength-001 | Core | Report | Dentro |  |
| core/property/minCount-001 | Core | Report | Dentro |  |
| core/property/minCount-002 | Core | Report | Dentro |  |
| core/property/minExclusive-001 | Core | Report | Dentro |  |
| core/property/minExclusive-002 | Core | Report | Dentro |  |
| core/property/minLength-001 | Core | Report | Dentro |  |
| core/property/node-001 | Core | Report | Dentro |  |
| core/property/node-002 | Core | Report | Dentro |  |
| core/property/nodeKind-001 | Core | Report | Dentro |  |
| core/property/not-001 | Core | Report | Dentro |  |
| core/property/or-001 | Core | Report | Dentro |  |
| core/property/or-datatypes-001 | Core | Report | Dentro |  |
| core/property/pattern-001 | Core | Report | Dentro |  |
| core/property/pattern-002 | Core | Report | Dentro |  |
| core/property/property-001 | Core | Report | Dentro |  |
| core/property/qualifiedMinCountDisjoint-001 | Core | Report | Dentro |  |
| core/property/qualifiedValueShape-001 | Core | Report | Dentro |  |
| core/property/qualifiedValueShapesDisjoint-001 | Core | Report | Dentro |  |
| core/property/uniqueLang-001 | Core | Report | Dentro |  |
| core/property/uniqueLang-002 | Core | Report | Dentro | dati in un file separato |
| core/targets/multipleTargets-001 | Core | Report | Dentro |  |
| core/targets/targetClass-001 | Core | Report | Dentro |  |
| core/targets/targetClassImplicit-001 | Core | Report | Dentro |  |
| core/targets/targetNode-001 | Core | Report | Dentro |  |
| core/targets/targetObjectsOf-001 | Core | Report | Dentro |  |
| core/targets/targetSubjectsOf-001 | Core | Report | Dentro |  |
| core/targets/targetSubjectsOf-002 | Core | Report | Dentro |  |
| core/validation-reports/shared | Core | Report | Dentro | dati in un file separato |
| sparql/component/nodeValidator-001 | SHACL-SPARQL | Report | Fuori (proposed) | componente SPARQL (sh:validator), sh:prefixes |
| sparql/component/optional-001 | SHACL-SPARQL | Report | Dentro | componente SPARQL (sh:validator), sh:prefixes |
| sparql/component/propertyValidator-select-001 | SHACL-SPARQL | Report | Dentro | componente SPARQL (sh:validator), sh:prefixes |
| sparql/component/validator-001 | SHACL-SPARQL | Report | Dentro | componente SPARQL (sh:validator) |
| sparql/node/prefixes-001 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/node/sparql-001 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/node/sparql-002 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/node/sparql-003 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-001 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-002 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-003 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-004 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-005 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-006 | SHACL-SPARQL | sht:Failure | Dentro | sh:prefixes |
| sparql/pre-binding/pre-binding-007 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/shapesGraph-001 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
| sparql/pre-binding/unsupported-sparql-001 | SHACL-SPARQL | sht:Failure | Dentro |  |
| sparql/pre-binding/unsupported-sparql-002 | SHACL-SPARQL | sht:Failure | Dentro |  |
| sparql/pre-binding/unsupported-sparql-003 | SHACL-SPARQL | sht:Failure | Dentro |  |
| sparql/pre-binding/unsupported-sparql-004 | SHACL-SPARQL | sht:Failure | Dentro |  |
| sparql/pre-binding/unsupported-sparql-005 | SHACL-SPARQL | sht:Failure | Dentro |  |
| sparql/pre-binding/unsupported-sparql-006 | SHACL-SPARQL | sht:Failure | Dentro | componente SPARQL (sh:validator) |
| sparql/property/sparql-001 | SHACL-SPARQL | Report | Dentro | sh:prefixes |
