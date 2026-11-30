#!/usr/bin/env bash
# Explicit opt-in installation. Writes only to .tools, never to global tool locations.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SDK=10.0.404
case "$(uname -s)" in Darwin) OS=osx;; Linux) OS=linux;; *) echo 'Use the official .NET 10 SDK installer for this OS.'; exit 1;; esac
case "$(uname -m)" in arm64|aarch64) ARCH=arm64;; x86_64) ARCH=x64;; *) echo 'Unsupported architecture';exit 1;; esac
mkdir -p "$ROOT/.tools/dotnet"
if [ -x "$ROOT/.tools/dotnet/dotnet" ] && [ "$("$ROOT/.tools/dotnet/dotnet" --version)" = "$SDK" ]; then echo "Local SDK $SDK already installed";exit 0;fi
curl -fSL --retry 3 https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json -o "$ROOT/.tools/releases.json"
python3 - "$ROOT/.tools/releases.json" "$SDK" "$OS-$ARCH" "$ROOT/.tools/sdk-download.txt" <<'PY'
import json,sys
data=json.load(open(sys.argv[1]))
for release in data['releases']:
    for sdk in release.get('sdks',[release.get('sdk',{})]):
        if sdk.get('version')==sys.argv[2]:
            for f in sdk['files']:
                if f['rid']==sys.argv[3] and f['url'].endswith('.tar.gz'):
                    open(sys.argv[4],'w').write(f['url']+'\n'+f['hash']+'\n');sys.exit(0)
sys.exit('Pinned SDK not found in Microsoft release metadata')
PY
URL="$(sed -n '1p' "$ROOT/.tools/sdk-download.txt")"
curl -fSL --retry 3 "$URL" -o "$ROOT/.tools/sdk.tar.gz"
python3 - "$ROOT/.tools/sdk.tar.gz" "$ROOT/.tools/sdk-download.txt" <<'PY'
import hashlib,sys
h=hashlib.sha512()
with open(sys.argv[1],'rb') as f:
    for block in iter(lambda:f.read(1024*1024),b''):h.update(block)
assert h.hexdigest().lower()==open(sys.argv[2]).read().splitlines()[1].lower(),'SDK checksum mismatch'
print('Microsoft SDK SHA512 verified')
PY
tar -xzf "$ROOT/.tools/sdk.tar.gz" -C "$ROOT/.tools/dotnet"
bash "$ROOT/scripts/dotnet.sh" --info
