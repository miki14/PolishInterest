<#
.SYNOPSIS
    Sprawdza stopy NBP i aktualizuje stopy zaszyte w bibliotece.

.DESCRIPTION
    Pobiera archiwum stóp i plik z bieżącymi stopami z static.nbp.pl, sprawdza je i porównuje z archiwum zaszytym w repozytorium.
    Gdy archiwum NBP się zmieniło, podmienia zaszyty plik kopią bez zmian. Dodatkowo, przy pierwszym przebiegu w nowym miesiącu,
    podbija samą datę EmbeddedRateProvider.VerifiedUpTo. Skrypt nie robi commita ani pusha, to robi workflow.

    Wynik dla workflow trafia do pliku GITHUB_OUTPUT: changed (true/false), message (treść commita), valid_from (data ostatniej stopy).

.PARAMETER DryRun
    Tylko pokazuje, co zostałoby zmienione; nie modyfikuje plików w repozytorium.

.PARAMETER RepoRoot
    Katalog główny repozytorium (domyślnie dwa poziomy nad skryptem).

.PARAMETER Today
    Dzień sprawdzenia (domyślnie dzisiejsza data w strefie Europe/Warsaw); przydatne do testów.
#>
[CmdletBinding()]
param(
    [switch]$DryRun,
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path,
    [DateTime]$Today
)

$ErrorActionPreference = 'Stop'

$ArchiveUrl = 'https://static.nbp.pl/dane/stopy/stopy_procentowe_archiwum.xml'
$CurrentUrl = 'https://static.nbp.pl/dane/stopy/stopy_procentowe.xml'
$FirstArchiveDate = '1998-02-26'

$embeddedArchivePath = Join-Path $RepoRoot 'PolishInterest/Data/stopy_procentowe_archiwum.xml'
$providerPath = Join-Path $RepoRoot 'PolishInterest/EmbeddedRateProvider.cs'

# ----------------------------------------------------
# Dzisiejsza data (czas polski)
# ----------------------------------------------------

if (-not $PSBoundParameters.ContainsKey('Today')) {
    $zone = $null

    foreach ($id in 'Europe/Warsaw', 'Central European Standard Time') {
        try { $zone = [TimeZoneInfo]::FindSystemTimeZoneById($id); break } catch { }
    }

    if ($null -eq $zone) {
        throw 'Nie znaleziono strefy czasowej Europe/Warsaw.'
    }

    $Today = [TimeZoneInfo]::ConvertTimeFromUtc([DateTime]::UtcNow, $zone).Date
}
else {
    $Today = $Today.Date
}

$todayText = $Today.ToString('yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture)

# ----------------------------------------------------
# Funkcje pomocnicze
# ----------------------------------------------------

function Set-WorkflowOutput([string]$name, [string]$value) {
    if ($env:GITHUB_OUTPUT) {
        Add-Content -Path $env:GITHUB_OUTPUT -Value "$name=$value" -Encoding utf8
    }
}

function Write-WarningAnnotation([string]$text) {
    # Adnotacja widoczna na stronie przebiegu w GitHubie; poza GitHubem zwykły tekst.
    Write-Host "::warning::$text"
}

function Read-XmlFile([string]$path) {
    # DTD wyłączamy (nie ma po co go przetwarzać); BOM na początku plików NBP czyta sam parser.
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null

    $reader = [System.Xml.XmlReader]::Create($path, $settings)

    try {
        $document = New-Object System.Xml.XmlDocument
        $document.Load($reader)
        return $document
    }
    finally {
        $reader.Dispose()
    }
}

function Test-DateText([string]$text, [string]$where) {
    if ($text -notmatch '^\d{4}-\d{2}-\d{2}$') {
        throw "Nieprawidłowa data '$text' ($where)."
    }
}

# Zwraca uporządkowany słownik: data wejścia w życie -> słownik id pozycji -> oprocentowanie (tekst z pliku).
function Read-Archive([string]$path, [string]$label) {
    $document = Read-XmlFile $path

    if ($document.DocumentElement.Name -ne 'stopy_procentowe_archiwum') {
        throw "$label : nieoczekiwany element główny '$($document.DocumentElement.Name)'."
    }

    $entries = [ordered]@{}
    $previous = $null

    foreach ($group in $document.DocumentElement.SelectNodes('pozycje')) {
        $date = $group.GetAttribute('obowiazuje_od')
        Test-DateText $date "$label, obowiazuje_od"

        if ($entries.Contains($date)) {
            throw "$label : powtórzona data $date."
        }

        if ($null -ne $previous -and [string]::CompareOrdinal($date, $previous) -le 0) {
            throw "$label : wpisy nie są uporządkowane rosnąco (po $previous jest $date)."
        }

        $rates = @{}

        foreach ($item in $group.SelectNodes('pozycja')) {
            $rates[$item.GetAttribute('id')] = $item.GetAttribute('oprocentowanie')
        }

        if (-not $rates.ContainsKey('ref')) {
            throw "$label : brak stopy referencyjnej dla pozycji od $date."
        }

        $entries[$date] = $rates
        $previous = $date
    }

    if ($entries.Count -eq 0) {
        throw "$label : brak wpisów."
    }

    return $entries
}

# Zapis pozycji w postaci niezależnej od formatowania pliku, do porównywania treści.
function Get-Canonical($rates) {
    return (($rates.Keys | Sort-Object | ForEach-Object { "$_=$($rates[$_])" }) -join ';')
}

function ConvertTo-Percent([string]$text) {
    # NBP zapisuje liczby z przecinkiem dziesiętnym, np. "3,75".
    return [decimal]::Parse($text.Trim().Replace(',', '.'), [Globalization.CultureInfo]::InvariantCulture)
}

# ----------------------------------------------------
# Pobranie plików NBP
# ----------------------------------------------------

$tempDir = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $tempDir | Out-Null

try {
    $downloadedArchive = Join-Path $tempDir 'archiwum.xml'
    $downloadedCurrent = Join-Path $tempDir 'biezace.xml'

    Write-Host "Pobieranie $ArchiveUrl"
    Invoke-WebRequest -Uri $ArchiveUrl -OutFile $downloadedArchive -UserAgent 'PolishInterest-update-rates' -TimeoutSec 60 | Out-Null

    Write-Host "Pobieranie $CurrentUrl"
    Invoke-WebRequest -Uri $CurrentUrl -OutFile $downloadedCurrent -UserAgent 'PolishInterest-update-rates' -TimeoutSec 60 | Out-Null

    # ----------------------------------------------------
    # Walidacja pobranego archiwum względem zaszytego
    # ----------------------------------------------------

    $old = Read-Archive $embeddedArchivePath 'Archiwum zaszyte w bibliotece'
    $new = Read-Archive $downloadedArchive 'Archiwum pobrane z NBP'

    $oldDates = @($old.Keys)
    $newDates = @($new.Keys)

    if ($newDates[0] -ne $FirstArchiveDate) {
        throw "Archiwum z NBP zaczyna się od $($newDates[0]), oczekiwano $FirstArchiveDate."
    }

    if ($new.Count -lt $old.Count) {
        throw "Archiwum z NBP ma mniej wpisów ($($new.Count)) niż zaszyte ($($old.Count))."
    }

    foreach ($date in $oldDates) {
        if (-not $new.Contains($date)) {
            throw "W archiwum z NBP brakuje wpisu od $date, który jest w zaszytym archiwum."
        }
    }

    $lastNew = $newDates[-1]
    $lastOld = $oldDates[-1]

    if ([string]::CompareOrdinal($lastNew, $lastOld) -lt 0) {
        throw "Ostatni wpis w archiwum z NBP ($lastNew) jest wcześniejszy niż w zaszytym ($lastOld)."
    }

    # ----------------------------------------------------
    # Zgodność z plikiem bieżącym (jak NbpReferenceRateSource.Merge)
    # ----------------------------------------------------

    $current = Read-XmlFile $downloadedCurrent

    if ($current.DocumentElement.Name -ne 'stopy_procentowe') {
        throw "Plik bieżący NBP: nieoczekiwany element główny '$($current.DocumentElement.Name)'."
    }

    $currentRef = $current.SelectSingleNode("//pozycja[@id='ref']")

    if ($null -eq $currentRef) {
        throw 'W pliku z bieżącymi stopami NBP brak stopy referencyjnej.'
    }

    $currentDate = $currentRef.GetAttribute('obowiazuje_od')
    Test-DateText $currentDate 'plik bieżący, obowiazuje_od'

    if ($new.Contains($currentDate)) {
        $archiveRef = ConvertTo-Percent $new[$currentDate]['ref']
        $currentRefValue = ConvertTo-Percent $currentRef.GetAttribute('oprocentowanie')

        if ($archiveRef -ne $currentRefValue) {
            throw "Pliki NBP podają różne stopy referencyjne od ${currentDate}: archiwum $archiveRef%, plik bieżący $currentRefValue%."
        }

        $currentLombard = $current.SelectSingleNode("//pozycja[@id='lom']")

        if ($null -ne $currentLombard -and $currentLombard.GetAttribute('obowiazuje_od') -eq $currentDate -and $new[$currentDate].ContainsKey('lom')) {
            $archiveLombard = ConvertTo-Percent $new[$currentDate]['lom']
            $currentLombardValue = ConvertTo-Percent $currentLombard.GetAttribute('oprocentowanie')

            if ($archiveLombard -ne $currentLombardValue) {
                throw "Pliki NBP podają różne stopy lombardowe od ${currentDate}: archiwum $archiveLombard%, plik bieżący $currentLombardValue%."
            }
        }
    }
    elseif ([string]::CompareOrdinal($currentDate, $lastNew) -gt 0 -and [string]::CompareOrdinal($currentDate, $todayText) -le 0) {
        # Stopa już obowiązuje, a archiwum NBP jeszcze jej nie ma: nie możemy uczciwie ustawić VerifiedUpTo na dziś.
        Write-WarningAnnotation "Plik bieżący NBP ma stopę od $currentDate, której nie ma jeszcze w archiwum NBP (ostatni wpis: $lastNew). Zmian nie wprowadzono, następny przebieg spróbuje ponownie."
        Set-WorkflowOutput 'changed' 'false'
        return
    }

    # ----------------------------------------------------
    # Czy archiwum się zmieniło (porównanie treści, nie bajtów)
    # ----------------------------------------------------

    $addedDates = @($newDates | Where-Object { -not $old.Contains($_) })
    $modifiedDates = @($oldDates | Where-Object { (Get-Canonical $old[$_]) -ne (Get-Canonical $new[$_]) })
    $archiveChanged = ($addedDates.Count -gt 0) -or ($modifiedDates.Count -gt 0)

    # ----------------------------------------------------
    # Czy podbić VerifiedUpTo (zmiana stóp albo pierwszy przebieg w nowym miesiącu)
    # ----------------------------------------------------

    $providerBytes = [IO.File]::ReadAllBytes($providerPath)
    $hasBom = $providerBytes.Length -ge 3 -and $providerBytes[0] -eq 0xEF -and $providerBytes[1] -eq 0xBB -and $providerBytes[2] -eq 0xBF
    $providerText = [IO.File]::ReadAllText($providerPath)

    # Pasuje zarówno do "new DateTime(r, m, d)", jak i do skróconego "new(r, m, d)".
    $verifiedRegex = [regex]'(VerifiedUpTo\s*=\s*new(?:\s+DateTime)?\s*\()(\d{4}),\s*(\d{1,2}),\s*(\d{1,2})(\))'
    $verifiedMatch = $verifiedRegex.Match($providerText)

    if (-not $verifiedMatch.Success) {
        throw "Nie znaleziono definicji VerifiedUpTo w $providerPath."
    }

    $verified = [DateTime]::new([int]$verifiedMatch.Groups[2].Value, [int]$verifiedMatch.Groups[3].Value, [int]$verifiedMatch.Groups[4].Value)
    $newMonth = ($Today.Year * 12 + $Today.Month) -gt ($verified.Year * 12 + $verified.Month)

    Write-Host "Zaszyte archiwum: $($old.Count) wpisów, ostatni od $lastOld; archiwum NBP: $($new.Count) wpisów, ostatni od $lastNew."
    Write-Host "VerifiedUpTo: $($verified.ToString('yyyy-MM-dd')); dzisiaj: $todayText."

    if ($addedDates.Count -gt 0) { Write-Host "Nowe wpisy od: $($addedDates -join ', ')" }
    if ($modifiedDates.Count -gt 0) { Write-Host "Zmienione wpisy od: $($modifiedDates -join ', ')" }

    if (-not $archiveChanged -and -not $newMonth) {
        Write-Host 'Brak zmian stóp i VerifiedUpTo z bieżącego miesiąca - nic do zrobienia.'
        Set-WorkflowOutput 'changed' 'false'
        return
    }

    if ($archiveChanged) {
        $message = "Aktualizacja zaszytych stóp NBP (obowiązują od $lastNew)"
    }
    else {
        $message = "Aktualizacja daty sprawdzenia zaszytych stóp NBP ($todayText)"
    }

    if ($DryRun) {
        Write-Host "DryRun: zostałby wykonany commit '$message'."
        if ($archiveChanged) { Write-Host 'DryRun: zostałoby podmienione archiwum stóp.' }
        Write-Host "DryRun: VerifiedUpTo zostałoby ustawione na $todayText."
        Set-WorkflowOutput 'changed' 'false'
        return
    }

    # ----------------------------------------------------
    # Wprowadzenie zmian
    # ----------------------------------------------------

    if ($archiveChanged) {
        Copy-Item -Path $downloadedArchive -Destination $embeddedArchivePath -Force
        Write-Host 'Podmieniono zaszyte archiwum stóp.'
    }

    $evaluator = [System.Text.RegularExpressions.MatchEvaluator] {
        param($match)
        '{0}{1}, {2}, {3}{4}' -f $match.Groups[1].Value, $Today.Year, $Today.Month, $Today.Day, $match.Groups[5].Value
    }

    $updatedText = $verifiedRegex.Replace($providerText, $evaluator, 1)

    if ($updatedText -ne $providerText) {
        [IO.File]::WriteAllText($providerPath, $updatedText, (New-Object System.Text.UTF8Encoding($hasBom)))
        Write-Host "VerifiedUpTo ustawione na $todayText."
    }

    Set-WorkflowOutput 'changed' 'true'
    Set-WorkflowOutput 'message' $message
    Set-WorkflowOutput 'valid_from' $lastNew
}
finally {
    Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
}
