# 27/12/2026 (tappa 1 della sicurezza del portale): cambia in appsettings.Production.json del PORTALE solo tre valori:
#   Portale:VerificaBrowserNuovi  (true/false)       codice via email al primo accesso da un browser nuovo
#   Portale:ClientiSenzaEmail     (blocca/entra)     cosa succede se il cliente non ha email o l'invio non riesce
#   Smtp:NomeMittente             (testo)            nome del mittente delle email del portale
# Non mostra mai gli altri valori del file (contiene segreti). Prima fa una copia di sicurezza accanto al file; dopo controlla
# che il file sia ancora un JSON valido, che i valori siano quelli giusti e che il resto del file sia identico, altrimenti
# rimette la copia. Gli script di pubblicazione non copiano gli appsettings: l'impostazione resta.
# Il portale legge queste impostazioni all'avvio: dopo la modifica lo script lo riavvia con app_offline.htm
# (pochi secondi di pausa) e controlla che risponda.
#
# Uso (PowerShell, dal PC dell'ufficio):
#   cd C:\Sviluppo\LaboratorioAI
#   .\scripts\Imposta-SicurezzaPortale.ps1 -SoloControlla
#   .\scripts\Imposta-SicurezzaPortale.ps1 -VerificaBrowserNuovi true -ClientiSenzaEmail blocca -NomeMittente "MARE.A - Area Clienti"
#   .\scripts\Imposta-SicurezzaPortale.ps1 -VerificaBrowserNuovi false          # per spegnerla
# Si cambia solo quello che si indica.

param(
    [string]$Percorso = '\\SRVMAREA\marea\LaboratorioAI\Produzione\Portale\appsettings.Production.json',
    [ValidateSet('', 'true', 'false')][string]$VerificaBrowserNuovi = '',
    [ValidateSet('', 'blocca', 'entra')][string]$ClientiSenzaEmail = '',
    [string]$NomeMittente = '',
    [string]$UrlVerifica = 'https://portale.mare-a.com/stato',
    [switch]$SoloControlla,
    [switch]$NonRiavviare
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Percorso)) { Write-Host "File non trovato: $Percorso" -ForegroundColor Red; exit 1 }

$byte = [IO.File]::ReadAllBytes($Percorso)
$conBom = $byte.Length -ge 3 -and $byte[0] -eq 0xEF -and $byte[1] -eq 0xBB -and $byte[2] -eq 0xBF
$testo = [IO.File]::ReadAllText($Percorso)

# ── Lettura dei soli tre valori ─────────────────────────────────────────────
function Leggi-Valori([string]$t) {
    $j = $t | ConvertFrom-Json
    function Valore($oggetto, $sezione, $chiave) {
        $s = $oggetto.PSObject.Properties[$sezione]; if (-not $s -or $null -eq $s.Value) { return $null }
        $c = $s.Value.PSObject.Properties[$chiave]; if ($c) { return [string]$c.Value } else { return $null }
    }
    [pscustomobject]@{
        VerificaBrowserNuovi = Valore $j 'Portale' 'VerificaBrowserNuovi'
        ClientiSenzaEmail    = Valore $j 'Portale' 'ClientiSenzaEmail'
        NomeMittente         = Valore $j 'Smtp' 'NomeMittente'
    }
}
function Mostra($v) {
    $n = '(assente: vale il valore del programma)'
    Write-Host ("  Portale:VerificaBrowserNuovi = {0}" -f $(if ($null -ne $v.VerificaBrowserNuovi) { $v.VerificaBrowserNuovi.ToLower() } else { "$n, spenta" }))
    Write-Host ("  Portale:ClientiSenzaEmail    = {0}" -f $(if ($v.ClientiSenzaEmail) { $v.ClientiSenzaEmail } else { "$n, blocca" }))
    Write-Host ("  Smtp:NomeMittente            = {0}" -f $(if ($v.NomeMittente) { $v.NomeMittente } else { $n }))
}

# ── Lettura «a mano» della struttura JSON, per cambiare solo il pezzo che serve ──
function Salta-Spazi([string]$t, [int]$i) { while ($i -lt $t.Length -and [char]::IsWhiteSpace($t[$i])) { $i++ }; return $i }
function Fine-Stringa([string]$t, [int]$i) {
    # $i sulla virgoletta iniziale; restituisce l'indice dopo la virgoletta finale.
    $i++
    while ($i -lt $t.Length) {
        if ($t[$i] -eq '\') { $i += 2; continue }
        if ($t[$i] -eq '"') { return $i + 1 }
        $i++
    }
    throw 'Stringa non chiusa'
}
function Fine-Valore([string]$t, [int]$i) {
    $c = $t[$i]
    if ($c -eq '"') { return Fine-Stringa $t $i }
    if ($c -eq '{' -or $c -eq '[') {
        $livello = 0
        while ($i -lt $t.Length) {
            $c = $t[$i]
            if ($c -eq '"') { $i = Fine-Stringa $t $i; continue }
            if ($c -eq '{' -or $c -eq '[') { $livello++ }
            elseif ($c -eq '}' -or $c -eq ']') { $livello--; if ($livello -eq 0) { return $i + 1 } }
            $i++
        }
        throw 'Oggetto non chiuso'
    }
    while ($i -lt $t.Length -and $t[$i] -notmatch '[,\}\]\s]') { $i++ }
    return $i
}
function Chiavi([string]$t, [int]$inizio) {
    # Chiavi di primo livello dell'oggetto che comincia con «{» in $inizio: nome -> inizio/fine del valore.
    $r = @{}; $i = Salta-Spazi $t ($inizio + 1)
    if ($t[$i] -eq '}') { return $r }
    while ($true) {
        $i = Salta-Spazi $t $i
        $fk = Fine-Stringa $t $i
        $nome = ($t.Substring($i, $fk - $i) | ConvertFrom-Json)
        $i = Salta-Spazi $t $fk
        if ($t[$i] -ne ':') { throw 'Atteso «:»' }
        $vi = Salta-Spazi $t ($i + 1)
        $vf = Fine-Valore $t $vi
        $r[$nome] = [pscustomobject]@{ Inizio = $vi; Fine = $vf }
        $i = Salta-Spazi $t $vf
        if ($t[$i] -eq ',') { $i++; continue }
        if ($t[$i] -eq '}') { return $r }
        throw 'Atteso «,» o «}»'
    }
}
function Imposta([string]$t, [string]$sezione, [string]$chiave, [string]$valoreJson) {
    $radice = Salta-Spazi $t 0
    if ($t[$radice] -ne '{') { throw 'Il file non comincia con «{»' }
    $sezioni = Chiavi $t $radice
    if (-not $sezioni.ContainsKey($sezione)) {
        $virgola = if ($sezioni.Count -gt 0) { ',' } else { '' }
        $blocco = "`r`n  `"$sezione`": {`r`n    `"$chiave`": $valoreJson`r`n  }$virgola"
        return $t.Insert($radice + 1, $blocco)
    }
    $s = $sezioni[$sezione]
    if ($t[$s.Inizio] -ne '{') { throw "La sezione $sezione non è un oggetto" }
    $chiavi = Chiavi $t $s.Inizio
    if ($chiavi.ContainsKey($chiave)) {
        $c = $chiavi[$chiave]
        return $t.Substring(0, $c.Inizio) + $valoreJson + $t.Substring($c.Fine)
    }
    $virgola = if ($chiavi.Count -gt 0) { ',' } else { '' }
    return $t.Insert($s.Inizio + 1, "`r`n    `"$chiave`": $valoreJson$virgola")
}

# ── Controllo ───────────────────────────────────────────────────────────────
try { $prima = Leggi-Valori $testo; $null = Chiavi $testo (Salta-Spazi $testo 0) }
catch { Write-Host "Il file non è un JSON valido (o ha commenti): non tocco nulla." -ForegroundColor Red; exit 1 }
Write-Host "Adesso:"; Mostra $prima
if ($SoloControlla) { exit 0 }

$modifiche = @()
if ($VerificaBrowserNuovi) { $modifiche += , @('Portale', 'VerificaBrowserNuovi', $VerificaBrowserNuovi) }
if ($ClientiSenzaEmail) { $modifiche += , @('Portale', 'ClientiSenzaEmail', ($ClientiSenzaEmail | ConvertTo-Json)) }
if ($NomeMittente.Trim()) { $modifiche += , @('Smtp', 'NomeMittente', ($NomeMittente.Trim() | ConvertTo-Json)) }
if ($modifiche.Count -eq 0) { Write-Host "Niente da cambiare: indica -VerificaBrowserNuovi, -ClientiSenzaEmail o -NomeMittente." -ForegroundColor Yellow; exit 0 }

$atteso = [pscustomobject]@{
    VerificaBrowserNuovi = if ($VerificaBrowserNuovi) { $VerificaBrowserNuovi } else { $prima.VerificaBrowserNuovi }
    ClientiSenzaEmail    = if ($ClientiSenzaEmail) { $ClientiSenzaEmail } else { $prima.ClientiSenzaEmail }
    NomeMittente         = if ($NomeMittente.Trim()) { $NomeMittente.Trim() } else { $prima.NomeMittente }
}
if (("$($atteso.VerificaBrowserNuovi)".ToLower() -eq "$($prima.VerificaBrowserNuovi)".ToLower()) -and
    ($atteso.ClientiSenzaEmail -eq $prima.ClientiSenzaEmail) -and ($atteso.NomeMittente -eq $prima.NomeMittente)) {
    Write-Host "Già a posto: niente da cambiare." -ForegroundColor Green; exit 0
}

try { $nuovo = $testo; foreach ($m in $modifiche) { $nuovo = Imposta $nuovo $m[0] $m[1] $m[2] } }
catch { Write-Host "Non riesco a leggere la struttura del file: non tocco nulla." -ForegroundColor Red; exit 1 }

# Il resto del file deve restare identico: si confronta il JSON senza i tre valori.
function Senza-Valori([string]$t) {
    $j = $t | ConvertFrom-Json
    foreach ($x in @(@('Portale', 'VerificaBrowserNuovi'), @('Portale', 'ClientiSenzaEmail'), @('Smtp', 'NomeMittente'))) {
        $s = $j.PSObject.Properties[$x[0]]
        if ($s -and $null -ne $s.Value) {
            $s.Value.PSObject.Properties.Remove($x[1])
            if (@($s.Value.PSObject.Properties).Count -eq 0) { $j.PSObject.Properties.Remove($x[0]) }
        }
    }
    $j | ConvertTo-Json -Depth 50 -Compress
}

$copia = "$Percorso.bak-$(Get-Date -Format 'yyyyMMdd-HHmmss-fff')"
Copy-Item -LiteralPath $Percorso -Destination $copia
[IO.File]::WriteAllText($Percorso, $nuovo, (New-Object Text.UTF8Encoding($conBom)))

$ok = $true
try {
    $testoDopo = [IO.File]::ReadAllText($Percorso)
    $dopo = Leggi-Valori $testoDopo
    if ("$($dopo.VerificaBrowserNuovi)".ToLower() -ne "$($atteso.VerificaBrowserNuovi)".ToLower() -or
        $dopo.ClientiSenzaEmail -ne $atteso.ClientiSenzaEmail -or $dopo.NomeMittente -ne $atteso.NomeMittente) { $ok = $false }
    if ((Senza-Valori $testoDopo) -ne (Senza-Valori $testo)) { $ok = $false }
} catch { $ok = $false }
if (-not $ok) {
    Copy-Item -LiteralPath $copia -Destination $Percorso -Force
    Write-Host "Dopo la modifica il file non era come doveva: ho rimesso la copia. Nessun cambiamento." -ForegroundColor Red; exit 1
}
Write-Host "Fatto:" -ForegroundColor Green; Mostra $dopo
Write-Host "Copia di sicurezza: $copia"

if ($NonRiavviare) { Write-Host "Portale NON riavviato (-NonRiavviare): i valori valgono dal prossimo riavvio." -ForegroundColor Yellow; exit 0 }

# ── Riavvio del portale con app_offline.htm ─────────────────────────────────
$cartella = Split-Path -Parent $Percorso
$offline = Join-Path $cartella 'app_offline.htm'
Write-Host "Riavvio il portale (pochi secondi)..."
[IO.File]::WriteAllText($offline, '<!DOCTYPE html><html lang="it"><meta charset="utf-8"><title>Area Clienti MARE.A</title><p>Area Clienti in aggiornamento: riprova tra un minuto.</p></html>', (New-Object Text.UTF8Encoding($false)))
Start-Sleep -Seconds 8
Remove-Item -LiteralPath $offline -Force
$risponde = $false
for ($n = 1; $n -le 12 -and -not $risponde; $n++) {
    Start-Sleep -Seconds 5
    try { $r = Invoke-WebRequest -Uri $UrlVerifica -UseBasicParsing -TimeoutSec 20; $risponde = $r.StatusCode -eq 200 } catch { }
}
if ($risponde) { Write-Host "Il portale risponde di nuovo ($UrlVerifica)." -ForegroundColor Green }
else { Write-Host "Il portale non risponde ancora a ${UrlVerifica}: controlla tra qualche minuto e, se serve, guarda il log in $cartella\log." -ForegroundColor Red; exit 1 }
