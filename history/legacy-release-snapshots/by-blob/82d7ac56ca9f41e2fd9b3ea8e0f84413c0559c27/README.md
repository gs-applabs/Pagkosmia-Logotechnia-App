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
Τα στοιχεία αφορούν τη βιβλιοθήκη R82, όχι τα συνθετικά δεδομένα του CI.
| Στοιχείο | Πλήθος |
|---|---:|
| Καταχωρίσεις | 120 |
| Αρχεία έργων | 117 |
| Αρχικές ενότητες | 128.943 |
| Με ελληνική απόδοση | 80.366 |
| Έργα με εξώφυλλο | 96 |
| Με εικόνα οπισθοφύλλου | 4 |

### Εγκατάσταση
Windows x64, αυτοτελές .NET 11 runtime, εγκατάσταση ανά χρήστη. Η βιβλιοθήκη δεν βρίσκεται στο Git: κατεβαίνει από το release `data-r82`. Μην χρησιμοποιείτε τα CI fixtures ως βιβλιοθήκη. Το αποθετήριο είναι ιδιωτικό. Βλ. [οδηγό build](docs/BUILD-EL.md).

### Απόρρητο
Η ανάγνωση, η αναζήτηση και οι εξαγωγές δεν χρειάζονται δίκτυο.

## English
A WPF / .NET 11 offline library: cover grid and list, catalogue and full-text search, parallel reading, six themes built on the Opsis.UI 6 design tokens, local annotations and A5 book exports. The R82 library holds 120 records with 80,366 of 128,943 source blocks translated into Greek. Translation coverage is incomplete and draft status is preserved. Follow the [build guide](docs/BUILD-EL.md).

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
Η ενεργή βιβλιοθήκη και το ξεχωριστό πακέτο πρωτοτύπων και μεταφράσεων είναι στο [release data-r82](https://github.com/gs-applabs/Pagkosmia-Logotechnia/releases/tag/data-r82). Ο κώδικας εφαρμογής παραμένει αποκλειστικά στο παρόν αποθετήριο. Το πακέτο μεταφράσεων δεν περιέχει εκτελέσιμα ή κώδικα εφαρμογής.
