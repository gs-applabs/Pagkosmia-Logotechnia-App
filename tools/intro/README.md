# Εισαγωγικό βίντεο (Spectrum V2 Footer R5, Παγκόσμια Λογοτεχνία)

`master/intro.webm` είναι η εγκεκριμένη έκδοση της εφαρμογής (1920x1080, 20 fps, 15,03 s, VP9 + Opus), από το
`Spectrum-V2-Footer-R5-all-apps.zip` του κατόχου. SHA-256: `2c282e6347563b6db58bab4bd5a49230d8f5ece1220b62a8714fc81e22046074`.
Τα στοιχεία του πακέτου βρίσκονται στο `master/intro.json`. Το build το αντιγράφει αυτούσιο και αποτυγχάνει αν αλλάξουν τα bytes
(`IntroAssets.targets`). Οι λεζάντες είναι μέρος του βίντεο: ο player δεν γράφει τίποτα πάνω του.
Το `PGK.Desktop.Wpf/Intro/poster-clean.png` είναι καρέ του βίντεο (14,4 s), για τη φόρτωση και τη μειωμένη κίνηση.

Ο installer εκτελεί `PGK.Desktop.Wpf.exe --installer-intro {language}` στην τελευταία σελίδα (προαιρετικό πλαίσιο, όχι σε σιωπηλή
εγκατάσταση). Αν λείπει το WebView2 Runtime ή αποτύχει η αναπαραγωγή, το παράθυρο κλείνει και η εγκατάσταση συνεχίζει.

Ο έλεγχος `--smoke-intro` ανοίγει τον πραγματικό player και βεβαιώνεται ότι το βίντεο φορτώνει και προχωρά.


## Spectrum R7 — isolated native review, not activation

Canonical source: `gs-applabs/gs-applabs` at immutable commit `df6ce0d2744a4029f0b09a68c515217c1aa2a6f1`, `assets/intro-r7/Literature.mp4` and `posters/Literature.png`. No ZIP upload, conversion, or new artwork is necessary. The central recovery registry explicitly blocks production activation because the historical emblem differs from the current App15 icon. The existing native player is reused in an isolated CI fixture, with exact video/poster hash and size verification, held read locks, offline URL allowlist, actual playback and reduced-motion capture, and tamper refusal. The review directory is forbidden to both installer scripts and candidate publishing is blocked. Normal startup, settings, installer and approved R5 master remain unchanged.
