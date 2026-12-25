[CmdletBinding()]
param(
    [string]$ContainerName = 'roshan-angular-sqlserver-1',
    [string]$DatabaseName = 'RoshanStoreDb',
    [string]$OutputDirectory = '.\\backups',
    [string]$EnvFile = '.\\.env'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path $EnvFile)) {
    throw "Environment file '$EnvFile' was not found. Copy .env.example to .env first."
}

$envLine = Get-Content $EnvFile | Where-Object { $_ -match '^MSSQL_SA_PASSWORD=' } | Select-Object -First 1
if (-not $envLine) { throw 'MSSQL_SA_PASSWORD is missing from the environment file.' }
$password = ($envLine -split '=', 2)[1].Trim().Trim('"').Trim("'")
if ([string]::IsNullOrWhiteSpace($password)) { throw 'MSSQL_SA_PASSWORD is empty.' }

$container = docker ps --filter "name=^/$ContainerName$" --format '{{.Names}}'
if (-not $container) { throw "SQL Server container '$ContainerName' is not running." }

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$fileName = "$DatabaseName-$timestamp.bak"
$containerPath = "/var/opt/mssql/backup/$fileName"
$hostPath = Join-Path $OutputDirectory $fileName

docker exec $ContainerName mkdir -p /var/opt/mssql/backup | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not create backup directory in SQL Server container.' }

# Pass the password as an environment variable rather than a command-line argument.
$query = "BACKUP DATABASE [$DatabaseName] TO DISK = N'$containerPath' WITH INIT, COMPRESSION, CHECKSUM"
docker exec -e "SQLCMDPASSWORD=$password" $ContainerName /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q $query
if ($LASTEXITCODE -ne 0) { throw 'SQL Server backup command failed.' }

docker cp "${ContainerName}:$containerPath" $hostPath
if ($LASTEXITCODE -ne 0) { throw 'Could not copy the backup file out of the container.' }

Write-Host "Backup created: $hostPath" -ForegroundColor Green
Write-Warning 'Store backups off-host and test restoration regularly. A backup that has never been restored is not a verified recovery plan.'
