# AI-Based Smart Helpdesk and Ticket Management System with Automated Classification and Human Feedback

A working M.Tech project for a simulated bank. ASP.NET Core 10 controllers, Angular 21 + Material, Identity cookie authentication, EF Core SQLite, and a real offline ML.NET classifier. Runs on macOS without Docker, subscriptions, paid APIs, or a GPU.

The model supports **eight BANKING77 categories only**. Agent corrections are stored as feedback; they do not update the running model. See [methodology](docs/methodology.md), [architecture](docs/architecture.md), [demo walkthrough](docs/demo.md), and [verification status](STATUS.md).

## Run on this Mac

Open Terminal:

```bash
cd /Users/santoshmakne/Project
bash scripts/start.sh
```

Open **http://127.0.0.1:4200**. The API runs at http://127.0.0.1:5080. Use the same hostname throughout; mixing `localhost` and `127.0.0.1` creates separate browser cookie contexts. Ctrl-C stops both services. The current workspace already has the local SDK, dependencies, trained model, and database.

## Reproduce from source on a Mac

Prerequisites: Git, Python 3, a compatible Node installation, and .NET 10 SDK. This project pins SDK **10.0.404** in `global.json`; framework/EF packages **10.0.15**, ML.NET **5.0.1**, Angular framework **21.2.26**, CLI/build **21.2.30**, Material/CDK **21.2.14**, and TypeScript **5.9.3**. NuGet `packages.lock.json`, `dotnet-tools.json`, and npm `package-lock.json` are included. Use project-local tools, not the older global Angular CLI.

The verified Mac has Arm64 Node **20.19.5** and npm **10.8.2**, which satisfy Angular 21's version constraints. For a fresh installation, use **Node 24 LTS**; Node 20 is outside its upstream support lifecycle. Angular also accepts Node ^22.12.0 or ^24.0.0. To install a separate Node 24 through Homebrew without replacing other global installations:

```bash
brew install node@24 python
export PATH="$(brew --prefix node@24)/bin:$PATH"
node --version
python3 --version
```

Use native Arm64 on Apple Silicon and x64 on Intel. `uname -m` should show `arm64` or `x86_64`; use the corresponding .NET package. The explicit SDK installer below selects the native architecture and verifies Microsoft's SHA512. It only writes `.tools/`, preserving global SDKs:

```bash
cd /path/to/Project
bash scripts/install-dotnet.sh
bash scripts/setup.sh
bash scripts/start.sh
```

`setup.sh` restores locked dependencies, prepares data, runs the early save/reload smoke test, trains and evaluates, builds the backend, applies migrations, runs tests, and builds Angular. Development seeding runs at API startup. First setup needs internet. If Microsoft/NuGet/npm downloads time out, retry; setup is repeatable. Alternatively install the native SDK from [Microsoft](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), then use the same scripts. No script upgrades global tools automatically.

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

These accounts are for local demonstrations. Identity manages password hashes and lockout. To change a password programmatically use `UserManager.ChangePasswordAsync`; password-reset/self-registration screens are outside this project scope. User secrets and runtime databases are excluded from source control.

## Dataset, training and evaluation

```bash
python3 scripts/prepare_data.py
bash scripts/dotnet.sh restore SmartHelpdesk.sln --locked-mode
bash scripts/train.sh
```

The data command pins [BANKING77](https://github.com/PolyAI-LDN/task-specific-datasets/tree/57ec275d8078af65b7731c2a98be812d844a6d6b/banking_data) to a source revision and records SHA256 hashes, attribution, filtering, duplicate/conflict audit, deterministic stratified splits, and counts. Original test examples are reserved for final evaluation. No synthetic research examples are used.

For blocked downloads, manually download `train.csv` and `test.csv` from that pinned URL into `data/raw/`, then run:

```bash
python3 scripts/prepare_data.py --manual
bash scripts/train.sh
```

The trainer parses CSV with CsvHelper, fits preprocessing on training data only, saves `artifacts/models/model.zip` and `metadata.json`, and reloads in a separate process. `docs/experiment-freeze.json` records fixed model/baseline choices before final test evaluation. Reports live in `artifacts/reports/`: per-class precision/recall/F1, correctly calculated macro-F1, accuracy, confusion matrix, hashed per-example predictions, and measured latency. Dataset messages and model binaries are generated and ignored; reports and provenance are retained. Restart the API after retraining. Use `Paths__Model=/absolute/path/model.zip` to select a different trusted model with matching sibling metadata.

Measured on this Arm64 Mac using 320 reserved examples:

| Method | Accuracy | Macro-F1 |
|---|---:|---:|
| ML.NET text + SDCA | 97.19% | 0.9719 |
| Frozen keyword baseline | 68.44% | 0.7856 |

These are eight-category BANKING77 results, not general banking-support accuracy. Scores on individual tickets are not verified probabilities. Unrelated requests can be misclassified. Every new ticket awaits human review. Missing/invalid models and unknown labels still save tickets into the admin review queue.

## Migrations, startup and verification

```bash
# Build / database / test
bash scripts/dotnet.sh build SmartHelpdesk.sln --no-restore
bash scripts/dotnet.sh tool restore
bash scripts/dotnet.sh tool run dotnet-ef database update --project src/SmartHelpdesk.Api
bash scripts/dotnet.sh test SmartHelpdesk.sln --no-restore

# Independent terminals, if preferred
ASPNETCORE_ENVIRONMENT=Development bash scripts/dotnet.sh run --project src/SmartHelpdesk.Api --no-launch-profile --urls http://127.0.0.1:5080
cd src/smart-helpdesk-ui
npm start
```

Development startup also applies committed migrations and seeds data. The database defaults to `src/SmartHelpdesk.Api/App_Data/helpdesk.db`; paths resolve against the API content root, independent of the terminal working directory. Override with `Paths__Database=/absolute/path/helpdesk.db`. Published builds resolve against their publish directory; set `HELPDESK_CONTENT_ROOT` if needed. `SeedDemo=false` disables fixtures. Production requires separately provisioned users, HTTPS and applying migrations explicitly.

```bash
bash scripts/verify.sh
# With the app running, and Google Chrome installed:
cd src/smart-helpdesk-ui
npm run e2e
```

For browser testing without installed Chrome, install the Playwright Chromium browser with `npx playwright install chromium`, then change `channel:'chrome'` in the Playwright config to use Chromium. Production frontend build: `cd src/smart-helpdesk-ui && npm run build`. Output: `dist/smart-helpdesk-ui/browser/`. Serve the built frontend and proxy `/api` to the API from the same origin; the included development proxy handles this locally. Cross-origin CORS is deliberately unnecessary in this setup.

Authentication uses HttpOnly Identity cookies and ASP.NET antiforgery. Angular sends the `XSRF-TOKEN` cookie in `X-XSRF-TOKEN` for relative `/api` requests; login and logout refresh tokens. Other clients must first GET `/api/auth/csrf`, preserve cookies, and send the returned token on every unsafe request. CSRF protection includes login. Authentication failures return 401, permission failures 403 or visibility-safe 404, invalid transitions/concurrent updates 409.
