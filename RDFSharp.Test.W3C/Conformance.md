# RDFSharp conformance to the W3C test suites

Run of December 3, 2026 on branch `v4.1` with `RDFSharp.Test.W3C`. A test is either passing or listed in the baseline of its suite (`Baselines/*.txt`) with the code of its cause. See [AtGlance.md](AtGlance.md) for the summary gauges.

| Suite | Tests | Pass | Baselined | Pass rate |
| --- | --- | --- | --- | --- |
| RDF 1.1 | 993 | 796 | 197 | 80.2% |
| SPARQL 1.1 | 524 | 385 | 139 | 73.5% |
| SHACL 1.0 | 120 | 69 | 51 | 57.5% |

## RDF 1.1

RDFSharp passes 796 of the 993 RDF 1.1 syntax tests (80.2%). Suites from w3c/rdf-tests at commit c68f2340; `rdf-mt` is left out because RDFSharp has no entailment.

| Suite | Tests | Pass | Baselined |
| --- | --- | --- | --- |
| N-Triples | 70 | 62 | 8 |
| N-Quads | 87 | 73 | 14 |
| Turtle | 313 | 282 | 31 |
| TriG | 357 | 295 | 62 |
| RDF/XML | 166 | 84 | 82 |

| Code | Cause | Tests |
| --- | --- | --- |
| N1 | N-Triples/N-Quads accept malformed escapes, labels and IRIs | 14 |
| N2 | a comment right after a statement is refused | 2 |
| T1 | Turtle/TriG accept lone surrogate escapes | 20 |
| T3 | Turtle/TriG accept undeclared prefixes (resolved to the default namespace) | 4 |
| T4 | Turtle/TriG accept @BASE in upper case | 2 |
| T5 | TriG accepts other invalid documents | 1 |
| T6 | collections get extra rdf:type rdf:List triples | 19 |
| T7 | prefix names with dots or non-ASCII letters are refused | 6 |
| T8 | relative IRI resolution (RFC 3986) fails | 6 |
| T9 | TriG refuses statements without whitespace between terms | 1 |
| S1 | blank node graph names are refused | 10 |
| S2 | TriG puts default graph triples in a named graph | 30 |
| X1 | RDF/XML accepts forbidden rdf: names and rdf:ID misuse | 39 |
| X2 | RDF/XML xml:base resolution is wrong | 9 |
| X3 | RDF/XML rdf:ID on property elements (reification) unsupported | 6 |
| X4 | RDF/XML refuses ill-typed literals (legal in RDF) | 2 |
| X5 | RDF/XML other wrong output (containers, empty elements, XMLLiteral, reification) | 26 |

### N-Triples

| Test | Status | Cause |
| --- | --- | --- |
| nt-syntax-bad-bnode-01 | Baselined | N1 |
| nt-syntax-bad-bnode-02 | Baselined | N1 |
| nt-syntax-bad-esc-01 | Baselined | N1 |
| nt-syntax-bad-esc-02 | Baselined | N1 |
| nt-syntax-bad-esc-03 | Baselined | N1 |
| nt-syntax-bad-string-05 | Baselined | N1 |
| nt-syntax-bad-uri-09 | Baselined | N1 |
| comment_following_triple | Baselined | N2 |
| langtagged_string | Pass |  |
| lantag_with_subtag | Pass |  |
| literal | Pass |  |
| literal_all_controls | Pass |  |
| literal_all_punctuation | Pass |  |
| literal_ascii_boundaries | Pass |  |
| literal_with_2_dquotes | Pass |  |
| literal_with_2_squotes | Pass |  |
| literal_with_BACKSPACE | Pass |  |
| literal_with_CARRIAGE_RETURN | Pass |  |
| literal_with_CHARACTER_TABULATION | Pass |  |
| literal_with_dquote | Pass |  |
| literal_with_FORM_FEED | Pass |  |
| literal_with_LINE_FEED | Pass |  |
| literal_with_numeric_escape4 | Pass |  |
| literal_with_numeric_escape8 | Pass |  |
| literal_with_REVERSE_SOLIDUS | Pass |  |
| literal_with_REVERSE_SOLIDUS2 | Pass |  |
| literal_with_squote | Pass |  |
| literal_with_UTF8_boundaries | Pass |  |
| minimal_whitespace | Pass |  |
| nt-syntax-bad-base-01 | Pass |  |
| nt-syntax-bad-lang-01 | Pass |  |
| nt-syntax-bad-num-01 | Pass |  |
| nt-syntax-bad-num-02 | Pass |  |
| nt-syntax-bad-num-03 | Pass |  |
| nt-syntax-bad-prefix-01 | Pass |  |
| nt-syntax-bad-string-01 | Pass |  |
| nt-syntax-bad-string-02 | Pass |  |
| nt-syntax-bad-string-03 | Pass |  |
| nt-syntax-bad-string-04 | Pass |  |
| nt-syntax-bad-string-06 | Pass |  |
| nt-syntax-bad-string-07 | Pass |  |
| nt-syntax-bad-struct-01 | Pass |  |
| nt-syntax-bad-struct-02 | Pass |  |
| nt-syntax-bad-uri-01 | Pass |  |
| nt-syntax-bad-uri-02 | Pass |  |
| nt-syntax-bad-uri-03 | Pass |  |
| nt-syntax-bad-uri-04 | Pass |  |
| nt-syntax-bad-uri-05 | Pass |  |
| nt-syntax-bad-uri-06 | Pass |  |
| nt-syntax-bad-uri-07 | Pass |  |
| nt-syntax-bad-uri-08 | Pass |  |
| nt-syntax-bnode-01 | Pass |  |
| nt-syntax-bnode-02 | Pass |  |
| nt-syntax-bnode-03 | Pass |  |
| nt-syntax-datatypes-01 | Pass |  |
| nt-syntax-datatypes-02 | Pass |  |
| nt-syntax-file-01 | Pass |  |
| nt-syntax-file-02 | Pass |  |
| nt-syntax-file-03 | Pass |  |
| nt-syntax-str-esc-01 | Pass |  |
| nt-syntax-str-esc-02 | Pass |  |
| nt-syntax-str-esc-03 | Pass |  |
| nt-syntax-string-01 | Pass |  |
| nt-syntax-string-02 | Pass |  |
| nt-syntax-string-03 | Pass |  |
| nt-syntax-subm-01 | Pass |  |
| nt-syntax-uri-01 | Pass |  |
| nt-syntax-uri-02 | Pass |  |
| nt-syntax-uri-03 | Pass |  |
| nt-syntax-uri-04 | Pass |  |

### N-Quads

| Test | Status | Cause |
| --- | --- | --- |
| nt-syntax-bad-bnode-01 | Baselined | N1 |
| nt-syntax-bad-bnode-02 | Baselined | N1 |
| nt-syntax-bad-esc-01 | Baselined | N1 |
| nt-syntax-bad-esc-02 | Baselined | N1 |
| nt-syntax-bad-esc-03 | Baselined | N1 |
| nt-syntax-bad-string-05 | Baselined | N1 |
| nt-syntax-bad-uri-09 | Baselined | N1 |
| comment_following_triple | Baselined | N2 |
| nq-syntax-bnode-01 | Baselined | S1 |
| nq-syntax-bnode-02 | Baselined | S1 |
| nq-syntax-bnode-03 | Baselined | S1 |
| nq-syntax-bnode-04 | Baselined | S1 |
| nq-syntax-bnode-05 | Baselined | S1 |
| nq-syntax-bnode-06 | Baselined | S1 |
| langtagged_string | Pass |  |
| lantag_with_subtag | Pass |  |
| literal | Pass |  |
| literal_all_controls | Pass |  |
| literal_all_punctuation | Pass |  |
| literal_ascii_boundaries | Pass |  |
| literal_with_2_dquotes | Pass |  |
| literal_with_2_squotes | Pass |  |
| literal_with_BACKSPACE | Pass |  |
| literal_with_CARRIAGE_RETURN | Pass |  |
| literal_with_CHARACTER_TABULATION | Pass |  |
| literal_with_dquote | Pass |  |
| literal_with_FORM_FEED | Pass |  |
| literal_with_LINE_FEED | Pass |  |
| literal_with_numeric_escape4 | Pass |  |
| literal_with_numeric_escape8 | Pass |  |
| literal_with_REVERSE_SOLIDUS | Pass |  |
| literal_with_REVERSE_SOLIDUS2 | Pass |  |
| literal_with_squote | Pass |  |
| literal_with_UTF8_boundaries | Pass |  |
| minimal_whitespace | Pass |  |
| nq-syntax-bad-literal-01 | Pass |  |
| nq-syntax-bad-literal-02 | Pass |  |
| nq-syntax-bad-literal-03 | Pass |  |
| nq-syntax-bad-quint-01 | Pass |  |
| nq-syntax-bad-uri-01 | Pass |  |
| nq-syntax-uri-01 | Pass |  |
| nq-syntax-uri-02 | Pass |  |
| nq-syntax-uri-03 | Pass |  |
| nq-syntax-uri-04 | Pass |  |
| nq-syntax-uri-05 | Pass |  |
| nq-syntax-uri-06 | Pass |  |
| nt-syntax-bad-base-01 | Pass |  |
| nt-syntax-bad-lang-01 | Pass |  |
| nt-syntax-bad-num-01 | Pass |  |
| nt-syntax-bad-num-02 | Pass |  |
| nt-syntax-bad-num-03 | Pass |  |
| nt-syntax-bad-prefix-01 | Pass |  |
| nt-syntax-bad-string-01 | Pass |  |
| nt-syntax-bad-string-02 | Pass |  |
| nt-syntax-bad-string-03 | Pass |  |
| nt-syntax-bad-string-04 | Pass |  |
| nt-syntax-bad-string-06 | Pass |  |
| nt-syntax-bad-string-07 | Pass |  |
| nt-syntax-bad-struct-01 | Pass |  |
| nt-syntax-bad-struct-02 | Pass |  |
| nt-syntax-bad-uri-01 | Pass |  |
| nt-syntax-bad-uri-02 | Pass |  |
| nt-syntax-bad-uri-03 | Pass |  |
| nt-syntax-bad-uri-04 | Pass |  |
| nt-syntax-bad-uri-05 | Pass |  |
| nt-syntax-bad-uri-06 | Pass |  |
| nt-syntax-bad-uri-07 | Pass |  |
| nt-syntax-bad-uri-08 | Pass |  |
| nt-syntax-bnode-01 | Pass |  |
| nt-syntax-bnode-02 | Pass |  |
| nt-syntax-bnode-03 | Pass |  |
| nt-syntax-datatypes-01 | Pass |  |
| nt-syntax-datatypes-02 | Pass |  |
| nt-syntax-file-01 | Pass |  |
| nt-syntax-file-02 | Pass |  |
| nt-syntax-file-03 | Pass |  |
| nt-syntax-str-esc-01 | Pass |  |
| nt-syntax-str-esc-02 | Pass |  |
| nt-syntax-str-esc-03 | Pass |  |
| nt-syntax-string-01 | Pass |  |
| nt-syntax-string-02 | Pass |  |
| nt-syntax-string-03 | Pass |  |
| nt-syntax-subm-01 | Pass |  |
| nt-syntax-uri-01 | Pass |  |
| nt-syntax-uri-02 | Pass |  |
| nt-syntax-uri-03 | Pass |  |
| nt-syntax-uri-04 | Pass |  |

### Turtle

| Test | Status | Cause |
| --- | --- | --- |
| turtle-syntax-bad-numeric-escape-01 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-02 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-03 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-04 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-05 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-06 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-07 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-08 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-09 | Baselined | T1 |
| turtle-syntax-bad-numeric-escape-10 | Baselined | T1 |
| turtle-syntax-bad-prefix-01 | Baselined | T3 |
| turtle-syntax-bad-prefix-02 | Baselined | T3 |
| turtle-syntax-bad-base-02 | Baselined | T4 |
| blankNodePropertyList_containing_collection | Baselined | T6 |
| collection_object | Baselined | T6 |
| collection_subject | Baselined | T6 |
| first | Baselined | T6 |
| last | Baselined | T6 |
| nested_collection | Baselined | T6 |
| turtle-eval-lists-02 | Baselined | T6 |
| turtle-eval-lists-03 | Baselined | T6 |
| turtle-eval-lists-04 | Baselined | T6 |
| turtle-eval-lists-05 | Baselined | T6 |
| turtle-eval-lists-06 | Baselined | T6 |
| turtle-subm-08 | Baselined | T6 |
| prefix_with_non_leading_extras | Baselined | T7 |
| prefix_with_PN_CHARS_BASE_character_boundaries | Baselined | T7 |
| turtle-syntax-ns-dots | Baselined | T7 |
| IRI-resolution-01 | Baselined | T8 |
| IRI-resolution-02 | Baselined | T8 |
| IRI-resolution-07 | Baselined | T8 |
| anonymous_blank_node_object | Pass |  |
| anonymous_blank_node_subject | Pass |  |
| bareword_a_predicate | Pass |  |
| bareword_decimal | Pass |  |
| bareword_double | Pass |  |
| bareword_integer | Pass |  |
| blankNodePropertyList_as_object | Pass |  |
| blankNodePropertyList_as_object_containing_objectList | Pass |  |
| blankNodePropertyList_as_object_containing_objectList_of_two_objects | Pass |  |
| blankNodePropertyList_as_subject | Pass |  |
| blankNodePropertyList_with_multiple_triples | Pass |  |
| comment_following_localName | Pass |  |
| comment_following_PNAME_NS | Pass |  |
| default_namespace_IRI | Pass |  |
| double_lower_case_e | Pass |  |
| empty_collection | Pass |  |
| HYPHEN_MINUS_in_localName | Pass |  |
| IRI-resolution-08 | Pass |  |
| IRI_subject | Pass |  |
| IRI_with_all_punctuation | Pass |  |
| IRI_with_eight_digit_numeric_escape | Pass |  |
| IRI_with_four_digit_numeric_escape | Pass |  |
| IRIREF_datatype | Pass |  |
| labeled_blank_node_object | Pass |  |
| labeled_blank_node_subject | Pass |  |
| labeled_blank_node_with_leading_digit | Pass |  |
| labeled_blank_node_with_leading_underscore | Pass |  |
| labeled_blank_node_with_non_leading_extras | Pass |  |
| labeled_blank_node_with_PN_CHARS_BASE_character_boundaries | Pass |  |
| langtagged_LONG | Pass |  |
| langtagged_LONG_with_subtag | Pass |  |
| langtagged_non_LONG | Pass |  |
| lantag_with_subtag | Pass |  |
| LITERAL1 | Pass |  |
| LITERAL1_all_controls | Pass |  |
| LITERAL1_all_punctuation | Pass |  |
| LITERAL1_ascii_boundaries | Pass |  |
| LITERAL1_with_UTF8_boundaries | Pass |  |
| LITERAL2 | Pass |  |
| LITERAL2_ascii_boundaries | Pass |  |
| LITERAL2_with_UTF8_boundaries | Pass |  |
| literal_false | Pass |  |
| LITERAL_LONG1 | Pass |  |
| LITERAL_LONG1_ascii_boundaries | Pass |  |
| LITERAL_LONG1_with_1_squote | Pass |  |
| LITERAL_LONG1_with_2_squotes | Pass |  |
| LITERAL_LONG1_with_UTF8_boundaries | Pass |  |
| LITERAL_LONG2 | Pass |  |
| LITERAL_LONG2_ascii_boundaries | Pass |  |
| LITERAL_LONG2_with_1_squote | Pass |  |
| LITERAL_LONG2_with_2_squotes | Pass |  |
| LITERAL_LONG2_with_REVERSE_SOLIDUS | Pass |  |
| LITERAL_LONG2_with_UTF8_boundaries | Pass |  |
| literal_true | Pass |  |
| literal_with_BACKSPACE | Pass |  |
| literal_with_CARRIAGE_RETURN | Pass |  |
| literal_with_CHARACTER_TABULATION | Pass |  |
| literal_with_escaped_BACKSPACE | Pass |  |
| literal_with_escaped_CARRIAGE_RETURN | Pass |  |
| literal_with_escaped_CHARACTER_TABULATION | Pass |  |
| literal_with_escaped_FORM_FEED | Pass |  |
| literal_with_escaped_LINE_FEED | Pass |  |
| literal_with_FORM_FEED | Pass |  |
| literal_with_LINE_FEED | Pass |  |
| literal_with_numeric_escape4 | Pass |  |
| literal_with_numeric_escape8 | Pass |  |
| literal_with_REVERSE_SOLIDUS | Pass |  |
| localName_with_assigned_nfc_bmp_PN_CHARS_BASE_character_boundaries | Pass |  |
| localName_with_assigned_nfc_PN_CHARS_BASE_character_boundaries | Pass |  |
| localname_with_COLON | Pass |  |
| localName_with_leading_digit | Pass |  |
| localName_with_leading_underscore | Pass |  |
| localName_with_nfc_PN_CHARS_BASE_character_boundaries | Pass |  |
| localName_with_non_leading_extras | Pass |  |
| negative_numeric | Pass |  |
| nested_blankNodePropertyLists | Pass |  |
| number_sign_following_localName | Pass |  |
| number_sign_following_PNAME_NS | Pass |  |
| numeric_with_leading_0 | Pass |  |
| objectList_with_two_objects | Pass |  |
| old_style_base | Pass |  |
| old_style_prefix | Pass |  |
| percent_escaped_localName | Pass |  |
| positive_numeric | Pass |  |
| predicateObjectList_with_blankNodePropertyList_as_object | Pass |  |
| predicateObjectList_with_two_objectLists | Pass |  |
| prefix_only_IRI | Pass |  |
| prefix_reassigned_and_used | Pass |  |
| prefixed_IRI_object | Pass |  |
| prefixed_IRI_predicate | Pass |  |
| prefixed_name_datatype | Pass |  |
| repeated_semis_at_end | Pass |  |
| repeated_semis_not_at_end | Pass |  |
| reserved_escaped_localName | Pass |  |
| sole_blankNodePropertyList | Pass |  |
| SPARQL_style_base | Pass |  |
| SPARQL_style_prefix | Pass |  |
| turtle-eval-lists-01 | Pass |  |
| turtle-eval-struct-01 | Pass |  |
| turtle-eval-struct-02 | Pass |  |
| turtle-subm-01 | Pass |  |
| turtle-subm-02 | Pass |  |
| turtle-subm-03 | Pass |  |
| turtle-subm-04 | Pass |  |
| turtle-subm-05 | Pass |  |
| turtle-subm-06 | Pass |  |
| turtle-subm-07 | Pass |  |
| turtle-subm-09 | Pass |  |
| turtle-subm-10 | Pass |  |
| turtle-subm-11 | Pass |  |
| turtle-subm-12 | Pass |  |
| turtle-subm-13 | Pass |  |
| turtle-subm-14 | Pass |  |
| turtle-subm-15 | Pass |  |
| turtle-subm-16 | Pass |  |
| turtle-subm-17 | Pass |  |
| turtle-subm-18 | Pass |  |
| turtle-subm-19 | Pass |  |
| turtle-subm-20 | Pass |  |
| turtle-subm-21 | Pass |  |
| turtle-subm-22 | Pass |  |
| turtle-subm-23 | Pass |  |
| turtle-subm-24 | Pass |  |
| turtle-subm-25 | Pass |  |
| turtle-subm-26 | Pass |  |
| turtle-subm-27 | Pass |  |
| turtle-syntax-bad-base-01 | Pass |  |
| turtle-syntax-bad-base-03 | Pass |  |
| turtle-syntax-bad-blank-label-dot-end | Pass |  |
| turtle-syntax-bad-bnode-01 | Pass |  |
| turtle-syntax-bad-bnode-02 | Pass |  |
| turtle-syntax-bad-esc-01 | Pass |  |
| turtle-syntax-bad-esc-02 | Pass |  |
| turtle-syntax-bad-esc-03 | Pass |  |
| turtle-syntax-bad-esc-04 | Pass |  |
| turtle-syntax-bad-kw-01 | Pass |  |
| turtle-syntax-bad-kw-02 | Pass |  |
| turtle-syntax-bad-kw-03 | Pass |  |
| turtle-syntax-bad-kw-04 | Pass |  |
| turtle-syntax-bad-kw-05 | Pass |  |
| turtle-syntax-bad-lang-01 | Pass |  |
| turtle-syntax-bad-LITERAL2_with_langtag_and_datatype (turtle-syntax-bad-num-05) | Pass |  |
| turtle-syntax-bad-ln-dash-start | Pass |  |
| turtle-syntax-bad-ln-escape | Pass |  |
| turtle-syntax-bad-ln-escape-start | Pass |  |
| turtle-syntax-bad-missing-ns-dot-end | Pass |  |
| turtle-syntax-bad-missing-ns-dot-start | Pass |  |
| turtle-syntax-bad-n3-extras-01 | Pass |  |
| turtle-syntax-bad-n3-extras-02 | Pass |  |
| turtle-syntax-bad-n3-extras-03 | Pass |  |
| turtle-syntax-bad-n3-extras-04 | Pass |  |
| turtle-syntax-bad-n3-extras-05 | Pass |  |
| turtle-syntax-bad-n3-extras-06 | Pass |  |
| turtle-syntax-bad-n3-extras-07 | Pass |  |
| turtle-syntax-bad-n3-extras-08 | Pass |  |
| turtle-syntax-bad-n3-extras-09 | Pass |  |
| turtle-syntax-bad-n3-extras-10 | Pass |  |
| turtle-syntax-bad-n3-extras-11 | Pass |  |
| turtle-syntax-bad-n3-extras-12 | Pass |  |
| turtle-syntax-bad-n3-extras-13 | Pass |  |
| turtle-syntax-bad-ns-dot-end | Pass |  |
| turtle-syntax-bad-ns-dot-start | Pass |  |
| turtle-syntax-bad-num-01 | Pass |  |
| turtle-syntax-bad-num-02 | Pass |  |
| turtle-syntax-bad-num-03 | Pass |  |
| turtle-syntax-bad-num-04 | Pass |  |
| turtle-syntax-bad-num-05 | Pass |  |
| turtle-syntax-bad-number-dot-in-anon | Pass |  |
| turtle-syntax-bad-pname-01 | Pass |  |
| turtle-syntax-bad-pname-02 | Pass |  |
| turtle-syntax-bad-pname-03 | Pass |  |
| turtle-syntax-bad-prefix-03 | Pass |  |
| turtle-syntax-bad-prefix-04 | Pass |  |
| turtle-syntax-bad-prefix-05 | Pass |  |
| turtle-syntax-bad-string-01 | Pass |  |
| turtle-syntax-bad-string-02 | Pass |  |
| turtle-syntax-bad-string-03 | Pass |  |
| turtle-syntax-bad-string-04 | Pass |  |
| turtle-syntax-bad-string-05 | Pass |  |
| turtle-syntax-bad-string-06 | Pass |  |
| turtle-syntax-bad-string-07 | Pass |  |
| turtle-syntax-bad-struct-01 | Pass |  |
| turtle-syntax-bad-struct-02 | Pass |  |
| turtle-syntax-bad-struct-03 | Pass |  |
| turtle-syntax-bad-struct-04 | Pass |  |
| turtle-syntax-bad-struct-05 | Pass |  |
| turtle-syntax-bad-struct-06 | Pass |  |
| turtle-syntax-bad-struct-07 | Pass |  |
| turtle-syntax-bad-struct-08 | Pass |  |
| turtle-syntax-bad-struct-09 | Pass |  |
| turtle-syntax-bad-struct-10 | Pass |  |
| turtle-syntax-bad-struct-11 | Pass |  |
| turtle-syntax-bad-struct-12 | Pass |  |
| turtle-syntax-bad-struct-13 | Pass |  |
| turtle-syntax-bad-struct-14 | Pass |  |
| turtle-syntax-bad-struct-15 | Pass |  |
| turtle-syntax-bad-struct-16 | Pass |  |
| turtle-syntax-bad-struct-17 | Pass |  |
| turtle-syntax-bad-uri-01 | Pass |  |
| turtle-syntax-bad-uri-02 | Pass |  |
| turtle-syntax-bad-uri-03 | Pass |  |
| turtle-syntax-bad-uri-04 | Pass |  |
| turtle-syntax-bad-uri-05 | Pass |  |
| turtle-syntax-bad-uri-escape-01 | Pass |  |
| turtle-syntax-bad-uri-escape-02 | Pass |  |
| turtle-syntax-bad-uri-escape-03 | Pass |  |
| turtle-syntax-bad-uri-escape-04 | Pass |  |
| turtle-syntax-base-01 | Pass |  |
| turtle-syntax-base-02 | Pass |  |
| turtle-syntax-base-03 | Pass |  |
| turtle-syntax-base-04 | Pass |  |
| turtle-syntax-blank-label | Pass |  |
| turtle-syntax-bnode-01 | Pass |  |
| turtle-syntax-bnode-02 | Pass |  |
| turtle-syntax-bnode-03 | Pass |  |
| turtle-syntax-bnode-04 | Pass |  |
| turtle-syntax-bnode-05 | Pass |  |
| turtle-syntax-bnode-06 | Pass |  |
| turtle-syntax-bnode-07 | Pass |  |
| turtle-syntax-bnode-08 | Pass |  |
| turtle-syntax-bnode-09 | Pass |  |
| turtle-syntax-bnode-10 | Pass |  |
| turtle-syntax-datatypes-01 | Pass |  |
| turtle-syntax-datatypes-02 | Pass |  |
| turtle-syntax-file-01 | Pass |  |
| turtle-syntax-file-02 | Pass |  |
| turtle-syntax-file-03 | Pass |  |
| turtle-syntax-kw-01 | Pass |  |
| turtle-syntax-kw-02 | Pass |  |
| turtle-syntax-kw-03 | Pass |  |
| turtle-syntax-ln-colons | Pass |  |
| turtle-syntax-ln-dots | Pass |  |
| turtle-syntax-number-01 | Pass |  |
| turtle-syntax-number-02 | Pass |  |
| turtle-syntax-number-03 | Pass |  |
| turtle-syntax-number-04 | Pass |  |
| turtle-syntax-number-05 | Pass |  |
| turtle-syntax-number-06 | Pass |  |
| turtle-syntax-number-07 | Pass |  |
| turtle-syntax-number-08 | Pass |  |
| turtle-syntax-number-09 | Pass |  |
| turtle-syntax-number-10 | Pass |  |
| turtle-syntax-number-11 | Pass |  |
| turtle-syntax-number-12 | Pass |  |
| turtle-syntax-number-13 | Pass |  |
| turtle-syntax-pname-esc-01 | Pass |  |
| turtle-syntax-pname-esc-02 | Pass |  |
| turtle-syntax-pname-esc-03 | Pass |  |
| turtle-syntax-prefix-01 | Pass |  |
| turtle-syntax-prefix-02 | Pass |  |
| turtle-syntax-prefix-03 | Pass |  |
| turtle-syntax-prefix-04 | Pass |  |
| turtle-syntax-prefix-05 | Pass |  |
| turtle-syntax-prefix-06 | Pass |  |
| turtle-syntax-prefix-07 | Pass |  |
| turtle-syntax-prefix-08 | Pass |  |
| turtle-syntax-prefix-09 | Pass |  |
| turtle-syntax-str-esc-01 | Pass |  |
| turtle-syntax-str-esc-02 | Pass |  |
| turtle-syntax-str-esc-03 | Pass |  |
| turtle-syntax-string-01 | Pass |  |
| turtle-syntax-string-02 | Pass |  |
| turtle-syntax-string-03 | Pass |  |
| turtle-syntax-string-04 | Pass |  |
| turtle-syntax-string-05 | Pass |  |
| turtle-syntax-string-06 | Pass |  |
| turtle-syntax-string-07 | Pass |  |
| turtle-syntax-string-08 | Pass |  |
| turtle-syntax-string-09 | Pass |  |
| turtle-syntax-string-10 | Pass |  |
| turtle-syntax-string-11 | Pass |  |
| turtle-syntax-struct-01 | Pass |  |
| turtle-syntax-struct-02 | Pass |  |
| turtle-syntax-struct-03 | Pass |  |
| turtle-syntax-struct-04 | Pass |  |
| turtle-syntax-struct-05 | Pass |  |
| turtle-syntax-uri-01 | Pass |  |
| turtle-syntax-uri-02 | Pass |  |
| turtle-syntax-uri-03 | Pass |  |
| turtle-syntax-uri-04 | Pass |  |
| two_LITERAL_LONG2s | Pass |  |
| underscore_in_localName | Pass |  |

### TriG

| Test | Status | Cause |
| --- | --- | --- |
| alternating_bnode_graphs | Baselined | S1 |
| anonymous_blank_node_graph | Baselined | S1 |
| labeled_blank_node_graph | Baselined | S1 |
| trig-kw-graph-06 | Baselined | S1 |
| alternating_iri_graphs | Baselined | S2 |
| default_namespace_IRI | Baselined | S2 |
| IRI-resolution-08 | Baselined | S2 |
| langtagged_LONG_with_subtag | Baselined | S2 |
| LITERAL_LONG2_with_REVERSE_SOLIDUS | Baselined | S2 |
| localName_with_non_leading_extras | Baselined | S2 |
| old_style_base | Baselined | S2 |
| SPARQL_style_base | Baselined | S2 |
| trig-subm-01 | Baselined | S2 |
| trig-subm-02 | Baselined | S2 |
| trig-subm-03 | Baselined | S2 |
| trig-subm-04 | Baselined | S2 |
| trig-subm-05 | Baselined | S2 |
| trig-subm-06 | Baselined | S2 |
| trig-subm-07 | Baselined | S2 |
| trig-subm-09 | Baselined | S2 |
| trig-subm-13 | Baselined | S2 |
| trig-subm-14 | Baselined | S2 |
| trig-subm-15 | Baselined | S2 |
| trig-subm-16 | Baselined | S2 |
| trig-subm-17 | Baselined | S2 |
| trig-subm-18 | Baselined | S2 |
| trig-subm-19 | Baselined | S2 |
| trig-subm-20 | Baselined | S2 |
| trig-subm-21 | Baselined | S2 |
| trig-subm-22 | Baselined | S2 |
| trig-subm-23 | Baselined | S2 |
| trig-subm-24 | Baselined | S2 |
| trig-subm-27 | Baselined | S2 |
| two_LITERAL_LONG2s | Baselined | S2 |
| trig-syntax-bad-numeric-escape-01 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-02 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-03 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-04 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-05 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-06 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-07 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-08 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-09 | Baselined | T1 |
| trig-syntax-bad-numeric-escape-10 | Baselined | T1 |
| trig-syntax-bad-prefix-01 | Baselined | T3 |
| trig-syntax-bad-prefix-02 | Baselined | T3 |
| trig-syntax-bad-base-02 | Baselined | T4 |
| trig-turtle-bad-01 | Baselined | T5 |
| blankNodePropertyList_containing_collection | Baselined | T6 |
| collection_object | Baselined | T6 |
| collection_subject | Baselined | T6 |
| first | Baselined | T6 |
| last | Baselined | T6 |
| nested_collection | Baselined | T6 |
| trig-subm-08 | Baselined | T6 |
| prefix_with_non_leading_extras | Baselined | T7 |
| prefix_with_PN_CHARS_BASE_character_boundaries | Baselined | T7 |
| trig-syntax-ns-dots | Baselined | T7 |
| IRI-resolution-01 | Baselined | T8 |
| IRI-resolution-02 | Baselined | T8 |
| IRI-resolution-07 | Baselined | T8 |
| trig-syntax-minimal-whitespace-01 | Baselined | T9 |
| anonymous_blank_node_object | Pass |  |
| anonymous_blank_node_subject | Pass |  |
| bareword_a_predicate | Pass |  |
| bareword_decimal | Pass |  |
| bareword_double | Pass |  |
| bareword_integer | Pass |  |
| blankNodePropertyList_as_object | Pass |  |
| blankNodePropertyList_as_object_containing_objectList | Pass |  |
| blankNodePropertyList_as_object_containing_objectList_of_two_objects | Pass |  |
| blankNodePropertyList_as_subject | Pass |  |
| blankNodePropertyList_with_multiple_triples | Pass |  |
| comment_following_localName | Pass |  |
| comment_following_PNAME_NS | Pass |  |
| double_lower_case_e | Pass |  |
| empty_collection | Pass |  |
| HYPHEN_MINUS_in_localName | Pass |  |
| IRI_subject | Pass |  |
| IRI_with_all_punctuation | Pass |  |
| IRI_with_eight_digit_numeric_escape | Pass |  |
| IRI_with_four_digit_numeric_escape | Pass |  |
| IRIREF_datatype | Pass |  |
| labeled_blank_node_object | Pass |  |
| labeled_blank_node_subject | Pass |  |
| labeled_blank_node_with_leading_digit | Pass |  |
| labeled_blank_node_with_leading_underscore | Pass |  |
| labeled_blank_node_with_non_leading_extras | Pass |  |
| labeled_blank_node_with_PN_CHARS_BASE_character_boundaries | Pass |  |
| langtagged_LONG | Pass |  |
| langtagged_non_LONG | Pass |  |
| lantag_with_subtag | Pass |  |
| LITERAL1 | Pass |  |
| LITERAL1_all_controls | Pass |  |
| LITERAL1_all_punctuation | Pass |  |
| LITERAL1_ascii_boundaries | Pass |  |
| LITERAL1_with_UTF8_boundaries | Pass |  |
| LITERAL2 | Pass |  |
| LITERAL2_ascii_boundaries | Pass |  |
| LITERAL2_with_UTF8_boundaries | Pass |  |
| literal_false | Pass |  |
| LITERAL_LONG1 | Pass |  |
| LITERAL_LONG1_ascii_boundaries | Pass |  |
| LITERAL_LONG1_with_1_squote | Pass |  |
| LITERAL_LONG1_with_2_squotes | Pass |  |
| LITERAL_LONG1_with_UTF8_boundaries | Pass |  |
| LITERAL_LONG2 | Pass |  |
| LITERAL_LONG2_ascii_boundaries | Pass |  |
| LITERAL_LONG2_with_1_squote | Pass |  |
| LITERAL_LONG2_with_2_squotes | Pass |  |
| LITERAL_LONG2_with_UTF8_boundaries | Pass |  |
| literal_true | Pass |  |
| literal_with_BACKSPACE | Pass |  |
| literal_with_CARRIAGE_RETURN | Pass |  |
| literal_with_CHARACTER_TABULATION | Pass |  |
| literal_with_escaped_BACKSPACE | Pass |  |
| literal_with_escaped_CARRIAGE_RETURN | Pass |  |
| literal_with_escaped_CHARACTER_TABULATION | Pass |  |
| literal_with_escaped_FORM_FEED | Pass |  |
| literal_with_escaped_LINE_FEED | Pass |  |
| literal_with_FORM_FEED | Pass |  |
| literal_with_LINE_FEED | Pass |  |
| literal_with_numeric_escape4 | Pass |  |
| literal_with_numeric_escape8 | Pass |  |
| literal_with_REVERSE_SOLIDUS | Pass |  |
| localName_with_assigned_nfc_bmp_PN_CHARS_BASE_character_boundaries | Pass |  |
| localName_with_assigned_nfc_PN_CHARS_BASE_character_boundaries | Pass |  |
| localname_with_COLON | Pass |  |
| localName_with_leading_digit | Pass |  |
| localName_with_leading_underscore | Pass |  |
| localName_with_nfc_PN_CHARS_BASE_character_boundaries | Pass |  |
| negative_numeric | Pass |  |
| nested_blankNodePropertyLists | Pass |  |
| number_sign_following_localName | Pass |  |
| number_sign_following_PNAME_NS | Pass |  |
| numeric_with_leading_0 | Pass |  |
| objectList_with_two_objects | Pass |  |
| old_style_prefix | Pass |  |
| percent_escaped_localName | Pass |  |
| positive_numeric | Pass |  |
| predicateObjectList_with_blankNodePropertyList_as_object | Pass |  |
| predicateObjectList_with_two_objectLists | Pass |  |
| prefix_only_IRI | Pass |  |
| prefix_reassigned_and_used | Pass |  |
| prefixed_IRI_object | Pass |  |
| prefixed_IRI_predicate | Pass |  |
| prefixed_name_datatype | Pass |  |
| repeated_semis_at_end | Pass |  |
| repeated_semis_not_at_end | Pass |  |
| reserved_escaped_localName | Pass |  |
| sole_blankNodePropertyList | Pass |  |
| SPARQL_style_prefix | Pass |  |
| trig-bnodeplist-graph-01 (trig-bnodeplist-graph-bad-01) | Pass |  |
| trig-collection-graph-01 (trig-collection-graph-bad-01) | Pass |  |
| trig-collection-graph-02 (trig-collection-graph-bad-02) | Pass |  |
| trig-eval-struct-01 | Pass |  |
| trig-eval-struct-02 | Pass |  |
| trig-graph-bad-01 | Pass |  |
| trig-graph-bad-02 | Pass |  |
| trig-graph-bad-03 | Pass |  |
| trig-graph-bad-04 | Pass |  |
| trig-graph-bad-05 | Pass |  |
| trig-graph-bad-06 | Pass |  |
| trig-graph-bad-07 | Pass |  |
| trig-graph-bad-08 | Pass |  |
| trig-graph-bad-09 | Pass |  |
| trig-graph-bad-10 | Pass |  |
| trig-graph-bad-11 | Pass |  |
| trig-kw-graph-01 | Pass |  |
| trig-kw-graph-02 | Pass |  |
| trig-kw-graph-03 | Pass |  |
| trig-kw-graph-04 | Pass |  |
| trig-kw-graph-05 | Pass |  |
| trig-kw-graph-07 | Pass |  |
| trig-kw-graph-08 | Pass |  |
| trig-kw-graph-09 | Pass |  |
| trig-kw-graph-10 | Pass |  |
| trig-kw-graph-11 | Pass |  |
| trig-subm-10 | Pass |  |
| trig-subm-11 | Pass |  |
| trig-subm-12 | Pass |  |
| trig-subm-25 | Pass |  |
| trig-subm-26 | Pass |  |
| trig-syntax-bad-base-01 | Pass |  |
| trig-syntax-bad-base-03 | Pass |  |
| trig-syntax-bad-base-04 | Pass |  |
| trig-syntax-bad-base-05 | Pass |  |
| trig-syntax-bad-blank-label-dot-end | Pass |  |
| trig-syntax-bad-bnode-01 | Pass |  |
| trig-syntax-bad-bnode-02 | Pass |  |
| trig-syntax-bad-esc-01 | Pass |  |
| trig-syntax-bad-esc-02 | Pass |  |
| trig-syntax-bad-esc-03 | Pass |  |
| trig-syntax-bad-esc-04 | Pass |  |
| trig-syntax-bad-kw-01 | Pass |  |
| trig-syntax-bad-kw-02 | Pass |  |
| trig-syntax-bad-kw-03 | Pass |  |
| trig-syntax-bad-kw-04 | Pass |  |
| trig-syntax-bad-kw-05 | Pass |  |
| trig-syntax-bad-lang-01 | Pass |  |
| trig-syntax-bad-list-01 | Pass |  |
| trig-syntax-bad-list-02 | Pass |  |
| trig-syntax-bad-list-03 | Pass |  |
| trig-syntax-bad-list-04 | Pass |  |
| trig-syntax-bad-LITERAL2_with_langtag_and_datatype (trig-syntax-bad-num-05) | Pass |  |
| trig-syntax-bad-ln-dash-start | Pass |  |
| trig-syntax-bad-ln-escape | Pass |  |
| trig-syntax-bad-ln-escape-start | Pass |  |
| trig-syntax-bad-missing-ns-dot-end | Pass |  |
| trig-syntax-bad-missing-ns-dot-start | Pass |  |
| trig-syntax-bad-n3-extras-01 | Pass |  |
| trig-syntax-bad-n3-extras-02 | Pass |  |
| trig-syntax-bad-n3-extras-03 | Pass |  |
| trig-syntax-bad-n3-extras-04 | Pass |  |
| trig-syntax-bad-n3-extras-05 | Pass |  |
| trig-syntax-bad-n3-extras-06 | Pass |  |
| trig-syntax-bad-n3-extras-07 | Pass |  |
| trig-syntax-bad-n3-extras-08 | Pass |  |
| trig-syntax-bad-n3-extras-09 | Pass |  |
| trig-syntax-bad-n3-extras-10 | Pass |  |
| trig-syntax-bad-n3-extras-11 | Pass |  |
| trig-syntax-bad-n3-extras-12 | Pass |  |
| trig-syntax-bad-n3-extras-13 | Pass |  |
| trig-syntax-bad-ns-dot-end | Pass |  |
| trig-syntax-bad-ns-dot-start | Pass |  |
| trig-syntax-bad-num-01 | Pass |  |
| trig-syntax-bad-num-02 | Pass |  |
| trig-syntax-bad-num-03 | Pass |  |
| trig-syntax-bad-num-04 | Pass |  |
| trig-syntax-bad-num-05 | Pass |  |
| trig-syntax-bad-number-dot-in-anon | Pass |  |
| trig-syntax-bad-pname-01 | Pass |  |
| trig-syntax-bad-pname-02 | Pass |  |
| trig-syntax-bad-pname-03 | Pass |  |
| trig-syntax-bad-prefix-03 | Pass |  |
| trig-syntax-bad-prefix-04 | Pass |  |
| trig-syntax-bad-prefix-05 | Pass |  |
| trig-syntax-bad-prefix-06 | Pass |  |
| trig-syntax-bad-prefix-07 | Pass |  |
| trig-syntax-bad-string-01 | Pass |  |
| trig-syntax-bad-string-02 | Pass |  |
| trig-syntax-bad-string-03 | Pass |  |
| trig-syntax-bad-string-04 | Pass |  |
| trig-syntax-bad-string-05 | Pass |  |
| trig-syntax-bad-string-06 | Pass |  |
| trig-syntax-bad-string-07 | Pass |  |
| trig-syntax-bad-struct-02 | Pass |  |
| trig-syntax-bad-struct-03 | Pass |  |
| trig-syntax-bad-struct-04 | Pass |  |
| trig-syntax-bad-struct-05 | Pass |  |
| trig-syntax-bad-struct-06 | Pass |  |
| trig-syntax-bad-struct-07 | Pass |  |
| trig-syntax-bad-struct-09 | Pass |  |
| trig-syntax-bad-struct-10 | Pass |  |
| trig-syntax-bad-struct-12 | Pass |  |
| trig-syntax-bad-struct-13 | Pass |  |
| trig-syntax-bad-struct-14 | Pass |  |
| trig-syntax-bad-struct-15 | Pass |  |
| trig-syntax-bad-struct-16 | Pass |  |
| trig-syntax-bad-struct-17 | Pass |  |
| trig-syntax-bad-uri-01 | Pass |  |
| trig-syntax-bad-uri-02 | Pass |  |
| trig-syntax-bad-uri-03 | Pass |  |
| trig-syntax-bad-uri-04 | Pass |  |
| trig-syntax-bad-uri-05 | Pass |  |
| trig-syntax-bad-uri-escape-01 | Pass |  |
| trig-syntax-bad-uri-escape-02 | Pass |  |
| trig-syntax-bad-uri-escape-03 | Pass |  |
| trig-syntax-bad-uri-escape-04 | Pass |  |
| trig-syntax-base-01 | Pass |  |
| trig-syntax-base-02 | Pass |  |
| trig-syntax-base-03 | Pass |  |
| trig-syntax-base-04 | Pass |  |
| trig-syntax-blank-label | Pass |  |
| trig-syntax-bnode-01 | Pass |  |
| trig-syntax-bnode-02 | Pass |  |
| trig-syntax-bnode-03 | Pass |  |
| trig-syntax-bnode-04 | Pass |  |
| trig-syntax-bnode-05 | Pass |  |
| trig-syntax-bnode-06 | Pass |  |
| trig-syntax-bnode-07 | Pass |  |
| trig-syntax-bnode-08 | Pass |  |
| trig-syntax-bnode-09 | Pass |  |
| trig-syntax-bnode-10 | Pass |  |
| trig-syntax-datatypes-01 | Pass |  |
| trig-syntax-datatypes-02 | Pass |  |
| trig-syntax-file-01 | Pass |  |
| trig-syntax-file-02 | Pass |  |
| trig-syntax-file-03 | Pass |  |
| trig-syntax-kw-01 | Pass |  |
| trig-syntax-kw-02 | Pass |  |
| trig-syntax-kw-03 | Pass |  |
| trig-syntax-lists-01 | Pass |  |
| trig-syntax-lists-02 | Pass |  |
| trig-syntax-lists-03 | Pass |  |
| trig-syntax-lists-04 | Pass |  |
| trig-syntax-lists-05 | Pass |  |
| trig-syntax-ln-colons | Pass |  |
| trig-syntax-ln-dots | Pass |  |
| trig-syntax-number-01 | Pass |  |
| trig-syntax-number-02 | Pass |  |
| trig-syntax-number-03 | Pass |  |
| trig-syntax-number-04 | Pass |  |
| trig-syntax-number-05 | Pass |  |
| trig-syntax-number-06 | Pass |  |
| trig-syntax-number-07 | Pass |  |
| trig-syntax-number-08 | Pass |  |
| trig-syntax-number-09 | Pass |  |
| trig-syntax-number-10 | Pass |  |
| trig-syntax-number-11 | Pass |  |
| trig-syntax-number-12 | Pass |  |
| trig-syntax-number-13 | Pass |  |
| trig-syntax-pname-esc-01 | Pass |  |
| trig-syntax-pname-esc-02 | Pass |  |
| trig-syntax-pname-esc-03 | Pass |  |
| trig-syntax-prefix-01 | Pass |  |
| trig-syntax-prefix-02 | Pass |  |
| trig-syntax-prefix-03 | Pass |  |
| trig-syntax-prefix-04 | Pass |  |
| trig-syntax-prefix-05 | Pass |  |
| trig-syntax-prefix-06 | Pass |  |
| trig-syntax-prefix-07 | Pass |  |
| trig-syntax-prefix-08 | Pass |  |
| trig-syntax-prefix-09 | Pass |  |
| trig-syntax-str-esc-01 | Pass |  |
| trig-syntax-str-esc-02 | Pass |  |
| trig-syntax-str-esc-03 | Pass |  |
| trig-syntax-string-01 | Pass |  |
| trig-syntax-string-02 | Pass |  |
| trig-syntax-string-03 | Pass |  |
| trig-syntax-string-04 | Pass |  |
| trig-syntax-string-05 | Pass |  |
| trig-syntax-string-06 | Pass |  |
| trig-syntax-string-07 | Pass |  |
| trig-syntax-string-08 | Pass |  |
| trig-syntax-string-09 | Pass |  |
| trig-syntax-string-10 | Pass |  |
| trig-syntax-string-11 | Pass |  |
| trig-syntax-struct-01 | Pass |  |
| trig-syntax-struct-02 | Pass |  |
| trig-syntax-struct-03 | Pass |  |
| trig-syntax-struct-04 | Pass |  |
| trig-syntax-struct-05 | Pass |  |
| trig-syntax-struct-06 | Pass |  |
| trig-syntax-struct-07 | Pass |  |
| trig-syntax-uri-01 | Pass |  |
| trig-syntax-uri-02 | Pass |  |
| trig-syntax-uri-03 | Pass |  |
| trig-syntax-uri-04 | Pass |  |
| trig-turtle-01 | Pass |  |
| trig-turtle-02 | Pass |  |
| trig-turtle-03 | Pass |  |
| trig-turtle-04 | Pass |  |
| trig-turtle-05 | Pass |  |
| trig-turtle-06 | Pass |  |
| trig-turtle-bad-02 | Pass |  |
| underscore_in_localName | Pass |  |

### RDF/XML

| Test | Status | Cause |
| --- | --- | --- |
| rdf-containers-syntax-vs-schema-error001 | Baselined | X1 |
| rdf-containers-syntax-vs-schema-error002 | Baselined | X1 |
| rdfms-abouteach-error001 | Baselined | X1 |
| rdfms-abouteach-error002 | Baselined | X1 |
| rdfms-difference-between-ID-and-about-error1 | Baselined | X1 |
| rdfms-empty-property-elements-error001 | Baselined | X1 |
| rdfms-empty-property-elements-error002 | Baselined | X1 |
| rdfms-rdf-id-error001 | Baselined | X1 |
| rdfms-rdf-id-error002 | Baselined | X1 |
| rdfms-rdf-id-error004 | Baselined | X1 |
| rdfms-rdf-id-error005 | Baselined | X1 |
| rdfms-rdf-id-error006 | Baselined | X1 |
| rdfms-rdf-id-error007 | Baselined | X1 |
| rdfms-rdf-names-use-error-001 | Baselined | X1 |
| rdfms-rdf-names-use-error-002 | Baselined | X1 |
| rdfms-rdf-names-use-error-003 | Baselined | X1 |
| rdfms-rdf-names-use-error-004 | Baselined | X1 |
| rdfms-rdf-names-use-error-005 | Baselined | X1 |
| rdfms-rdf-names-use-error-006 | Baselined | X1 |
| rdfms-rdf-names-use-error-007 | Baselined | X1 |
| rdfms-rdf-names-use-error-008 | Baselined | X1 |
| rdfms-rdf-names-use-error-009 | Baselined | X1 |
| rdfms-rdf-names-use-error-010 | Baselined | X1 |
| rdfms-rdf-names-use-error-011 | Baselined | X1 |
| rdfms-rdf-names-use-error-012 | Baselined | X1 |
| rdfms-rdf-names-use-error-013 | Baselined | X1 |
| rdfms-rdf-names-use-error-014 | Baselined | X1 |
| rdfms-rdf-names-use-error-015 | Baselined | X1 |
| rdfms-rdf-names-use-error-016 | Baselined | X1 |
| rdfms-rdf-names-use-error-017 | Baselined | X1 |
| rdfms-rdf-names-use-error-018 | Baselined | X1 |
| rdfms-rdf-names-use-error-019 | Baselined | X1 |
| rdfms-rdf-names-use-error-020 | Baselined | X1 |
| rdfms-syntax-incomplete-error001 | Baselined | X1 |
| rdfms-syntax-incomplete-error002 | Baselined | X1 |
| rdfms-syntax-incomplete-error003 | Baselined | X1 |
| rdfms-syntax-incomplete-error004 | Baselined | X1 |
| rdfms-syntax-incomplete-error005 | Baselined | X1 |
| rdfms-syntax-incomplete-error006 | Baselined | X1 |
| xmlbase-test002 | Baselined | X2 |
| xmlbase-test003 | Baselined | X2 |
| xmlbase-test004 | Baselined | X2 |
| xmlbase-test006 | Baselined | X2 |
| xmlbase-test007 | Baselined | X2 |
| xmlbase-test009 | Baselined | X2 |
| xmlbase-test010 | Baselined | X2 |
| xmlbase-test013 | Baselined | X2 |
| xmlbase-test014 | Baselined | X2 |
| rdfms-empty-property-elements-test005 | Baselined | X3 |
| rdfms-empty-property-elements-test006 | Baselined | X3 |
| rdfms-empty-property-elements-test011 | Baselined | X3 |
| rdfms-empty-property-elements-test012 | Baselined | X3 |
| rdfms-not-id-and-resource-attr-test001 | Baselined | X3 |
| rdfms-reification-required-test002 | Baselined | X3 |
| datatypes-test002 | Baselined | X4 |
| rdf-containers-syntax-vs-schema-test004 | Baselined | X4 |
| rdf-charmod-literals-test001 | Baselined | X5 |
| rdf-containers-syntax-vs-schema-test001 | Baselined | X5 |
| rdf-containers-syntax-vs-schema-test002 | Baselined | X5 |
| rdf-containers-syntax-vs-schema-test003 | Baselined | X5 |
| rdf-containers-syntax-vs-schema-test007 | Baselined | X5 |
| rdf-containers-syntax-vs-schema-test008 | Baselined | X5 |
| rdf-element-not-mandatory-test001 | Baselined | X5 |
| rdf-ns-prefix-confusion-test0011 | Baselined | X5 |
| rdf-ns-prefix-confusion-test0012 | Baselined | X5 |
| rdf-ns-prefix-confusion-test0013 | Baselined | X5 |
| rdf-ns-prefix-confusion-test0014 | Baselined | X5 |
| rdfms-empty-property-elements-test002 | Baselined | X5 |
| rdfms-empty-property-elements-test008 | Baselined | X5 |
| rdfms-empty-property-elements-test013 | Baselined | X5 |
| rdfms-empty-property-elements-test014 | Baselined | X5 |
| rdfms-empty-property-elements-test015 | Baselined | X5 |
| rdfms-identity-anon-resources-test004 | Baselined | X5 |
| rdfms-not-id-and-resource-attr-test002 | Baselined | X5 |
| rdfms-not-id-and-resource-attr-test004 | Baselined | X5 |
| rdfms-not-id-and-resource-attr-test005 | Baselined | X5 |
| rdfms-rdf-names-use-test-031 | Baselined | X5 |
| rdfms-seq-representation-test001 | Baselined | X5 |
| rdfms-seq-representation-test002 | Baselined | X5 |
| rdfms-syntax-incomplete-test004 | Baselined | X5 |
| xml-canon-test001 | Baselined | X5 |
| xml-canon-test002 | Baselined | X5 |
| amp-in-url-test001 | Pass |  |
| datatypes-test001 | Pass |  |
| rdf-charmod-uris-test001 | Pass |  |
| rdf-charmod-uris-test002 | Pass |  |
| rdf-containers-syntax-vs-schema-test006 | Pass |  |
| rdf-node-element-test001 | Pass |  |
| rdf-ns-prefix-confusion-test0001 | Pass |  |
| rdf-ns-prefix-confusion-test0003 | Pass |  |
| rdf-ns-prefix-confusion-test0004 | Pass |  |
| rdf-ns-prefix-confusion-test0005 | Pass |  |
| rdf-ns-prefix-confusion-test0006 | Pass |  |
| rdf-ns-prefix-confusion-test0009 | Pass |  |
| rdf-ns-prefix-confusion-test0010 | Pass |  |
| rdfms-difference-between-ID-and-about-test1 | Pass |  |
| rdfms-difference-between-ID-and-about-test2 | Pass |  |
| rdfms-difference-between-ID-and-about-test3 | Pass |  |
| rdfms-duplicate-member-props-test001 | Pass |  |
| rdfms-empty-property-elements-test001 | Pass |  |
| rdfms-empty-property-elements-test004 | Pass |  |
| rdfms-empty-property-elements-test007 | Pass |  |
| rdfms-empty-property-elements-test010 | Pass |  |
| rdfms-empty-property-elements-test016 | Pass |  |
| rdfms-empty-property-elements-test017 | Pass |  |
| rdfms-identity-anon-resources-test001 | Pass |  |
| rdfms-identity-anon-resources-test002 | Pass |  |
| rdfms-identity-anon-resources-test003 | Pass |  |
| rdfms-identity-anon-resources-test005 | Pass |  |
| rdfms-para196-test001 | Pass |  |
| rdfms-rdf-id-error003 | Pass |  |
| rdfms-rdf-names-use-test-001 | Pass |  |
| rdfms-rdf-names-use-test-002 | Pass |  |
| rdfms-rdf-names-use-test-003 | Pass |  |
| rdfms-rdf-names-use-test-004 | Pass |  |
| rdfms-rdf-names-use-test-005 | Pass |  |
| rdfms-rdf-names-use-test-006 | Pass |  |
| rdfms-rdf-names-use-test-007 | Pass |  |
| rdfms-rdf-names-use-test-008 | Pass |  |
| rdfms-rdf-names-use-test-009 | Pass |  |
| rdfms-rdf-names-use-test-010 | Pass |  |
| rdfms-rdf-names-use-test-011 | Pass |  |
| rdfms-rdf-names-use-test-012 | Pass |  |
| rdfms-rdf-names-use-test-013 | Pass |  |
| rdfms-rdf-names-use-test-014 | Pass |  |
| rdfms-rdf-names-use-test-015 | Pass |  |
| rdfms-rdf-names-use-test-016 | Pass |  |
| rdfms-rdf-names-use-test-017 | Pass |  |
| rdfms-rdf-names-use-test-018 | Pass |  |
| rdfms-rdf-names-use-test-019 | Pass |  |
| rdfms-rdf-names-use-test-020 | Pass |  |
| rdfms-rdf-names-use-test-021 | Pass |  |
| rdfms-rdf-names-use-test-022 | Pass |  |
| rdfms-rdf-names-use-test-023 | Pass |  |
| rdfms-rdf-names-use-test-024 | Pass |  |
| rdfms-rdf-names-use-test-025 | Pass |  |
| rdfms-rdf-names-use-test-026 | Pass |  |
| rdfms-rdf-names-use-test-027 | Pass |  |
| rdfms-rdf-names-use-test-028 | Pass |  |
| rdfms-rdf-names-use-test-029 | Pass |  |
| rdfms-rdf-names-use-test-030 | Pass |  |
| rdfms-rdf-names-use-test-032 | Pass |  |
| rdfms-rdf-names-use-test-033 | Pass |  |
| rdfms-rdf-names-use-test-034 | Pass |  |
| rdfms-rdf-names-use-test-035 | Pass |  |
| rdfms-rdf-names-use-test-036 | Pass |  |
| rdfms-rdf-names-use-test-037 | Pass |  |
| rdfms-rdf-names-use-warn-001 | Pass |  |
| rdfms-rdf-names-use-warn-002 | Pass |  |
| rdfms-rdf-names-use-warn-003 | Pass |  |
| rdfms-reification-required-test001 | Pass |  |
| rdfms-syntax-incomplete-test001 | Pass |  |
| rdfms-syntax-incomplete-test002 | Pass |  |
| rdfms-syntax-incomplete-test003 | Pass |  |
| rdfms-uri-substructure-test001 | Pass |  |
| rdfms-xmllang-test003 | Pass |  |
| rdfms-xmllang-test004 | Pass |  |
| rdfms-xmllang-test005 | Pass |  |
| rdfms-xmllang-test006 | Pass |  |
| rdfs-domain-and-range-test001 | Pass |  |
| rdfs-domain-and-range-test002 | Pass |  |
| unrecognised-xml-attributes-test001 | Pass |  |
| unrecognised-xml-attributes-test002 | Pass |  |
| xmlbase-test001 | Pass |  |
| xmlbase-test008 | Pass |  |
| xmlbase-test011 | Pass |  |

## SPARQL 1.1

RDFSharp passes 385 of the 524 SPARQL 1.1 tests in scope (73.5%). Suites from w3c/rdf-tests at commit c68f2340. Out of scope: `service`, `protocol`, `graph-store-protocol`, `service-description` and `entailment`, which test HTTP servers, remote endpoints or reasoners. Expected results are read only with RDFSharp's own readers; language tags compare without case and `xsd:string` equals a simple literal (RDF 1.1), numbers are not canonicalized.

| Folder | Kind | Tests | Pass | Baselined |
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

| Code | Cause | Tests |
| --- | --- | --- |
| Q1 | FROM and FROM NAMED are refused by design (the caller supplies the dataset) | 5 |
| Q2 | WITH and USING are refused by design (the caller supplies the dataset) | 18 |
| Q3 | an empty GRAPH pattern is refused | 7 |
| Q4 | XSD constructor functions (casts) are not supported | 8 |
| Q5 | CONCAT and COALESCE with fewer than 2 arguments are refused | 4 |
| Q6 | blank nodes in INSERT DATA templates are refused | 2 |
| Q7 | other valid syntax is refused (path in a collection, + before a variable, empty request) | 5 |
| Q8 | invalid queries and updates are accepted | 20 |
| R1 | the SRX reader refuses blank node bindings | 4 |
| R2 | the expected results are in a format RDFSharp cannot read (SRJ, TSV, result-set graph) | 10 |
| R3 | no CSV or TSV results writer | 4 |
| N1 | numeric results in a non-canonical lexical form (the value is right) | 11 |
| D1 | dates and times lose their timezone | 4 |
| U1 | string functions count UTF-16 code units instead of characters | 3 |
| L1 | string functions drop the language tag | 5 |
| E1 | functions return a value where SPARQL requires a type error | 6 |
| F1 | IRI()/URI() and the REPLACE i flag give wrong results | 2 |
| A1 | aggregates over an empty set without GROUP BY give no row | 2 |
| A2 | GROUP BY (expression AS ?var) leaves the variable unbound | 1 |
| M1 | MINUS gives wrong results on partially bound solutions | 2 |
| G1 | wrong results on datasets with named graphs | 5 |
| P1 | property paths give wrong results (duplicates, alternatives in sequences, constant start) | 4 |
| V1 | post-query VALUES combined with GROUP BY gives wrong results | 4 |
| C1 | CONSTRUCT templates with collections produce no triples | 1 |
| B1 | blank nodes of two INSERT WHERE operations in one request are merged | 2 |

### Query

| Test | Folder | Status | Cause |
| --- | --- | --- | --- |
| graph-from-named-1 (VALUES inside GRAPH binding the graph name variable, with FROM NAMED) | bindings | Baselined | Q1 |
| graph-from-named-2 (Graph name variable bound outside GRAPH to graphs outside the dataset, with FROM NAMED) | bindings | Baselined | Q1 |
| graph-from-named-3 (GRAPH with a fixed IRI outside the dataset around VALUES, with FROM NAMED) | bindings | Baselined | Q1 |
| constructwhere04 (constructwhere04 - CONSTRUCT WHERE) | construct | Baselined | Q1 |
| test_42 (syntax-construct-where-02.rq) | syntax-query | Baselined | Q1 |
| graph (VALUES inside GRAPH binding the same variable as the graph name) | bindings | Baselined | Q3 |
| graph-no-var (VALUES inside GRAPH not mentioning the graph name variable) | bindings | Baselined | Q3 |
| pp06 ((pp06) Path with two graphs) | property-path | Baselined | Q3 |
| pp07 ((pp07) Path with one graph) | property-path | Baselined | Q3 |
| pp34 ((pp34) Named Graph 1) | property-path | Baselined | Q3 |
| pp35 ((pp35) Named Graph 2) | property-path | Baselined | Q3 |
| subquery15 (sq15 - Subquery with OFFSET/LIMIT over VALUES inside GRAPH) | subquery | Baselined | Q3 |
| agg-err-02 (Protect from error in AVG) | aggregates | Baselined | Q4 |
| agg-group-fn (GROUP BY with a function) | aggregates | Baselined | Q4 |
| cast-bool (xsd:boolean cast) | cast | Baselined | Q4 |
| cast-decimal (xsd:decimal cast) | cast | Baselined | Q4 |
| cast-double (xsd:double cast) | cast | Baselined | Q4 |
| cast-float (xsd:float cast) | cast | Baselined | Q4 |
| cast-int (xsd:integer cast) | cast | Baselined | Q4 |
| cast-string (xsd:string cast) | cast | Baselined | Q4 |
| coalesce-empty (COALESCE() without arguments) | functions | Baselined | Q5 |
| coalesce01 (COALESCE()) | functions | Baselined | Q5 |
| concat-empty (CONCAT() without parameter) | functions | Baselined | Q5 |
| concat-single (CONCAT() with a single parameter) | functions | Baselined | Q5 |
| test_4 (syntax-select-expr-04.rq) | syntax-query | Baselined | Q7 |
| test_pp_coll (syn-pp-in-collection) | syntax-query | Baselined | Q7 |
| agg08 (COUNT 8) | aggregates | Baselined | Q8 |
| agg09 (COUNT 9) | aggregates | Baselined | Q8 |
| agg10 (COUNT 10) | aggregates | Baselined | Q8 |
| agg11 (COUNT 11) | aggregates | Baselined | Q8 |
| agg12 (COUNT 12) | aggregates | Baselined | Q8 |
| group06 (Group-6) | grouping | Baselined | Q8 |
| group07 (Group-7) | grouping | Baselined | Q8 |
| test_43 (syn-bad-01.rq) | syntax-query | Baselined | Q8 |
| test_44 (syn-bad-02.rq) | syntax-query | Baselined | Q8 |
| test_45 (syn-bad-03.rq) | syntax-query | Baselined | Q8 |
| test_49 (syn-bad-07.rq) | syntax-query | Baselined | Q8 |
| test_50 (syn-bad-08.rq) | syntax-query | Baselined | Q8 |
| test_51 (syntax-bindings-09.rq) | syntax-query | Baselined | Q8 |
| test_65 (syntax-SELECTscope2) | syntax-query | Baselined | Q8 |
| test_codepoint_invalid_escaped_bad_06 (\u unicode codepoint escaping in literal using partial surrogate pair) | syntax-query | Baselined | Q8 |
| test_group_by_values_scope_03 (GROUP BY with trailing VALUES variable reassigned by SELECT expression) | syntax-query | Baselined | Q8 |
| test_pn_bad_05 (syn-bad-pname-05) | syntax-query | Baselined | Q8 |
| test_pn_bad_07 (syn-bad-pname-07) | syntax-query | Baselined | Q8 |
| bnode01 (BNODE(str)) | functions | Baselined | R1 |
| bnode02 (BNODE()) | functions | Baselined | R1 |
| plus-1-corrected | functions | Baselined | R1 |
| plus-2-corrected | functions | Baselined | R1 |
| agg-empty-group-count-1 (COUNT: no match, with group) | aggregates | Baselined | R2 |
| agg-empty-group-count-2 (COUNT: no match, no group) | aggregates | Baselined | R2 |
| agg-empty-group-count-graph (COUNT: no GROUP BY inside of GRAPH) | aggregates | Baselined | R2 |
| tsv01 (tsv01 - TSV Result Format) | csv-tsv-res | Baselined | R2 |
| tsv02 (tsv02 - TSV Result Format) | csv-tsv-res | Baselined | R2 |
| tsv03 (tsv03 - TSV Result Format) | csv-tsv-res | Baselined | R2 |
| jsonres01 (jsonres01 - JSON Result Format) | json-res | Baselined | R2 |
| jsonres02 (jsonres02 - JSON Result Format) | json-res | Baselined | R2 |
| jsonres03 (jsonres03 - JSON Result Format) | json-res | Baselined | R2 |
| jsonres04 (jsonres04 - JSON Result Format) | json-res | Baselined | R2 |
| csv01 (csv01 - CSV Result Format) | csv-tsv-res | Baselined | R3 |
| csv02 (cvs02 - CSV Result Format) | csv-tsv-res | Baselined | R3 |
| csv03 (csv03 - CSV Result Format) | csv-tsv-res | Baselined | R3 |
| csv04 (csv04 - CSV Result Format with CRLF line endings) | csv-tsv-res | Baselined | R3 |
| agg-avg-02 (AVG with GROUP BY) | aggregates | Baselined | N1 |
| agg-max-01 (MAX) | aggregates | Baselined | N1 |
| agg-max-02 (MAX with GROUP BY) | aggregates | Baselined | N1 |
| agg-max-distinct (MAX DISTINCT with GROUP BY) | aggregates | Baselined | N1 |
| agg-min-02 (MIN with GROUP BY) | aggregates | Baselined | N1 |
| agg-min-distinct (MIN DISTINCT with GROUP BY) | aggregates | Baselined | N1 |
| agg-sum-02 (SUM with GROUP BY) | aggregates | Baselined | N1 |
| ceil01 (CEIL()) | functions | Baselined | N1 |
| floor01 (FLOOR()) | functions | Baselined | N1 |
| round01 (ROUND()) | functions | Baselined | N1 |
| seconds (SECONDS()) | functions | Baselined | N1 |
| hours (HOURS()) | functions | Baselined | D1 |
| timezone (TIMEZONE()) | functions | Baselined | D1 |
| tz (TZ()) | functions | Baselined | D1 |
| temporal-proximity-by-exclusion-nex-1 (Medical, temporal proximity by exclusion (NOT EXISTS)) | negation | Baselined | D1 |
| length01-non-bmp (STRLEN() on non-BMP unicode strings) | functions | Baselined | U1 |
| substring01-non-bmp (SUBSTR() (3-argument) on non-BMP unicode strings) | functions | Baselined | U1 |
| substring02-non-bmp (SUBSTR() (2-argument) on non-BMP unicode strings) | functions | Baselined | U1 |
| agg-groupconcat-04 (GROUP_CONCAT with same language tag) | aggregates | Baselined | L1 |
| agg-groupconcat-05 (GROUP_CONCAT with different language tags) | aggregates | Baselined | L1 |
| agg-groupconcat-06 (GROUP_CONCAT with one element) | aggregates | Baselined | L1 |
| concat02 (CONCAT() 2) | functions | Baselined | L1 |
| replace01 (REPLACE()) | functions | Baselined | L1 |
| if01 (IF()) | functions | Baselined | E1 |
| strafter02 (STRAFTER() datatyping) | functions | Baselined | E1 |
| strbefore02 (STRBEFORE() datatyping) | functions | Baselined | E1 |
| strdt01 (STRDT()) | functions | Baselined | E1 |
| strdt03-rdf11 (STRDT() TypeErrors (updated for RDF 1.1)) | functions | Baselined | E1 |
| projexp07 (Expression has variable that may be unbound) | project-expression | Baselined | E1 |
| iri01 (IRI()/URI()) | functions | Baselined | F1 |
| replace-case-insensitive (REPLACE() with the 'i' option) | functions | Baselined | F1 |
| agg-avg-03 (AVG with empty group (value defined to be 0)) | aggregates | Baselined | A1 |
| agg-empty-group-max-2 (agg on empty set, no grouping) | aggregates | Baselined | A1 |
| group04 (Group-4) | grouping | Baselined | A2 |
| full-minuend (Subtraction with MINUS from a fully bound minuend) | negation | Baselined | M1 |
| partial-minuend (Subtraction with MINUS from a partially bound minuend) | negation | Baselined | M1 |
| exists-graph-variable (GRAPH variable inside of EXISTS is bound to external variable) | exists | Baselined | G1 |
| graph-minus (outer GRAPH operator does not affect MINUS disjointness) | negation | Baselined | G1 |
| subquery03 (sq03 - Subquery within graph pattern, graph variable is not bound) | subquery | Baselined | G1 |
| subquery04 (sq04 - Subquery within graph pattern, default graph does not apply) | subquery | Baselined | G1 |
| subquery16 (sq16 - Subquery with ORDER BY/OFFSET/LIMIT inside GRAPH) | subquery | Baselined | G1 |
| pp11 ((pp11) Simple path and two paths to same target node) | property-path | Baselined | P1 |
| pp31 ((pp31) Operator precedence 2) | property-path | Baselined | P1 |
| zero_or_more_set_start (* with start being a constant on the empty dataset) | property-path | Baselined | P1 |
| zero_or_one_set_start (? with start being a constant on the empty dataset) | property-path | Baselined | P1 |
| values-construct-group-by (Post-query VALUES with CONSTRUCT and GROUP BY) | bindings | Baselined | V1 |
| values-group-by-projection (Post-query VALUES with GROUP BY and projected VALUES variable) | bindings | Baselined | V1 |
| values-group-by-select-expression (Post-query VALUES with GROUP BY and VALUES variable in SELECT expression) | bindings | Baselined | V1 |
| values-group-order-by (Post-query VALUES with GROUP BY and ORDER BY) | bindings | Baselined | V1 |
| constructlist (CONSTRUCT list) | construct | Baselined | C1 |
| agg-avg-01 (AVG) | aggregates | Pass |  |
| agg-avg-distinct (AVG DISTINCT with GROUP BY) | aggregates | Pass |  |
| agg-count-distinct (COUNT DISTINCT with GROUP BY) | aggregates | Pass |  |
| agg-count-rows-distinct (COUNT(DISTINCT *) with GROUP BY) | aggregates | Pass |  |
| agg-empty-group-max-1 (agg on empty set, explicit grouping) | aggregates | Pass |  |
| agg-err-01 (Error in AVG) | aggregates | Pass |  |
| agg-group-builtin (GROUP BY with a built-in function) | aggregates | Pass |  |
| agg-groupconcat-01 (GROUP_CONCAT 1) | aggregates | Pass |  |
| agg-groupconcat-02 (GROUP_CONCAT 2) | aggregates | Pass |  |
| agg-groupconcat-03 (GROUP_CONCAT with SEPARATOR) | aggregates | Pass |  |
| agg-groupconcat-distinct (GROUP_CONCAT DISTINCT) | aggregates | Pass |  |
| agg-min-01 (MIN) | aggregates | Pass |  |
| agg-multiple-having (HAVING: multiple conditions) | aggregates | Pass |  |
| agg-sample-01 (SAMPLE) | aggregates | Pass |  |
| agg-sample-distinct (SAMPLE DISTINCT) | aggregates | Pass |  |
| agg-sum-01 (SUM) | aggregates | Pass |  |
| agg-sum-distinct (SUM DISTINCT with GROUP BY) | aggregates | Pass |  |
| agg01 (COUNT 1) | aggregates | Pass |  |
| agg02 (COUNT 2) | aggregates | Pass |  |
| agg03 (COUNT 3) | aggregates | Pass |  |
| agg04 (COUNT 4) | aggregates | Pass |  |
| agg05 (COUNT 5) | aggregates | Pass |  |
| agg06 (COUNT 6) | aggregates | Pass |  |
| agg07 (COUNT 7) | aggregates | Pass |  |
| agg08b (COUNT 8b) | aggregates | Pass |  |
| bind01 (bind01 - BIND) | bind | Pass |  |
| bind02 (bind02 - BIND) | bind | Pass |  |
| bind03 (bind03 - BIND) | bind | Pass |  |
| bind04 (bind04 - BIND) | bind | Pass |  |
| bind05 (bind05 - BIND) | bind | Pass |  |
| bind06 (bind06 - BIND) | bind | Pass |  |
| bind07 (bind07 - BIND) | bind | Pass |  |
| bind08 (bind08 - BIND) | bind | Pass |  |
| bind10 (bind10 - BIND scoping - Variable in filter not in scope) | bind | Pass |  |
| bind11 (bind11 - BIND scoping - Variable in filter in scope) | bind | Pass |  |
| inline1 (Inline VALUES graph pattern) | bindings | Pass |  |
| inline2 (Post-subquery VALUES) | bindings | Pass |  |
| values-ask (Post-query VALUES with ASK) | bindings | Pass |  |
| values-construct (Post-query VALUES with CONSTRUCT) | bindings | Pass |  |
| values-construct-limit (Post-query VALUES with CONSTRUCT and LIMIT) | bindings | Pass |  |
| values-distinct (Post-query VALUES with DISTINCT) | bindings | Pass |  |
| values-group-by-join (Post-query VALUES with GROUP BY joined on the grouping variable) | bindings | Pass |  |
| values-no-vars-no-rows (Post-query VALUES without variables and without rows) | bindings | Pass |  |
| values-no-vars-two-rows (Post-query VALUES without variables and with two rows) | bindings | Pass |  |
| values-offset-limit (Post-query VALUES with OFFSET and LIMIT) | bindings | Pass |  |
| values-order-by (Post-query VALUES with ORDER BY) | bindings | Pass |  |
| values-select-star (Post-query VALUES with SELECT *) | bindings | Pass |  |
| values-subquery-offset-limit (Post-subquery VALUES with OFFSET and LIMIT) | bindings | Pass |  |
| values1 (Post-query VALUES with subj-var, 1 row) | bindings | Pass |  |
| values2 (Post-query VALUES with obj-var, 1 row) | bindings | Pass |  |
| values3 (Post-query VALUES with 2 obj-vars, 1 row) | bindings | Pass |  |
| values4 (Post-query VALUES with 2 obj-vars, 1 row with UNDEF) | bindings | Pass |  |
| values5 (Post-query VALUES with 2 obj-vars, 2 rows with UNDEF) | bindings | Pass |  |
| values6 (Post-query VALUES with pred-var, 1 row) | bindings | Pass |  |
| values7 (Post-query VALUES with (OPTIONAL) obj-var, 1 row) | bindings | Pass |  |
| values8 (Post-query VALUES with subj/obj-vars, 2 rows with UNDEF) | bindings | Pass |  |
| constructwhere01 (constructwhere01 - CONSTRUCT WHERE) | construct | Pass |  |
| constructwhere02 (constructwhere02 - CONSTRUCT WHERE) | construct | Pass |  |
| constructwhere03 (constructwhere03 - CONSTRUCT WHERE) | construct | Pass |  |
| constructwhere05 (constructwhere05 - CONSTRUCT WHERE) | construct | Pass |  |
| constructwhere06 (constructwhere06 - CONSTRUCT WHERE) | construct | Pass |  |
| exists01 (Exists with one constant) | exists | Pass |  |
| exists02 (Exists with ground triple) | exists | Pass |  |
| exists03 (Exists within graph pattern) | exists | Pass |  |
| exists04 (Nested positive exists) | exists | Pass |  |
| exists05 (Nested negative exists in positive exists) | exists | Pass |  |
| abs01 (ABS()) | functions | Pass |  |
| concat01 (CONCAT()) | functions | Pass |  |
| contains01 (CONTAINS()) | functions | Pass |  |
| day (DAY()) | functions | Pass |  |
| encode01 (ENCODE_FOR_URI()) | functions | Pass |  |
| encode01-non-bmp (ENCODE_FOR_URI() on non-BMP unicode strings) | functions | Pass |  |
| ends01 (STRENDS()) | functions | Pass |  |
| if02 (IF() error propogation) | functions | Pass |  |
| in01 (IN 1) | functions | Pass |  |
| in02 (IN 2) | functions | Pass |  |
| iri02 (IRI()/URI() when the input is an IRI) | functions | Pass |  |
| isnumeric01 (isNumeric()) | functions | Pass |  |
| lcase01 (LCASE()) | functions | Pass |  |
| lcase01-non-bmp (LCASE() on non-BMP unicode strings) | functions | Pass |  |
| length01 (STRLEN()) | functions | Pass |  |
| md5-01 (MD5()) | functions | Pass |  |
| md5-02 (MD5() over Unicode data) | functions | Pass |  |
| minutes (MINUTES()) | functions | Pass |  |
| month (MONTH()) | functions | Pass |  |
| notin01 (NOT IN 1) | functions | Pass |  |
| notin02 (NOT IN 2) | functions | Pass |  |
| now01 (NOW()) | functions | Pass |  |
| rand01 (RAND()) | functions | Pass |  |
| replace02 (REPLACE() with overlapping pattern) | functions | Pass |  |
| replace03 (REPLACE() with captured substring) | functions | Pass |  |
| sha1-01 (SHA1()) | functions | Pass |  |
| sha1-02 (SHA1() on Unicode data) | functions | Pass |  |
| sha256-01 (SHA256()) | functions | Pass |  |
| sha256-02 (SHA256() on Unicode data) | functions | Pass |  |
| sha384-01 (SHA384()) | functions | Pass |  |
| sha384-02 (SHA384() on Unicode data) | functions | Pass |  |
| sha512-01 (SHA512()) | functions | Pass |  |
| sha512-02 (SHA512() on Unicode data) | functions | Pass |  |
| starts01 (STRSTARTS()) | functions | Pass |  |
| strafter01a (STRAFTER()) | functions | Pass |  |
| strbefore01a (STRBEFORE()) | functions | Pass |  |
| strdt02 (STRDT(STR())) | functions | Pass |  |
| strlang01 (STRLANG()) | functions | Pass |  |
| strlang02 (STRLANG(STR())) | functions | Pass |  |
| strlang03-rdf11 (STRLANG() TypeErrors (updated for RDF 1.1)) | functions | Pass |  |
| strlang04 (STRLANG() with language tags differing in case) | functions | Pass |  |
| struuid01 (STRUUID() pattern match) | functions | Pass |  |
| substring01 (SUBSTR() (3-argument)) | functions | Pass |  |
| substring02 (SUBSTR() (2-argument)) | functions | Pass |  |
| ucase01 (UCASE()) | functions | Pass |  |
| ucase01-non-bmp (UCASE() on non-BMP unicode strings) | functions | Pass |  |
| uuid01 (UUID() pattern match) | functions | Pass |  |
| uuid02 (UUID() per binding) | functions | Pass |  |
| year (YEAR()) | functions | Pass |  |
| group01 (Group-1) | grouping | Pass |  |
| group03 (Group-3) | grouping | Pass |  |
| group05 (Group-5) | grouping | Pass |  |
| exists-01 (Positive EXISTS 1) | negation | Pass |  |
| exists-02 (Positive EXISTS 2) | negation | Pass |  |
| set-equals-1 (Calculate which sets have the same elements) | negation | Pass |  |
| subset-01 (Calculate which sets are subsets of others (include A subsetOf A)) | negation | Pass |  |
| subset-02 (Calculate which sets are subsets of others (exclude A subsetOf A)) | negation | Pass |  |
| subset-03 (Calculate proper subset) | negation | Pass |  |
| subset-by-exclusion-minus-1 (Subsets by exclusion (MINUS)) | negation | Pass |  |
| subset-by-exclusion-nex-1 (Subsets by exclusion (NOT EXISTS)) | negation | Pass |  |
| projexp01 (Expression is equality) | project-expression | Pass |  |
| projexp02 (Expression raise an error) | project-expression | Pass |  |
| projexp03 (Reuse a project expression variable in select) | project-expression | Pass |  |
| projexp04 (Reuse a project expression variable in order by) | project-expression | Pass |  |
| projexp05 (Expression may return no value) | project-expression | Pass |  |
| projexp06 (Expression has undefined variable) | project-expression | Pass |  |
| nps_a (Negated Property Set with the rdf:type property written using 'a') | property-path | Pass |  |
| nps_a_inverse (Negated Property Set with the inverse rdf:type property written using '^a') | property-path | Pass |  |
| nps_direct_and_inverse (Negated Property Set with both direct and inverse properties) | property-path | Pass |  |
| nps_inverse (Negated Property Set with inverse properties) | property-path | Pass |  |
| pp01 ((pp01) Simple path) | property-path | Pass |  |
| pp02 ((pp02) Star path) | property-path | Pass |  |
| pp03 ((pp03) Simple path with loop) | property-path | Pass |  |
| pp08 ((pp08) Reverse path) | property-path | Pass |  |
| pp09 ((pp09) Reverse sequence path) | property-path | Pass |  |
| pp10 ((pp10) Path with negation) | property-path | Pass |  |
| pp12 ((pp12) Variable length path and two paths to same target node) | property-path | Pass |  |
| pp14 ((pp14) Star path over foaf:knows) | property-path | Pass |  |
| pp16 ((pp16) Duplicate paths and cycles through foaf:knows*) | property-path | Pass |  |
| pp21 ((pp21) Diamond -- :p+) | property-path | Pass |  |
| pp23 ((pp23) Diamond, with tail -- :p+) | property-path | Pass |  |
| pp25 ((pp25) Diamond, with loop -- :p+) | property-path | Pass |  |
| pp28a ((pp28a) Diamond, with loop -- (:p/:p)?) | property-path | Pass |  |
| pp30 ((pp30) Operator precedence 1) | property-path | Pass |  |
| pp32 ((pp32) Operator precedence 3) | property-path | Pass |  |
| pp33 ((pp33) Operator precedence 4) | property-path | Pass |  |
| pp36 ((pp36) Arbitrary path with bound endpoints) | property-path | Pass |  |
| pp37 ((pp37) Nested (*)*) | property-path | Pass |  |
| values_and_path (ZeroOrX property paths should only return terms in the graph and not also terms defined in the query) | property-path | Pass |  |
| zero_or_more_set_end (* with end being a constant on the empty dataset) | property-path | Pass |  |
| zero_or_one_set_end (? with end being a constant on the empty dataset) | property-path | Pass |  |
| subquery01 (sq01 - Subquery within graph pattern) | subquery | Pass |  |
| subquery02 (sq02 - Subquery within graph pattern, graph variable is bound) | subquery | Pass |  |
| subquery05 (sq05 - Subquery within graph pattern, from named applies) | subquery | Pass |  |
| subquery06 (sq06 - Subquery with graph pattern, from named applies) | subquery | Pass |  |
| subquery07 (sq07 - Subquery with from ) | subquery | Pass |  |
| subquery08 (sq08 - Subquery with aggregate) | subquery | Pass |  |
| subquery09 (sq09 - Nested Subqueries) | subquery | Pass |  |
| subquery10 (sq10 - Subquery with exists) | subquery | Pass |  |
| subquery11 (sq11 - Subquery limit per resource) | subquery | Pass |  |
| subquery12 (sq12 - Subquery in CONSTRUCT with built-ins) | subquery | Pass |  |
| subquery13 (sq13 - Subqueries don't inject bindings) | subquery | Pass |  |
| subquery14 (sq14 - limit by resource) | subquery | Pass |  |
| test_1 (syntax-service-01.rq) | syntax-fed | Pass |  |
| test_2 (syntax-service-02.rq) | syntax-fed | Pass |  |
| test_3 (syntax-service-03.rq) | syntax-fed | Pass |  |
| test_1 (syntax-select-expr-01.rq) | syntax-query | Pass |  |
| test_10 (syntax-aggregate-05.rq) | syntax-query | Pass |  |
| test_11 (syntax-aggregate-06.rq) | syntax-query | Pass |  |
| test_12 (syntax-aggregate-07.rq) | syntax-query | Pass |  |
| test_13 (syntax-aggregate-08.rq) | syntax-query | Pass |  |
| test_14 (syntax-aggregate-09.rq) | syntax-query | Pass |  |
| test_15 (syntax-aggregate-10.rq) | syntax-query | Pass |  |
| test_16 (syntax-aggregate-11.rq) | syntax-query | Pass |  |
| test_17 (syntax-aggregate-12.rq) | syntax-query | Pass |  |
| test_18 (syntax-aggregate-13.rq) | syntax-query | Pass |  |
| test_19 (syntax-aggregate-14.rq) | syntax-query | Pass |  |
| test_2 (syntax-select-expr-02.rq) | syntax-query | Pass |  |
| test_20 (syntax-aggregate-15.rq) | syntax-query | Pass |  |
| test_21 (syntax-subquery-01.rq) | syntax-query | Pass |  |
| test_22 (syntax-subquery-02.rq) | syntax-query | Pass |  |
| test_23 (syntax-subquery-03.rq) | syntax-query | Pass |  |
| test_24 (syntax-not-exists-01.rq) | syntax-query | Pass |  |
| test_25 (syntax-not-exists-02.rq) | syntax-query | Pass |  |
| test_26 (syntax-not-exists-03.rq) | syntax-query | Pass |  |
| test_27 (syntax-exists-01.rq) | syntax-query | Pass |  |
| test_28 (syntax-exists-02.rq) | syntax-query | Pass |  |
| test_29 (syntax-exists-03.rq) | syntax-query | Pass |  |
| test_3 (syntax-select-expr-03.rq) | syntax-query | Pass |  |
| test_30 (syntax-minus-01.rq) | syntax-query | Pass |  |
| test_31 (syntax-oneof-01.rq) | syntax-query | Pass |  |
| test_32 (syntax-oneof-02.rq) | syntax-query | Pass |  |
| test_33 (syntax-oneof-03.rq) | syntax-query | Pass |  |
| test_34 (syntax-bindingBINDscopes-01.rq) | syntax-query | Pass |  |
| test_35a (syntax-bindings-02a.rq with VALUES clause) | syntax-query | Pass |  |
| test_36a (syntax-bindings-03a.rq with VALUES clause) | syntax-query | Pass |  |
| test_38a (syntax-bindings-05a.rq with VALUES clause) | syntax-query | Pass |  |
| test_40 (syntax-bind-02.rq) | syntax-query | Pass |  |
| test_41 (syntax-construct-where-01.rq) | syntax-query | Pass |  |
| test_46 (syn-bad-04.rq) | syntax-query | Pass |  |
| test_47 (syn-bad-05.rq) | syntax-query | Pass |  |
| test_48 (syn-bad-06.rq) | syntax-query | Pass |  |
| test_5 (syntax-select-expr-05.rq) | syntax-query | Pass |  |
| test_53 (PrefixName with hex-encoded colons) | syntax-query | Pass |  |
| test_54 (PrefixName with unescaped colons) | syntax-query | Pass |  |
| test_55 (syntax-BINDscope1.rq) | syntax-query | Pass |  |
| test_56 (syntax-BINDscope2.rq) | syntax-query | Pass |  |
| test_57 (syntax-BINDscope3.rq) | syntax-query | Pass |  |
| test_58 (syntax-BINDscope4.rq) | syntax-query | Pass |  |
| test_59 (syntax-BINDscope5.rq) | syntax-query | Pass |  |
| test_6 (syntax-aggregate-01.rq) | syntax-query | Pass |  |
| test_60 (syntax-BINDscope6.rq) | syntax-query | Pass |  |
| test_61a (syntax-BINDscope7.rq) | syntax-query | Pass |  |
| test_62a (syntax-BINDscope8.rq) | syntax-query | Pass |  |
| test_63 (syntax-propertyPaths-01.rq) | syntax-query | Pass |  |
| test_64 (syntax-SELECTscope1.rq) | syntax-query | Pass |  |
| test_66 (syntax-SELECTscope3.rq) | syntax-query | Pass |  |
| test_7 (syntax-aggregate-02.rq) | syntax-query | Pass |  |
| test_8 (syntax-aggregate-03.rq) | syntax-query | Pass |  |
| test_9 (syntax-aggregate-04.rq) | syntax-query | Pass |  |
| test_bad_values_too_few (Too few values in a VALUE clause compared to the number of variables) | syntax-query | Pass |  |
| test_bad_values_too_many (Too many values in a VALUE clause compared to the number of variables) | syntax-query | Pass |  |
| test_codepoint_boundaries_04 (utf8 literal using codepoints at notable unicode boundaries) | syntax-query | Pass |  |
| test_codepoint_boundaries_escaped_05 (\U and \u unicode codepoint escaping in literal using codepoints at notable unicode boundaries) | syntax-query | Pass |  |
| test_codepoint_escape_01 (\U unicode codepoint escaping in literal) | syntax-query | Pass |  |
| test_codepoint_escape_bad_02 (Invalid multi-pass codepoint escaping (\u then \U)) | syntax-query | Pass |  |
| test_codepoint_escape_bad_03 (Invalid multi-pass codepoint escaping (\U then \u)) | syntax-query | Pass |  |
| test_group_by_values_scope_01 (GROUP BY with trailing VALUES variable in projection) | syntax-query | Pass |  |
| test_group_by_values_scope_02 (GROUP BY with trailing VALUES variable in SELECT expression) | syntax-query | Pass |  |
| test_pn_01 (syn-pname-01) | syntax-query | Pass |  |
| test_pn_02 (syn-pname-02) | syntax-query | Pass |  |
| test_pn_03 (syn-pname-03) | syntax-query | Pass |  |
| test_pn_04 (syn-pname-04) | syntax-query | Pass |  |
| test_pn_05 (syn-pname-05) | syntax-query | Pass |  |
| test_pn_06 (syn-pname-06) | syntax-query | Pass |  |
| test_pn_07 (syn-pname-07) | syntax-query | Pass |  |
| test_pn_08 (syn-pname-08) | syntax-query | Pass |  |
| test_pn_09 (syn-pname-09) | syntax-query | Pass |  |
| test_pn_bad_01 (syn-bad-pname-01) | syntax-query | Pass |  |
| test_pn_bad_02 (syn-bad-pname-02) | syntax-query | Pass |  |
| test_pn_bad_03 (syn-bad-pname-03) | syntax-query | Pass |  |
| test_pn_bad_04 (syn-bad-pname-04) | syntax-query | Pass |  |
| test_pn_bad_06 (syn-bad-pname-06) | syntax-query | Pass |  |
| test_pn_bad_08 (syn-bad-pname-08) | syntax-query | Pass |  |
| test_pn_bad_09 (syn-bad-pname-09) | syntax-query | Pass |  |
| test_pn_bad_10 (syn-bad-pname-10) | syntax-query | Pass |  |
| test_pn_bad_11 (syn-bad-pname-11) | syntax-query | Pass |  |
| test_pn_bad_12 (syn-bad-pname-12) | syntax-query | Pass |  |
| test_pn_bad_13 (syn-bad-pname-13) | syntax-query | Pass |  |

### Update

| Test | Folder | Status | Cause |
| --- | --- | --- | --- |
| insert-using-01 (INSERT USING 01) | basic-update | Baselined | Q2 |
| insert-where-03 (INSERT 03) | basic-update | Baselined | Q2 |
| insert-where-04 (INSERT 04) | basic-update | Baselined | Q2 |
| dawg-delete-using-01 (Simple DELETE 1 (USING)) | delete | Baselined | Q2 |
| dawg-delete-using-02a (Simple DELETE 2 (USING)) | delete | Baselined | Q2 |
| dawg-delete-using-03 (Simple DELETE 3 (USING)) | delete | Baselined | Q2 |
| dawg-delete-using-04 (Simple DELETE 4 (USING)) | delete | Baselined | Q2 |
| dawg-delete-using-05 (Graph-specific DELETE 1 (USING)) | delete | Baselined | Q2 |
| dawg-delete-using-06a (Graph-specific DELETE 2 (USING)) | delete | Baselined | Q2 |
| dawg-delete-with-01 (Simple DELETE 1 (WITH)) | delete | Baselined | Q2 |
| dawg-delete-with-02 (Simple DELETE 2 (WITH)) | delete | Baselined | Q2 |
| dawg-delete-with-03 (Simple DELETE 3 (WITH)) | delete | Baselined | Q2 |
| dawg-delete-with-04 (Simple DELETE 4 (WITH)) | delete | Baselined | Q2 |
| dawg-delete-with-05 (Graph-specific DELETE 1 (WITH)) | delete | Baselined | Q2 |
| dawg-delete-with-06 (Graph-specific DELETE 2 (WITH)) | delete | Baselined | Q2 |
| test_32 (syntax-update-32.ru) | syntax-update-1 | Baselined | Q2 |
| test_33 (syntax-update-33.ru) | syntax-update-1 | Baselined | Q2 |
| test_34 (syntax-update-34.ru) | syntax-update-1 | Baselined | Q2 |
| insert-data-same-bnode (INSERTing the same bnode with INSERT DATA into two different Graphs is the same bnode) | basic-update | Baselined | Q6 |
| test_53 (syntax-update-53.ru) | syntax-update-1 | Baselined | Q6 |
| test_38 (syntax-update-38.ru) | syntax-update-1 | Baselined | Q7 |
| test_39 (syntax-update-39.ru) | syntax-update-1 | Baselined | Q7 |
| test_40 (syntax-update-40.ru) | syntax-update-1 | Baselined | Q7 |
| test_50 (syntax-update-bad-10.ru) | syntax-update-1 | Baselined | Q8 |
| test_51 (syntax-update-bad-11.ru) | syntax-update-1 | Baselined | Q8 |
| insert-where-same-bnode (INSERTing the same bnode with two INSERT WHERE statement within one request is NOT the same bnode) | basic-update | Baselined | B1 |
| insert-where-same-bnode2 (INSERTing the same bnode with two INSERT WHERE statement within one request is NOT the same bnode even if both WHERE clauses have the empty solution mapping as the only solution.) | basic-update | Baselined | B1 |
| add01 (ADD 1) | add | Pass |  |
| add02 (ADD 2) | add | Pass |  |
| add03 (ADD 3) | add | Pass |  |
| add04 (ADD 4) | add | Pass |  |
| add05 (ADD 5) | add | Pass |  |
| add06 (ADD 6) | add | Pass |  |
| add07 (ADD 7) | add | Pass |  |
| add08 (ADD 8) | add | Pass |  |
| insert-05a (INSERT same bnode twice) | basic-update | Pass |  |
| insert-data-spo-named1 (Simple insert data named 1) | basic-update | Pass |  |
| insert-data-spo-named2 (Simple insert data named 2) | basic-update | Pass |  |
| insert-data-spo-named3 (Simple insert data named 3) | basic-update | Pass |  |
| insert-data-spo1 (Simple insert data 1) | basic-update | Pass |  |
| insert-where-01 (INSERT 01) | basic-update | Pass |  |
| insert-where-02 (INSERT 02) | basic-update | Pass |  |
| dawg-clear-all-01 (CLEAR ALL) | clear | Pass |  |
| dawg-clear-default-01 (CLEAR DEFAULT) | clear | Pass |  |
| dawg-clear-graph-01 (CLEAR GRAPH) | clear | Pass |  |
| dawg-clear-named-01 (CLEAR NAMED) | clear | Pass |  |
| copy01 (COPY 1) | copy | Pass |  |
| copy02 (COPY 2) | copy | Pass |  |
| copy03 (COPY 3) | copy | Pass |  |
| copy04 (COPY 4) | copy | Pass |  |
| copy06 (COPY 6) | copy | Pass |  |
| copy07 (COPY 7) | copy | Pass |  |
| dawg-delete-01 (Simple DELETE 1) | delete | Pass |  |
| dawg-delete-02 (Simple DELETE 2) | delete | Pass |  |
| dawg-delete-03 (Simple DELETE 3) | delete | Pass |  |
| dawg-delete-04 (Simple DELETE 4) | delete | Pass |  |
| dawg-delete-05 (Graph-specific DELETE 1) | delete | Pass |  |
| dawg-delete-06 (Graph-specific DELETE 2) | delete | Pass |  |
| dawg-delete-07 (Simple DELETE 7) | delete | Pass |  |
| dawg-delete-data-01 (Simple DELETE DATA 1) | delete-data | Pass |  |
| dawg-delete-data-02 (Simple DELETE DATA 2) | delete-data | Pass |  |
| dawg-delete-data-03 (Simple DELETE DATA 3) | delete-data | Pass |  |
| dawg-delete-data-04 (Simple DELETE DATA 4) | delete-data | Pass |  |
| dawg-delete-data-05 (Graph-specific DELETE DATA 1) | delete-data | Pass |  |
| dawg-delete-data-06 (Graph-specific DELETE DATA 2) | delete-data | Pass |  |
| dawg-delete-insert-01 (DELETE INSERT 1) | delete-insert | Pass |  |
| dawg-delete-insert-01b (DELETE INSERT 1b) | delete-insert | Pass |  |
| dawg-delete-insert-01c (DELETE INSERT 1c) | delete-insert | Pass |  |
| dawg-delete-insert-02 (DELETE INSERT 2) | delete-insert | Pass |  |
| dawg-delete-insert-03 (DELETE INSERT 3) | delete-insert | Pass |  |
| dawg-delete-insert-03b (DELETE INSERT 3b) | delete-insert | Pass |  |
| dawg-delete-insert-04 (DELETE INSERT 4) | delete-insert | Pass |  |
| dawg-delete-insert-04b (DELETE INSERT 4b) | delete-insert | Pass |  |
| dawg-delete-insert-05 (DELETE INSERT 5) | delete-insert | Pass |  |
| dawg-delete-insert-05b (DELETE INSERT 5b) | delete-insert | Pass |  |
| dawg-delete-insert-06 (DELETE INSERT 6) | delete-insert | Pass |  |
| dawg-delete-insert-06b (DELETE INSERT 6b) | delete-insert | Pass |  |
| dawg-delete-insert-07 (DELETE INSERT 7) | delete-insert | Pass |  |
| dawg-delete-insert-07b (DELETE INSERT 7b) | delete-insert | Pass |  |
| dawg-delete-insert-08 (DELETE INSERT 8) | delete-insert | Pass |  |
| dawg-delete-insert-09 (DELETE INSERT 9) | delete-insert | Pass |  |
| delete-insert-halloween-problem (Halloween Problem: A delete/insert operation should not be able to read its own writes) | delete-insert | Pass |  |
| dawg-delete-where-01 (Simple DELETE WHERE 1) | delete-where | Pass |  |
| dawg-delete-where-02 (Simple DELETE WHERE 2) | delete-where | Pass |  |
| dawg-delete-where-03 (Simple DELETE WHERE 3) | delete-where | Pass |  |
| dawg-delete-where-04 (Simple DELETE WHERE 4) | delete-where | Pass |  |
| dawg-delete-where-05 (Graph-specific DELETE WHERE 1) | delete-where | Pass |  |
| dawg-delete-where-06 (Graph-specific DELETE WHERE 2) | delete-where | Pass |  |
| dawg-drop-all-01 (DROP ALL) | drop | Pass |  |
| dawg-drop-default-01 (DROP DEFAULT) | drop | Pass |  |
| dawg-drop-graph-01 (DROP GRAPH) | drop | Pass |  |
| dawg-drop-named-01 (DROP NAMED) | drop | Pass |  |
| move01 (MOVE 1) | move | Pass |  |
| move02 (MOVE 2) | move | Pass |  |
| move03 (MOVE 3) | move | Pass |  |
| move04 (MOVE 4) | move | Pass |  |
| move06 (MOVE 6) | move | Pass |  |
| move07 (MOVE 7) | move | Pass |  |
| test_1 (syntax-update-01.ru) | syntax-update-1 | Pass |  |
| test_10 (syntax-update-10.ru) | syntax-update-1 | Pass |  |
| test_11 (syntax-update-11.ru) | syntax-update-1 | Pass |  |
| test_12 (syntax-update-12.ru) | syntax-update-1 | Pass |  |
| test_13 (syntax-update-13.ru) | syntax-update-1 | Pass |  |
| test_14 (syntax-update-14.ru) | syntax-update-1 | Pass |  |
| test_15 (syntax-update-15.ru) | syntax-update-1 | Pass |  |
| test_16 (syntax-update-16.ru) | syntax-update-1 | Pass |  |
| test_17 (syntax-update-17.ru) | syntax-update-1 | Pass |  |
| test_18 (syntax-update-18.ru) | syntax-update-1 | Pass |  |
| test_19 (syntax-update-19.ru) | syntax-update-1 | Pass |  |
| test_2 (syntax-update-02.ru) | syntax-update-1 | Pass |  |
| test_20 (syntax-update-20.ru) | syntax-update-1 | Pass |  |
| test_21 (syntax-update-21.ru) | syntax-update-1 | Pass |  |
| test_22 (syntax-update-22.ru) | syntax-update-1 | Pass |  |
| test_23 (syntax-update-23.ru) | syntax-update-1 | Pass |  |
| test_24 (syntax-update-24.ru) | syntax-update-1 | Pass |  |
| test_25 (syntax-update-25.ru) | syntax-update-1 | Pass |  |
| test_26 (syntax-update-26.ru) | syntax-update-1 | Pass |  |
| test_27 (syntax-update-27.ru) | syntax-update-1 | Pass |  |
| test_28 (syntax-update-28.ru) | syntax-update-1 | Pass |  |
| test_29 (syntax-update-29.ru) | syntax-update-1 | Pass |  |
| test_3 (syntax-update-03.ru) | syntax-update-1 | Pass |  |
| test_30 (syntax-update-30.ru) | syntax-update-1 | Pass |  |
| test_31 (syntax-update-31.ru) | syntax-update-1 | Pass |  |
| test_35 (syntax-update-35.ru) | syntax-update-1 | Pass |  |
| test_36 (syntax-update-36.ru) | syntax-update-1 | Pass |  |
| test_37 (syntax-update-37.ru) | syntax-update-1 | Pass |  |
| test_4 (syntax-update-04.ru) | syntax-update-1 | Pass |  |
| test_41 (syntax-update-bad-01.ru) | syntax-update-1 | Pass |  |
| test_42 (syntax-update-bad-02.ru) | syntax-update-1 | Pass |  |
| test_43 (syntax-update-bad-03.ru) | syntax-update-1 | Pass |  |
| test_44 (syntax-update-bad-04.ru) | syntax-update-1 | Pass |  |
| test_45 (syntax-update-bad-05.ru) | syntax-update-1 | Pass |  |
| test_46 (syntax-update-bad-06.ru) | syntax-update-1 | Pass |  |
| test_47 (syntax-update-bad-07.ru) | syntax-update-1 | Pass |  |
| test_48 (syntax-update-bad-08.ru) | syntax-update-1 | Pass |  |
| test_49 (syntax-update-bad-09.ru) | syntax-update-1 | Pass |  |
| test_5 (syntax-update-05.ru) | syntax-update-1 | Pass |  |
| test_52 (syntax-update-bad-12.ru) | syntax-update-1 | Pass |  |
| test_54 (syntax-update-54.ru) | syntax-update-1 | Pass |  |
| test_6 (syntax-update-06.ru) | syntax-update-1 | Pass |  |
| test_7 (syntax-update-07.ru) | syntax-update-1 | Pass |  |
| test_8 (syntax-update-08.ru) | syntax-update-1 | Pass |  |
| test_9 (syntax-update-09.ru) | syntax-update-1 | Pass |  |
| syntax-update-other-01 | syntax-update-2 | Pass |  |
| add-silent (ADD SILENT) | update-silent | Pass |  |
| add-to-default-silent (ADD SILENT TO DEFAULT) | update-silent | Pass |  |
| clear-default-silent (CLEAR SILENT DEFAULT) | update-silent | Pass |  |
| clear-silent (CLEAR SILENT GRAPH iri) | update-silent | Pass |  |
| copy-silent (COPY SILENT) | update-silent | Pass |  |
| copy-to-default-silent (COPY SILENT TO DEFAULT) | update-silent | Pass |  |
| create-silent (CREATE SILENT iri) | update-silent | Pass |  |
| drop-default-silent (DROP SILENT DEFAULT) | update-silent | Pass |  |
| drop-silent (DROP SILENT GRAPH iri) | update-silent | Pass |  |
| load-into-silent (LOAD SILENT INTO) | update-silent | Pass |  |
| load-silent (LOAD SILENT) | update-silent | Pass |  |
| move-silent (MOVE SILENT) | update-silent | Pass |  |
| move-to-default-silent (MOVE SILENT TO DEFAULT) | update-silent | Pass |  |

## SHACL 1.0

RDFSharp passes 69 of the 120 approved SHACL tests (57.5%): 66 of 98 SHACL Core and 3 of 22 SHACL-SPARQL. Suite from w3c/data-shapes at commit 0d4b2d0b; `sparql/component/nodeValidator-001` is out of scope because it is still `sht:proposed`. The runner follows the [W3C test suite page](https://w3c.github.io/data-shapes/data-shapes-test-suite/):

- The produced report must be isomorphic to the expected one (the subgraph of `mf:result`) after keeping only `sh:conforms`, `sh:result`, the report and result types, `sh:focusNode`, `sh:resultPath` with its path nodes, `sh:resultSeverity`, `sh:sourceConstraint`, `sh:sourceConstraintComponent`, `sh:sourceShape` and `sh:value`; `sh:resultMessage` is kept only where the test states the same text. This is full compliance, not only `sh:conforms`.
- A test that expects `sht:Failure` passes when RDFSharp raises an error instead of producing a report.
- A test file that RDFSharp cannot read still counts: it fails with the message of the reader.

| Folder | Tests | Pass | Baselined |
| --- | --- | --- | --- |
| core/complex | 2 | 2 | 0 |
| core/misc | 5 | 2 | 3 |
| core/node | 32 | 14 | 18 |
| core/path | 13 | 10 | 3 |
| core/property | 38 | 31 | 7 |
| core/targets | 7 | 6 | 1 |
| core/validation-reports | 1 | 1 | 0 |
| sparql/component | 3 | 0 | 3 |
| sparql/node | 4 | 0 | 4 |
| sparql/pre-binding | 14 | 3 | 11 |
| sparql/property | 1 | 0 | 1 |

| Code | Cause | Tests |
| --- | --- | --- |
| H1 | literal focus nodes (sh:targetNode or sh:targetObjectsOf literals) are not validated | 16 |
| H2 | the Turtle reader refuses ill-typed literals (legal in RDF) | 4 |
| H3 | IRIs with a one-letter scheme are refused by System.Uri (.NET limit) | 2 |
| H4 | sh:node also reports the results of the nested shape | 3 |
| H5 | sh:datatype rdf:langString rejects language-tagged literals | 1 |
| H6 | custom sh:severity values are not supported | 1 |
| H7 | a shape listed twice in sh:xone is counted once | 1 |
| H8 | ill-formed or repeated-step paths are read differently (list with sh:inversePath, repeated blank node step) | 3 |
| H9 | sh:uniqueLang "1"^^xsd:boolean activates the constraint (the suite expects only the literal true to) | 1 |
| S1 | sh:prefixes and sh:declare are not supported | 10 |
| S2 | SPARQL-based constraint components (sh:validator) are not supported | 4 |
| S3 | SPARQL queries that break the pre-binding rules are not refused | 3 |
| S4 | SPARQL constraint results lack sh:sourceConstraint and the property shape sh:resultPath | 2 |

### SHACL Core

| Test | Status | Cause |
| --- | --- | --- |
| core/misc/deactivated-002 | Baselined | H1 |
| core/misc/severity-001 | Baselined | H1 |
| core/node/class-002 | Baselined | H1 |
| core/node/datatype-002 | Baselined | H1 |
| core/node/hasValue-001 | Baselined | H1 |
| core/node/languageIn-001 | Baselined | H1 |
| core/node/maxExclusive-001 | Baselined | H1 |
| core/node/maxInclusive-001 | Baselined | H1 |
| core/node/minExclusive-001 | Baselined | H1 |
| core/node/minInclusive-001 | Baselined | H1 |
| core/node/minInclusive-002 | Baselined | H1 |
| core/node/minInclusive-003 | Baselined | H1 |
| core/node/nodeKind-001 | Baselined | H1 |
| core/node/pattern-001 | Baselined | H1 |
| core/node/pattern-002 | Baselined | H1 |
| core/targets/targetObjectsOf-001 | Baselined | H1 |
| core/node/datatype-001 | Baselined | H2 |
| core/property/datatype-001 | Baselined | H2 |
| core/property/datatype-ill-formed | Baselined | H2 |
| core/property/or-datatypes-001 | Baselined | H2 |
| core/node/maxLength-001 | Baselined | H3 |
| core/node/minLength-001 | Baselined | H3 |
| core/node/node-001 | Baselined | H4 |
| core/property/node-001 | Baselined | H4 |
| core/property/node-002 | Baselined | H4 |
| core/property/datatype-003 | Baselined | H5 |
| core/misc/severity-002 | Baselined | H6 |
| core/node/xone-duplicate | Baselined | H7 |
| core/path/path-complex-002 | Baselined | H8 |
| core/path/path-strange-001 | Baselined | H8 |
| core/path/path-strange-002 | Baselined | H8 |
| core/property/uniqueLang-002 | Baselined | H9 |
| core/complex/personexample | Pass |  |
| core/complex/shacl-shacl | Pass |  |
| core/misc/deactivated-001 | Pass |  |
| core/misc/message-001 | Pass |  |
| core/node/and-001 | Pass |  |
| core/node/and-002 | Pass |  |
| core/node/class-001 | Pass |  |
| core/node/class-003 | Pass |  |
| core/node/closed-001 | Pass |  |
| core/node/closed-002 | Pass |  |
| core/node/disjoint-001 | Pass |  |
| core/node/equals-001 | Pass |  |
| core/node/in-001 | Pass |  |
| core/node/not-001 | Pass |  |
| core/node/not-002 | Pass |  |
| core/node/or-001 | Pass |  |
| core/node/qualified-001 | Pass |  |
| core/node/xone-001 | Pass |  |
| core/path/path-alternative-001 | Pass |  |
| core/path/path-complex-001 | Pass |  |
| core/path/path-inverse-001 | Pass |  |
| core/path/path-oneOrMore-001 | Pass |  |
| core/path/path-sequence-001 | Pass |  |
| core/path/path-sequence-002 | Pass |  |
| core/path/path-sequence-duplicate-001 | Pass |  |
| core/path/path-unused-001 | Pass |  |
| core/path/path-zeroOrMore-001 | Pass |  |
| core/path/path-zeroOrOne-001 | Pass |  |
| core/property/and-001 | Pass |  |
| core/property/class-001 | Pass |  |
| core/property/datatype-002 | Pass |  |
| core/property/disjoint-001 | Pass |  |
| core/property/equals-001 | Pass |  |
| core/property/hasValue-001 | Pass |  |
| core/property/in-001 | Pass |  |
| core/property/languageIn-001 | Pass |  |
| core/property/lessThan-001 | Pass |  |
| core/property/lessThan-002 | Pass |  |
| core/property/lessThanOrEquals-001 | Pass |  |
| core/property/maxCount-001 | Pass |  |
| core/property/maxCount-002 | Pass |  |
| core/property/maxExclusive-001 | Pass |  |
| core/property/maxInclusive-001 | Pass |  |
| core/property/maxLength-001 | Pass |  |
| core/property/minCount-001 | Pass |  |
| core/property/minCount-002 | Pass |  |
| core/property/minExclusive-001 | Pass |  |
| core/property/minExclusive-002 | Pass |  |
| core/property/minLength-001 | Pass |  |
| core/property/nodeKind-001 | Pass |  |
| core/property/not-001 | Pass |  |
| core/property/or-001 | Pass |  |
| core/property/pattern-001 | Pass |  |
| core/property/pattern-002 | Pass |  |
| core/property/property-001 | Pass |  |
| core/property/qualifiedMinCountDisjoint-001 | Pass |  |
| core/property/qualifiedValueShape-001 | Pass |  |
| core/property/qualifiedValueShapesDisjoint-001 | Pass |  |
| core/property/uniqueLang-001 | Pass |  |
| core/targets/multipleTargets-001 | Pass |  |
| core/targets/targetClass-001 | Pass |  |
| core/targets/targetClassImplicit-001 | Pass |  |
| core/targets/targetNode-001 | Pass |  |
| core/targets/targetSubjectsOf-001 | Pass |  |
| core/targets/targetSubjectsOf-002 | Pass |  |
| core/validation-reports/shared | Pass |  |

### SHACL-SPARQL

| Test | Status | Cause |
| --- | --- | --- |
| sparql/node/prefixes-001 | Baselined | S1 |
| sparql/node/sparql-002 | Baselined | S1 |
| sparql/node/sparql-003 | Baselined | S1 |
| sparql/pre-binding/pre-binding-001 | Baselined | S1 |
| sparql/pre-binding/pre-binding-002 | Baselined | S1 |
| sparql/pre-binding/pre-binding-003 | Baselined | S1 |
| sparql/pre-binding/pre-binding-004 | Baselined | S1 |
| sparql/pre-binding/pre-binding-005 | Baselined | S1 |
| sparql/pre-binding/pre-binding-007 | Baselined | S1 |
| sparql/pre-binding/shapesGraph-001 | Baselined | S1 |
| sparql/component/optional-001 | Baselined | S2 |
| sparql/component/propertyValidator-select-001 | Baselined | S2 |
| sparql/component/validator-001 | Baselined | S2 |
| sparql/pre-binding/unsupported-sparql-006 | Baselined | S2 |
| sparql/pre-binding/unsupported-sparql-001 | Baselined | S3 |
| sparql/pre-binding/unsupported-sparql-002 | Baselined | S3 |
| sparql/pre-binding/unsupported-sparql-004 | Baselined | S3 |
| sparql/node/sparql-001 | Baselined | S4 |
| sparql/property/sparql-001 | Baselined | S4 |
| sparql/pre-binding/pre-binding-006 | Pass |  |
| sparql/pre-binding/unsupported-sparql-003 | Pass |  |
| sparql/pre-binding/unsupported-sparql-005 | Pass |  |
