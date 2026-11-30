#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
bash scripts/dotnet.sh build src/SmartHelpdesk.Api --no-restore
API_PID=''
UI_PID=''
cleanup(){ if [ -n "$API_PID" ];then kill "$API_PID" 2>/dev/null || true;fi;if [ -n "$UI_PID" ];then kill "$UI_PID" 2>/dev/null || true;fi; }
trap cleanup EXIT INT TERM
ASPNETCORE_ENVIRONMENT=Development bash scripts/dotnet.sh "$ROOT/src/SmartHelpdesk.Api/bin/Debug/net10.0/SmartHelpdesk.Api.dll" --urls http://127.0.0.1:5080 &
API_PID=$!
(cd src/smart-helpdesk-ui && exec node node_modules/@angular/cli/bin/ng.js serve --host 127.0.0.1 --port 4200 --proxy-config proxy.json) &
UI_PID=$!
echo 'Open http://127.0.0.1:4200 — API http://127.0.0.1:5080'
echo 'Press Ctrl-C to stop both services.'
wait "$API_PID" "$UI_PID"
