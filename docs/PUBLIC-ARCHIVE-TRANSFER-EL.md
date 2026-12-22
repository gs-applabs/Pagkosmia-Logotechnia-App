# Public-only PGK archive transfer

Owner decision PGK-PUBLIC-ONLY-STORAGE-01: no permanent local archive. Existing local archive is temporary staging until public byte readback succeeds. Three security-blocked assets are excluded. The planned archive tags are new public archive tags, not original private Git refs. Never mirror unreviewed private history or publish private issue/PR contents.

1. Download the pinned inventory and transfer tool from this repository. Run the tool without --publish against the existing staging folder. It verifies all 42 asset bytes again and generates a review ledger, including exact ZIP member hashes. Optional --seed points to the exact S182B review candidate; if absent, seed closure remains pending.
2. Review rights, sensitive information and security for each archive and its members (including nested payloads, executable contents, artwork and historical logs). Complete the review ledger using actual evidence. Never treat a hash, source ownership or the owner's storage preference as rights evidence. No automatic approval.
3. Run with --publish after review. Only completely approved release groups are uploaded. The tool uses gs-applabs, verifies destination ID 1476362580, creates draft archives, refuses overwrite, verifies GitHub SHA-256 metadata, publishes archives as prereleases, then verifies each asset anonymously from its public URL. It never deletes a repository, old asset, or temporary migration staging.
4. Store sanitized verification metadata in public Git and validate actual public-only reconstruction of R260/R376 and AutoSync seed. Private Git history and issue metadata are separate review/disposition gates. Do not remove the old source before final closure.

No release is claimed published by this source commit. The connector does not expose release upload; use the existing authenticated local gh on the workstation which contains the verified bytes. The local review ledger should not be published verbatim if it contains private information.

## Public-only recovery after verified publication

`python -m tools.recover_corpus_local --public --text-only --output ../PGK-Text-Review` uses the pinned public text archive and removes its temporary downloaded input automatically. Omit --text-only for the full R260. `python -m tools.fetch_public_corpus --kind seed --output <existing-working-directory>` fetches the exact S182B seed for existing AutoSync. These commands fail closed before releases exist or on hash mismatch. No private fallback. Existing --base remains supported for migration staging only. No permanent local backup required after the public assets are verified.
