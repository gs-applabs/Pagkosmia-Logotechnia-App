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

<!-- R5-CONTINUITY {"id":"R5-GOV-CONTINUITY-V2-DEV","baseline":"59ffdb6ca25f9a973dd870851883e6d6c73f8086","requirements":["R45-GOV-01","R45-GOV-04"],"existing":"V1 reusable check 9ea53a9ea823db4dfe0fdef574ff30402bc99c8e; validated V2 c29935ac59491fa303cf9ad36843440a22bdcaed, central run 50835892359 (30 regression cases, both jobs PASS).","delta":"Change only the existing reusable workflow pin to V2; record this exact governance delta in the existing journal.","paths":[".github/workflows/r5-continuity.yml"],"preserve":["Existing application source and branch history","All prior approved requirements, assets and local journals","Native CI, editorial, design and release gates"],"design":"Nonvisual governance-only change; no application or artwork modifications.","tests":"Central V2 30/30 PASS; exact repository invocation pending.","limitations":"Structural validation only; no branch protection or application certification."} -->

## R5 — Coverage and provenance 01

- Existing coverage dialog and work detail display now distinguish catalogue metadata from direct local file counts, flag missing files and identity/count mismatches, and include a scoped series view. No editorial or rights percentage is inferred.
- Native smoke and actual WPF screenshot capture added to the existing fixture CI path. Final visual review and real corpus acceptance pending.

<!-- R5-CONTINUITY {"id":"PGK-R5-COVERAGE-PROVENANCE-01","baseline":"c12b50ee0ef1c2b2b6540bc3cab5db488357d670","requirements":["PGK-01","PGK-02","R45-LIT-04","Pagkosmia-Logotechnia-App-LIBRARY","R41-LIB-07","R41-LIB-08","R41-LIB-18"],"existing":["PGK.Desktop.Wpf/Views/InstalledCoverage.cs@05895929757526fc107b878f417791de892ecf3a","PGK.Desktop.Wpf/MainWindow.xaml.cs@b52e4e21499fb8cda92ebbfad8a8a748d59ae397","docs/R41-READER-MAIN-RECONCILIATION.md","docs/APP-1.5-PASS01-05-CLOSURE.md","prior fixture CI 50838990131; R5 structural CI 50838990676","main corpus 04e7165c9f101ae9faa7422b4053c2016a765a43; full-public-corpus d0cf82caef66f7384bbe0b7aa48803c9005bcdee"],"delta":"Extend existing coverage dialog and work detail cards with direct selected-file counts, explicit catalogue-versus-file scope, duplicate/empty ID and missing-file handling, discrepancy notices, catalogue series view and keyboard close. Add five native smoke assertions and actual fixture screenshot capture in existing Windows CI.","paths":["PGK.Desktop.Wpf/Views/InstalledCoverage.cs","PGK.Desktop.Wpf/MainWindow.xaml.cs",".github/workflows/pgk-wpf11-ci.yml","CHANGELOG.md"],"preserve":["Existing approved logo, icon geometry, nine palettes, motion policy, WPF pin and reader layout","Existing catalogue, source text, translation and artwork bytes; no corpus copy from reader into main","Existing exports, installer, personal notes and offline operation","No independent review or rights approval inferred; no promotion or release"],"design":"Uses actual InstalledCoverage WPF rings/cards, existing ThemePalette and MainWindow typography. Light/dark and compact coverage screenshots wired into existing native capture command; before/after visual review and physical DPI acceptance pending.","tests":["Exact source anchor checks executed before commit; native smoke and four WPF screenshot captures added but not yet executed","Previous CI green applies only to baseline; new CI pending"],"limitations":["Synthetic fixture is not real corpus or final visual acceptance","Production corpus, independent editorial review, rights and installer acceptance pending","Reader diverges from main; no stale corpus merge","No Linux native implementation or Opsis.UI 0.7.0 artifact promotion"]} -->

## R5 — Edition artwork view 02

- Existing work detail view now presents actual front/back covers with explicit availability, distinguishes reader artwork from declared export artwork, and retains accessible persistent actions. Added native negative-path assertions and four edition fixture screenshots.
- Prior continuity schema failure diagnosed; preserve the historical entry and append typed amendment. No release or real-corpus visual acceptance.

<!-- R5-CONTINUITY {"id":"PGK-R5-COVERAGE-PROVENANCE-01-AMENDMENT","baseline":"94d5c4202570bdb3feeca6aa1fa1be34f6884ed2","requirements":["R45-GOV-01","R45-GOV-04","PGK-01"],"existing":"Prior journal entry PGK-R5-COVERAGE-PROVENANCE-01, commit 94d5c4202570bdb3feeca6aa1fa1be34f6884ed2 and failed run 50857944857. Existing/tests/limitations must be nonempty strings under pinned V2.","delta":"Append a conforming clarification of previous evidence; retain the original record unchanged. Previous coverage implementation remains in ancestry.","paths":["CHANGELOG.md"],"preserve":["Append-only prior evidence","Existing pinned validator and all acceptance gates"],"design":"Nonvisual correction of journal field typing only.","tests":"Confirmed exact failure from job 156971797396; no validator change. Previous exact WPF candidate job 156971797691 succeeded.","limitations":"Original run remains failed; future current-delta validation does not certify prior record or real corpus."} -->
<!-- R5-CONTINUITY {"id":"PGK-R5-EDITION-VIEW-02","baseline":"94d5c4202570bdb3feeca6aa1fa1be34f6884ed2","requirements":["PGK-02","Pagkosmia-Logotechnia-App-EDITORIAL","Pagkosmia-Logotechnia-App-READER","R41-LIB-14","R41-LIB-18"],"existing":"94d5c4202570bdb3feeca6aa1fa1be34f6884ed2; MainWindow.xaml.cs@0f62b059aca41b0c5864f7b98cdcbe70473cf1b4; MainWindow.Plates.cs@6902ecb679d708f5870b10ab8121e996850de684; existing BookImage reader art lookup, A5BookLayout.cs and EditionExport.cs use catalogue art; previous native exact WPF job 156971797691 success, fixture visual artifact 17461623168; R5 structural job 156971797396 failed because prior existing/tests/limitations were arrays, not required strings.","delta":"Add artwork presentation to existing work details with front/back from actual local assets, comparison to declared export artwork, explicit missing/unsafe states and permanent keyboard close/actions; add negative native assertions and four edition screenshots in existing capture workflow. Append corrected typed continuity evidence without modifying the rejected historical record.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs",".github/workflows/pgk-wpf11-ci.yml","CHANGELOG.md"],"preserve":["Existing artwork bytes, approved identity, cover aspect ratio, existing palettes, shared WPF DLL pin","Existing work details, coverage, author/series navigation and export writers","No change to main corpus or rights, no release, no private repository change"],"design":"Uses actual existing BookImage assets and ThemePalette, not new or synthetic production artwork. Four native fixture screenshots planned; baseline artifact existence verified but images not inspected. Actual before/after visual review remains open.","tests":"Exact unique source-anchor substitutions checked; previous native candidate job success and fixture artifact existence confirmed; new native assertions and screenshot checks are unexecuted at commit time. Prior continuity failure is not claimed repaired retroactively.","limitations":"No real-corpus visual approval or rights approval; no export artwork reconciliation yet; no real installer or Linux acceptance. Prior failed R5 record retained append-only; current record uses required string fields, original failed run remains failed."} -->

## R5 — Reader and source evidence 03A

- Actual text determines reading and export language availability; TOC follows the selected language, with transparent fallback. Missing cells remain explicit and accessible.
- Existing source command opens local language counts and a copyable, stable-ID passage reference. Native multilingual fixture and screenshot checks extended. No release or certification.

<!-- R5-CONTINUITY {"id":"PGK-R5-READER-EVIDENCE-03A","baseline":"ca966b77ac07b5db837c3cac59b563107a6d43d6","requirements":["PGK-02","PGK-03","Pagkosmia-Logotechnia-App-READER","R41-LIB-09","R41-LIB-10","R41-LIB-18"],"existing":"MainWindow.xaml.cs@674f1f02e82f94477190e87d4a2034487dad2da5; EditionExport.cs@caef10f2c5181c30a508f0206931939d893e3042; existing ReaderState.Hash, InstalledCoverage cards and source toolbar; PASS02 R5 run 50858816746 success, exact WPF job 156974872361 success, full Windows build pending.","delta":"Unify actual-text reading/export availability, prevent metadata-only and whitespace-only modes, keep distinct English original and translation, rebuild TOC for selected language, label missing cells, expose local source/language counts and stable passage citation with explicit limits; extend existing multilingual fixture and capture four reader screenshots.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs","PGK.Desktop.Wpf/Services/EditionExport.cs","PGK.Desktop.Wpf/Smoke.cs",".github/workflows/pgk-wpf11-ci.yml","CHANGELOG.md","PGK.Desktop.Wpf/Services/ReaderLanguages.cs","PGK.Desktop.Wpf/MainWindow.ReaderEvidence.cs"],"preserve":["Five existing export modes and all reader modes when actual text is present","Existing approved logo, art bytes, themes, motion, WPF pin, reader grid and print dimensions","Stable IDs, annotations, profile and source data; no corpus or rights changes","Existing draft-only PDF and Word acceptance boundaries; no release or main promotion"],"design":"Uses actual WPF reading grids and existing coverage rings, theme resources, typography and source toolbar command. New source dialog and explicit missing-language cells are implemented; synthetic CI screenshots only, actual before/after and multi-DPI review pending.","tests":"Unique source anchors and continuity field types checked. Added actual-mode/whitespace, English-original, citation, missing-cell assertions; extended existing native fixture to exercise a three-language fixture file and screenshot capture. New build and runtime tests not yet executed.","limitations":"No new translations, independent philological or rights certification, production corpus validation, real Office/print or Linux verification. Source-derived coverage is not semantic alignment certification; citation is local, not an independently verified bibliographic reference."} -->

## R5 — Shared edition typography 03B

- HTML reading exports now use the same selected Edition typography as A5, EPUB and Word. Reader line spacing is propagated with bounded values; default margins and atomic export preserved.
- Static and native typography assertions extended. Real-book export and visual acceptance pending.

<!-- R5-CONTINUITY {"id":"PGK-R5-EDITION-TYPOGRAPHY-03B","baseline":"1c99bdb9967b9ee2c4e5f0e4fa176a22fe4eaea8","requirements":["PGK-02","Pagkosmia-Logotechnia-App-READER","R41-LIB-16","R41-LIB-18"],"existing":"ReaderTypography.cs@68c367739942f663376dcd3732f302b84f0c2bf1; A5BookLayout.cs@950947f868cb263857ac1884a4c67b50b0836c31; ExportDraft.cs@45312f1206731d5987e8219ba79b86b28e3b5b1f; 03A commit 1c99bdb9967b9ee2c4e5f0e4fa176a22fe4eaea8; existing physical edition and HTML contracts.","delta":"Propagate bounded reader line spacing to native A5 layout, EPUB CSS, Word paragraph style and HTML draft; share actual Edition instance with HTML/TXT while keeping public overload, defaults, format choices and physical margins. Add focused native typography assertion and extend static print gate.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs","PGK.Desktop.Wpf/Services/EditionExport.cs","PGK.Desktop.Wpf/Services/ReaderTypography.cs","PGK.Desktop.Wpf/Services/A5BookLayout.cs","PGK.Desktop.Wpf/Services/ExportDraft.cs","tests/check_print_contract.py","CHANGELOG.md"],"preserve":["Existing default typography, physical ISO A5 margins, covers, notes, five export editions and atomic output","Existing reader fonts, profile, source corpus, shared UI and approved artwork","Existing PDF and Office acceptance limits; no production promotion"],"design":"Uses the existing reader typography profile in existing edition surfaces; no new visual assets. Physical pagination and visual inspection of real books pending.","tests":"Exact source anchors and required record types checked; default CSS and Word spacing retained at 1.42, native custom-spacing assertion and static print contract updated. No new test run completed at commit creation.","limitations":"Word relative line spacing and EPUB rendering depend on client fonts; no exact equivalence or physical printing certified; no new rights or editorial status."} -->

## R5 — Native visual review corrections 03C

- Downloaded and inspected actual PASS02 WPF fixture PNGs (artifact 17462143287, verified SHA-256). Transparent dialog capture roots and narrow single-column metric cards identified. Apply the existing shell brush directly and use responsive coverage grids.
- Fixture screenshots also revealed an optional real reader plate mixed into the synthetic fixture; isolate generation in the next build correction. No claim of production visual acceptance.

<!-- R5-CONTINUITY {"id":"PGK-R5-VISUAL-REVIEW-03C","baseline":"093f23be893da48411fc4154f5a7838a7dcb9357","requirements":["PGK-01","PGK-02","R41-LIB-03","R41-LIB-04","R41-LIB-18"],"existing":"Native CI 50858816004 success; actual downloaded artifact 17462143287 SHA-256 e44a89690de67fa6eb11297ae4b5b89bb8c1dfbcef1d618c0f0c04233d875640. Inspected eight coverage/edition PNGs: alpha 0–255 at dialog root; composited onto exact ThemePalette Shell for review. Compact coverage cards occupied one column with unused horizontal space. PASS03A/B structural checks success; native exact WPF jobs 156982541409 and 156983269373 success.","delta":"Apply actual theme shell background to capture roots, use measured-width responsive uniform coverage cards with wrapped labels, add focused width-breakpoint assertion. No image replacement or artwork generation.","paths":["PGK.Desktop.Wpf/MainWindow.xaml","PGK.Desktop.Wpf/MainWindow.xaml.cs","PGK.Desktop.Wpf/MainWindow.ReaderEvidence.cs","PGK.Desktop.Wpf/Views/InstalledCoverage.cs","CHANGELOG.md"],"preserve":["Existing theme palette, circular indicators, counts, accessible labels and unknown semantics","Existing logo, reader, approved artwork, local data and export code","Original native QA and final real-corpus visual acceptance"],"design":"Visual changes respond to actual prior fixture screenshots at 424px and 704px content width. Light/dark screenshots inspected with exact background compositing; current changes not yet visually accepted.","tests":"Prior actual fixture artifact SHA verified, eight PNGs decoded and reviewed, transparent root confirmed. Exact source-anchor checks and width-breakpoint assertion added; new Windows CI pending.","limitations":"Fixture not real corpus; previous mixed fixture/reader artwork identified and needs isolation in build. New screenshots and real DPI/keyboard review pending; no release or rights changes."} -->

## R5 — Fixture artwork isolation 03D

- Actual prior screenshots revealed optional production reader art in a synthetic fixture. Explicit CI-only image generation now consumes only marked synthetic assets; real generation path unchanged. Added isolation and opaque screenshot artifact checks.
- Prior artifact is historical evidence, not production visual approval. No rights or release changes.

<!-- R5-CONTINUITY {"id":"PGK-R5-FIXTURE-ART-ISOLATION-03D","baseline":"ca952cdb51533ac4a098556cbbe9ef658134d9c8","requirements":["PGK-02","CORE-05","R41-LIB-20","Pagkosmia-Logotechnia-App-EDITORIAL"],"existing":"PASS02 actual artifact 17462143287 verified by SHA-256; edition screenshot shows optional reader plate from production registry in synthetic work. PGK.Desktop.Wpf.csproj@62e493ab5df1fbccbea3493993171e6a394e348b and tools/reader_images.py@e0949563f2b1bfbec1e66d16f09bff953201eba8 confirmed generation used production registry unconditionally. 03C visual capture correction ca952cdb51533ac4a098556cbbe9ef658134d9c8.","delta":"Use the existing image-generation pipeline in explicit fixture-only mode, with exact marker, synthetic alternate back and anchored interior record; clear generated stage to prevent stale asset carryover, preserve real generation path. Add deterministic isolation test and PNG opacity/dimension verification for native screenshots.","paths":["PGK.Desktop.Wpf/PGK.Desktop.Wpf.csproj","tools/reader_images.py","tests/make_ci_fixture.py",".github/workflows/pgk-wpf11-ci.yml","CHANGELOG.md","tests/test_reader_images_fixture.py","tools/verify_reader_visual_fixture.py"],"preserve":["Existing real reader image pipeline, SHA checks, artwork bytes and approved visual registry","Existing canonical corpus, WPF pin, CI fixture rejection for production and release gates","No release, no private repository change, no rights approval"],"design":"Actual prior fixture screenshots informed correction. Synthetic optional plate remains a test-only marker, not replacement art. Current native screenshots must be opaque and are not visual certification.","tests":"Exact source anchors checked. New fixture test mocks production registry enumeration to fail if accessed, verifies exact source bytes and anchor, rejects missing fixture marker. New PNG validation added to existing CI; not yet executed at commit time.","limitations":"No real-corpus build, rights audit or visual approval. Existing artifact retained as historical evidence with fixture contamination caveat. Final runtime CI pending."} -->

## R5 — Native visual encoding correction 03E

- New strict opacity gate correctly flagged PNG alpha 254 at antialiased pixels. Downloaded exact failed artifact: all 25 PNGs had alpha 254–255 and opaque corners. Native capture now rejects any alpha below 254 and encodes the validated visual in RGB. External strict PNG gate unchanged.
- Prior failed run remains evidence; no final certification claimed.

<!-- R5-CONTINUITY {"id":"PGK-R5-VISUAL-ENCODING-03E","baseline":"be983c219dca1c0aa5787fef1c0d859028492d60","requirements":["CORE-05","R41-LIB-20","PGK-02"],"existing":"Exact failed native screenshot check 50862415469 job 156987472586; artifact 17462829206 downloaded and SHA-256 verified 7973c1ec2d3ba155e3d055d3a5b6280d8593192b4c75b8b8a047e3a3e4a1cf45. All 25 captured PNGs measured alpha extrema 254–255 with four opaque corners; no transparent root. Prior PASS03B actual artifact 17462753269 reviewed; native reader/exports passed 50861210683.","delta":"Reject any actual WPF capture alpha below 254 before encoding to opaque RGB PNG; preserve exact strict external opacity gate. Document observed one-unit premultiplied-alpha quantization rather than hide failed run.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs","CHANGELOG.md"],"preserve":["Strict visual artifact check in tools/verify_reader_visual_fixture.py unchanged","Real WPF visuals, existing shell colors, layouts, fixture-only art, no reconstructed screenshots","Existing historical failed run and native/real-corpus certification gates"],"design":"Visual evidence encoding correction, not a UI redesign. Previous 25 PNGs inspected for alpha and corner values; final exact RGB artifacts need CI revalidation.","tests":"Prior artifact bytes verified and all 25 PNGs decoded; min alpha 254 and every corner 255. Exact source anchor checked. New RGB encoding and native gate pending.","limitations":"No new production corpus or visual acceptance. Original failed run stays recorded. RGB normalization only after a measured opaque visual; full Windows, DPI and real-book review still required."} -->

## R5 — Comparative reading workspace 04A

- Add local two-work, language-specific search with exact excerpts, stable references, current-text validation and optional user-authored comparison saved only to a new local JSON file. No automatic changes to notes or corpus.
- Native regression and light/dark fixture screenshot gates added. Existing atlas and chronology ownership preserved.

<!-- R5-CONTINUITY {"id":"PGK-R5-COMPARATIVE-RESEARCH-04A","baseline":"b8df196fcbe3a58b4f51803d7d6621210813069d","requirements":["PGK-03","R45-PGK-01","R45-PGK-04","R41-LIB-11","R41-LIB-18"],"existing":"R5 PASS03E native Windows CI 50862891829 and continuity 50862892311 both successful; existing local LibraryRepository, ReaderLanguages, stable ID and hash references, literary context browser, chronology and personal journal inspected. Main 04e7165c9f101ae9faa7422b4053c2016a765a43 and full-public-corpus d0cf82caef66f7384bbe0b7aa48803c9005bcdee untouched. Existing atlas map ownership remains Chronikologio.","delta":"Add a single local two-work comparative reading workspace under existing personal library. Search actual passages by language with bounded result list, exact source substrings, stable identities, SHA-256 validation, explicit source and annotation; local new-file JSON export and reader navigation with revalidation. Extend native tests and two actual fixture screenshots.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs","tools/verify_reader_visual_fixture.py","CHANGELOG.md","PGK.Desktop.Wpf/Services/LiteraryComparison.cs","PGK.Desktop.Wpf/MainWindow.Comparison.cs"],"preserve":["Existing author context, chronology, search, journal, notes, artwork, translations and user profile","No map ownership duplication, internet calls, generated analysis, automatic note uploads or changes to corpus","Existing WPF themes, UI pin and fixture-only acceptance; no release"],"design":"Uses actual WPF themed two-column cards, bounded text preview, named controls, cancelable background search and persistent local annotation/export actions. Existing real screenshots from prior PASS03E accepted by CI; new comparison visuals pending.","tests":"Exact source anchors and continuity fields validated. Native tests added for normalized search, duplicate exclusion, exact excerpt offset, changed hash, bounded results and non-overwriting local export. New screenshot count gate added; runtime not yet executed.","limitations":"No new literary classification or independent source collation, no rights approval or real-corpus latency/visual acceptance. Excerpts limited to selected local source passages; annotation is user-authored. No production promotion."} -->

## R5 — Interactive publication chronology 04B

- Enhance the existing publication timeline with actual catalogue-decade distribution, explicit unknown dates, accessible range filtering and unchanged separate plot chronology. Add synthetic date coverage and native visual gates; comparison binding corrected.

<!-- R5-CONTINUITY {"id":"PGK-R5-PUBLICATION-TIMELINE-04B","baseline":"6ef5430f38645e6f92df3da76bfd55977cd37072","requirements":["PGK-03","R45-PGK-01","R41-LIB-18","Pagkosmia-Logotechnia-App-ATLAS-READER"],"existing":"Existing PublicationTimeline15, CatalogueGroups15, literary context browser and Chronikologio map owner inspected. PASS04A comparison commit 6ef5430f38645e6f92df3da76bfd55977cd37072; R5 structural CI 50865466215 passed, Windows CI still running. Prior PASS03E fully green.","delta":"Extend existing publication chronology with interactive decade buckets based only on declared publication years, author/text filtering independent of year selection, explicit unknown/invalid dates and keyboard accessible range buttons. Reject ambiguous work selection. Add native decade edge tests, synthetic date fixture and two light/dark screenshots. Correct comparison list binding to public Caption and reject zero-length quotes.","paths":["PGK.Desktop.Wpf/MainWindow.xaml.cs","PGK.Desktop.Wpf/Services/LiteraryComparison.cs","tests/make_ci_fixture.py","tools/verify_reader_visual_fixture.py","CHANGELOG.md"],"preserve":["Existing catalogue years, distinct plot chronology and author context, all real corpus and art bytes","Existing atlas ownership, reader/profile, exact theme and WPF pin","No independent date verification or release"],"design":"Uses actual WPF themed count bars with explicit counts, keyboard accessible buttons and existing timeline list. Native screenshots use clearly marked synthetic dates; no generated geographic facts.","tests":"Exact source anchors validated; native assertions for years 1,9,1850s,9999,10000 and unknown; fixture screenshot gates extended. New runtime CI pending.","limitations":"No new verified bibliography; all date counts describe catalogue rows. No real-corpus timing, physical DPI or final acceptance."} -->
