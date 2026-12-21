# Avvia LaboratorioAI (sviluppo) e apre il browser.
# Se il server e' gia' in esecuzione chiede se riavviarlo (21/12/2026): senza riavvio si vede ancora
# il programma compilato prima delle ultime modifiche.
# Funziona su entrambe le postazioni (ufficio e portatile): la cartella del progetto
# e' quella in cui si trova questo file.
# Prima di partire controlla la configurazione (scripts\Controlla-Ambiente.ps1):
# se l'app puntasse ai database di PRODUZIONE, NON parte.

$url      = 'http://localhost:5080'
$progetto = $PSScriptRoot

function ServerSu {
    try { Invoke-WebRequest -UseBasicParsing "$url/stato" -TimeoutSec 2 | Out-Null; return $true }
    catch { return $false }
}

if (ServerSu) {
    $proc = Get-Process LaboratorioAI.Web -ErrorAction SilentlyContinue | Select-Object -First 1
    $da = if ($proc) { " (acceso il $($proc.StartTime.ToString('dd/MM/yyyy')) alle $($proc.StartTime.ToString('HH:mm')))" } else { '' }
    Write-Host "LaboratorioAI e' gia' acceso$da."
    Write-Host "Per vedere le ultime modifiche al programma va riavviato."
    $r = Read-Host "Lo riavvio? [S = si', Invio = si', N = apri solo il browser]"
    if ($r -notmatch '^[nN]') {
        Write-Host "Chiudo il server acceso..."
        Get-Process LaboratorioAI.Web -ErrorAction SilentlyContinue | Stop-Process -Force
        for ($i = 0; $i -lt 20 -and (ServerSu); $i++) { Start-Sleep -Milliseconds 500 }
    }
}

if (-not (ServerSu)) {
    & (Join-Path $progetto 'scripts\Controlla-Ambiente.ps1') -Progetto Web
    if ($LASTEXITCODE -ne 0) {
        Write-Host ""
        Read-Host "Premi Invio per chiudere"
        exit 1
    }

    Write-Host "Avvio del server..."
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    # il server gira in una finestra dedicata: chiuderla (o Ctrl+C) lo ferma.
    Start-Process cmd -ArgumentList '/k', "cd /d `"$progetto`" && dotnet run --project src\LaboratorioAI.Web"

    for ($i = 0; $i -lt 90; $i++) {
        if (ServerSu) { break }
        Start-Sleep -Seconds 1
    }
}

Start-Process $url
