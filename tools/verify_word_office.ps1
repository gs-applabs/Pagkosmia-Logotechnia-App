# Requires desktop Microsoft Word; never silently skip or claim success without it.
param([Parameter(Mandatory=$true)][string]$ExportDir)
$ErrorActionPreference='Stop'
$word=$null;$doc=$null
try {
 $word=New-Object -ComObject Word.Application
 $word.Visible=$false;$word.DisplayAlerts=0
 $word.AutomationSecurity=3
 $file=(Resolve-Path (Join-Path $ExportDir 'blue-facing.docx')).Path
 $doc=$word.Documents.Open($file,$false,$true,$false)
 $doc.Repaginate();$null=$doc.Fields.Update();$doc.Repaginate()
 $groups=0;$left=$null
 foreach($sec in $doc.Sections){
  $type=[int]$sec.PageSetup.SectionStart # wdSectionEvenPage=3, wdSectionOddPage=4
  if($type -ne 3 -and $type -ne 4){continue}
  $rng=$sec.Range.Duplicate;$rng.Collapse(1)
  $page=[int]$rng.Information(3) # physical page, not adjusted page number
  if($type -eq 3){if($null -ne $left -or $page%2 -ne 0){throw "Invalid original page $page"};$left=$page}
  else {if($null -eq $left -or $page%2 -ne 1 -or $page -ne ($left+1)){throw "Translation page $page not facing original $left"};$groups++;$left=$null}
 }
 if($groups -eq 0 -or $null -ne $left){throw 'Incomplete facing groups'}
 if($doc.Footnotes.Count -lt 1){throw 'Missing footnotes'}
 if($doc.Bookmarks.Count -lt 1){throw 'Missing chapter bookmarks'}
 $width=[double]$doc.PageSetup.PageWidth;$height=[double]$doc.PageSetup.PageHeight
 if([math]::Abs($width-148*72/25.4) -gt 1 -or [math]::Abs($height-210*72/25.4) -gt 1){throw 'Not A5'}
 Write-Host "PASS Word physical layout: $groups facing groups, $($doc.Footnotes.Count) footnotes; visual checks still required."
} finally {
 if($null -ne $doc){$doc.Close(0);[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($doc)}
 if($null -ne $word){$word.Quit();[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($word)}
}
