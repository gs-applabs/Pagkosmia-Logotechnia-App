# ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ 0.8.0 WPF R68 — Windows QA

- Build/publish: https://github.com/gs-applabs/Opsis.UI/actions/runs/45613982029 — success.
- Reader and edition QA: https://github.com/gs-applabs/Opsis.UI/actions/runs/45615038466 — success.
- Full payload installer compilation and installation smoke: https://github.com/gs-applabs/Opsis.UI/actions/runs/45616440126 — compilation passed; installation smoke pending at report creation.
- Scope: two real books (cases/blue, cases/gold), reduced-resolution artwork for CI only. Full portable corpus remains unchanged. No Microsoft Word rendering or 150/200% DPI verification.
- Tests: state recovery, corpus verification, reader, 20 open/close cycles, export validation PDF/Word/EPUB/HTML/TXT, sample Inno Setup build. All passed in the two-work workflow.
- Measurements at 96 DPI: first window layout 474.374 ms (excludes startup and repository construction), search 7.3855 ms, median open/close 284.55805 ms (170.2547–392.4296 ms), working set while reading 166.832 MiB and at idle 170.883 MiB, managed memory 31.72 MiB. CPU time 2140.625 ms during 3001.6295 ms interval immediately after stress run (71.32% of one logical processor); steady-state idle performance remains unverified and must be investigated.
- QA evidence artifact: https://github.com/gs-applabs/Opsis.UI/actions/runs/45615038466/artifacts/15022610023 . The local ZIP passed CRC verification. Contains actual exported files, screenshot and performance report.
- Production setup expects five previously distributed R68 portable parts and verifies their joined SHA-256: `4187da69ac1ad6e951f836e7732605ecb2421b4f7b0ea1a7ae21d51c41e00ae8`.
