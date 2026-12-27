# R4.1 closure 06–12, pass 03 — alpha.12

- Full-corpus ranked top 300 verified results; bounded priority queue, total match count, deterministic ties. Whole-word, metadata and heading signals; no early stop at 300.
- Persistent per-work trigram postings keyed by exact content fingerprint, bounded to 250,000 postings per work; exact ordinal substring verification and complete fallback for short queries/oversized works. Independent repository fork, progress and skipped-work count, stable block ID navigation.
- Added regression assertions for ranking and trigram correctness. CI/native benchmarks and visual acceptance pending. No corpus, shared UI or agent changes.
