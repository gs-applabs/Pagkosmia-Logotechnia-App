# Εισαγωγικό βίντεο (Spectrum V2 Footer R5, Παγκόσμια Λογοτεχνία)

`master/intro.mp4` είναι η εγκεκριμένη έκδοση της εφαρμογής σε MP4 (1920x1080, 20 fps, 15 s, H.264 + AAC, SSIM 0,998 ως προς το αρχικό WebM VP9 + Opus), από το
`Spectrum-V2-Footer-R5-all-apps.zip` του κατόχου. SHA-256: `8121dfbcbc0f67fc7e38fb3514ef74aee5ee9ce2766cdd47054d23b3fff780ee`.
Τα στοιχεία του πακέτου βρίσκονται στο `master/intro.json`. Το build το αντιγράφει αυτούσιο και αποτυγχάνει αν αλλάξουν τα bytes
(`IntroAssets.targets`). Οι λεζάντες είναι μέρος του βίντεο: ο player δεν γράφει τίποτα πάνω του.
Το `PGK.Desktop.Wpf/Intro/poster-clean.png` είναι καρέ του βίντεο (14,4 s), για τη φόρτωση και τη μειωμένη κίνηση.

Ο installer εκτελεί `PGK.Desktop.Wpf.exe --installer-intro {language}` αυτόματα και περιμένει (όχι σε σιωπηλή
εγκατάσταση). Αν λείπει το WebView2 Runtime ή αποτύχει η αναπαραγωγή, το παράθυρο κλείνει και η εγκατάσταση συνεχίζει.

Ο έλεγχος `--smoke-intro` ανοίγει τον πραγματικό player και βεβαιώνεται ότι το βίντεο φορτώνει και προχωρά.
