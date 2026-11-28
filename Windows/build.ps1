param([ValidateSet("win-x64", "win-arm64")][string]$Runtime = "win-x64")
$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "ShaoXi/ShaoXi.csproj"
$output = Join-Path $PSScriptRoot "../dist/windows-$Runtime"
dotnet run --project (Join-Path $PSScriptRoot "ClockChecks/ClockChecks.csproj") -c Release
if ($LASTEXITCODE -ne 0) { throw "计时逻辑检查失败" }
dotnet publish $project -c Release -r $Runtime --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o $output
if ($LASTEXITCODE -ne 0) { throw "Windows 构建失败" }
Copy-Item (Join-Path $PSScriptRoot "README.md") (Join-Path $output "使用说明.md")
Write-Host "已生成：$output/ShaoXi.exe"
