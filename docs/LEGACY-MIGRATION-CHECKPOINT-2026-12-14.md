# Canonical public repository — migration checkpoint, 2026-12-14

Owner decision remains the one in AGENTS.md (2026-12-09). All development must use gs-applabs/Pagkosmia-Logotechnia-App. The old repository is read-only for migration purposes, not a development destination.

## Verified Git tree inventory before this commit
- Legacy main: 93b5c14e1aedb0ee8b691533f196c2a13cba24e3, 830 blobs.
- Public main: d7627765f341ac3b2fc5d78e042054578cd49321, 100 blobs. 63 exact, 740 legacy paths absent, 27 differing, 10 public-only.
- Public integration/full-public-corpus: 980742d0a2a22b3cdbb1e303ee23bb90ec8808fe, 479 blobs. 369 exact legacy blobs, 363 absent, 98 different; 48 of 116 recovery patches match latest legacy hashes, 68 differ.
- Existing PR #4 is open and conflicted; do not overwrite public application changes.
- Legacy release data-r260 contains the full 322818484-byte ZIP and 24843460-byte text ZIP. No public releases were returned.
- No release bytes, private history, or binary content transferred in this commit. No verified backup or deletion.
- Last observed legacy Windows run 49241799283 failed before recorded steps. This is not a diagnosis of public CI.

## Public code transfer
Migrate the historical reconciliation and replay tools and their regression tests into public main. The replay's local full-archive verifier is retained without importing the old private publication engine. The replay is offline only. For actual inputs, use a verified migration workspace; the public main alone does not yet include all required data. No runtime tests or certification claimed by this checkpoint.

## Retirement gate
Reconcile the existing public migration branch with current public main, all current recovery hashes and all missing data. Preserve private history and non-redistributable data in a recoverable local backup; publish only rights-cleared content. Verify remote readback of approved assets. Do not delete the migration source until these gates pass. GitHub connector cannot download release bytes or delete repositories; use the authenticated workstation procedure in AGENTS.md.
