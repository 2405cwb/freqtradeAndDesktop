$ErrorActionPreference = "Stop"

Set-Location -LiteralPath $PSScriptRoot
dotnet run --project tools\FreqtradeControlCenter\FreqtradeControlCenter.csproj
