#!/usr/bin/env bash
set -euo pipefail
social_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
source "$social_root/scripts/dotnet-env.sh"
cd "$social_root"
"$social_dotnet" run --project FFXIVSocial.Tests -c Release
