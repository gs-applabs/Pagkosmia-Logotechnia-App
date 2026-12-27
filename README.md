<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-light.svg"/><img src="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/projects/world-literature-light.svg" alt="Pagkosmia-Logotechnia-App" width="100%"/></picture></p>

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-light.svg"/><img src="https://raw.githubusercontent.com/gs-applabs/gs-applabs/main/assets/buttons/beta-light.svg" alt="Beta — content in progress" width="230"/></picture></p>

**BETA · Συνεχής ενσωμάτωση περιεχομένου / Content in continuous development.** Canonical public application and editorial tooling; book content is separately reviewed before redistribution.

# ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ · 0.8.0 BETA

Εφαρμογή Windows (WPF, .NET 11) για ανάγνωση παγκόσμιας λογοτεχνίας με πρωτότυπα κείμενα και ελληνικές αποδόσεις, χωρίς σύνδεση.

*A WPF / .NET 11 offline reader for world literature: parallel reading, six themes, local annotations and A5 book exports.*

**Μοναδικό ενεργό αποθετήριο για εφαρμογή, μεταφράσεις, επιμέλεια, εικονογραφήσεις και corpus.** Η πλήρης μεταφορά από το παλαιό ιδιωτικό αποθετήριο βρίσκεται σε εξέλιξη στον κλάδο `integration/full-public-corpus`. Η διανομή περιεχομένου απαιτεί έλεγχο δικαιωμάτων και ακεραιότητας. [Κοινές οδηγίες όλων των συνεδριών](AGENTS.md).

*This is the sole active repository for the application and all editorial and corpus work. The old private repository is a temporary migration source only. Redistribution remains subject to rights and exact-byte review.*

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

## Ενοποιημένη ανάπτυξη / Unified development

Ο ενεργός στόχος βιβλιοθήκης είναι R376 πάνω στο επακριβώς κλειδωμένο R260. Το 128.919/128.919 αποτελεί στόχο επαλήθευσης πραγματικών χωρίων, όχι βεβαίωση ολοκληρωμένης φιλολογικής επιμέλειας.

Για τοπική δοκιμή με πραγματική βιβλιοθήκη, χωρίς διανεμητέο installer:

```powershell
.\Build-Windows.ps1 -EditorialQA -EditorialDataDirectory "D:\PGK-data" -CorpusDirectory "D:\PGK-R260"
```

[Οδηγός ενοποίησης και δικαιωμάτων](docs/CORPUS-DISTRIBUTION-EL.md).

## Linux (προεπισκόπηση)

Ξεχωριστός native αναγνώστης (`PGK.Desktop.Linux`, Avalonia 12, MIT) πάνω στον ίδιο κώδικα βιβλιοθήκης με τα Windows: κατάλογος, αναζήτηση πλήρους κειμένου, περιεχόμενα, παράλληλες γλώσσες, 9 θέματα, αγαπημένα, σελιδοδείκτες και σημειώσεις. Δεν έχει ακόμη εξαγωγές, εκτύπωση, ανάγνωση με φωνή, συγκρίσεις ούτε AutoSync.

```sh
dotnet publish PGK.Desktop.Linux/PGK.Desktop.Linux.csproj -c Release -r linux-x64 --self-contained -o publish
docker run --rm -v "$PWD:/work" ubuntu:22.04 sh /work/tools/linux/collect_native.sh /work/native
python3 tools/linux/package.py publish --native native --out packages --version 1.5.0-alpha.16   # tar.gz, deb, rpm
pagkosmia-logotechnia --corpus /διαδρομή/Corpus
```

Τα πακέτα φέρνουν μέσα τους το .NET, το ICU, τις βιβλιοθήκες X11 και γραμματοσειρών και τις γραμματοσειρές DejaVu· από το σύστημα χρειάζονται μόνο glibc 2.35 ή νεότερη και libstdc++. Δεν περιέχουν τη βιβλιοθήκη· διαβάζεται από `/usr/share/pagkosmia-logotechnia/Corpus`, `--corpus` ή `PGK_CORPUS`. Το προφίλ μένει στο `~/.local/share/PagkosmiaLogotechnia-1.5-preview/`. Η υποστήριξη διανομών τεκμηριώνεται μόνο από το workflow «PGK Linux CI».

## Τεκμηρίωση
- [Build](docs/BUILD-EL.md)
- [Οδηγός χρήσης](docs/USER-GUIDE-EL.md)
- [Εκδοτικές προδιαγραφές](docs/PGK-BOOK-EDITORIAL-CONTRACT-EL.md)
- [Ιστορικό αλλαγών](CHANGELOG.md)
- [Άδεια κώδικα (MIT)](LICENSE). Η άδεια του κώδικα δεν εκχωρεί δικαιώματα τρίτων για κείμενα, μεταφράσεις ή εικόνες.


[GS App Labs portfolio](https://github.com/gs-applabs)
