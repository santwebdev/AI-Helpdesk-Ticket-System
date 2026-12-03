# Windows environment and troubleshooting

The supported setup target for this project is **Windows 11 x64** with **64-bit Windows PowerShell 5.1 or PowerShell 7**. Use Node.js **24.x x64**, Python **3.12 x64** on PATH, and optional Google Chrome for Playwright. The pinned local .NET SDK is **10.0.404 win-x64**, installed by `setup.ps1`. SQLite is included through the .NET packages.

These instructions follow [Microsoft's Windows .NET installation documentation](https://learn.microsoft.com/en-us/dotnet/core/install/windows) and [Angular's Node.js version requirements](https://angular.dev/reference/versions). Windows 10 support depends on its edition and servicing status; Windows 11 is the documented project target.

## First setup

```powershell
Set-Location C:\Projects\SmartHelpdesk
Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned
.\scripts\setup.ps1
.\scripts\start.ps1
```

There is no Homebrew, Bash, WSL, global Angular installation, SQL Server service, paid API or GPU dependency. The project SDK is selected through `.\scripts\dotnet.ps1`; running plain `dotnet` can select a different globally installed SDK.

## Common problems

| Symptom | Resolution |
|---|---|
| Scripts are disabled | Use the process-scoped policy command above; unblock a trusted downloaded ZIP before extraction. Organization policy may require administrator assistance. |
| `node.exe`, `npm.cmd` or Python missing | Install the x64 prerequisites with PATH enabled, then reopen PowerShell. Disable the Python Store alias if it shadows your installed Python. |
| SDK/package download failed | Check internet/proxy access to Microsoft, NuGet, npm and raw.githubusercontent.com, then repeat setup. SDK archives must pass SHA512 validation. |
| Copied output fails to load | Rerun setup; it rebuilds C# output and recreates npm dependencies for Windows. Do not copy generated tools and packages between operating systems. |
| Port 4200 or 5080 occupied | Stop the prior application terminal or identify its process with `Get-NetTCPConnection -LocalPort 4200,5080`. Startup checks both ports before launching. |
| Login fails or no demo users | Launch through `start.ps1`, which sets Development. Demo seeding also requires `SeedDemo=true` in development settings. Use `127.0.0.1:4200` consistently. |
| Model is missing | Run `train.ps1` or repeat setup. Check `artifacts\models\model.zip` and matching `metadata.json`, then restart. |
| Dataset cannot download | Place the pinned original `train.csv` and `test.csv` in `data\raw`, then run `train.ps1`; it checks their hashes. Source links are in the main README. |
| Browser tests cannot find Chrome | Install Google Chrome or follow the README's Playwright Chromium alternative. |

Demo login: `customer@demo.local`, `cards@demo.local`, or `admin@demo.local`, password `DemoHelpdesk!2026`. Never use these public credentials for a deployed service.

## Verification boundary

Existing reports, timings and saved test results came from the earlier macOS Arm64 development environment (.NET 10.0.404, Node 20.19.5). They remain historical evidence and were not relabeled as Windows results. This conversion has not been executed on a Windows machine in this session. Run `verify.ps1` and browser tests on Windows; the included Windows CI workflow automates those checks when it runs. Windows setup does not include production hosting or load validation.
