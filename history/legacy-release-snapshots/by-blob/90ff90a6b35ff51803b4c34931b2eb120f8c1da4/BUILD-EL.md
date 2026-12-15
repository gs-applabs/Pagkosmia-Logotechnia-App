# Build 0.8.0 BETA (R76)

Windows x64. Απαιτούνται .NET 11 SDK, Python 3.12+ και Inno Setup 6. Λειτουργεί με Windows PowerShell 5.1 ή PowerShell 7.

```powershell
python -m pip install -r tools/requirements-build.txt
```

## Με την πραγματική βιβλιοθήκη
```powershell
gh release download data-r236 --pattern PGK-R236-data.zip
```
```powershell
python tools/import_release_data.py PGK-R236-data.zip
```
```powershell
./Build-Windows.ps1
```
Αποτέλεσμα: `dist/PGK-0.8.0-BETA-R76-Setup-x64.exe` και SHA-256, μόνο αν περάσουν όλοι οι έλεγχοι.

## Μόνο για δοκιμή (συνθετικά δεδομένα)
```powershell
./Build-Windows.ps1 -Fixture
```

## Τι ελέγχεται
| Βήμα | Περιγραφή |
|---|---|
| `verify_consolidated.py` | SHA-256 κάθε αρχείου της βιβλιοθήκης |
| `prepare_corpus.py`, `qa_all.py`, `test_static.py`, `audit_editions.py` | Ευρετήριο και ακεραιότητα (μόνο πραγματικά δεδομένα) |
| `tests/check_*_contract.py` | Εμφάνιση, αντίθεση χρωμάτων, εκτύπωση, περιεχόμενα (στατικά) |
| `--verify-corpus`, `--verify-production` | Βιβλιοθήκη· ο δεύτερος απορρίπτει τα συνθετικά |
| `--smoke-ui`, `--smoke-reader`, `--smoke-print`, `--smoke-toc`, `--smoke-a5`, `--smoke-book-layout` | Οι έλεγχοι με τα ονόματα της Hellenika |
| `--smoke-intro` | Το εισαγωγικό βίντεο παίζει στον πραγματικό player (WebView2), γεμίζει σωστά το παράθυρο και η «Παράλειψη» το κλείνει |
| `--verify-state`, `--verify-reader`, `--verify-exports`, `--verify-performance` | Οι προηγούμενοι έλεγχοι της PGK |
| Installer | Σιωπηλή εγκατάσταση, εκτέλεση, απεγκατάσταση με χωριστή ταυτότητα QA |

Οι αποδείξεις γράφονται στο `%TEMP%\PGK-WPF-*.txt` και οι μετρήσεις στο `dist/qa-logs/`.

## Διαφορές από τη Hellenika
Η βιβλιοθήκη μένει σε φάκελο `Corpus` δίπλα στο εκτελέσιμο και όχι σε overlay μέσα στο EXE, οπότε δεν υπάρχουν `--verify-overlay` και bootstrap wrapper.

## Ενσωμάτωση μεταφράσεων R81–R198
Η βάση R236 περιέχει τις προγενέστερες μεταφράσεις. Τα R181–R198 προσθέτουν 2.749 κειμενικές ενότητες. Το `data/application-integration-target.json` ορίζει το ελάχιστο απαιτούμενο περιεχόμενο: 107.988/128.919, Κόμισσα 2.767/2.767, Σολμς 2.086/2.958. Το production build εφαρμόζει τα patches στο προσωρινό Corpus, επανελέγχει κάθε κείμενο σε staged/published/installed δεδομένα και δεν διπλοπακετάρει τα patches. Απευθείας IDE build πάνω στην πιστοποιημένη βάση χρησιμοποιεί τα ίδια Git δεδομένα μέσω TranslationOverlay, με έλεγχο blob, πρωτοτύπου, συνέχειας και κάλυψης. Το GitHub workflow `Real application translation integration` ενεργοποιείται αυτόματα με το target και παράγει installer μόνο μετά τους ελέγχους. Δεν απαιτείται χειροκίνητη ενέργεια του χρήστη. Η επιτυχία του Windows build και η φιλολογική επιμέλεια δεν τεκμαίρονται από την καταχώριση του κώδικα.
