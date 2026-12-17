# 17/12/2026: accende (o spegne) l'importazione notturna AZW/ArcLab in produzione cambiando SOLO la chiave
# Provvigioni:ImportazioneNotturna in appsettings.Production.json. Non mostra il resto del file (contiene segreti).
# Prima fa una copia di sicurezza accanto al file; dopo controlla che il file sia ancora un JSON valido,
# altrimenti rimette la copia. Mostra solo il valore della chiave e, se c'è, l'ora (Provvigioni:OraImportazione).
#
# Uso (PowerShell, dal PC dell'ufficio):
#   cd C:\Sviluppo\LaboratorioAI
#   .\scripts\Imposta-ImportazioneNotturna.ps1            # accende (true)
#   .\scripts\Imposta-ImportazioneNotturna.ps1 -Spegni    # spegne (false)
#   .\scripts\Imposta-ImportazioneNotturna.ps1 -SoloControlla
# L'app legge la chiave solo all'avvio: dopo, riciclare il pool in IIS (o ripubblicare).

param(
    [string]$Percorso = '\\SRVMAREA\marea\LaboratorioAI\Produzione\Web\appsettings.Production.json',
    [switch]$Spegni,
    [switch]$SoloControlla
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Percorso)) { Write-Host "File non trovato: $Percorso" -ForegroundColor Red; exit 1 }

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

try { $prima = Leggi-Valori $testo } catch { Write-Host "Il file non è un JSON valido: non tocco nulla." -ForegroundColor Red; exit 1 }
$oraTesto = if ($prima.Ora) { $prima.Ora } else { '03:30 (predefinita)' }
Write-Host ("Adesso: Provvigioni:ImportazioneNotturna = {0}; ora dell'importazione = {1}" -f $(if ($null -eq $prima.Notturna) { 'assente (= false)' } else { $prima.Notturna }), $oraTesto)
if ($SoloControlla) { exit 0 }

$valore = if ($Spegni) { 'false' } else { 'true' }
if ("$($prima.Notturna)" -eq $valore) { Write-Host "Già $valore`: niente da cambiare." -ForegroundColor Green; exit 0 }

# Modifica testuale minima, così il resto del file resta identico (spazi, ordine, commenti di testo).
$rxChiave = '("ImportazioneNotturna"\s*:\s*)(true|false|"true"|"false")'
$rxSezione = '"Provvigioni"\s*:\s*\{'
if ([regex]::IsMatch($testo, $rxChiave)) {
    $nuovo = ([regex]$rxChiave).Replace($testo, { param($m) $m.Groups[1].Value + $valore }, 1)
} elseif ([regex]::IsMatch($testo, $rxSezione)) {
    $nuovo = ([regex]$rxSezione).Replace($testo, { param($m) $m.Value + "`r`n    `"ImportazioneNotturna`": $valore," }, 1)
} else {
    $nuovo = ([regex]'\{').Replace($testo, "{`r`n  `"Provvigioni`": {`r`n    `"ImportazioneNotturna`": $valore`r`n  },", 1)
}

$copia = "$Percorso.bak-$(Get-Date -Format 'yyyyMMdd-HHmmss')"
Copy-Item -LiteralPath $Percorso -Destination $copia
[IO.File]::WriteAllText($Percorso, $nuovo, (New-Object Text.UTF8Encoding($conBom)))

try { $dopo = Leggi-Valori ([IO.File]::ReadAllText($Percorso)) }
catch {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "Dopo la modifica il file non era valido: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
if ("$($dopo.Notturna)" -ne $valore) {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "La chiave non risulta cambiata: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
Write-Host "Fatto: Provvigioni:ImportazioneNotturna = $($dopo.Notturna). Copia di sicurezza: $copia" -ForegroundColor Green
Write-Host "Ricorda: l'app legge la chiave all'avvio. Ricicla il pool in IIS (vedi istruzioni)."
