> **ΜΟΝΑΔΙΚΟ ΕΝΕΡΓΟ ΑΠΟΘΕΤΗΡΙΟ — [Pagkosmia-Logotechnia-App](https://github.com/gs-applabs/Pagkosmia-Logotechnia-App).** Από 2026-12-09 όλες οι συνεδρίες, μεταφράσεις, επιμέλεια, εικόνες, κώδικας και installers συνεχίζονται αποκλειστικά στο δημόσιο αποθετήριο. Το παρόν είναι προσωρινή πηγή ανάκτησης μέχρι την πλήρη επαληθευμένη μεταφορά και κατάργηση. Μην ξεκινάτε νέα ανάπτυξη εδώ. Διαβάστε [AGENTS.md](https://github.com/gs-applabs/Pagkosmia-Logotechnia-App/blob/main/AGENTS.md) και [PR μεταφοράς #4](https://github.com/gs-applabs/Pagkosmia-Logotechnia-App/pull/4).

> **Canonical public application source / Ενιαία δημόσια πηγή εφαρμογής (2026-12-09).** All future application, WPF, updater, build/installer and editorial-tool code work belongs to [Pagkosmia-Logotechnia-App](https://github.com/gs-applabs/Pagkosmia-Logotechnia-App), merged PR #3, commit 194911e997bb196ac6997295aa0fc975d0241b8d. This private repository retains original corpus, editorial staging and history only until per-file redistribution rights and exact real-corpus acceptance are verified. No existing content has been deleted, made public or marked finally certified. Do not continue a separate application engine here.

<p align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/banner-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="docs/banner-light.svg"/><img src="docs/banner-light.svg" alt="World Literature — private development" width="100%"/></picture></p>

<p align="center"><b>PRIVATE DEVELOPMENT · ΙΔΙΩΤΙΚΗ ΑΝΑΠΤΥΞΗ</b><br/><sub>Prepared for a future launch only after explicit owner approval.</sub></p>

<p align="center"><a href="docs/GS-APP-LABS-FAQ.md">Private FAQ / Συχνές ερωτήσεις</a> · <a href="../../issues/new/choose">Feedback / Προτάσεις</a></p>

<p align="center"><b>Παγκόσμια Λογοτεχνία</b><br/>Ψηφιακή βιβλιοθήκη λογοτεχνίας, μεταφράσεων και εκδόσεων βιβλίων.</p>
<p align="center"><a href="../../releases">Releases / Εκδόσεις</a> · <a href="../../issues">Issues</a> · <a href="../../actions">Builds / CI</a></p>


<p align="center"><a href="docs/PRODUCT-EL.md">Ελληνικά</a> · <a href="docs/PRODUCT-EN.md">English</a></p>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/features-dark.svg"/><source media="(prefers-color-scheme: light)" srcset="docs/features-light.svg"/><img src="docs/features-light.svg" alt="Offline library, parallel reading, book exports" width="100%"/></picture>

## Product showcase / Παρουσίαση προϊόντος

<p align="center"><a href="docs/SHOWCASE.md"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/product-snapshots/02-%CE%A3%CE%BA%CE%BF%CF%84%CE%B5%CE%B9%CE%BD%CF%8C.webp"/><source media="(prefers-color-scheme: light)" srcset="docs/product-snapshots/01-%CE%99%CE%B2%CE%BF%CF%85%CE%AC%CF%81.webp"/><img src="docs/product-snapshots/01-%CE%99%CE%B2%CE%BF%CF%85%CE%AC%CF%81.webp" width="100%" alt="Original World Literature theme-matched preview"/></picture></a><br/><sub>Original Light/Dark captures / Πραγματικές λήψεις και των δύο θεμάτων.</sub></p>

**[Explore the visual gallery / Εξερεύνηση της συλλογής (10)](docs/SHOWCASE.md)** · [Original snapshots / Αρχικά στιγμιότυπα](docs/product-snapshots/README.md)

<sub>Actual interface captured using the pinned offline library. Translation draft status remains visible; not a final literary certification. / Πραγματική διεπαφή με την επαληθευμένη offline βιβλιοθήκη της λήψης· οι ενδείξεις μεταφραστικής προόδου παραμένουν. Capture source: `ebc9e6731750`. This preview may predate the current development branch.</sub>

## Product overview / Επισκόπηση προϊόντος

An offline literary collection with original works, Greek translations and personal reading tools. / Ψηφιακή βιβλιοθήκη με πρωτότυπα, ελληνικές αποδόσεις και εργαλεία ανάγνωσης.

| Area / Ενότητα | Capabilities / Δυνατότητες |
|---|---|
| **Discover / Ανακάλυψη** | Cover grid, author catalogue and full-text search / Εξώφυλλα, κατάλογος και αναζήτηση |
| **Read / Ανάγνωση** | Parallel texts, six themes and annotations / Παράλληλα κείμενα, έξι θέματα και σημειώσεις |
| **Export / Εξαγωγή** | A5 book layout and PDF, EPUB, DOCX, HTML, TXT options / Βιβλία A5 και εξαγωγές |

### Technical profile / Τεχνικά στοιχεία

- **Platform / Πλατφόρμα:** Windows x64 · WPF · .NET 11.
- **Status / Κατάσταση:** 0.8.0 BETA per current README; incomplete translation coverage. Corpus and source code distributed separately within this private project.
- **Documentation / Τεκμηρίωση:** See the build guide, editorial contract and data-release instructions below.
- **Access / Πρόσβαση:** Private repository; no public distribution is implied. / Ιδιωτικό αποθετήριο, χωρίς δημόσια διάθεση.

---

## Full documentation / Αναλυτική τεκμηρίωση

# ΠΑΓΚΟΣΜΙΑ ΛΟΓΟΤΕΧΝΙΑ · 0.8.0 BETA

[![Windows CI](https://github.com/gs-applabs/Pagkosmia-Logotechnia/actions/workflows/pgk-wpf11-ci.yml/badge.svg)](https://github.com/gs-applabs/Pagkosmia-Logotechnia/actions/workflows/pgk-wpf11-ci.yml)

Ανεξάρτητη εφαρμογή Windows για την παγκόσμια λογοτεχνία, με πρωτότυπα κείμενα και ελληνικές αποδόσεις, πλήρως χωρίς σύνδεση. **BETA**, όχι πιστοποιημένη τελική έκδοση.

*An independent offline world-literature library for Windows with original texts and Greek translations. **BETA**, not a certified final edition.*

![Θέμα Ιβουάρ](docs/screenshot-ivory.png)

## Περιεχόμενα / Contents
- [Ελληνικά](#ελληνικά)
- [English](#english)
- [Τεκμηρίωση](#τεκμηρίωση)

## Ελληνικά
### Λειτουργίες
| Ενότητα | Δυνατότητες |
|---|---|
| Βιβλιοθήκη | Εξώφυλλα ή λίστα, μπάρα κάλυψης, φίλτρα, συγγραφείς Α–Ω, αναζήτηση καταλόγου και πλήρους κειμένου |
| Αναγνωστήριο | Πρωτότυπο, νέα ελληνικά, αγγλικά όπου υπάρχουν, παράλληλη και τρίγλωσση ανάγνωση, καρτέλες, συντομεύσεις |
| Προσωποποίηση | Έξι θέματα (Opsis.UI 6), τυπογραφία, σελιδοδείκτες, σημειώσεις, επισημάνσεις, συλλογές |
| Έκδοση βιβλίου | A5, εξώφυλλο, σελίδα τίτλου, περιεχόμενα, κεφαλίδες, οπισθόφυλλο |
| Εξαγωγή | PDF, EPUB, DOCX, HTML, TXT σε πέντε εκδόσεις γλώσσας |

### Κατάσταση περιεχομένου (27 Νοεμβρίου 2026)
Τα στοιχεία αφορούν τη βιβλιοθήκη R260, όχι τα συνθετικά δεδομένα του CI.
| Στοιχείο | Πλήθος |
|---|---:|
| Καταχωρίσεις | 120 |
| Αρχεία έργων | 117 |
| Αρχικές ενότητες | 128.919 |
| Με ελληνική απόδοση | 118.564 |
| Έργα με εξώφυλλο | 96 |
| Με εικόνα οπισθοφύλλου | 4 |

### Εγκατάσταση
Windows x64, αυτοτελές .NET 11 runtime, εγκατάσταση ανά χρήστη. Η βιβλιοθήκη δεν βρίσκεται στο Git: κατεβαίνει από το release `data-r260`. Μην χρησιμοποιείτε τα CI fixtures ως βιβλιοθήκη. Το αποθετήριο είναι ιδιωτικό. Βλ. [οδηγό build](docs/BUILD-EL.md).

### Απόρρητο
Η ανάγνωση, η αναζήτηση και οι εξαγωγές δεν χρειάζονται δίκτυο.

## English
A WPF / .NET 11 offline library: cover grid and list, catalogue and full-text search, parallel reading, six themes built on the Opsis.UI 6 design tokens, local annotations and A5 book exports. The R260 library holds 120 records with 118,564 of 128,919 source blocks translated into Greek. Translation coverage is incomplete and draft status is preserved. Follow the [build guide](docs/BUILD-EL.md).

## Τεκμηρίωση
- [Build και δεδομένα](docs/BUILD-EL.md)
- [Εκδοτικές προδιαγραφές](docs/PGK-BOOK-EDITORIAL-CONTRACT-EL.md)
- [Οδηγός χρήσης](docs/USER-GUIDE-EL.md)
- [Προτάσεις](docs/PROPOSALS-EL.md)
- [Ιστορικό](CHANGELOG.md)
- [Μεταφορά από άλλα αποθετήρια](docs/MIGRATION-EL.md)
- [Άδεια κώδικα](LICENSE). Η άδεια του κώδικα δεν εκχωρεί δικαιώματα τρίτων για κείμενα, μεταφράσεις ή εικόνες.

Το Opsis.UI παραμένει ανεξάρτητο έργο· βλ. [προέλευση των πόρων](PGK.Desktop.Wpf/Resources/Opsis/SOURCE.md).

### Μεταφραστική βάση
Η ενεργή βιβλιοθήκη και το ξεχωριστό πακέτο πρωτοτύπων και μεταφράσεων είναι στο [release data-r260](https://github.com/gs-applabs/Pagkosmia-Logotechnia/releases/tag/data-r260). Ο κώδικας εφαρμογής παραμένει αποκλειστικά στο παρόν αποθετήριο. Το πακέτο μεταφράσεων δεν περιέχει εκτελέσιμα ή κώδικα εφαρμογής.

### Νέα διαδικασία μεταφράσεων
Η νεότερη εργάσιμη έκδοση και η ουρά αλλαγών βρίσκονται στο [data/translation-queue.json](data/translation-queue.json). Η διανεμόμενη βιβλιοθήκη παραμένει στην τελευταία συγκεντρωτικά δημοσιευμένη έκδοση. Βλ. [διαδικασία μαζικής μετάφρασης](docs/TRANSLATION-WORKFLOW-EL.md).
