# Préparation unique de QuoteBoosters (clé JWT, tables, données d'exemple).
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

Write-Host "1/4 Cle JWT..." -ForegroundColor Cyan
$secrets = dotnet user-secrets list --project src/QuoteBoosters.Api
if (-not ($secrets -match '^Jwt:Key')) {
    $bytes = New-Object byte[] 48
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project src/QuoteBoosters.Api | Out-Null
    Write-Host "   cle generee et enregistree"
} else { Write-Host "   deja presente" }

Write-Host "2/4 Outil dotnet-ef..." -ForegroundColor Cyan
dotnet tool restore | Out-Null

Write-Host "3/4 Migration (creation de la base et des tables)..." -ForegroundColor Cyan
dotnet ef database update --project src/QuoteBoosters.Infrastructure --startup-project src/QuoteBoosters.Api
if ($LASTEXITCODE -ne 0) { throw "La migration a echoue." }

Write-Host "4/4 Donnees d'exemple : saisissez le mot de passe postgres quand psql le demande." -ForegroundColor Cyan
& "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h localhost -p 5432 -U postgres -d quoteboosters -v ON_ERROR_STOP=1 -f sql/exemple-donnees.sql
if ($LASTEXITCODE -ne 0) { throw "Le script SQL a echoue." }

Write-Host "Preparation terminee." -ForegroundColor Green
