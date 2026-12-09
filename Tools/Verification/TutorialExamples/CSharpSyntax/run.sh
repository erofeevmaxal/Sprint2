#!/usr/bin/env bash
set -euo pipefail

syntax_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
syntax_repo="$(git -C "$syntax_dir" rev-parse --show-toplevel)"
mkdir -p "$syntax_dir/Artifacts"
export DOTNET_CLI_HOME="$syntax_dir/Artifacts/dotnet-home"
export NUGET_PACKAGES="$syntax_dir/Artifacts/packages"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_GENERATE_ASPNET_CERTIFICATE=false
export DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true

dotnet restore "$syntax_dir/SyntaxChecks.csproj" --configfile "$syntax_dir/NuGet.Config" --verbosity quiet
dotnet run --no-restore --project "$syntax_dir/SyntaxChecks.csproj" -- "$syntax_repo" 2>&1 \
  | tee "$syntax_dir/Artifacts/syntax-report.txt"
