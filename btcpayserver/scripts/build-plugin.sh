#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
plugin_dir="$repo_root/btcpayserver/Minmo.BTCPayServer.Plugin"
btcpay_dir="$repo_root/btcpayserver/submodules/btcpayserver"

if [[ ! -f "$btcpay_dir/BTCPayServer/BTCPayServer.csproj" ]]; then
  echo "BTCPay Server submodule is missing. Run:"
  echo "  btcpayserver/scripts/init-btcpay-submodule.sh"
  exit 1
fi

project="$plugin_dir/Minmo.BTCPayServer.Plugin.csproj"

dotnet restore "$project" -m:1 -p:NuGetAudit=false
dotnet build "$project" --no-restore -m:1 -p:NuGetAudit=false
