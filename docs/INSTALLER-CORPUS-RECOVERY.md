# Installer-assisted recovery (public repository)
The newest installer asset found in the legacy repository is PGK-0.8.0-BETA-R76-Setup-x64.exe, 430183904 bytes, SHA256 47be32fed802536c94d039f4127de69aaa9b9977d4f2c8a5a622c74a8849ba28. No newer production installer was found in the public releases list. The installer has not been downloaded or executed here. R76 is older than R260/R376 and is never assumed to contain their latest translations.

On Windows, use an existing installed copy or extract the verified installer offline. The production Inno default directory is `%LOCALAPPDATA%\\Programs\\PagkosmiaLogotechniaWpfPreview`; the corpus is in `Corpus`. Do not execute an unverified installer. In the public migration checkout:

```powershell
$corpus = Join-Path $env:LOCALAPPDATA 'Programs\\PagkosmiaLogotechniaWpfPreview\\Corpus'
py -3 tools/audit_installed_corpus.py --corpus $corpus --output "$HOME\\Downloads\\PGK-Installed-Recovery"
```

The audit copies only exact R260 member hashes; it records missing and differing files and never overwrites source data. If every pinned text member matches, it creates a reconstructed text ZIP with its exact member manifest. This is not the original release ZIP. The explicit local replay option verifies the member set and every pinned SHA256 before processing:

```powershell
py -3 -m tools.replay_editorial_r376 --base "$HOME\\Downloads\\PGK-Installed-Recovery\\PGK-R260-reconstructed-text.zip" --member-verified-text --output "$HOME\\Downloads\\PGK-R376-Review"
```

If only a subset matches, retain the exact-members folder and report for reconciliation with other sources; do not treat it as a complete corpus. No artwork/installer certification or publication follows from text-only recovery.
