# 17/12/2026: aggiunge (o aggiorna) in appsettings.Production.json di produzione SOLO la sezione «CodicePortale»
# (pagina Ricerche → Codice cliente portale: indirizzo del portale Palomar e Rispondi-a dell'email col codice).
# Gli script di pubblicazione non copiano gli appsettings, quindi la sezione va messa a mano una volta.
# Non mostra il resto del file (contiene segreti). Prima fa una copia di sicurezza accanto al file; dopo controlla che il
# file sia ancora un JSON valido e che i valori siano quelli giusti, altrimenti rimette la copia.
#
# Uso (PowerShell, dal PC dell'ufficio):
#   cd C:\Sviluppo\LaboratorioAI
#   .\scripts\Imposta-CodicePortale.ps1 -SoloControlla    # mostra solo i due valori
#   .\scripts\Imposta-CodicePortale.ps1                   # aggiunge o aggiorna la sezione
# L'app rilegge da sola il file quando cambia: non serve riciclare il pool.

param(
    [string]$Percorso = '\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\appsettings.Production.json',
    [string]$UrlPortale = 'https://marea.palomar.srl/portale',
    [string]$RispondiA = 'refertazione@mare-a.com',
    [switch]$SoloControlla
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Percorso)) { Write-Host "File non trovato: $Percorso" -ForegroundColor Red; exit 1 }

$byte = [IO.File]::ReadAllBytes($Percorso)
$conBom = $byte.Length -ge 3 -and $byte[0] -eq 0xEF -and $byte[1] -eq 0xBB -and $byte[2] -eq 0xBF
$testo = [IO.File]::ReadAllText($Percorso)

function Leggi-Valori([string]$t) {
    $j = $t | ConvertFrom-Json
    $s = $j.PSObject.Properties['CodicePortale']
    $url = $null; $ra = $null
    if ($s) {
        $u = $s.Value.PSObject.Properties['UrlPortale']; if ($u) { $url = $u.Value }
        $r = $s.Value.PSObject.Properties['RispondiA']; if ($r) { $ra = $r.Value }
    }
    [pscustomobject]@{ Sezione = [bool]$s; UrlPortale = $url; RispondiA = $ra }
}
function Mostra($v) {
    if (-not $v.Sezione) { Write-Host "Sezione CodicePortale: assente"; return }
    Write-Host ("CodicePortale:UrlPortale = {0}" -f $(if ($v.UrlPortale) { $v.UrlPortale } else { '(assente)' }))
    Write-Host ("CodicePortale:RispondiA  = {0}" -f $(if ($v.RispondiA) { $v.RispondiA } else { '(assente)' }))
}

try { $prima = Leggi-Valori $testo } catch { Write-Host "Il file non è un JSON valido: non tocco nulla." -ForegroundColor Red; exit 1 }
Write-Host "Adesso:"; Mostra $prima
if ($SoloControlla) { exit 0 }

if ($prima.UrlPortale -eq $UrlPortale -and $prima.RispondiA -eq $RispondiA) { Write-Host "Già a posto: niente da cambiare." -ForegroundColor Green; exit 0 }

# Testo JSON dei valori (con le virgolette e i caratteri speciali a posto).
$jUrl = $UrlPortale | ConvertTo-Json
$jRa = $RispondiA | ConvertTo-Json
$blocco = "`"CodicePortale`": {`r`n    `"UrlPortale`": $jUrl,`r`n    `"RispondiA`": $jRa`r`n  }"

# Modifica testuale minima: si sostituisce solo il blocco CodicePortale (che non ha sottosezioni) o lo si aggiunge in cima.
$rxSezione = '"CodicePortale"\s*:\s*\{[^{}]*\}'
if ([regex]::IsMatch($testo, $rxSezione)) {
    $nuovo = ([regex]$rxSezione).Replace($testo, { param($m) $blocco }, 1)
} else {
    $nuovo = ([regex]'\{').Replace($testo, { param($m) "{`r`n  $blocco," }, 1)
}

$copia = "$Percorso.bak-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
Copy-Item -LiteralPath $Percorso -Destination $copia
[IO.File]::WriteAllText($Percorso, $nuovo, (New-Object Text.UTF8Encoding($conBom)))

try { $dopo = Leggi-Valori ([IO.File]::ReadAllText($Percorso)) }
catch {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "Dopo la modifica il file non era valido: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
if ($dopo.UrlPortale -ne $UrlPortale -or $dopo.RispondiA -ne $RispondiA) {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "I valori non risultano cambiati: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
Write-Host "Fatto:" -ForegroundColor Green; Mostra $dopo
Write-Host "Copia di sicurezza: $copia"
Write-Host "L'app rilegge il file da sola: riapri la pagina «Codice cliente portale» tra qualche secondo."
