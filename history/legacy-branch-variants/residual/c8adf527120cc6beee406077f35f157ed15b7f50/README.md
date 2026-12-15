# R376 offline replay input transfer

Pinned source: 5a1c350d878537fd4ed9a7c8f45451de7152b13d. This is a private, minimal input snapshot, not an application release. All 116 recovery patches are exact existing Git blobs. The R260 translations ZIP is not duplicated here. Use the existing recovery tool with the uploaded ZIP:

```powershell
py -3 -m tools.recover_corpus_local --text-only --base "$HOME\Downloads\PGK-R260-translations.zip" --output "$HOME\Downloads\PGK-R376-Verified"
```

This snapshot is for offline replay only. Do not use --publish or --publish-readable from this transfer tree. No certification is claimed before actual replay and verification.
