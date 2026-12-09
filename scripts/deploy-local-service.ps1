#Requires -RunAsAdministrator
# Actualiza C:\PaqSystems\PaqAgent con el publish Release (conserva appsettings*).
$ErrorActionPreference = "Stop"
$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$src = Join-Path $repoRoot "artifacts\agent-publish"
$dest = "C:\PaqSystems\PaqAgent"
if (-not (Test-Path $src)) {
    throw "Falta $src. Ejecutar antes: dotnet publish src\PaqAgent\PaqAgent.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts\agent-publish"
}
Stop-Service PaqAgent -Force
Start-Sleep -Seconds 2
Get-ChildItem $src | Where-Object { $_.Name -notmatch '^appsettings' } | ForEach-Object {
    Copy-Item $_.FullName -Destination (Join-Path $dest $_.Name) -Force
}
Start-Service PaqAgent
Start-Sleep -Seconds 3
Get-Service PaqAgent | Format-List Status, Name
Get-Item (Join-Path $dest "PaqAgent.exe") | Format-List FullName, LastWriteTime, Length
