# Startup presentation contract — PGK 1.5 Preview

- Source: repository user guide and tools/intro/README.md and tools/intro/master/intro.json (approved R5, unchanged SHA-256 2c282e6347563b6db58bab4bd5a49230d8f5ece1220b62a8714fc81e22046074).
- Static startup loading card with app preview icon, separate local atomic preferences, no artificial wait, no new animation assets. Design is provisional pending app-specific visual approval; not a certified splash asset.
- Intro default off. Existing isolated installer intro player, optional replay/startup and setup opt-in, existing reduced-motion and skip behavior. No new video or captions.
- Preview Inno AppId GSAppLabs.PGK.Preview15; stable installer untouched. Payload identity, compiler, install/uninstall/rollback and failure paths must be verified before distribution. No installer built or released.
- CI queued; no successful playback, splash or installation asserted.
