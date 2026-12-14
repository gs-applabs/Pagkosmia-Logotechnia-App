# Μεταφορά από άλλα αποθετήρια — 26–27 Νοεμβρίου 2026

## Τι μεταφέρθηκε
| Προέλευση | Περιεχόμενο | Νέα θέση |
|---|---|---|
| `PGK_SOURCE.zip` (R75, 642 αρχεία) | Κώδικας WPF, εργαλεία | `PGK.Desktop.Wpf/`, `tools/`, `installer/` |
| το ίδιο | Βιβλιοθήκη `Source/site` | release `data-r74`, asset `PGK-R74-data.zip`, καρφωμένο στο `data/consolidated-manifest.json` |
| το ίδιο | Ιστορικό, παλιός Go reader, scripts R75 | `history/` |
| `gs-applabs/Opsis.UI`, κλάδος `ci/pgk-wpf11-r67`, commit `29a91b5` | 16 αρχεία `pgk-*` (workflows, payload, installer) | `history/opsis-ui/`, αυτούσια. Τα workflows είναι ανενεργά |
| ο ίδιος κλάδος | Ολόκληρο το ιστορικό Git (45 commits μαζί με την κοινή βάση με τον `master`) | release `archive-opsis-ui`, `Opsis.UI-ci-pgk-wpf11-r67-29a91b5.bundle` |
| Actions artifacts του Opsis.UI (με ημερομηνία λήξης) | Και τα 16 πακέτα `PGK-*`: runtime, setup, στοιχεία και αρχεία καταγραφής QA R68, R70 transfer, R75 | release `archive-opsis-ui`, με `SHA256SUMS.txt` |

Δεν βρέθηκαν αρχεία της Παγκόσμιας Λογοτεχνίας σε άλλο αποθετήριο του `gs-applabs` (αναζήτηση ονομάτων αρχείων σε όλους τους κλάδους).

## Διαγραφή της πηγής (27 Νοεμβρίου 2026)
Ο κλάδος `ci/pgk-wpf11-r67` του Opsis.UI διαγράφηκε με ρητή έγκριση του κατόχου, αφού:
1. πέρασε το CI αυτού του αποθετηρίου (με συνθετικά δεδομένα),
2. κατέβηκε το `PGK-R74-data.zip` και ελέγχθηκαν το SHA-256 του και των 549 αρχείων,
3. τα 16 αρχεία του κλάδου συγκρίθηκαν ως πανομοιότυπα με το `history/opsis-ui/`,
4. δεν βρέθηκε αναφορά στον κλάδο έξω από τα δικά του workflows (αρχεία κώδικα, ρυθμίσεων και κειμένου στην κορυφή κάθε κλάδου των αποθετηρίων του `gs-applabs`),
5. το bundle κατέβηκε ξανά από το release και ανακτήθηκε με `git fsck`.

Οι υπόλοιποι κλάδοι του Opsis.UI δεν άλλαξαν. Ο κλάδος `ci/hellenika-wpf11-20261123` ανήκει στη Hellenika.

## Επαναφορά του κλάδου
Μέσα σε αντίγραφο του Opsis.UI, με το bundle στον ίδιο φάκελο:

```powershell
git fetch .\Opsis.UI-ci-pgk-wpf11-r67-29a91b5.bundle ci/pgk-wpf11-r67:ci/pgk-wpf11-r67
```
