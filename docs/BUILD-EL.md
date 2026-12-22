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

## ROADMAP 5.0 — απομονωμένο 1.5 Preview

Ο κλάδος αναγνώστη 1.5 δεν επιτρέπεται να παράγει installer δημόσιας έκδοσης 0.8. Η υφιστάμενη `-Fixture` και η τοπική `-EditorialQA` διαδρομή παραμένουν απομονωμένες. Ο έλεγχος εγκατάστασης συγκρίνει πλέον κάθε αρχείο του publish (μέγεθος και SHA-256), όχι μόνο το EXE, και καταγράφει συνοπτικό `dist/qa-logs/installed-payload.json`.

Για ρητή **τοπική** προετοιμασία του χωριστού 1.5 Preview installer μετά τους ελέγχους πραγματικού corpus και δικαιωμάτων:

```powershell
./Build-Windows.ps1 -EditorialQA -PreviewPackage -EditorialDataDirectory 'D:\PGK\Editorial' -CorpusDirectory 'D:\PGK\Corpus' -RightsManifest 'D:\PGK\rights-reviewed.json'
```

Οι διαδρομές είναι παραδείγματα· χρησιμοποιήστε τα πραγματικά εγκεκριμένα τοπικά αρχεία. Η επιλογή απαιτεί ρητή επαλήθευση δικαιωμάτων στο staged, published και εγκατεστημένο corpus QA, ακριβή αντιστοίχιση έκδοσης και νέο απομονωμένο φάκελο εξόδου. Δεν εκτελεί τον πραγματικό Preview installer, δεν προωθεί έκδοση και δεν πιστοποιεί την τελική ταυτότητα εγκατάστασης ή αναβάθμιση. Η τρέχουσα CI εξακολουθεί να χρησιμοποιεί μόνο συνθετικά δεδομένα.

Ο έλεγχος του απομονωμένου QA installer καταγράφει πλέον ανά αρχείο σχετική διαδρομή, μέγεθος και SHA-256, επιτρέπει μόνο τα αρχεία uninstaller του Inno πέρα από το publish και ελέγχει ότι μετά την απεγκατάσταση δεν απομένει κανένα αρχείο στον δοκιμαστικό φάκελο (`uninstall-payload.json`). Η απευθείας εκτέλεση του παλαιού ISCC χωρίς `Fixture` απορρίπτει payload άλλης έκδοσης και συνθετικό corpus. Τα receipts δεν είναι υπογεγραμμένο SBOM ή αποδοχή πραγματικής διανομής.
