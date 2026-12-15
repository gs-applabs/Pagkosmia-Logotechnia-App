# Μεταφορά από άλλα αποθετήρια — 26 Νοεμβρίου 2026

## Τι μεταφέρθηκε
| Προέλευση | Περιεχόμενο | Νέα θέση |
|---|---|---|
| `PGK_SOURCE.zip` (R75, 642 αρχεία) | Κώδικας WPF, εργαλεία | `PGK.Desktop.Wpf/`, `tools/`, `installer/` |
| το ίδιο | Βιβλιοθήκη `Source/site` | release `data-r74`, asset `PGK-R74-data.zip`, καρφωμένο στο `data/consolidated-manifest.json` |
| το ίδιο | Ιστορικό, παλιός Go reader, scripts R75 | `history/` |
| `gs-applabs/Opsis.UI`, κλάδος `ci/pgk-wpf11-r67`, commit `29a91b5` | 17 αρχεία `pgk-*` (workflows, payload, installer) | `history/opsis-ui/`, αυτούσια. Τα workflows είναι ανενεργά |
| Actions artifacts του Opsis.UI (με ημερομηνία λήξης) | R68 runtime και QA, R70 transfer, R75 setup και log | release `archive-opsis-ui` |

Δεν μεταφέρθηκε το ιστορικό Git του Opsis.UI. Δεν βρέθηκαν αρχεία της Παγκόσμιας Λογοτεχνίας σε άλλο αποθετήριο του `gs-applabs` (αναζήτηση ονομάτων αρχείων σε όλους τους κλάδους).

## Πηγή
Η πηγή παραμένει αναλλοίωτη. Διαγραφή του κλάδου στο Opsis.UI γίνεται μόνο με ρητή έγκριση του κατόχου, αφού:
1. περάσει το CI αυτού του αποθετηρίου,
2. κατέβει και ελεγχθεί το `PGK-R74-data.zip`,
3. επιβεβαιωθεί ότι κανένα άλλο έργο δεν εξαρτάται από τον κλάδο.

Ο ενεργός κλάδος `ci/hellenika-wpf11-20261123` ανήκει στη Hellenika και δεν αγγίζεται.
