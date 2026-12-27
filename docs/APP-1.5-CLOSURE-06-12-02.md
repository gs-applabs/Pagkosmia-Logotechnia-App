# R4.1 closure 06–12, pass 02 — alpha.11

- Local disposable per-work text index, SHA-256 payload check, versioned keys, atomic writes, fallback to source; up to 128 MiB / 2048 entries (16 MiB per entry). No notes, queries or corpus edits.
- Exact per-work text fingerprint, normalized text disk cache and existing bounded RAM LRU; test profiles use isolated index folders.
- Added regression assertions for disk round-trip, revision separation and corruption rejection. Windows CI pending; no performance measurements, persistent inverted index or real-corpus acceptance claimed.
