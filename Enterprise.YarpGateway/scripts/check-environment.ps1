$ErrorActionPreference = "Stop"
Write-Host "=== Gateway development environment ==="
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error ".NET SDK not found. Install the .NET 10 SDK."
    exit 1
}
dotnet --list-sdks
$sdks = dotnet --list-sdks
if (-not ($sdks | Where-Object { $_ -match '^10\.' })) {
    Write-Error ".NET 10 SDK is not installed."
    exit 1
}
Write-Host "Environment check passed."
