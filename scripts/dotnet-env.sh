#!/usr/bin/env bash
set -euo pipefail

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1

if command -v dotnet >/dev/null 2>&1; then
    social_dotnet="$(command -v dotnet)"
elif [[ -x "$HOME/.local/share/ffxivsocial/dotnet/dotnet" ]]; then
    social_dotnet="$HOME/.local/share/ffxivsocial/dotnet/dotnet"
else
    echo 'Instale o .NET SDK 10 antes de compilar. Veja README.md.' >&2
    exit 1
fi
