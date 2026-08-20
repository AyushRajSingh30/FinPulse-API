$coverageFile = (Get-ChildItem -Path . -Filter "coverage.cobertura.xml" -Recurse | Select-Object -First 1).FullName
if (-not $coverageFile) {
    Write-Error "No coverage.cobertura.xml file found!"
    exit 1
}
[xml]$xml = Get-Content $coverageFile
$package = $xml.coverage.packages.package | Where-Object { $_.name -eq 'taskmanager.Api' }
if (-not $package) {
    $package = $xml.coverage.packages.package | Where-Object { $_.name -notlike '*test*' }
}
$lineRate = [double]$package.'line-rate'
$coveragePercent = [math]::Round($lineRate * 100, 2)

Write-Host "=========================================="
Write-Host "         CODE COVERAGE REPORT             "
Write-Host "=========================================="
Write-Host "Target Package: $($package.name)"
Write-Host "Overall Line Coverage: $coveragePercent%"
Write-Host "=========================================="
Write-Host ""
Write-Host "Class-level Details:"
Write-Host "------------------------------------------"
$failedClasses = @()
$classes = $package.classes.class
foreach ($class in $classes) {
    $classRate = [double]$class.'line-rate'
    $classPercent = [math]::Round($classRate * 100, 2)
    Write-Host "- Class: $($class.name)"
    Write-Host "  File: $($class.filename)"
    Write-Host "  Coverage: $classPercent%"
    if ($classPercent -lt 60) {
        $failedClasses += [PSCustomObject]@{
            Name = $class.name
            Coverage = $classPercent
        }
    }
}
Write-Host "------------------------------------------"
if ($coveragePercent -lt 60) {
    Write-Host ""
    Write-Host "[ERROR] Code coverage check failed!"
    Write-Host "Minimum required coverage: 60%"
    Write-Host "Actual coverage: $coveragePercent%"
    Write-Host ""
    Write-Host "âŒ Classes that do not meet the 60% coverage threshold:"
    foreach ($fc in $failedClasses) {
        Write-Host "  - $($fc.Name) ($($fc.Coverage)%)"
    }
    exit 1
} else {
    Write-Host ""
    Write-Host "âœ…[SUCCESS] Code coverage check passed!"
    Write-Host "Actual coverage: $coveragePercent% (Minimum required: 60%)"
}
