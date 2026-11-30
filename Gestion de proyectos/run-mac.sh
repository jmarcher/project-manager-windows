#!/usr/bin/env bash
# Build and run the Avalonia (.NET) port of the app on macOS. SQL Server runs in Docker.
set -euo pipefail
cd "$(dirname "$0")"
export DOTNET_ROOT="${DOTNET_ROOT:-/opt/homebrew/opt/dotnet/libexec}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
docker compose up -d
exec dotnet run --project Mac/InterfazAvalonia/InterfazAvalonia.csproj
