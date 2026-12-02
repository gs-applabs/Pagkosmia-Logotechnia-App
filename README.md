<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-light.svg"/><img src="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-light.svg" alt="Pagkosmia-Logotechnia-App" width="100%"/></picture></p>

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-light.svg"/><img src="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-light.svg" alt="Beta — content in progress" width="230"/></picture></p>

**BETA · Συνεχής ενσωμάτωση περιεχομένου / Content in continuous development.** Public application code only; no corpus or released installer is provided here.

# ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ · 0.8.0 BETA

Εφαρμογή Windows (WPF, .NET 11) για ανάγνωση παγκόσμιας λογοτεχνίας με πρωτότυπα κείμενα και ελληνικές αποδόσεις, χωρίς σύνδεση.

*A WPF / .NET 11 offline reader for world literature: parallel reading, six themes, local annotations and A5 book exports.*

**Εδώ υπάρχει μόνο ο κώδικας της εφαρμογής.** Η βιβλιοθήκη (κείμενα, μεταφράσεις, εξώφυλλα και εικόνες) δεν περιλαμβάνεται και δεν διατίθεται από αυτό το αποθετήριο.

*This repository holds the application code only. No books, translations or artwork are included.*

<p align="center"><a href="docs/PRODUCT-EL.md">Ελληνικά</a> · <a href="docs/PRODUCT-EN.md">English</a></p>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/features-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="docs/features-light.svg"/><img src="docs/features-light.svg" alt="Reading library, Parallel texts, A5 book layout" width="100%"/></picture>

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


[GS App Labs portfolio](https://github.com/gs-applabs)
