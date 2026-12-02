# avvia-simulatore.ps1
# Prepara e avvia il simulatore web di Interview Simulator sul PC (Windows).
# Cosa fa, in ordine: controlla Git e .NET 8 (e propone di installarli), aggiorna il branch del progetto,
# chiede se usare Gemini (la chiave si scrive nascosta e vale solo per questa finestra, non viene salvata),
# poi avvia il simulatore e apre il browser. Compatibile con Windows PowerShell 5.1 e PowerShell 7.
# Uso: doppio clic su "Avvia-Simulatore.cmd" oppure, da PowerShell:  .\harness\valutazione\demo\avvia-simulatore.ps1

$ErrorActionPreference = 'Stop'
$Branch = 'feat/ruolo-c-valutazione'
$Radice = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$Progetto = Join-Path $Radice 'harness\valutazione\demo\Valutazione.Web'

function Passo($testo) { Write-Host ''; Write-Host "== $testo" -ForegroundColor Cyan }
function Ok($testo) { Write-Host "   OK  $testo" -ForegroundColor Green }
function Attenzione($testo) { Write-Host "   !!  $testo" -ForegroundColor Yellow }
function Chiedi($domanda) { $r = Read-Host "   $domanda (s/n)"; return ($r -match '^(s|si|sì|y|yes)$') }
function Esiste($comando) { return [bool](Get-Command $comando -ErrorAction SilentlyContinue) }

function Fine($codice) {
    Write-Host ''
    Read-Host '   Premi Invio per chiudere'
    exit $codice
}

Write-Host ''
Write-Host '  Interview Simulator - preparazione del simulatore web (bozza)' -ForegroundColor White

# 1. Programmi necessari --------------------------------------------------------------------------
Passo '1/4  Controllo i programmi necessari'
if (Esiste 'git') { Ok "Git trovato" } else {
    Attenzione 'Git non è installato.'
    if ((Esiste 'winget') -and (Chiedi 'Lo installo adesso con winget?')) {
        winget install --id Git.Git -e --source winget
        Attenzione 'Git installato: chiudi questa finestra e rilancia lo script.'
        Fine 0
    }
    Attenzione 'Installa Git da https://git-scm.com e rilancia lo script.'
    Fine 1
}

$dotnetOk = $false
if (Esiste 'dotnet') {
    $sdk = (& dotnet --list-sdks 2>$null) | Where-Object { $_ -match '^8\.' }
    if ($sdk) { $dotnetOk = $true; Ok ".NET 8 SDK trovato" }
}
if (-not $dotnetOk) {
    Attenzione 'Manca il .NET 8 SDK.'
    if ((Esiste 'winget') -and (Chiedi 'Lo installo adesso con winget?')) {
        winget install --id Microsoft.DotNet.SDK.8 -e --source winget
        Attenzione '.NET 8 installato: chiudi questa finestra e rilancia lo script.'
        Fine 0
    }
    Attenzione 'Installa ".NET 8 SDK" da https://dotnet.microsoft.com/download e rilancia lo script.'
    Fine 1
}

# 2. Progetto aggiornato --------------------------------------------------------------------------
Passo '2/4  Aggiorno il progetto'
Push-Location $Radice
try {
    $modifiche = (& git status --porcelain) | Where-Object { $_ }
    $attuale = (& git rev-parse --abbrev-ref HEAD).Trim()
    if ($modifiche) {
        Attenzione 'Ci sono modifiche locali non salvate: non aggiorno, per non perderle. Uso la versione che hai.'
    } else {
        & git fetch origin $Branch
        if ($attuale -ne $Branch) { & git checkout $Branch }
        & git pull --ff-only origin $Branch
        Ok "Branch $Branch aggiornato"
    }
} catch {
    Attenzione "Aggiornamento non riuscito ($($_.Exception.Message)). Continuo con la versione che hai."
} finally { Pop-Location }

# Le cartelle sincronizzate con OneDrive o protette da Windows (Documenti, Desktop) spesso impediscono a .NET di
# creare i file di compilazione: lo segnalo subito, con la soluzione.
if ($Radice -match 'OneDrive|\\Documents\\|\\Documenti\\|\\Desktop\\') {
    Attenzione 'Il progetto è dentro Documenti, Desktop o OneDrive: la compilazione potrebbe non riuscire.'
    Attenzione 'Se succede, scarica il progetto in una cartella come C:\Users\<te>\Progetti e rilancia da lì.'
}

if (-not (Test-Path (Join-Path $Progetto 'Valutazione.Web.csproj'))) {
    Attenzione "Non trovo il simulatore in $Progetto. Sei sul branch $Branch?"
    Fine 1
}

# 3. Chiave Gemini (facoltativa) ------------------------------------------------------------------
Passo '3/4  Modalità: Gemini o prova'
if ($env:GEMINI_API_KEY) {
    Ok 'Chiave Gemini già impostata in questa finestra: uso Gemini.'
} elseif (Chiedi 'Vuoi usare Gemini? (serve la tua chiave; con "n" parte la modalità di prova)') {
    # La leggo nascosta e la tengo solo in memoria per questa finestra: non finisce in file né nella cronologia.
    $sicura = Read-Host '   Incolla la chiave Gemini (non si vede mentre scrivi)' -AsSecureString
    $puntatore = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sicura)
    try { $env:GEMINI_API_KEY = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($puntatore) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($puntatore) }
    if ($env:GEMINI_API_KEY) { Ok 'Chiave impostata solo per questa finestra.' } else { Attenzione 'Chiave vuota: parto in modalità di prova.' }
} else {
    Ok 'Modalità di prova: domande e voti di esempio, nessuna chiave.'
}

# 4. Avvio -----------------------------------------------------------------------------------------
Passo '4/4  Avvio il simulatore (la prima volta scarica i pacchetti: circa un minuto)'
Write-Host '   Il browser si apre da solo su http://localhost:5080' -ForegroundColor Gray
Write-Host '   Per chiudere il simulatore: Ctrl+C in questa finestra.' -ForegroundColor Gray
Write-Host ''
Push-Location $Radice
try { & dotnet run --project $Progetto } finally { Pop-Location }
# Il codice 1 è un errore di compilazione; chiudere con Ctrl+C dà altri codici e non è un problema.
if ($LASTEXITCODE -eq 1) {
    Attenzione 'Il simulatore non è partito. Se l''errore parla di file in "obj" non trovati, il progetto è in una cartella'
    Attenzione 'protetta (Documenti/OneDrive): scaricalo in C:\Users\<te>\Progetti e rilancia lo script da lì.'
}
Fine $LASTEXITCODE
