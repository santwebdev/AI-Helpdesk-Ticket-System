#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
if ! bash scripts/dotnet.sh --version; then
  echo 'Install the pinned SDK locally: bash scripts/install-dotnet.sh';exit 1
fi
node -e 'const [m,n,p]=process.versions.node.split(".").map(Number);if(!((m===20&&(n>19||n===19&&p>=0))||(m===22&&(n>=12))||m===24)){console.error("Use Node 24 LTS, Node >=22.12, or Node >=20.19");process.exit(1)}'
python3 --version
bash scripts/dotnet.sh restore SmartHelpdesk.sln --locked-mode
bash scripts/dotnet.sh tool restore
(cd src/smart-helpdesk-ui && npm ci --no-fund --cache "$ROOT/.tools/npm")
bash scripts/train.sh
bash scripts/dotnet.sh build SmartHelpdesk.sln --no-restore
bash scripts/dotnet.sh tool run dotnet-ef database update --project src/SmartHelpdesk.Api --no-build
bash scripts/dotnet.sh test SmartHelpdesk.sln --no-build --no-restore
(cd src/smart-helpdesk-ui && npm run build)
echo 'Setup verified. Run: bash scripts/start.sh'
