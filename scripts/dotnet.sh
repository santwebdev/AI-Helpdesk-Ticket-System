#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
export DOTNET_CLI_HOME="$ROOT/.tools/home"
export NUGET_PACKAGES="$ROOT/.tools/nuget"
export DOTNET_NOLOGO=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
if [ -x "$ROOT/.tools/dotnet/dotnet" ]; then
  export DOTNET_ROOT="$ROOT/.tools/dotnet"
  exec "$DOTNET_ROOT/dotnet" "$@"
fi
exec dotnet "$@"
