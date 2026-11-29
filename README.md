# ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ · 0.8.0 BETA

Εφαρμογή Windows (WPF, .NET 11) για ανάγνωση παγκόσμιας λογοτεχνίας με πρωτότυπα κείμενα και ελληνικές αποδόσεις, χωρίς σύνδεση.

*A WPF / .NET 11 offline reader for world literature: parallel reading, six themes, local annotations and A5 book exports.*

**Εδώ υπάρχει μόνο ο κώδικας της εφαρμογής.** Η βιβλιοθήκη (κείμενα, μεταφράσεις, εξώφυλλα και εικόνες) δεν περιλαμβάνεται και δεν διατίθεται από αυτό το αποθετήριο.

*This repository holds the application code only. No books, translations or artwork are included.*

## Δοκιμή με συνθετικά δεδομένα
Απαιτούνται Windows x64, .NET 11 SDK, Python 3.12+ και Inno Setup 6.

```powershell
python -m pip install -r tools/requirements-build.txt
```
```powershell
./Build-Windows.ps1 -Fixture
```

Το αποτέλεσμα είναι δοκιμαστικός installer που δεν προορίζεται για διανομή.

## Τεκμηρίωση
- [Build](docs/BUILD-EL.md)
- [Οδηγός χρήσης](docs/USER-GUIDE-EL.md)
- [Εκδοτικές προδιαγραφές](docs/PGK-BOOK-EDITORIAL-CONTRACT-EL.md)
- [Ιστορικό αλλαγών](CHANGELOG.md)
- [Άδεια κώδικα (MIT)](LICENSE). Η άδεια του κώδικα δεν εκχωρεί δικαιώματα τρίτων για κείμενα, μεταφράσεις ή εικόνες.
