$ErrorActionPreference="Stop"
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DefineConstants=SELFTEST -o ..\portabletest
if($LASTEXITCODE){throw "build"}
Push-Location ..\portabletest
$p=Start-Process .\EdgePaddles.exe -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
$p.ExitCode
if($p.ExitCode){Get-Content failure.txt;throw "tests"}
Pop-Location
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o ..\portablefinal
