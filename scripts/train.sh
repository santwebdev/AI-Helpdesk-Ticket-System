#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
if [ -f data/raw/train.csv ] && [ -f data/raw/test.csv ]; then
  python3 scripts/prepare_data.py --manual
else
  python3 scripts/prepare_data.py
fi
bash scripts/dotnet.sh build src/SmartHelpdesk.Trainer --no-restore
for COMMAND in smoke-train smoke-predict train predict evaluate; do
  bash scripts/dotnet.sh run --project src/SmartHelpdesk.Trainer --no-build -- "$COMMAND" "$ROOT"
done
echo 'Model updated. Restart the API to load this model version.'
