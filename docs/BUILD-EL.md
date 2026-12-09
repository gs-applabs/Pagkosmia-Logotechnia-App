# Build 0.8.0 BETA (R76)

Windows x64. Απαιτούνται .NET 11 SDK, Python 3.12+ και Inno Setup 6. Λειτουργεί με Windows PowerShell 5.1 ή PowerShell 7.

```powershell
python -m pip install -r tools/requirements-build.txt
```

## Βιβλιοθήκη
Το αποθετήριο δεν περιέχει βιβλία, μεταφράσεις ή εικόνες. Το πλήρες build γίνεται μόνο με τη βιβλιοθήκη του κατόχου. Εδώ τρέχει το δοκιμαστικό build.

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


## Ενοποιημένη πηγή
Ο νεότερος τρόπος build με πραγματικό corpus και ρητό φάκελο editorial δεδομένων περιγράφεται στο [CORPUS-DISTRIBUTION-EL.md](CORPUS-DISTRIBUTION-EL.md). Η λειτουργία Fixture συνεχίζει να μην απαιτεί ιδιωτικά δεδομένα.
