# E003 session 26 — local canonical replay and historical overlay

In a clean authenticated checkout, obtain the full 322818484-byte R260 data archive (not the text-only ZIP):

```powershell
gh release download data-r260 --repo gs-applabs/Pagkosmia-Logotechnia --pattern PGK-R260-data.zip --dir ../pgk-input
python -m tools.replay_editorial_r376 --base ../pgk-input/PGK-R260-data.zip --output ../pgk-r376-editorial-review
```

This produces local review archives and a decision ledger. Conflicts are not overwritten. Original text, book metadata and translation counts must remain unchanged by the historical overlay. The output is not an authorized published release or installer. Resolve the actual CI pre-step failure using the GitHub Actions annotation; no source-code cause has been established.

## Text-only fallback (session 28 recovery)

The exact 24,843,460-byte text archive is sufficient to replay and verify the literary text, including the guarded historical overlay. Artwork and installer verification still require the full archive. Both modes refuse unexpected archive hashes and existing output directories.

```powershell
gh release download data-r260 --repo gs-applabs/Pagkosmia-Logotechnia --pattern PGK-R260-translations.zip --dir ../pgk-input
python -m tools.replay_editorial_r376 --base ../pgk-input/PGK-R260-translations.zip --output ../pgk-r376-text-review
```

Expected SHA256 for the text asset: `95f8c9ba1c6e2c15f86b70544c8aba87c29ce949454ee4f07974f50ef10f12f7`.
The report distinguishes text-only verification from full data verification and never certifies the installer or literary quality. Do not start new translation batches before the actual corpus and CI blockers are resolved. Latest known Windows job failed before any recorded step; inspect the original check annotation in the GitHub UI rather than changing runner or workflow settings speculatively.
