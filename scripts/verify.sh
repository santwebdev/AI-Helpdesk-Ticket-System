#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
bash scripts/dotnet.sh restore SmartHelpdesk.sln --locked-mode
bash scripts/dotnet.sh build SmartHelpdesk.sln --no-restore
bash scripts/dotnet.sh tool run dotnet-ef migrations has-pending-model-changes --project src/SmartHelpdesk.Api --no-build
bash scripts/dotnet.sh test SmartHelpdesk.sln --no-build --no-restore
(cd src/smart-helpdesk-ui && npm run build)
echo 'For browser checks, run the app then: cd src/smart-helpdesk-ui && npm run e2e'
