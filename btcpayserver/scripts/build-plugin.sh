#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
plugin_name="${1:-Minmo.BTCPayServer.Plugin}"
plugin_dir="$repo_root/btcpayserver/$plugin_name"
btcpay_dir="$repo_root/btcpayserver/submodules/btcpayserver"

if [[ ! -f "$btcpay_dir/BTCPayServer/BTCPayServer.csproj" ]]; then
  echo "BTCPay Server submodule is missing. Run:"
  echo "  btcpayserver/scripts/init-btcpay-submodule.sh"
  exit 1
fi

project="$plugin_dir/$plugin_name.csproj"

if [[ ! -f "$project" ]]; then
  echo "Plugin project not found: $project"
  exit 1
fi

dotnet restore "$project" -m:1 -p:NuGetAudit=false
dotnet build "$project" --no-restore -m:1 -p:NuGetAudit=false
