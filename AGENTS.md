# Pagkosmia-Logotechnia-App — mandatory cumulative instructions

Read [MASTER ROADMAP 5.0](https://github.com/gs-applabs/gs-applabs/blob/main/docs/roadmap/R5.0/MASTER-ROADMAP.md), [TASKS.json](https://github.com/gs-applabs/gs-applabs/blob/main/docs/roadmap/R5.0/TASKS.json), applicable R41 carry-forward, Source First, Content First and existing project documentation before every continuation. Existing evidence journal: `CHANGELOG.md`. Reader development lane: `integration/r41-reader-main-reconciled`; check exact live HEAD, main and parallel changes. Use recorded audits by SHA, only unresolved deltas; no duplicate recovery or implementation. All prior owner requirements and approved assets/design decisions are cumulative; preserve accessibility, localization, pins, compatibility and installer/rollback. Apply central R5-CONTINUITY structured record contract to the existing journal before pushing substantive changes. Read actual design sources before visual changes; real before/after evidence and separate acceptance, no schematic or compile counted as visual completion. Focused checks during implementation, full certification on frozen candidate; never invent PASS or blend percentages. No automatic release/default promotion, deletion or unauthorized dependencies. The public repository is the sole development owner; former private Pagkosmia-Logotechnia is recovery-only; owner resumed verification on 2026-12-22, deletion remains gated. Follow docs/SOURCE-INTEGRITY-EL.md, source hashes, stable block IDs, independent edition collation, rights, editorial status and current corpus; preserve actual verified translations, 1.5 approved artwork, exports and offline packaging. Translation/philology stays in the existing production lane, reconcile main before writing; no repeated blocks or fabricated verification.

## Retained prior repository instructions (all applicable source and safety rules remain in force)

# PGK — single canonical repository (owner decision, 2026-12-09)

Canonical repository: https://github.com/gs-applabs/Pagkosmia-Logotechnia-App

All new application, translation, editorial, illustration, corpus and installer work must read this public repository and its latest active development branches. Inspect main and integration/full-public-corpus before starting, reconcile exact HEADs and avoid duplicated work. Do not write new content or code to the former private repository. It is a temporary migration source only, not a second development engine.

Preserve R260 base and R376 target, exact block IDs, source hashes and all editorial status, including pending independent reviews. No invented certification. Migrate original files, translations, images, historical data and release assets with verified byte hashes and appropriate distribution rights. Keep non-redistributable third-party data or sensitive Git history in a secure local archive rather than publishing it. Do not delete the migration source before complete inventory, verified remote readback and recoverable local backup.

For all parallel ChatGPT / Claude Code sessions: use this repository URL and this file as the shared handoff; old links to the private repository are historical evidence only. Private source access is permitted solely for migration and verification of missing data. No separate app, updater or build engine.

## Local migration fallback (historical; backup already run 2026-12-22)

The GitHub connector cannot download the binary release assets or delete repositories. The verified migration inventory is in PR #4. On an authorized workstation, use GitHub CLI with the existing account session and run:

```powershell
gh auth setup-git
py -3 tools/prepare_legacy_migration.py --workspace "$HOME\\Downloads\\PGK-Migration"
````

Run from the public clone. Requires Python 3.12+, Git, current GitHub CLI and a new empty workspace with adequate space (release assets alone are approximately 3.94 GB). The utility makes a mirror and bundle of all refs, downloads and verifies every release asset against its published SHA-256, records branch-specific files, extracts exact missing/divergent files to local review storage, and clones the public migration branch. It does not publish private bytes or delete the source. The owner ran the later SafeResume backup: 42 verified release assets and three explicitly approved exclusions, Git mirror/restore passed per console log. Read the local partial report and preserve the private backup; do not rerun the download. See central PGK-RETIRE-ASSET-EXCEPTION-01. The old procedure below is historical; the active historical replay uses an explicit verified local ZIP (docs/RECOVER-CORPUS-LOCAL-EL.md). Use its report for reviewed import, public readback and final retirement, never as proof of completed migration.

## Mandatory literary source integrity (2026-12-18)

Follow `docs/SOURCE-INTEGRITY-EL.md` for all prior and future texts, translations and philological reviews. Run `tools/scan_text_integrity.py` across available text, then collate suspicious loci against at least two genuinely independent editions or scans. Preserve authorial wording, IDs, variants and rights. Never infer missing text, silently replace a source, or claim complete certification from a mechanical screen. Recheck all affected languages and existing corrections before continuing ordinary production. Record unresolved loci and do not promote them.

## Corpus/editorial production on main

When the task is content production rather than reader code, main remains the current corpus owner. Before each batch check main, the current stable IDs, latest applied source/translation/editorial evidence and other production sessions. Do not copy stale reader-branch corpus over newer main, or repeat already integrated blocks. Continue from the exact latest unfinished locus and preserve all verified text. Existing source-integrity and translation-production gates remain authoritative; the common R5 continuity gate covers substantive source, artwork and build changes, not independent philological certification. No release or reader code promotion is authorized by this instructions-only update.

## Owner-approved PGK R4 series (2026-12-23)
Follow docs/PGK-BOOK-EDITORIAL-CONTRACT-EL.md, approved burgundy/gold R4 layout; preserve approved front without portrait, put verified author portrait only on back above the author name; retain two work-specific synopsis paragraphs. Use authentic App15-preview.svg, exact series signature, static imagery only; no GIF, no empty portrait frame or invented author image. Reuse historical covers and credits first, source recovery before crop. The per-work review plan is data/visual-staging/r4-series/plan.json. No default/runtime promotion or publication without real review/export acceptance.

For PGK R4 new cover candidates, apply the full Fantine artistic and typographic model, not only its border. Preserve original historical engravings separately; distinguish legacy illustration studies from color cinematic realistic literary-scene candidates. Explicit title/subtitle/verified volume/year fields where applicable, no invented dates, no GIF. Owner-approved Fantine pixels remain immutable. Review record data/visual-staging/r4-series/cosette-style-review.json.

## Reconciled reader development lane
Use `integration/r41-reader-main-reconciled` as the common reader source owner; retain editorial/s229-onwards for ongoing content and check its exact HEAD before new integration. No production promotion or native certification implied by source reconciliation.
