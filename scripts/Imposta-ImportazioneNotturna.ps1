# 17/12/2026: accende (o spegne) l'importazione notturna AZW/ArcLab in produzione e ne imposta l'ora, cambiando SOLO le chiavi
# Provvigioni:ImportazioneNotturna e Provvigioni:OraImportazione in appsettings.Production.json. Non mostra il resto del file
# (contiene segreti). Prima fa una copia di sicurezza accanto al file; dopo controlla che il file sia ancora un JSON valido e che
# i valori siano quelli giusti, altrimenti rimette la copia.
#
# Uso (PowerShell, dal PC dell'ufficio):
#   cd C:\Sviluppo\LaboratorioAI
#   .\scripts\Imposta-ImportazioneNotturna.ps1 -SoloControlla          # mostra solo i due valori
#   .\scripts\Imposta-ImportazioneNotturna.ps1 -Ora 03:05              # accende (true) e mette l'ora 03:05
#   .\scripts\Imposta-ImportazioneNotturna.ps1                         # accende, l'ora resta com'è
#   .\scripts\Imposta-ImportazioneNotturna.ps1 -Spegni                 # spegne (false)
# L'app legge le chiavi solo all'avvio: dopo, riciclare il pool in IIS o ripubblicare (la pubblicazione riavvia l'app).

param(
    [string]$Percorso = '\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\appsettings.Production.json',
    [string]$Ora,
    [switch]$Spegni,
    [switch]$SoloControlla
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Percorso)) { Write-Host "File non trovato: $Percorso" -ForegroundColor Red; exit 1 }
if ($Ora) {
    if ($Ora -notmatch '^([01]?\d|2[0-3]):[0-5]\d$') { Write-Host "Ora non valida: $Ora (scrivila come 03:05)" -ForegroundColor Red; exit 1 }
    $h, $m = $Ora.Split(':'); $Ora = '{0:00}:{1}' -f [int]$h, $m
}

$byte = [IO.File]::ReadAllBytes($Percorso)
$conBom = $byte.Length -ge 3 -and $byte[0] -eq 0xEF -and $byte[1] -eq 0xBB -and $byte[2] -eq 0xBF
$testo = [IO.File]::ReadAllText($Percorso)

function Leggi-Valori([string]$t) {
    $j = $t | ConvertFrom-Json
    $p = $j.PSObject.Properties['Provvigioni']
    $notte = $null; $ora = $null
    if ($p) {
        $k = $p.Value.PSObject.Properties['ImportazioneNotturna']; if ($k) { $notte = $k.Value }
        $o = $p.Value.PSObject.Properties['OraImportazione']; if ($o) { $ora = $o.Value }
    }
    [pscustomobject]@{ Notturna = $notte; Ora = $ora }
}
function Mostra($v) {
    Write-Host ("Provvigioni:ImportazioneNotturna = {0}" -f $(if ($null -eq $v.Notturna) { 'assente (= false)' } else { "$($v.Notturna)".ToLower() }))
    Write-Host ("Provvigioni:OraImportazione     = {0}" -f $(if ($v.Ora) { $v.Ora } else { 'assente (= 03:05, predefinita dal 17/12/2026)' }))
}

# Imposta una chiave dentro la sezione Provvigioni con una modifica testuale minima (il resto del file resta identico).
function Imposta-Chiave([string]$t, [string]$chiave, [string]$valoreJson) {
    $rxChiave = '("' + $chiave + '"\s*:\s*)("[^"]*"|true|false|-?\d+(\.\d+)?)'
    $rxSezione = '"Provvigioni"\s*:\s*\{'
    if ([regex]::IsMatch($t, $rxChiave)) {
        return ([regex]$rxChiave).Replace($t, { param($x) $x.Groups[1].Value + $valoreJson }, 1)
    }
    if ([regex]::IsMatch($t, $rxSezione)) {
        $vuota = [regex]::IsMatch($t, '"Provvigioni"\s*:\s*\{\s*\}')
        $virgola = if ($vuota) { '' } else { ',' }
        return ([regex]$rxSezione).Replace($t, { param($x) $x.Value + "`r`n    `"$chiave`": $valoreJson$virgola" }, 1)
    }
    return ([regex]'\{').Replace($t, { param($x) "{`r`n  `"Provvigioni`": {`r`n    `"$chiave`": $valoreJson`r`n  }," }, 1)
}

try { $prima = Leggi-Valori $testo } catch { Write-Host "Il file non è un JSON valido: non tocco nulla." -ForegroundColor Red; exit 1 }
Write-Host "Adesso:"; Mostra $prima
if ($SoloControlla) { exit 0 }

$valore = if ($Spegni) { 'false' } else { 'true' }
$cambiaNotte = "$($prima.Notturna)" -ne $valore
$cambiaOra = $Ora -and "$($prima.Ora)" -ne $Ora
if (-not $cambiaNotte -and -not $cambiaOra) { Write-Host "Già a posto: niente da cambiare." -ForegroundColor Green; exit 0 }

$nuovo = $testo
if ($cambiaNotte) { $nuovo = Imposta-Chiave $nuovo 'ImportazioneNotturna' $valore }
if ($cambiaOra) { $nuovo = Imposta-Chiave $nuovo 'OraImportazione' ('"' + $Ora + '"') }

$copia = "$Percorso.bak-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
Copy-Item -LiteralPath $Percorso -Destination $copia
[IO.File]::WriteAllText($Percorso, $nuovo, (New-Object Text.UTF8Encoding($conBom)))

try { $dopo = Leggi-Valori ([IO.File]::ReadAllText($Percorso)) }
catch {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "Dopo la modifica il file non era valido: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
if ("$($dopo.Notturna)" -ne $valore -or ($Ora -and "$($dopo.Ora)" -ne $Ora)) {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "I valori non risultano cambiati: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
Write-Host "Fatto:" -ForegroundColor Green; Mostra $dopo
Write-Host "Copia di sicurezza: $copia"
Write-Host "L'app legge queste chiavi all'avvio: ricicla il pool in IIS o ripubblica."
