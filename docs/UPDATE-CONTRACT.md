# GS App Labs application updates

GearWin is the behavioral reference. One updater per app; explicit check, install and release notes; progress and cancellation; official stable release only, exact asset and SHA-256, locked persisted verification. No CI fixture, private corpus, credentials, or prerelease is distributed. Offline readers make no automatic network request until a release channel is approved. A missing release is reported, not treated as up-to-date. This implementation is a candidate pending Windows build, installer and UI tests.

This repository has no authorized release channel at the time of this change. Do not copy private corpus into the public app mirror.

## R5 — release metadata and payload guard

The existing disabled-by-default update channel remains disabled. The release API does not follow redirects; only HTTP 200 is accepted. An installer asset must be in GitHub’s `uploaded` state, have its exact canonical URL, bounded positive size and SHA-256 digest. The installer download follows only the existing HTTPS allowlist, rejects credentials, fragments and unexpected partial responses, and verifies the locked on-disk stream before launch. The existing deterministic Windows smoke covers redirect rejection, incomplete/tampered payloads and cancellation without contacting the network. GitHub-provided SHA-256 is integrity evidence, not an independent publisher signature; signed manifest, authorized channel, rollback and real upgrade acceptance remain outstanding.
