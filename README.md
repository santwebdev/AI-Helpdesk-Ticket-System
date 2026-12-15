# AI-Based Smart Helpdesk and Ticket Management System with Automated Classification and Human Feedback

A working M.Tech project for a simulated bank. ASP.NET Core 10 controllers, Angular 21 + Material, Identity cookie authentication, EF Core SQLite, and a real offline ML.NET classifier. Windows setup without Docker, subscriptions, paid APIs, or a GPU.

The model supports **eight BANKING77 categories only**. Agent corrections are stored as feedback; they do not update the running model. See [methodology](docs/methodology.md), [architecture](docs/architecture.md), [demo walkthrough](docs/demo.md), and [verification status](STATUS.md).

## Project reports and viva preparation

The [academic report index](docs/reports/README.md) contains the supplied abstract/outline, the mid-semester report with a dated repository review note, and a final report prepared from the implementation and retained evidence. The original mid-semester milestone is preserved; recorded Mac results and pending Windows validation are identified separately.

| Document | PDF | Editable version |
|---|---|---|
| Mid-semester report | [Read PDF](docs/reports/Smart_Helpdesk_Mid_Sem_Report.pdf) | [Word](docs/reports/Smart_Helpdesk_Mid_Sem_Report.docx) |
| Final report | [Read PDF](docs/reports/Smart_Helpdesk_Final_Report.pdf) | [Word](docs/reports/Smart_Helpdesk_Final_Report.docx) · [Markdown](docs/reports/Smart_Helpdesk_Final_Report.md) |
| 120 viva questions and answers | — | [Word](docs/Viva_Questions_and_Answers.docx) · [Markdown](docs/Viva_Questions_and_Answers.md) |

## Windows setup

Target: **Windows 11 x64**, using **64-bit Windows PowerShell 5.1 or PowerShell 7**. Run commands in PowerShell, from the project folder. Administrator access is not required by the project scripts. Bash, Homebrew, WSL, Docker, a global Angular CLI, and a separate database server are not required.

1. Install **Node.js 24.x x64** from [Node.js](https://nodejs.org/en/download), **Python 3.12 x64** from [Python](https://www.python.org/downloads/windows/) (select **Add python.exe to PATH**), and **Google Chrome** for the optional browser tests. Install Git if cloning the repository.
2. Copy or clone the source to a local folder, for example `C:\Projects\SmartHelpdesk`. Reopen PowerShell after installing prerequisites.
3. Run:

```powershell
Set-Location C:\Projects\SmartHelpdesk
# Applies only to this terminal session; does not change the machine policy.
Set-ExecutionPolicy -Scope Process -ExecutionPolicy RemoteSigned
node.exe --version
python.exe --version
.\scripts\setup.ps1
.\scripts\start.ps1
```

Open **http://127.0.0.1:4200**. The API uses **http://127.0.0.1:5080**. Keep the terminal open; **Ctrl+C** stops both services. Always use `127.0.0.1` for this demo so the UI and API cookies use consistent hostnames. Later launches need only `.\scripts\start.ps1` in a PowerShell session where scripts are permitted.

`setup.ps1` downloads the pinned **.NET SDK 10.0.404 for Windows x64**, verifies Microsoft's SHA512 checksum, and installs it into `.tools\dotnet`. It restores locked NuGet/npm dependencies, prepares BANKING77 data, runs smoke training and separate-process prediction, trains/evaluates the classifier, builds the API, applies SQLite migrations, runs backend tests, and builds Angular. Development accounts are seeded when the API starts. Setup needs internet and may take several minutes. Repeat setup if a download fails; all native command failures stop the script.

The scripts recreate C# `bin`/`obj` output and `npm ci` recreates `node_modules` for Windows. Transfer source files rather than copying generated SDKs, `node_modules`, `bin`, or `obj` from another OS. The existing project copy includes generated files tracked by its initial commit; `.gitignore` prevents new generated files from being added but does not untrack existing ones. No script deletes your ticket database.

For SDK installation alone, run `.\scripts\install-dotnet.ps1`. A global .NET installation is optional. The SDK is pinned in `global.json`; use `.\scripts\dotnet.ps1` for manual .NET commands so they use the project SDK. No script changes global SDKs, installs a global Angular CLI, or changes execution policy.

Versions: ASP.NET Core/EF **10.0.15**, ML.NET **5.0.1**, Angular **21.2.26**, CLI/build **21.2.30**, Material/CDK **21.2.14**, TypeScript **5.9.3**. The included NuGet `packages.lock.json`, `dotnet-tools.json`, and npm `package-lock.json` control restoration. See [Windows environment and troubleshooting](docs/environment.md) and [script details](scripts/README.md).

The setup now targets Windows only. Historical model metrics and test artifacts were produced on the earlier development machine; they are not evidence of a Windows test run. The Windows workflow in `.github/workflows/windows.yml` runs setup, verification and browser tests when executed on GitHub.

## Demo accounts

All use the public development-only password **`DemoHelpdesk!2026`**.

| Login | Role / team |
|---|---|
| `customer@demo.local` | Customer; owns eight labeled sample tickets |
| `customer2@demo.local` | Customer; initially no tickets |
| `cards@demo.local`, `cards2@demo.local` | Cards Support agents |
| `payments@demo.local` | Payments Support agent |
| `transfers@demo.local` | Transfers Support agent |
| `atm@demo.local` | ATM Support agent |
| `account@demo.local` | Account Support agent |
| `admin@demo.local` | Admin |

Seeding requires **both** `ASPNETCORE_ENVIRONMENT=Development` and `SeedDemo=true`. Roles, teams, categories, users and `DEMO-001`…`DEMO-008` fixtures are idempotent. Existing mappings/memberships are preserved on restart. Fixtures have manual categories, no fabricated prediction scores, and `IsDemo=true`. Browser verification also creates a real ticket with a title beginning `Browser workflow`.

These accounts are for local demonstrations. Identity manages password hashes and lockout. To change a password programmatically use `UserManager.ChangePasswordAsync`; password-reset/self-registration screens are outside this project scope. Do not commit secrets or runtime databases; the new .gitignore excludes them from future additions.

## Dataset, training and evaluation

```powershell
python.exe scripts/prepare_data.py
.\scripts\dotnet.ps1 restore SmartHelpdesk.sln --locked-mode
.\scripts\train.ps1
```

The data command pins [BANKING77](https://github.com/PolyAI-LDN/task-specific-datasets/tree/57ec275d8078af65b7731c2a98be812d844a6d6b/banking_data) to a source revision and records SHA256 hashes, attribution, filtering, duplicate/conflict audit, deterministic stratified splits, and counts. Original test examples are reserved for final evaluation. No synthetic research examples are used.

For blocked downloads, manually download `train.csv` and `test.csv` from that pinned URL into `data/raw/`, then run:

```powershell
python.exe scripts/prepare_data.py --manual
.\scripts\train.ps1
```

The trainer parses CSV with CsvHelper, fits preprocessing on training data only, saves `artifacts/models/model.zip` and `metadata.json`, and reloads in a separate process. `docs/experiment-freeze.json` records fixed model/baseline choices before final test evaluation. Reports live in `artifacts/reports/`: per-class precision/recall/F1, correctly calculated macro-F1, accuracy, confusion matrix, hashed per-example predictions, and measured latency. Dataset messages and model binaries are generated and ignored; reports and provenance are retained. Restart the API after retraining. Use `$env:Paths__Model = "C:\Models\model.zip"` to select a different trusted model with matching sibling metadata.

Historical measurements using 320 reserved examples (earlier development machine; rerun training for Windows results):

| Method | Accuracy | Macro-F1 |
|---|---:|---:|
| ML.NET text + SDCA | 97.19% | 0.9719 |
| Frozen keyword baseline | 68.44% | 0.7856 |

These are eight-category BANKING77 results, not general banking-support accuracy. Scores on individual tickets are not verified probabilities. Unrelated requests can be misclassified. Every new ticket awaits human review. Missing/invalid models and unknown labels still save tickets into the admin review queue.

## Migrations, startup and verification

```powershell
# Build / database / test
.\scripts\dotnet.ps1 build SmartHelpdesk.sln --no-restore
.\scripts\dotnet.ps1 tool restore
.\scripts\dotnet.ps1 tool run dotnet-ef database update --project src/SmartHelpdesk.Api
.\scripts\dotnet.ps1 test SmartHelpdesk.sln --no-restore

# Terminal 1 (keep it running):
$env:ASPNETCORE_ENVIRONMENT = "Development"
.\scripts\dotnet.ps1 run --project src/SmartHelpdesk.Api --no-launch-profile --urls http://127.0.0.1:5080
# Terminal 2 (start at the project root):
cd src/smart-helpdesk-ui
npm.cmd start
```

Development startup also applies committed migrations and seeds data. The database defaults to `src/SmartHelpdesk.Api/App_Data/helpdesk.db`; paths resolve against the API content root, independent of the terminal working directory. Override with `$env:Paths__Database = "C:\HelpdeskData\helpdesk.db"`. Published builds resolve against their publish directory; set `HELPDESK_CONTENT_ROOT` if needed. `SeedDemo=false` disables fixtures. Production requires separately provisioned users, HTTPS and applying migrations explicitly.

```powershell
.\scripts\verify.ps1
# With the app running, and Google Chrome installed:
cd src/smart-helpdesk-ui
npm.cmd run e2e
```

For browser testing without installed Chrome, install the Playwright Chromium browser with `npx.cmd playwright install chromium`, then change `channel:'chrome'` in the Playwright config to use Chromium. Production frontend build: run `npm.cmd run build` from `src/smart-helpdesk-ui`. Output: `dist/smart-helpdesk-ui/browser/`. Serve the built frontend and proxy `/api` to the API from the same origin; the included development proxy handles this locally. Cross-origin CORS is deliberately unnecessary in this setup.

Authentication uses HttpOnly Identity cookies and ASP.NET antiforgery. Angular sends the `XSRF-TOKEN` cookie in `X-XSRF-TOKEN` for relative `/api` requests; login and logout refresh tokens. Other clients must first GET `/api/auth/csrf`, preserve cookies, and send the returned token on every unsafe request. CSRF protection includes login. Authentication failures return 401, permission failures 403 or visibility-safe 404, invalid transitions/concurrent updates 409.
