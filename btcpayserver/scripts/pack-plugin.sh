#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
plugin_name="${1:-Minmo.BTCPayServer.Plugin}"
plugin_dir="$repo_root/btcpayserver/$plugin_name"
btcpay_dir="$repo_root/btcpayserver/submodules/btcpayserver"

if [[ ! -f "$btcpay_dir/BTCPayServer.PluginPacker/BTCPayServer.PluginPacker.csproj" ]]; then
  echo "BTCPay Server submodule is missing. Run:"
  echo "  btcpayserver/scripts/init-btcpay-submodule.sh"
  exit 1
fi

"$repo_root/btcpayserver/scripts/build-plugin.sh" "$plugin_name"

packer_project="$btcpay_dir/BTCPayServer.PluginPacker/BTCPayServer.PluginPacker.csproj"
dotnet restore "$packer_project" -m:1 -p:NuGetAudit=false
dotnet build "$packer_project" --no-restore -m:1 -p:NuGetAudit=false

cd "$plugin_dir"
dotnet run --project "$packer_project" --no-build -- \
  bin/Debug/net10.0 \
  "$plugin_name" \
  ./artifacts

shopt -s globstar nullglob
packages=("$plugin_dir"/artifacts/"$plugin_name"/**/"$plugin_name".btcpay)
newest_package=""
for package in "${packages[@]}"; do
  if [[ -z "$newest_package" || "$package" -nt "$newest_package" ]]; then
    newest_package="$package"
  fi
done

echo "Packaged plugin:"
if [[ -z "$newest_package" ]]; then
  echo "  No .btcpay package found under $plugin_dir/artifacts"
else
  echo "  $newest_package"
fi
