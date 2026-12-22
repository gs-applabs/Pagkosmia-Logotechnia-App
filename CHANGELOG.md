# Μη εκδομένο

- Εισαγωγικό βίντεο (Spectrum V2 Footer R5) στην τελευταία σελίδα του installer: προαιρετικό, με «Παράλειψη» και σίγαση, ποτέ σε σιωπηλή εγκατάσταση. Το βίντεο καρφώνεται με SHA-256. Νέος έλεγχος `--smoke-intro`.

# R76 — 0.8.0 BETA (2026-11-26)

- Ανεξάρτητο αποθετήριο στη δομή της HELLENIKA: ενιαίο `Build-Windows.ps1`, CI, installer (ελληνικά/αγγλικά), καρφωμένη βιβλιοθήκη ως release asset, τεκμηρίωση.
- Οι έλεγχοι της HELLENIKA προσαρμοσμένοι: `--smoke-ui`, `--smoke-reader`, `--smoke-print`, `--smoke-toc`, `--smoke-a5`, `--smoke-book-layout`, `--verify-production`, στατικά συμβόλαια, εγκατάσταση/απεγκατάσταση.
- Νέα εμφάνιση με τα Opsis.UI 6 design tokens: έξι θέματα με ελεγμένη αντίθεση, νέοι έλεγχοι, εικονίδια, κάρτες βιβλίων με μπάρα κάλυψης.
- Αναδιάταξη: ενιαία αναζήτηση στην κεφαλίδα, μία γραμμή εργαλείων, περισσότερος χώρος ανάγνωσης, «Συνέχεια ανάγνωσης», καθαρισμός φίλτρων, συντομεύσεις, διάλογος ρυθμίσεων με προεπισκόπηση.
- Ενιαίο μενού εξαγωγής: πέντε μορφές σε πέντε εκδόσεις.
- HTML με σελίδα 148 × 210 mm, κεφαλίδα και αριθμό σελίδας.
- Διόρθωση: κεφαλαίοι πολυτονικοί τίτλοι άφηναν πεζά γράμματα (π.χ. «ψυχῆς»).
- Διόρθωση: δευτερογενές σφάλμα στο κλείσιμο αν το κύριο παράθυρο αποτύγχανε στην εκκίνηση.
- Η βιβλιοθήκη R74 παραμένει αμετάβλητη.

# R75 — one-pass application packaging

- Full available R74 corpus packaged with the exact R68 Windows-tested runtime (408 runtime files, 579 corpus files, byte comparison against originals).
- Fresh R75 offline setup compiled; mechanism installed, verified and uninstalled on Windows with two actual works (run 45865025075).
- Unified BUILD-ALL.cmd and PowerShell pipeline for source verification, complete Windows build, exports, installer compilation and isolated install/uninstall QA. Fresh full-corpus execution of this new pipeline is still outstanding.
- Dynamic corpus coverage verification, six archive-safety tests, 282 image decodes; no translation or artwork changes.
- Not a final literary or full-library Windows certification.

# R74 — corpus

- 181 νέες ελληνικές αποδόσεις (4842 λέξεις), ολοκλήρωση τέταρτου διηγήματος του Γραφείου Μπάρνετ.
- 78.470/128.943 αρχικές ενότητες με ελληνική απόδοση.
- Αμετάβλητο γαλλικό πρωτότυπο. Σωρευτική ενημέρωση R68/R70/R71/R72/R73 → R74.
- Δεν αποτελεί τελική φιλολογική πιστοποίηση ή νέα εκτέλεση Windows QA.

# R73 — corpus

- 171 νέες ελληνικές αποδόσεις (5197 λέξεις), ολοκλήρωση τρίτου διηγήματος του Γραφείου Μπάρνετ.
- 78.289/128.943 αρχικές ενότητες με ελληνική απόδοση.
- Αμετάβλητο γαλλικό πρωτότυπο. Σωρευτική ενημέρωση R68/R70/R71/R72 → R73.
- Δεν αποτελεί τελική φιλολογική πιστοποίηση ή νέα εκτέλεση Windows QA.

# R72 — corpus

- 99 νέες ελληνικές αποδόσεις (2677 λέξεις), ολοκλήρωση δεύτερου διηγήματος του Γραφείου Μπάρνετ.
- 78.118/128.943 αρχικές ενότητες με ελληνική απόδοση.
- Αμετάβλητο γαλλικό πρωτότυπο. Σωρευτική ενημέρωση R68/R70/R71 → R72.
- Δεν αποτελεί τελική φιλολογική πιστοποίηση ή νέα εκτέλεση Windows QA.

# R71 — corpus

- 111 νέες ελληνικές αποδόσεις του δεύτερου διηγήματος του Γραφείου Μπάρνετ (2.389 λέξεις).
- 78.019/128.943 αρχικές ενότητες με ελληνική απόδοση.
- Αμετάβλητο γαλλικό πρωτότυπο. Ενημέρωση R68/R70 → R71 με έλεγχο SHA-256.
- Δεν αποτελεί τελική φιλολογική πιστοποίηση ή νέα εκτέλεση Windows QA.

# R68 — Windows CI compiler fixes

- Renamed WPF Language field to LanguageFilter (CS0108).
- Renamed conflicting Word local variable to groupStart (CS0136).
- Windows CI build and publish started; no full corpus or Office certification yet.

# 0.8.0 WPF development preview — P0/P1
- Corpus migration/inventory from R54 + R57/R58; legacy Go source kept for rollback.
- New WPF .NET 11 x64 source, plum/gold/ivory/parchment palette, keyed local adapter.
- Offline library/reader, filters/search, tabs/state, personal collections/notes, HTML/TXT reading exports.
- Verified JPG/PNG sibling fallback or pixel-equivalent PNG for referenced WebP assets; retained originals.
- Windows build/publish and corpus verification scripts added; not executed here.
- No certification of final A5 editions, Windows runtime, or literary completion.

## R59 — P2 preview
- Restore 12 existing diagram/figure references; regenerate artwork and corpus inventories.
- Add EPUB 3 and single-language Word A5 export writers, source metadata, chapter anchors and footnotes; no claims of certified facing pages or PDF.
- Add Windows export smoke command and package-reference verifier (not yet run on Windows).
- Editorial: 11 corrected Greek paragraphs in chapter 6 of Barre-y-va, originals unchanged.

## R60 — application-only
- A5 single-language native WPF pagination preview with actual page count, chapter jumps, fixed Georgia body, alternating margins and centered running header/page number. Native print requests A5 and refuses mismatched paper. No direct PDF writer or certified full-page covers/facing-page output yet; notes appear inline in preview.
- Persistent paragraph highlights (hash-guarded), state backup/recovery, delayed writes, reopen tabs/languages, limit 12 tabs; conditional trilingual reading with original left. Export requires one/two languages.
- Windows runtime smoke tests extended to state recovery and native pagination. No local Windows/.NET runtime available. Corpus, images and editorial ledger are unchanged from R59.

## R61 — application-only
- Common physical A5 page plan for preview, print and a dependency-free raster PDF prototype. Covers occupy a separate A5 sheet with uniform scaling, not cropped. Chapter TOC shows actual physical page numbers and supports click navigation. Mirrored body margins remain fixed.
- Paired chapter pagination starts on even physical pages (original left, translation right), balances unequal page counts with empty continuation sheets, preserves all text. This does not guarantee paragraph-by-paragraph alignment across spreads. Notes remain inline in print/PDF preview.
- PDF prototype renders each page at 300 dpi, uses compressed RGB image streams and internal PDF link annotations. No selectable/searchable text, not archival/accessibility-certified. User sees explicit confirmation before export; not a final edition. Word facing pages remain blocked. Windows runtime verification extended to PDF object/stream checks, actual TOC destinations and even page parity.
- Verified offline assembly helper protects baseline hash, validates every overlay file, rejects path traversal and existing destination. No corpus/translation/illustration changes from R60. Windows build, actual generated PDF inspection and UI performance remain pending.

## R62 — application-only
- New Unicode PDF text layer derived from WPF's actual per-page GlyphRun characters and baseline positions; visible 300dpi raster unchanged. Nonmarking Type3 glyphs and ToUnicode maps avoid font redistribution. Selection geometry is approximate; actual extraction and reader compatibility remain pending Windows smoke/visual tests.
- PDF export uses an isolated STA worker/cache with page progress, cancellation between chapters/pages and atomic replacement. Added cancellation regression test for an existing destination, and Greek/English body extraction and facing-page parity tests against actual corpus phrases.
- No corpus, translation, artwork or editorial ledger changes. No Windows SDK/runtime in this container; no C# compile or Windows execution. Paired DOCX, exact paragraph alignment, accessible/vector PDF, OpsisUI 0.6.1 and installer remain open.

## R63 — application-only
- Paired A5 page planning groups the same contiguous block ranges on both sides (bounded 24-block candidate fit); each group starts on an even/odd spread, with multi-spread handling of oversized blocks. Line-level alignment and visual layout remain unverified.
- Paired Word export is now available as an explicitly labeled editable parallel-column draft, not a physical facing-page edition. Reuses native notes, chapter bookmarks and real source/translation rows; preserves artwork outside tables. Single-language bookmark construction improved.
- Windows smoke tests now require uninterrupted group coverage, spread parity, paired DOCX rows with the correct source and translation body phrases. Not executed on Windows.
- No corpus, translation, illustration or editorial ledger changes. Baseline R54 + cumulative R63. Physical facing-page Word and all Windows runtime acceptance gates remain open.

## R64
- Reader position, author directory, language-specific context search, optional offline speech, keyboard navigation.
- Editable Word even/odd sections, shared edition model in HTML/TXT, expanded export smoke tests.
- Preserves R59 content byte-for-byte. Windows build and real rendering not yet tested.

## R65 — application only
- A5 page-bottom notes: numbered paragraph-end references and measured reserved area, bounded group pagination. The same plan serves print, preview, and PDF; notes remain associated with the final page of an oversized paragraph. Notes on paired pages appear on the translation side. Long note sets shrink groups, not text; a note too long for one page fails explicitly. Existing 762 note records audited, no duplicate note-bearing block IDs.
- Precomputed catalogue search keys, isolated reader UI smoke (search, open, pair mode, position, bookmark, favorites, close). Real Office COM acceptance script checks physical even/odd adjacent section starts, bookmarks, notes and A5. Inno Setup preview installer recipe, self-contained publish and checksum.
- No .NET SDK / Windows or Office runtime in current environment. No claims of compilation, true Word spread acceptance, visual QA, DPI benchmarks or installer generation. OpsisUI 0.6.1 not verified, existing local adapter retained. Approved backcovers and series-logo asset still require validation; no fabricated content. Source books and images unchanged.

## R66 — application and distribution safety only
- Upgrade extraction rejects Windows reserved names, alternate data streams, trailing dot/space aliases, case and Unicode collisions, symlinks, and overlay file/directory conflicts. Six automated Python tests exercise safety and atomic assembly.
- Windows build deletes stale output, imposes bounded subprocess waits, retains per-test logs and records a full SHA-256 publish inventory only after all smoke tests pass. Installer requires a fresh pass marker. CI retains QA evidence separately.
- Read-only cover and artwork inventory, full image decoding, duplicate-byte candidate reporting. No changes to book content or artwork. Actual Windows build, Office, visual QA and 0.6.1 verification are outstanding.

## R67 — application only
- Reader persists an explicit active tab; closed tabs no longer reopen from history. State write skips identical bytes; an exclusive per-user state file lease protects interactive sessions. Cancelling a full-text query prevents stale error display.
- Windows smoke includes close/restart regression and real 20-cycle reader stress, first-layout and catalogue search latency, reading/idle working set, idle CPU and current-DPI screenshot. Results generated only on actual Windows. No local SDK; network DNS unavailable. No Windows build, Office verification or installer produced.
- No book, illustration or editorial changes.

## R70 — 2026-11-26
Unified source. R69/R70 Barnett: 233 aligned blocks, complete first-story draft. 5,515 final unique ledger entries verified; 128,943 original fields preserved. All 42 library WebP assets byte-identical. R68 tested binary unchanged; R70 corpus structurally verified, full Windows regression pending. Regenerate 30 lossless WPF PNG caches during build.

## S221 — 2026-12-21 — R5 corpus continuity

- Hugo, Cosette VIII I–II: 90 prose rows reviewed, 87 changes, 3,474 Greek words; AutoSync review-candidate only. Next: 01862.
- Concurrent R5 instructions commit preserved; no reader promotion or release. Independent collation and Windows certification remain open.

<!-- R5-CONTINUITY {"id":"PGK-S221-R5","baseline":"218c5355817c8802a89043466679109397f90869","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S220 ce9d53bed8e070fa6da9c965b75bdfbd1e6dd3ab","data/corpus-sync/manifest.json@c3e82de302fc51f3aef71430b9166d6d85cb6ba4","data/corpus-sync/overlap-index.json@886c5ec15463eea2e2f090cf7d86519103869c14","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","R5 continuity update 218c5355817c8802a89043466679109397f90869"],"delta":"Review stored prose Cosette VIII I–II, 90 rows, 87 edits, 3474 Greek words; append exact hash-bound candidate and advance next ID to 01862.","paths":["data/corpus-sync/patches/S221-cosette-cemeteries-chapters-01-02.json","data/corpus-sync/manifest.json","data/editorial-certification/S221-cosette-cemeteries-chapters-01-02-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","no release or private repository retirement"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","261 local exact hash checks and in-memory replay","2515 metadata blocks preserved","38 indexed packages matched and no overlap","Library upload verified","full integrity scan and Windows replay pending"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","reader branch manifest unavailable via connector; main manifest unchanged by concurrent R5 governance commit","full registry replay pending"]} -->

## S222 — 2026-12-21 — R5 corpus continuity

- Hugo, Cosette VIII III: 194 prose rows reviewed, 174 changes, 3,175 Greek words; AutoSync review-candidate only. Next: 02057.
- Cumulative reviewed-word milestone 150,000 exceeded; no production installation or independent certification. Wordplay and historical names require specialist collation.

<!-- R5-CONTINUITY {"id":"PGK-S222-R5","baseline":"f98ed345e1d374b88e0f9f045e2b0a81a98e9138","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S221 f98ed345e1d374b88e0f9f045e2b0a81a98e9138","data/corpus-sync/manifest.json@d2b17ade54ab04f0794c8fd7401ea2f78c50f6ff","data/corpus-sync/overlap-index.json@a1eded923201c743b4ae1159c0af85eb494411b1","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"],"delta":"Review stored prose Cosette VIII III, 194 rows, 174 edits, 3175 Greek words; append exact hash-bound candidate and advance next ID to 02057.","paths":["data/corpus-sync/patches/S222-cosette-cemeteries-chapter-03.json","data/corpus-sync/manifest.json","data/editorial-certification/S222-cosette-cemeteries-chapter-03-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","no release or private repository retirement"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","522 local exact hash checks and in-memory replay","2515 metadata blocks preserved","39 indexed packages matched and no overlap","Library upload verified","full integrity scan and Windows replay pending"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","historical and Catholic terms and wordplay require specialist review","full registry replay pending"]} -->

<!-- R5-CONTINUITY {"id":"R5-GOV-CONTINUITY-V2-MAIN","baseline":"f595900fbefdcc0a579273c9fc32e70f7ba5b339","requirements":["R45-GOV-01","R45-GOV-04"],"existing":"V1 reusable check 9ea53a9ea823db4dfe0fdef574ff30402bc99c8e; validated V2 c29935ac59491fa303cf9ad36843440a22bdcaed, central run 50835892359 (30 regression cases, both jobs PASS).","delta":"Change only the existing reusable workflow pin to V2; record this exact governance delta in the existing journal.","paths":[".github/workflows/r5-continuity.yml"],"preserve":["Existing application source and branch history","All prior approved requirements, assets and local journals","Native CI, editorial, design and release gates"],"design":"Nonvisual governance-only change; no application or artwork modifications.","tests":"Central V2 30/30 PASS; exact repository invocation pending.","limitations":"Structural validation only; no branch protection or application certification."} -->

## S223 — 2026-12-21 — R5 corpus continuity

- Hugo, Cosette VIII IV–V: 177 prose rows reviewed, 156 changes, 3,871 Greek words; AutoSync review-candidate only. Next: 02236.
- R5 V2 governance preserved. Independent collation and installed-corpus validation pending.

<!-- R5-CONTINUITY {"id":"PGK-S223-R5","baseline":"33c604887d9e0e818558cdb6ca9d4979369df5b6","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S222 f595900fbefdcc0a579273c9fc32e70f7ba5b339","data/corpus-sync/manifest.json@013e3d1b64346a240e40f02c1d42d8b3c1533c2d","data/corpus-sync/overlap-index.json@9e4bf79aa9eb8cc7832678b6e17816c34c39e918","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","R5 V2 governance 33c604887d9e0e818558cdb6ca9d4979369df5b6"],"delta":"Review stored prose Cosette VIII IV–V: 177 rows, 156 edits, 3871 Greek words; advance to 02236.","paths":["data/corpus-sync/patches/S223-cosette-cemeteries-chapters-04-05.json","data/corpus-sync/manifest.json","data/editorial-certification/S223-cosette-cemeteries-chapters-04-05-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","R5 V2 pin and private repository HOLD"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","468 local exact hash checks and in-memory replay","2515 metadata blocks preserved","40 indexed packages matched and no overlap","Library upload and local Git blob identity verified"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","historical and Catholic terms and idioms require specialist review","full integrity scan, full registry replay, Windows CI and reader branch reconciliation pending"]} -->

## S224 — 2026-12-21 — R5 corpus continuity

- Hugo, Cosette VIII VI–IX: 276 prose rows reviewed, 268 changes, 6,323 tokens in Greek renderings; AutoSync review-candidate only. Stored prose of Cosette now reviewed in full across passes; next: outstanding Fantine I–II, then Marius.
- R5 V2 governance preserved. Independent collation and installed-corpus validation pending.

<!-- R5-CONTINUITY {"id":"PGK-S224-R5","baseline":"28130ec61cf78b078b2af7e8ea70431f1867aa6e","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S223 28130ec61cf78b078b2af7e8ea70431f1867aa6e","data/corpus-sync/manifest.json@cf9eb2bb7e7b507ea81076cba449a6b471c3a66d","data/corpus-sync/overlap-index.json@39caf0e32645fa8194c9421969cffd38d144a959","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"],"delta":"Review stored prose Cosette VIII VI–IX: 276 rows, 268 edits, 6323 whitespace tokens in Greek renderings; finish stored prose of Cosette; return to outstanding Fantine I–II before Marius.","paths":["data/corpus-sync/patches/S224-cosette-cemeteries-chapters-06-09.json","data/corpus-sync/manifest.json","data/editorial-certification/S224-cosette-cemeteries-chapters-06-09-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","R5 V2 pin and private repository HOLD"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","804 local exact hash checks and in-memory replay","2515 metadata blocks preserved","41 indexed packages matched and no overlap","Library upload and local Git blob identity verified"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","Latin glosses and historical idioms require specialist review; whitespace count includes preserved Latin","full integrity scan, full registry replay, Windows CI and reader branch reconciliation pending"]} -->

## S225 — 2026-12-21 — R5 corpus continuity

- Hugo, Fantine preface and Book I I–II: 90 prose rows reviewed, 90 changes, 2,723 tokens in Greek renderings; AutoSync review-candidate only. Next: 00095.
- Source anomaly at 00001 retained unchanged pending independent edition collation. No production installation or independent certification.

<!-- R5-CONTINUITY {"id":"PGK-S225-R5","baseline":"85bc8f6ed5671106770e72063d4ef940b3fbe871","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S224 85bc8f6ed5671106770e72063d4ef940b3fbe871","data/corpus-sync/manifest.json@579cb071fa25bc90f8bc2c73215b79eceaa9e898","data/corpus-sync/overlap-index.json@61d7a4aee27e3abb7d7d79ffa3120d9de55c7162","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"],"delta":"Review Fantine preface and Book I I–II: 90 rows, 90 edits, 2723 whitespace tokens in Greek rendering; advance to 00095.","paths":["data/corpus-sync/patches/S225-fantine-preface-book-01-chapters-01-02.json","data/corpus-sync/manifest.json","data/editorial-certification/S225-fantine-preface-book-01-chapters-01-02-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","R5 V2 pin and private repository HOLD"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","270 local exact hash checks and in-memory replay","2938 metadata blocks preserved","90 source rows: unique IDs, no empty French, adjacent duplicates or invalid controls","42 indexed packages matched and no overlap","Library upload and local Git blob identity verified"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","suspected point de vie source typo preserved, provisional Greek rendering; historical titles and medical terms need specialist review","full integrity scan, full registry replay, Windows CI and reader branch reconciliation pending"]} -->

## S226 — 2026-12-21 — R5 corpus continuity

- Hugo, Fantine Book I III–V: 88 prose rows reviewed, 88 changes, 4,150 tokens in Greek renderings; AutoSync review-candidate only. Next: 00186.
- Regional dialect retained with provisional bracketed Greek glosses. Independent collation and installed-corpus validation pending.

<!-- R5-CONTINUITY {"id":"PGK-S226-R5","baseline":"120771125e35fbcebddee3a5cab75209598a69c7","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S225 120771125e35fbcebddee3a5cab75209598a69c7","data/corpus-sync/manifest.json@c130d38a17eee891e1a84226b9ff24ccb89381a9","data/corpus-sync/overlap-index.json@9c515e828c59b57a32cb4a74e6c91f48957cd372","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"],"delta":"Review Fantine Book I III–V: 88 rows, 88 edits, 4150 whitespace tokens in Greek rendering; advance to 00186.","paths":["data/corpus-sync/patches/S226-fantine-book-01-chapters-03-05.json","data/corpus-sync/manifest.json","data/editorial-certification/S226-fantine-book-01-chapters-03-05-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","R5 V2 pin and private repository HOLD"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","264 local exact hash checks and in-memory replay","2938 metadata blocks preserved","43 indexed packages matched and no overlap","Library upload and local Git blob identity verified"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","dialect glosses, historical ecclesiastical and textile terminology and biblical references require specialist review","full integrity scan, full registry replay, Windows CI and reader branch reconciliation pending"]} -->

## S227 — 2026-12-21 — R5 corpus continuity

- Hugo, Fantine Book I VI–VII: 82 prose rows reviewed, 79 changes, 3,124 tokens in Greek renderings; AutoSync review-candidate only. Next: 00270.
- Latin quotation preserved with provisional Greek gloss. Independent collation and installed-corpus validation pending.

<!-- R5-CONTINUITY {"id":"PGK-S227-R5","baseline":"306cdec99e5dc8f20f9ec65097190167a41d18ba","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":["S226 306cdec99e5dc8f20f9ec65097190167a41d18ba","data/corpus-sync/manifest.json@ce3badca7791281120f75534d7d241b6e254d33b","data/corpus-sync/overlap-index.json@d89444bbcff68d0baa48d9ca6e9fff19cf8d758f","S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef"],"delta":"Review Fantine Book I VI–VII: 82 rows, 79 edits, 3124 whitespace tokens in Greek rendering; advance to 00270.","paths":["data/corpus-sync/patches/S227-fantine-book-01-chapters-06-07.json","data/corpus-sync/manifest.json","data/editorial-certification/S227-fantine-book-01-chapters-06-07-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged","R5 V2 pin and private repository HOLD"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":["Seed SHA-256 verified","237 local exact hash checks and in-memory replay","2938 metadata blocks preserved","44 indexed packages matched and no overlap","Library upload and local Git blob identity verified"],"limitations":["Independent edition collation and philological certification pending","canonical credit zero","no production installation or reader promotion","Latin gloss, historic furniture, botany, Catholic terms and place names require specialist review","full integrity scan, full registry replay, Windows CI and reader branch reconciliation pending"]} -->

## R5 — AutoSync verified local patch cache 08B

- Main S227 registry has 45 packages / 4756 rows. Keep original seed and full hash-guarded replay, but reuse immutable local patch bytes only after exact Git hash and size verification. No change to corpus or registry; new counters distinguish downloads and cache hits.
- Existing single-file updater carries the exact new client, retains one task and rollback. New portable and Windows contract tests wired into existing CI.

<!-- R5-CONTINUITY {"id":"PGK-R5-AUTOSYNC-VERIFIED-CACHE-08B","baseline":"04e7165c9f101ae9faa7422b4053c2016a765a43","requirements":["CORE-05","PGK-01","R41-LIB-17","Pagkosmia-Logotechnia-App-PERFORMANCE","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Main S227 04e7165c9f101ae9faa7422b4053c2016a765a43 exact registry 45 packages 4756 rows; existing pgk_sync.py v2 SHA256 6e6929bbbe57232d620dabc8902bae4303f78d28d32f4bee7da227fc240e794b and single-console updater read. Current run re-downloads every registry patch on each changed prefix then fully replays seed. Reader lane independently advanced; no reader source copied into corpus main.","delta":"Add content-addressed, bounded, hash-verified local data patch cache; retain full seed replay, registry append-only check, source/Greek hashes, snapshot readback, lock and no code download. Add cache counters, reject reparse points, refetch invalid ordinary cache bytes before atomic replacement. Update existing single-file embedded installer payload with verified new client, accept v1/v2/v3, add portable cache and embedded payload tests in existing Windows and Ubuntu CI.","paths":["tools/pgk-autosync/pgk_sync.py","tools/pgk-autosync/test_autosync_v2.py","tools/pgk-autosync/Update-PGK-AutoSync.ps1",".github/workflows/pgk-wpf11-ci.yml","docs/PGK-CORPUS-AUTOSYNC.md","CHANGELOG.md"],"preserve":["Exact S182B seed, 45 existing registry entries and all actual text, artwork, source hashes and review status unchanged","Single existing scheduled task, one-console/silent options and local backup/rollback","No executable code remote auto-sync, no production or literary certification, no private repository change"],"design":"Nonvisual local data transport optimization; no new application UI or assets.","tests":"Exact source anchors; previous embedded v2 client SHA matched, SHA-256 implementation checked with standard abc vector, generated new client SHA 7f38562aba4e03c805d0655bd910dff5373550f3808b43adfb63aa66874d9d0a. Five new regression cases authored and wired into current existing CI; actual execution pending.","limitations":"Cache fills on first changed sync and full local replay remains; network request reduction derived from 45 current package entries, not measured speed. No local Windows Task Scheduler registration or real corpus replay performed."} -->

## R5 — AutoSync reproducible Windows checkout 08C

- Ubuntu 11/11 passed; Windows 10/11 passed with an exact client byte mismatch caused solely by Git's CRLF conversion. Pin the embedded client path to LF, keeping the SHA-256 and exact comparison gate unchanged.

<!-- R5-CONTINUITY {"id":"PGK-R5-AUTOSYNC-EXACT-CHECKOUT-08C","baseline":"8efba3e19bd15d27cd8475b56d61327966440349","requirements":["CORE-05","R41-LIB-17","Pagkosmia-Logotechnia-App-PERFORMANCE"],"existing":"08B continuity 50957229691 PASS, Ubuntu job 157310801045 all 11 AutoSync tests PASS; Windows job 157310801449 ten tests PASS, exact embedded client comparison failed because autocrlf checkout changed LF into CRLF while embedded payload retained original LF. Existing .gitattributes uses global text=auto and no client-specific EOL.","delta":"Pin only exact embedded Python client checkout to LF via Git attributes. Retain byte-equality test, embedded SHA256 and all other gates unchanged.","paths":[".gitattributes","CHANGELOG.md"],"preserve":["Exact client SHA256 7f38562aba4e03c805d0655bd910dff5373550f3808b43adfb63aa66874d9d0a and unchanged updater payload","Existing Windows one-console, cache, lock, registry and all hash replay safety","No corpus or registry edits; no local task deployment"],"design":"Nonvisual checkout reproducibility correction.","tests":"Actual prior Windows log demonstrates only CRLF mismatch; Ubuntu 11/11 PASS. New Windows and Ubuntu CI pending.","limitations":"No new installed local task or real corpus replay; previous failure remains documented."} -->


## 2026-12-22 — legacy retirement archive

Five exact historical main blobs retained under `history/legacy-main-20261222/` without production replay. Four translation variants remain drafts, not new certified translations. Private operational workflow remains for offline backup; no deletion or release performed.

<!-- R5-CONTINUITY {"id":"PGK-RETIRE-20261222-01","baseline":"2ee44429f939835a5182a3b8ac6ff59de24b08bf","requirements":["PGK-02","P0 old World Literature repo retirement"],"existing":["R5.0/PGK-MIGRATION-AUDIT-20261221.md","private main b60e40500cc3e5ed6bed8c72f4a096b294b7b2f3"],"delta":"Preserve five historical blobs in inactive archive on public main, four draft variants and old changelog; no production replay.","paths":["history/legacy-main-20261222/data/translation-candidates/R182-comtesse-XIII.json","history/legacy-main-20261222/data/translation-candidates/R183-comtesse-XIV-part1.json","history/legacy-main-20261222/data/translation-candidates/R183-comtesse-XIV-part2.json","history/legacy-main-20261222/data/translation-candidates/R188-comtesse-epilogue.json","history/legacy-main-20261222/CHANGELOG.md","CHANGELOG.md"],"preserve":["Current corpus and stable IDs","Current translation candidate files","Private workflow and operational metadata offline only","No release or deletion"],"design":"Nonvisual historical archive only.","tests":["Existing public blob fetches succeeded; exact tree verification required before update and after readback."],"limitations":["Complete private mirror, release bytes, LFS, issue/PR exports, restore and operational dependency verification pending; no deletion certification."]} -->


## 2026-12-22 — retired private corpus network paths

Historical R260 recovery now uses an explicitly supplied local archive with the original SHA-256/size pin. Legacy private publication CLI is disabled. Active public AutoSync, corpus, artwork, and reader remain unchanged. No release or repository deletion.

<!-- R5-CONTINUITY {"id":"PGK-RETIRE-OFFLINE-20261222-02","baseline":"5bba1e08cf0ce0f77b8adebf99548c6cc14317c4","requirements":["PGK-02","PGK-RETIRE-ASSET-EXCEPTION-01"],"existing":["Build-Windows.ps1 uses explicit local corpus; public AutoSync uses public repo; existing local recovery and SHA locks","Owner backup log 42/45 verified"],"delta":"Remove retired private download/publication path from main recovery CLI, reject legacy publisher, document explicit local recovery and add focused tests.","paths":["tools/recover_corpus_local.py","tools/publish_text_corpus.sh","docs/RECOVER-CORPUS-LOCAL-EL.md","docs/E003-SESSION25-RECOVERY.md","docs/E003-SESSION26-REPLAY.md","docs/TRANSLATION-WORKFLOW-EL.md","AGENTS.md","CHANGELOG.md","tests/test_local_corpus_download.py"],"preserve":["Pinned R260 SHA256 and all corpus/translation/artwork files","Historical original implementation in Git history","No automatic publication or installer promotion","Three approved asset exclusions only"],"design":"Nonvisual retirement dependency change.","tests":"Focused regression tests authored; CI execution pending; no actual local R260 replay.","limitations":"Local report not yet received; historical intro provenance, other branch-specific dependencies and real production build remain to be verified; no deletion."} -->


## 2026-12-22 — public intro provenance and continuity correction

Exact original icon repinned to public repository; no media change. Earlier continuity failure was an incorrectly typed evidence field; retained as historical failure.

<!-- R5-CONTINUITY {"id":"PGK-RETIRE-INTRO-MAIN-20261222","baseline":"70c8634ac2219263aba253df2dd4bf17c1d150c5","requirements":["PGK-RETIRE-ASSET-EXCEPTION-01","PGK-02"],"existing":"Previous offline retirement commit 70c8634ac2219263aba253df2dd4bf17c1d150c5; actual continuity job rejected array-typed existing field (record retained for append-only history). Intro icon source exact blob 0477968467b1e19a1a0cefe1a297661e21f7cf24 exists at the canonical public path.","delta":"Repin intro icon retrieval to the identical public Git blob; retain historical provenance. Append valid structured evidence correcting earlier format error without rewriting previous records.","paths":["tools/intro/master/intro.json","CHANGELOG.md"],"preserve":["Exact existing icon bytes and intro media","Existing corpus and reader","No release or deletion"],"design":"Nonvisual retrieval change; no artwork rendered or replaced.","tests":"Git tree readback proved exact matching icon blob on this branch; prior continuity failed on record schema, not code. New continuity pending.","limitations":"Historical failed checks remain recorded. Full local real-corpus execution and independent backup storage remain separate."} -->


## 2026-12-22 — public-only archive transfer

Prepare reviewed assets for durable public Releases with exact hashes; no remote binary transfer performed by this commit.

<!-- R5-CONTINUITY {"id":"PGK-PUBLIC-ARCHIVE-TRANSFER-20261222","baseline":"7e0cbf6dd19396caaa86f17cc0722e9c2d74ecfc","requirements":["PGK-PUBLIC-ONLY-STORAGE-01"],"existing":"Public inventory already records 45 private release assets; 42 verified locally and 3 excluded. No public releases observed. AutoSync requires exact S182B seed not included in the old release list.","delta":"Add exact public transfer inventory and gated resume-safe CLI for reviewed groups, optional pinned seed, public unauthenticated hash verification, and tests.","paths":["data/migration/public-storage-closure-20261222.json","tools/publish_verified_legacy_assets.py","tests/test_public_archive_transfer.py","docs/PUBLIC-ARCHIVE-TRANSFER-EL.md","CHANGELOG.md"],"preserve":["Exact original assets and corpus pins","Three security exclusions","No blind rights approval or private history publication","No deletion"],"design":"Nonvisual archive transfer tooling.","tests":"Three focused tests authored; actual CI and authenticated transfer pending.","limitations":"Existing local assets and seed unavailable to connector; rights and security review, public upload, actual public replay and private history disposition pending."} -->


## 2026-12-22 — public-only corpus bootstrap

Public hash-pinned fetch and optional public recovery, ready for reviewed public Releases; not evidence that the assets exist.

<!-- R5-CONTINUITY {"id":"PGK-PUBLIC-CORPUS-BOOTSTRAP-20261222","baseline":"b2a57c433d3c0fb0d8cf6f38e9fdd7945f97f133","requirements":["PGK-PUBLIC-ONLY-STORAGE-01"],"existing":"Public transfer inventory has R260 full/text and S182B seed exact pins. Offline CLI requires a local ZIP. Existing AutoSync accepts exact seed by path.","delta":"Add unauthenticated public hash-pinned fetch and optional public-only recovery, plus tests. Reuse local replay verification. No change to AutoSync embedded client.","paths":["tools/recover_corpus_local.py","tools/fetch_public_corpus.py","tests/test_public_corpus_fetch.py","docs/PUBLIC-ARCHIVE-TRANSFER-EL.md","CHANGELOG.md"],"preserve":["Exact R260 and S182B pins","Existing recovery behavior with explicit local base","No private fallback, overwrite, publication or deletion"],"design":"Nonvisual data bootstrap.","tests":"Three focused tests authored; actual CI pending. Public releases not yet available.","limitations":"Public transfer, reviewed rights, actual real-corpus replay and seed publication pending; no deletion."} -->


## 2026-12-22 — public release readback and real corpus replay

33 exact release assets confirmed, eight Git manifests reported exact, one private-history bundle held, three excluded. Clean public-only replay CI added.

<!-- R5-CONTINUITY {"id":"PGK-PUBLIC-RELEASE-READBACK-20261222","baseline":"c41d1e36644e9824a145c5690b5b4a3d82bbecb4","requirements":["PGK-PUBLIC-ONLY-STORAGE-01"],"existing":"Owner CLI reports 41/42 public assets verified; live GitHub release list confirms 33 published assets exactly match sizes and SHA-256; 8 exact public Git manifests reported by owner CLI.","delta":"Record actual published inventory and add clean public-only full/text replay CI using exact R260 hashes.","paths":["data/migration/public-storage-closure-20261222.json",".github/workflows/public-corpus-replay.yml","CHANGELOG.md"],"preserve":["Three security exclusions","Held opaque private Opsis.UI history bundle","No private credentials or local backup dependency in replay","No claim of rights or editorial certification"],"design":"Nonvisual verification.","tests":"Live release metadata readback 33/33; new public replay workflow pending.","limitations":"S182B absent; bundle held; full replay and final retirement not certified."} -->

## S228 — 2026-12-22 — R5 corpus continuity

- Hugo, Fantine Book I VIII–XIV: 197 prose rows reviewed, 188 changes, 11525 tokens in Greek renderings; AutoSync review-candidate only. Next: 00473.
- Latin quotations retained. Independent collation and installed-corpus validation pending.

<!-- R5-CONTINUITY {"id":"PGK-S228-R5","baseline":"070b0509d63e42b4d043e16e775fe4ac09824e84","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"S227 04e7165; data/corpus-sync/manifest.json@66c0c6bbc18b20b35616a7c17dd6869038fa8426; data/corpus-sync/overlap-index.json@04c62a5195fb1d2f2f4ed0f813bf480460e0a0ce; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Review Fantine Book I VIII–XIV: 197 rows, 188 edits, 11525 whitespace tokens in Greek rendering; advance to 00473.","paths":["data/corpus-sync/patches/S228-fantine-book-01-chapters-08-14.json","data/corpus-sync/manifest.json","data/editorial-certification/S228-fantine-book-01-chapters-08-14-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; Seed plus 46 packages replayed with pgk_sync, 4944 rows; 45 indexed packages matched and no overlap","limitations":"Independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S229 — 2026-12-22 — R5 corpus continuity

- L'Homme qui rit, chapter XII (02058–02154) retranslated from the French; obscene rendering of «mufle» at 02133 removed. 97 rows read, 96 changed, 2776 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book II chapter I, ID 00473.

<!-- R5-CONTINUITY {"id":"PGK-S229-R5","baseline":"2254394374805e7acc036bfb6871d706611130a0","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 46 packages at 2254394374805e7acc036bfb6871d706611130a0; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"L'Homme qui rit, chapter XII (02058–02154) retranslated from the French; obscene rendering of «mufle» at 02133 removed. 97 rows, 96 edits, 2776 whitespace tokens in Greek rendering; next: Fantine Book II chapter I, ID 00473.","paths":["data/corpus-sync/patches/S229-homme-rit-part2-book01-chapter-12.json","data/corpus-sync/manifest.json","data/editorial-certification/S229-homme-rit-part2-book01-chapter-12-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 47 packages replayed with pgk_sync, 5040 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S230 — 2026-12-22 — R5 corpus continuity

- Latin look-alike characters inside Greek words corrected in 25 Hugo rows (character substitution only). 25 rows read, 25 changed, 2823 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book II chapter I, ID 00473.

<!-- R5-CONTINUITY {"id":"PGK-S230-R5","baseline":"35b476c7244764bd4dbff2c18a747784f1f9bbe9","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 47 packages at 35b476c7244764bd4dbff2c18a747784f1f9bbe9; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Latin look-alike characters inside Greek words corrected in 25 Hugo rows (character substitution only). 25 rows, 25 edits, 2823 whitespace tokens in Greek rendering; next: Fantine Book II chapter I, ID 00473.","paths":["data/corpus-sync/patches/S230-hugo-latin-homoglyphs.json","data/corpus-sync/manifest.json","data/editorial-certification/S230-hugo-latin-homoglyphs-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 48 packages replayed with pgk_sync, 5065 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S231 — 2026-12-22 — R5 corpus continuity

- Retranslate Fantine Book II chapter I (00475–00646) from the French. 172 rows read, 170 changed, 3663 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book II chapter II, ID 00647.

<!-- R5-CONTINUITY {"id":"PGK-S231-R5","baseline":"4bcc52784eec9e9586428ed30e9a2217ce95b18f","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 48 packages at 4bcc52784eec9e9586428ed30e9a2217ce95b18f; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Retranslate Fantine Book II chapter I (00475–00646) from the French. 172 rows, 170 edits, 3663 whitespace tokens in Greek rendering; next: Fantine Book II chapter II, ID 00647.","paths":["data/corpus-sync/patches/S231-fantine-book-02-chapter-01.json","data/corpus-sync/manifest.json","data/editorial-certification/S231-fantine-book-02-chapter-01-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 49 packages replayed with pgk_sync, 5235 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S232 — 2026-12-22 — R5 corpus continuity

- Retranslate Fantine Book II chapters II–V (00648–00777) from the French. 127 rows read, 123 changed, 4737 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book II chapter VI, ID 00779.

<!-- R5-CONTINUITY {"id":"PGK-S232-R5","baseline":"ba1b8aadaec201a5669371d4e8c8ba27ff7277fc","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 49 packages at ba1b8aadaec201a5669371d4e8c8ba27ff7277fc; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Retranslate Fantine Book II chapters II–V (00648–00777) from the French. 127 rows, 123 edits, 4737 whitespace tokens in Greek rendering; next: Fantine Book II chapter VI, ID 00779.","paths":["data/corpus-sync/patches/S232-fantine-book-02-chapters-02-05.json","data/corpus-sync/manifest.json","data/editorial-certification/S232-fantine-book-02-chapters-02-05-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 50 packages replayed with pgk_sync, 5358 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S233 — 2026-12-22 — R5 corpus continuity

- Retranslate Fantine Book II chapters VI–XI (00779–00908) from the French. 125 rows read, 123 changed, 7821 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book II chapter XII, ID 00910.

<!-- R5-CONTINUITY {"id":"PGK-S233-R5","baseline":"4885efbda9c6a14586f05290b2533fe07d4b97af","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 50 packages at 4885efbda9c6a14586f05290b2533fe07d4b97af; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Retranslate Fantine Book II chapters VI–XI (00779–00908) from the French. 125 rows, 123 edits, 7821 whitespace tokens in Greek rendering; next: Fantine Book II chapter XII, ID 00910.","paths":["data/corpus-sync/patches/S233-fantine-book-02-chapters-06-11.json","data/corpus-sync/manifest.json","data/editorial-certification/S233-fantine-book-02-chapters-06-11-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 51 packages replayed with pgk_sync, 5481 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->

## S234 — 2026-12-22 — R5 corpus continuity

- Retranslate the raw rows of Fantine Book II chapters XII–XIII (00910–01051) from the French; earlier literary corrections 00946, 00969, 00992 and 01050 are preserved. 141 rows read, 137 changed, 3864 tokens in Greek renderings; translated/self-reviewed, not certified. Next: Fantine Book III chapter I, ID 01054.

<!-- R5-CONTINUITY {"id":"PGK-S234-R5","baseline":"e4c2f2c595198cef0f63ff4c649130bc31d7f744","requirements":["PGK-01","R45-LIT-03","Pagkosmia-Logotechnia-App-CORPUS"],"existing":"Registry of 51 packages at e4c2f2c595198cef0f63ff4c649130bc31d7f744; S182B seed SHA-256 1b42541a1cd3c7c24e02df0477bc1ed6b3f3eefb7d2e8f2e2508bb966ed0a6ef","delta":"Retranslate the raw rows of Fantine Book II chapters XII–XIII (00910–01051) from the French; earlier literary corrections 00946, 00969, 00992 and 01050 are preserved. 141 rows, 137 edits, 3864 whitespace tokens in Greek rendering; next: Fantine Book III chapter I, ID 01054.","paths":["data/corpus-sync/patches/S234-fantine-book-02-chapters-12-13.json","data/corpus-sync/manifest.json","data/editorial-certification/S234-fantine-book-02-chapters-12-13-audit.json","data/editorial-certification/E003-GIGA10-plan.json","data/corpus-sync/overlap-index.json","CHANGELOG.md"],"preserve":["stable block IDs and French text","all prior AutoSync entries","public main corpus owner","reader/installer/approved artwork unchanged"],"design":"Nonvisual corpus-only candidate; no reader or artwork changes.","tests":"Seed SHA-256 verified; seed plus 52 packages replayed with pgk_sync, 5618 rows; test_autosync_v2 and test_replay_editorial_r376 pass","limitations":"Self-reviewed only; independent edition collation and philological certification pending; canonical credit zero; no production installation; Windows sync and CI for this pass pending."} -->
