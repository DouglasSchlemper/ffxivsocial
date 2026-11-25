#!/usr/bin/env bash
set -euo pipefail
social_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
source "$social_root/scripts/dotnet-env.sh"
cd "$social_root"
"$social_dotnet" build FFXIVSocial/FFXIVSocial.csproj -c Release -p:RestoreLockedMode=true
python3 - <<'PY'
import json
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

output = Path('FFXIVSocial/bin/Release')
version = json.loads((output / 'FFXIVSocial.json').read_text())['AssemblyVersion']
artifact = Path('artifacts') / f'FFXIVSocial-{version}.zip'
artifact.parent.mkdir(exist_ok=True)
with ZipFile(artifact, 'w', ZIP_DEFLATED) as package:
    for name in ['FFXIVSocial.dll', 'FFXIVSocial.json', 'FFXIVSocial.deps.json']:
        package.write(output / name, name)
print(f'Pacote pronto: {artifact.resolve()}')
PY
