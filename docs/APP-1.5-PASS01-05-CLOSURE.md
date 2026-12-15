# R4.1 PASS 01–05 closure evidence (preview only)

- Pinned base: e2938a8fd7e4b4d1a1bd7150d1a5b30fdbec3e57
- Main inspected: 812ced0e1f9182eb937f14b9f46ffd1e08584078; 61 upstream changed paths relative to base, zero overlaps with preview paths at pre-closure audit. No merge or agent edits.
- Shared WPF DLL and manifest git blobs match base and main; pinned SHA-256 contract retained. Windows validation is not yet a pass.
- Preview branding: original SVG and 7-frame ICO; animated vector header. Legacy artwork retained; aesthetic acceptance pending.
- Motion: semantic command icons, dynamic menu and dialog icon helper, unload/deactivate reset, Windows high contrast and reduced motion plus persisted user preference. Remaining specialized dialog coverage subject to visual review.
- Theme: 9 themes, four independent paper modes, existing identities retained, preview profile isolation for settings. No edition/print typography change.
- Layout: compact/wide header and adaptive library/TOC and wrapped reader toolbar; Windows smoke checks added. CI synthetic fixture does not establish real-corpus or physical DPI acceptance.
- Existing visual contract invokes new check_app15_ui_contract.py. Native smoke adds App15Chrome. Final source/runtime/visual acceptance remain separate.
