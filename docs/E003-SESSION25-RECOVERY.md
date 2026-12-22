# E003 session 25 — recovery first

The historical staging helper requires the exact R260 text archive from the verified offline backup. Place a verified copy at the path below (see RECOVER-CORPUS-LOCAL-EL.md). Run from the canonical public checkout; no private GitHub access is needed:

```powershell
python -m tools.recover_corpus_local --base ../pgk-input/PGK-R260-translations.zip --text-only --output ../pgk-r376-text
python -m tools.reconcile_historical_editorial --base ../pgk-input/PGK-R260-translations.zip --ledger data/recovered-history/barre/editorial-changes.json --candidates data/editorial-certification/base-candidates --output ../pgk-barre-review
python -m unittest discover -s tests -p test_reconcile_historical_editorial.py
```

The historical helper produces a staged book and a decision ledger only. Do not copy the staged book into production without refreshing all inventory/catalogue hashes, verifying the complete corpus, and resolving conflicts. No review count is credited until canonical readback. For full R376 production use the explicit local full-archive recovery procedure; text-only recovery is not production release. The latest Windows job has one annotation but the available API cannot read it, and its log is absent. Inspect the Actions UI and resolve the actual runner/account/configuration error before editing build code.
