param(
    [string]$ResultsPath = "./TestResults",
    [double]$MinCoverage = 0
)

$coverageFiles = Get-ChildItem -Path $ResultsPath -Filter "coverage.cobertura.xml" -Recurse
if (-not $coverageFiles -or $coverageFiles.Count -eq 0) {
    Write-Error "No coverage.cobertura.xml files found under '$ResultsPath'!"
    exit 1
}

# Merge line hit counts across all test project coverage reports (avoiding double-counting)
$packages = @{}
foreach ($file in $coverageFiles) {
    [xml]$xml = Get-Content $file.FullName
    foreach ($pkg in $xml.coverage.packages.package) {
        $pkgName = $pkg.name
        if ($pkgName -like "*Test*") { continue }

        if (-not $packages.ContainsKey($pkgName)) {
            $packages[$pkgName] = @{}
        }

        foreach ($cls in $pkg.classes.class) {
            $clsKey = "$($cls.name)|$($cls.filename)"
            if (-not $packages[$pkgName].ContainsKey($clsKey)) {
                $packages[$pkgName][$clsKey] = @{}
            }

            foreach ($line in $cls.lines.line) {
                $num = [int]$line.number
                $hits = [int]$line.hits
                if (-not $packages[$pkgName][$clsKey].ContainsKey($num) -or $hits -gt $packages[$pkgName][$clsKey][$num]) {
                    $packages[$pkgName][$clsKey][$num] = $hits
                }
            }
        }
    }
}

$totalLines = 0
$totalCovered = 0
$packageSummaries = @()
$lowCoverageClasses = @()

foreach ($pkgName in ($packages.Keys | Sort-Object)) {
    $pkgLines = 0
    $pkgCovered = 0

    foreach ($clsKey in ($packages[$pkgName].Keys | Sort-Object)) {
        $clsLines = 0
        $clsCovered = 0
        foreach ($num in $packages[$pkgName][$clsKey].Keys) {
            $clsLines++
            if ($packages[$pkgName][$clsKey][$num] -gt 0) { $clsCovered++ }
        }
        $pkgLines += $clsLines
        $pkgCovered += $clsCovered

        $parts = $clsKey -split "\|", 2
        $clsPct = if ($clsLines -gt 0) { [math]::Round(($clsCovered / $clsLines) * 100, 2) } else { 100 }
        if ($clsPct -lt 60) {
            $lowCoverageClasses += [PSCustomObject]@{
                Package  = $pkgName
                Name     = $parts[0]
                File     = $parts[1]
                Coverage = $clsPct
            }
        }
    }

    $totalLines += $pkgLines
    $totalCovered += $pkgCovered
    $pkgPct = if ($pkgLines -gt 0) { [math]::Round(($pkgCovered / $pkgLines) * 100, 2) } else { 0 }

    $packageSummaries += [PSCustomObject]@{
        Package  = $pkgName
        Covered  = $pkgCovered
        Total    = $pkgLines
        Coverage = $pkgPct
    }
}

$overallPercent = if ($totalLines -gt 0) { [math]::Round(($totalCovered / $totalLines) * 100, 2) } else { 0 }

Write-Host "=========================================="
Write-Host "         CODE COVERAGE REPORT             "
Write-Host "=========================================="
foreach ($ps in $packageSummaries) {
    Write-Host ("{0,-25} : {1,5} / {2,-5} ({3}%)" -f $ps.Package, $ps.Covered, $ps.Total, $ps.Coverage)
}
Write-Host "------------------------------------------"
Write-Host ("Overall Line Coverage     : {0,5} / {1,-5} ({2}%)" -f $totalCovered, $totalLines, $overallPercent)
Write-Host "=========================================="

if ($env:GITHUB_STEP_SUMMARY) {
    $summary = @(
        "## Code Coverage Report",
        "",
        "| Package | Covered Lines | Total Lines | Coverage |",
        "| :--- | :---: | :---: | :---: |"
    )
    foreach ($ps in $packageSummaries) {
        $summary += "| ``$($ps.Package)`` | $($ps.Covered) | $($ps.Total) | **$($ps.Coverage)%** |"
    }
    $summary += "| **Overall** | **$totalCovered** | **$totalLines** | **$overallPercent%** |"
    $summary | Out-File -FilePath $env:GITHUB_STEP_SUMMARY -Append -Encoding utf8
}

if ($MinCoverage -gt 0 -and $overallPercent -lt $MinCoverage) {
    Write-Host ""
    Write-Host "[ERROR] Code coverage check failed!"
    Write-Host "Minimum required coverage: $MinCoverage%"
    Write-Host "Actual coverage: $overallPercent%"
    if ($lowCoverageClasses.Count -gt 0) {
        Write-Host ""
        Write-Host "Classes below 60% coverage:"
        foreach ($fc in $lowCoverageClasses) {
            Write-Host "  - [$($fc.Package)] $($fc.Name) ($($fc.Coverage)%)"
        }
    }
    exit 1
}

Write-Host ""
Write-Host "[SUCCESS] Code coverage report generated. Overall coverage: $overallPercent%"
