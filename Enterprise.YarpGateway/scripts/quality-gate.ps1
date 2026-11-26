$ErrorActionPreference = "Stop"
$solution = Get-ChildItem -Path . -Filter *.sln -File -Recurse | Select-Object -First 1
if (-not $solution) {
    Write-Host "No solution exists yet; quality gate skipped during scaffolding."
    exit 0
}
Write-Host "Running dotnet format verification..."
dotnet format $solution.FullName --verify-no-changes
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Building solution..."
dotnet build $solution.FullName --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Warning "Build failed. If packages have not been restored, run dotnet restore and retry."
    exit $LASTEXITCODE
}

Write-Host "Running tests..."
dotnet test $solution.FullName --no-build
exit $LASTEXITCODE
