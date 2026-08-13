#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
btcpay_dir="$repo_root/btcpayserver/submodules/btcpayserver"
compose_dir="$btcpay_dir/BTCPayServer.Tests"
plugin_names=(
  "Minmo.BTCPayServer.Plugin"
  "Minmo.BTCPayServer.ApiKeyLockdown.Plugin"
)
plugin_dlls=()
compose_project="${BTCPAY_DEV_COMPOSE_PROJECT:-btcpayservertests}"

if [[ ! -f "$btcpay_dir/BTCPayServer/BTCPayServer.csproj" ]]; then
  echo "BTCPay Server submodule is missing. Run:"
  echo "  btcpayserver/scripts/init-btcpay-submodule.sh"
  exit 1
fi

if [[ "${SKIP_PLUGIN_BUILD:-false}" != "true" ]]; then
  for plugin_name in "${plugin_names[@]}"; do
    "$repo_root/btcpayserver/scripts/build-plugin.sh" "$plugin_name"
  done
fi

for plugin_name in "${plugin_names[@]}"; do
  plugin_dll="$repo_root/btcpayserver/$plugin_name/bin/Debug/net10.0/$plugin_name.dll"
  if [[ ! -f "$plugin_dll" ]]; then
    echo "Plugin DLL is missing:"
    echo "  $plugin_dll"
    echo "Run without SKIP_PLUGIN_BUILD=true, or build the plugin first."
    exit 1
  fi
  plugin_dlls+=("$plugin_dll")
done

debug_plugins="$(IFS=';'; echo "${plugin_dlls[*]}")"

# Keep any shell or launch-profile bitcoin backend settings out of this run.
unset BTCPAY_BTCEXPLORERURL
unset BTCPAY_BTCLIGHTNING
unset BTCPAY_BTCEXTERNALLNDREST
unset BTCPAY_BTCEXTERNALLNDSEEDBACKUP
unset BTCPAY_BTCEXTERNALSPARK
unset BTCPAY_BTCEXTERNALCHARGE
unset BTCPAY_BTCEXTERNALRTL
unset BTCPAY_BTCEXTERNALTHUNDERHUB
unset BTCPAY_BTCEXTERNALTORQ
unset BTCPAY_EXPLORERPOSTGRES

postgres="${BTCPAY_POSTGRES:-User ID=postgres;Include Error Detail=true;Host=127.0.0.1;Port=39372;Database=btcpayserver}"
port="${BTCPAY_PORT:-23002}"
database="btcpayserver"

IFS=';' read -ra postgres_parts <<< "$postgres"
for part in "${postgres_parts[@]}"; do
  key="${part%%=*}"
  value="${part#*=}"
  key="${key//[[:space:]]/}"
  value="${value//[[:space:]]/}"
  if [[ "${key,,}" == "database" && -n "$value" ]]; then
    database="$value"
    break
  fi
done

if [[ "${SKIP_POSTGRES:-false}" != "true" ]]; then
  if [[ ! "$database" =~ ^[A-Za-z0-9_]+$ ]]; then
    echo "Database name must contain only letters, numbers, and underscores for automatic setup: $database"
    echo "Create the database yourself, then rerun with SKIP_POSTGRES=true."
    exit 1
  fi

  if docker compose version >/dev/null 2>&1; then
    compose=(docker compose)
  elif command -v docker-compose >/dev/null 2>&1; then
    compose=(docker-compose)
  else
    echo "Docker Compose is required to start the local Postgres service."
    echo "Install Docker Compose, start Postgres yourself, or rerun with SKIP_POSTGRES=true and BTCPAY_POSTGRES set."
    exit 1
  fi

  echo "Starting local Postgres only; bitcoin backend services are not started."
  echo "  Compose project: $compose_project"
  echo "  Postgres volume: ${compose_project}_postgres_test_datadir"
  (
    cd "$compose_dir"
    COMPOSE_PROJECT_NAME="$compose_project" \
      "${compose[@]}" up -d postgres

    echo "Waiting for Postgres on 127.0.0.1:39372..."
    for _ in {1..60}; do
      if COMPOSE_PROJECT_NAME="$compose_project" \
        "${compose[@]}" exec -T postgres pg_isready -U postgres >/dev/null 2>&1; then
        break
      fi
      sleep 1
    done

    if ! COMPOSE_PROJECT_NAME="$compose_project" \
      "${compose[@]}" exec -T postgres pg_isready -U postgres >/dev/null 2>&1; then
      echo "Postgres did not become ready in time."
      exit 1
    fi

    if ! COMPOSE_PROJECT_NAME="$compose_project" \
      "${compose[@]}" exec -T postgres psql -U postgres -tAc "SELECT 1 FROM pg_database WHERE datname = '$database'" \
      | grep -q 1; then
      COMPOSE_PROJECT_NAME="$compose_project" \
        "${compose[@]}" exec -T postgres createdb -U postgres "$database"
    fi
  )
fi

btcpay_project="$btcpay_dir/BTCPayServer/BTCPayServer.csproj"
dotnet restore "$btcpay_project" -m:1 -p:NuGetAudit=false
dotnet build "$btcpay_project" --no-restore -m:1 -p:NuGetAudit=false

echo "Starting BTCPay Server in Debug mode"
echo "  URL: http://127.0.0.1:$port"
echo "  Network: mainnet"
echo "  Chains: btc"
echo "  Plugins:"
for plugin_dll in "${plugin_dlls[@]}"; do
  echo "    $plugin_dll"
done
echo "  Bitcoin backend: not started by this script; BTCPAY_BTCEXPLORERURL is unset"
echo "  Postgres: ${postgres}"

cd "$btcpay_dir"
env \
  ASPNETCORE_ENVIRONMENT="${ASPNETCORE_ENVIRONMENT:-Development}" \
  BTCPAY_NETWORK=mainnet \
  BTCPAY_CHAINS=btc \
  BTCPAY_POSTGRES="$postgres" \
  BTCPAY_DEBUG_PLUGINS="$debug_plugins" \
  BTCPAY_LAUNCHSETTINGS=false \
  BTCPAY_PORT="$port" \
  BTCPAY_VERBOSE="${BTCPAY_VERBOSE:-true}" \
  BTCPAY_UPDATEURL="${BTCPAY_UPDATEURL:-}" \
  BTCPAY_RECOMMENDED-PLUGINS="${BTCPAY_RECOMMENDED_PLUGINS:-}" \
  "BTCPAY_ALLOW-ADMIN-REGISTRATION=${BTCPAY_ALLOW_ADMIN_REGISTRATION:-true}" \
  "BTCPAY_DISABLE-REGISTRATION=${BTCPAY_DISABLE_REGISTRATION:-false}" \
  dotnet run --project "$btcpay_project" -c Debug --no-launch-profile --no-build
