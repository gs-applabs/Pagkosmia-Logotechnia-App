# PGK — single canonical repository (owner decision, 2026-12-09)

Canonical repository: https://github.com/gs-applabs/Pagkosmia-Logotechnia-App

All new application, translation, editorial, illustration, corpus and installer work must read this public repository and its latest active development branches. Inspect main and integration/full-public-corpus before starting, reconcile exact HEADs and avoid duplicated work. Do not write new content or code to the former private repository. It is a temporary migration source only, not a second development engine.

Preserve R260 base and R376 target, exact block IDs, source hashes and all editorial status, including pending independent reviews. No invented certification. Migrate original files, translations, images, historical data and release assets with verified byte hashes and appropriate distribution rights. Keep non-redistributable third-party data or sensitive Git history in a secure local archive rather than publishing it. Do not delete the migration source before complete inventory, verified remote readback and recoverable local backup.

For all parallel ChatGPT / Claude Code sessions: use this repository URL and this file as the shared handoff; old links to the private repository are historical evidence only. Private source access is permitted solely for migration and verification of missing data. No separate app, updater or build engine.

## Local migration fallback

The GitHub connector cannot download the binary release assets or delete repositories. The verified migration inventory is in PR #4. On an authorized workstation, use GitHub CLI with the existing account session and run:

```powershell
gh auth setup-git
py -3 tools/prepare_legacy_migration.py --workspace "$HOME\\Downloads\\PGK-Migration"
````

Run from the public clone. Requires Python 3.12+, Git, current GitHub CLI and a new empty workspace with adequate space (release assets alone are approximately 3.94 GB). The utility makes a mirror and bundle of all refs, downloads and verifies every release asset against its published SHA-256, records branch-specific files, extracts exact missing/divergent files to local review storage, and clones the public migration branch. It does not publish private bytes or delete the source. It has not yet been executed against the actual legacy repository. Use its report for reviewed import, public readback and final retirement, never as proof of completed migration.

## Mandatory literary source integrity (2026-12-18)

Follow `docs/SOURCE-INTEGRITY-EL.md` for all prior and future texts, translations and philological reviews. Run `tools/scan_text_integrity.py` across available text, then collate suspicious loci against at least two genuinely independent editions or scans. Preserve authorial wording, IDs, variants and rights. Never infer missing text, silently replace a source, or claim complete certification from a mechanical screen. Recheck all affected languages and existing corrections before continuing ordinary production. Record unresolved loci and do not promote them.
