# Configure the local Supabase Transaction Pooler connection as a .NET User Secret.
# Run this from the repository root:
#   powershell -ExecutionPolicy Bypass -File .\scripts\configure-database-secret.ps1

$ErrorActionPreference = "Stop"
$projectPath = Join-Path $PSScriptRoot "..\portfolio\portfolio.csproj"
$projectPath = [System.IO.Path]::GetFullPath($projectPath)

if (-not (Test-Path $projectPath)) {
    throw "Could not find portfolio.csproj at: $projectPath"
}

Write-Host "Enter the exact Transaction Pooler values shown in Supabase > Connect > Transaction pooler."
$hostName = Read-Host "Pooler host (for example, aws-0-region.pooler.supabase.com)"
$poolerUser = Read-Host "Pooler username (copy the full username, often postgres.PROJECT_REF)"
$securePassword = Read-Host "Database password" -AsSecureString

if ([string]::IsNullOrWhiteSpace($hostName) -or [string]::IsNullOrWhiteSpace($poolerUser)) {
    throw "Pooler host and username are required."
}

$pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
try {
    $databasePassword = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    # Quote the password as an Npgsql connection-string value; escape embedded quotes.
    $escapedPassword = $databasePassword.Replace('"', '\"')
    $connectionString = 'Host={0};Port=6543;Database=postgres;Username={1};Password="{2}";SSL Mode=Require;Trust Server Certificate=true;Timeout=15;Command Timeout=30' -f $hostName.Trim(), $poolerUser.Trim(), $escapedPassword

    & dotnet user-secrets set "ConnectionStrings:DefaultConnection" $connectionString --project $projectPath
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet user-secrets set failed with exit code $LASTEXITCODE."
    }
}
finally {
    if ($pointer -ne [IntPtr]::Zero) {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
    $databasePassword = $null
    $connectionString = $null
    $escapedPassword = $null
}

Write-Host ""
Write-Host "Database User Secret saved for:"
Write-Host "  $projectPath"
Write-Host "Secret key: ConnectionStrings:DefaultConnection"
Write-Host "The password was not printed. Restart Visual Studio before running the app."
