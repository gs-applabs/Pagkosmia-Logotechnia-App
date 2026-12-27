# Ανάκτηση και επαλήθευση corpus χωρίς το παλαιό ιδιωτικό repository

Από 22/12/2026 το μοναδικό ενεργό αποθετήριο είναι το gs-applabs/Pagkosmia-Logotechnia-App. Η παλαιά διαδικασία λήψης και δημοσίευσης στο ιδιωτικό repo έχει αποσυρθεί. Ο ιστορικός πηγαίος κώδικας παραμένει στο προηγούμενο Git commit και στο ιδιωτικό αντίγραφο ασφαλείας. Δεν γίνεται αυτόματη δημοσίευση ούτε μεταβολή main.

Χρησιμοποιήστε το ήδη επαληθευμένο τοπικό αντίγραφο R260. Τα ονόματα αποθήκευσης μπορεί να είναι αριθμητικά asset IDs: εντοπίστε την πραγματική διαδρομή από το `assets_verified` στο PGK-backup-partial-report.json. Διατηρήστε το backup ιδιωτικό. Μην αντιγράφετε περιεχόμενο χωρίς δικαιώματα στο δημόσιο αποθετήριο.

```powershell
$vault = "$HOME\PGK-FinalBackup-20261222-132308"
$report = Get-Content "$vault\PGK-backup-partial-report.json" -Raw | ConvertFrom-Json
$asset = @($report.assets_verified | Where-Object { $_.name -eq "PGK-R260-data.zip" })
if ($asset.Count -ne 1) { throw "Expected one verified R260 archive" }
$base = Join-Path $vault $asset[0].path
py -3 -m tools.recover_corpus_local --base $base --output "$HOME\Downloads\PGK-Recovered-R376"
```

Για κείμενο μόνο, επιλέξτε το PGK-R260-translations.zip και προσθέστε --text-only. Το CLI απαιτεί ρητό --base ή --public και επαληθεύει SHA-256, μέγεθος και pinned μέλη πριν δημιουργήσει τον νέο φάκελο. Το --base παραμένει αποκλειστικά τοπικό. Το --public επιλέγει μόνο το ακριβές κλειδωμένο δημόσιο asset μέσω tools/fetch_public_corpus.py, χωρίς ιδιωτική πρόσβαση, gh ή δημοσίευση. Η ανάκτηση δεν ισοδυναμεί με φιλολογική πιστοποίηση ή πιστοποίηση installer. Το τρέχον AutoSync και η κανονική παραγωγή corpus συνεχίζονται σύμφωνα με AGENTS.md και τους ισχύοντες ελέγχους.

Η πραγματική επανεφαρμογή R376 και οι νεότερες μεταφράσεις ελέγχονται χωριστά. Η παλαιά δημοσίευση δεν αντικαθίσταται από σιωπηρή δημοσίευση στο public.
