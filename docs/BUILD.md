# Building Edge Paddles

Use Windows x64 with the .NET 8 or 9 SDK. Run these commands in PowerShell from the repository root. The first build needs NuGet access to restore packages.

## Compact app

```powershell
dotnet publish src/EdgePaddles/EdgePaddles.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o artifacts/app
```

Run `artifacts/app/EdgePaddles.exe` with the .NET 8 Windows Desktop Runtime installed. Copy the README and third-party notices alongside the executable when distributing a build. Neither driver is included. See the [setup guide](../README.md#first-run).

## Standalone runtime

```powershell
dotnet publish src/EdgePaddles/EdgePaddles.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o artifacts/standalone
```

This option bundles the .NET runtime. The same driver requirements apply for direct output.

## Run the simulated tests

```powershell
.\scripts\test.ps1
```

This builds a separate test executable in `artifacts/test`. It uses simulated input and a mock HidHide driver. Steam export tests read the local Steam PS5 template. The test executable writes its temporary files and screenshot in the test folder. Use a regular release build for playing.
