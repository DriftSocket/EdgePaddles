$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root 'artifacts\test'
$project = Join-Path $root 'src\EdgePaddles\EdgePaddles.csproj'
dotnet publish $project -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DefineConstants=SELFTEST -o $output
if ($LASTEXITCODE) { throw 'Test build failed' }
$process = Start-Process -FilePath (Join-Path $output 'EdgePaddles.exe') -WorkingDirectory $output -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
if ($process.ExitCode) {
    Get-Content (Join-Path $output 'failure.txt') -ErrorAction SilentlyContinue
    throw 'Tests failed'
}
Write-Output 'Simulated tests passed'
