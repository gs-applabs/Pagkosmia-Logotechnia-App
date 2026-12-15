# Build 0.8.0 BETA (R76)

Windows x64. Απαιτούνται .NET 11 SDK, Python 3.12+ και Inno Setup 6. Λειτουργεί με Windows PowerShell 5.1 ή PowerShell 7.

```powershell
python -m pip install -r tools/requirements-build.txt
```

## Με την πραγματική βιβλιοθήκη
```powershell
gh release download data-r138 --pattern PGK-R138-data.zip
```
```powershell
python tools/import_release_data.py PGK-R138-data.zip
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
| `--verify-state`, `--verify-reader`, `--verify-exports`, `--verify-performance` | Οι προηγούμενοι έλεγχοι της PGK |
| Installer | Σιωπηλή εγκατάσταση, εκτέλεση, απεγκατάσταση με χωριστή ταυτότητα QA |

Οι αποδείξεις γράφονται στο `%TEMP%\PGK-WPF-*.txt` και οι μετρήσεις στο `dist/qa-logs/`.

## Διαφορές από τη Hellenika
Η βιβλιοθήκη μένει σε φάκελο `Corpus` δίπλα στο εκτελέσιμο και όχι σε overlay μέσα στο EXE, οπότε δεν υπάρχουν `--verify-overlay` και bootstrap wrapper.
