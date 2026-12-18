# Preparation unique d'un poste de developpement QuoteBoosters :
# cle JWT, creation de la base et des tables, donnees d'exemple.
# Prerequis : la chaine de connexion est deja dans les user-secrets (voir CONTRIBUTING.md).
#
# Usage : .\setup-once.ps1                      (PostgreSQL local par defaut)
#         .\setup-once.ps1 -DbUser monuser -Port 5433
param(
    [string]$DbHost = 'localhost',
    [int]$Port = 5432,
    [string]$DbUser = 'postgres',
    [string]$Database = 'quoteboosters',
    [switch]$SkipSampleData
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$api = 'src/QuoteBoosters.Api'

Write-Host "1/4 Secrets..." -ForegroundColor Cyan
$secrets = @(dotnet user-secrets list --project $api)
if (-not ($secrets -match '^ConnectionStrings:Default')) {
    Write-Host "   Chaine de connexion absente. Lancez d'abord (en remplacant le mot de passe) :" -ForegroundColor Yellow
    Write-Host "   dotnet user-secrets set `"ConnectionStrings:Default`" `"Host=$DbHost;Port=$Port;Database=$Database;Username=$DbUser;Password=...`" --project $api"
    exit 1
}
if (-not ($secrets -match '^Jwt:Key')) {
    $bytes = New-Object byte[] 48
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    dotnet user-secrets set "Jwt:Key" ([Convert]::ToBase64String($bytes)) --project $api | Out-Null
    Write-Host "   cle JWT generee et enregistree"
} else { Write-Host "   deja configures" }

Write-Host "2/4 Outil dotnet-ef..." -ForegroundColor Cyan
dotnet tool restore | Out-Null

Write-Host "3/4 Migrations (creation de la base et des tables)..." -ForegroundColor Cyan
dotnet ef database update --project src/QuoteBoosters.Infrastructure --startup-project $api
if ($LASTEXITCODE -ne 0) { throw "La migration a echoue." }

if ($SkipSampleData) { Write-Host "Preparation terminee (sans donnees d'exemple)." -ForegroundColor Green; exit 0 }

Write-Host "4/4 Donnees d'exemple..." -ForegroundColor Cyan
# psql : dans le PATH, sinon la version la plus recente installee dans Program Files.
$psql = (Get-Command psql.exe -ErrorAction SilentlyContinue).Source
if (-not $psql) {
    $psql = Get-ChildItem "$env:ProgramFiles\PostgreSQL\*\bin\psql.exe" -ErrorAction SilentlyContinue |
        Sort-Object { [int]($_.Directory.Parent.Name -replace '\D', '') } -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $psql) {
    Write-Host "   psql introuvable : executez sql/exemple-donnees.sql dans pgAdmin (Query Tool)." -ForegroundColor Yellow
    exit 0
}
Write-Host "   Saisissez le mot de passe PostgreSQL de '$DbUser' quand psql le demande."
& $psql -h $DbHost -p $Port -U $DbUser -d $Database -v ON_ERROR_STOP=1 -f sql/exemple-donnees.sql
if ($LASTEXITCODE -ne 0) { throw "Le script SQL a echoue." }

Write-Host "Preparation terminee. Lancez : dotnet run --project $api" -ForegroundColor Green
