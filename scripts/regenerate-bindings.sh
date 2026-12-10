#!/usr/bin/env bash
# Regenerates src/Vela/Bindings from a live BitCraft module's schema, then builds and tests.
# Usage: scripts/regenerate-bindings.sh [module] [--no-build]   (module defaults to idc-7)
# See README.md, "Regenerating the SpacetimeDB bindings".
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
SERVER="https://bitcraft-release.spacetimedb.com"

# The CLI must be the client SDK's version (SDK_VERSION in setup-sdk.sh).
CLI_VERSION="2.10.0"
CLI_ASSET="spacetime-x86_64-unknown-linux-gnu.tar.gz"
CLI_SHA256="2188099ab1dde4a9a0ca88334fb10440eb9509bdcae93b4ef1147c7a66c8e702"

MODULE="idc-7"
BUILD=1
for arg in "$@"; do
  case "$arg" in
    --no-build) BUILD=0 ;;
    -*) echo "unknown option: $arg" >&2; exit 2 ;;
    *) MODULE="$arg" ;;
  esac
done

sdk_version="$(sed -n 's/^SDK_VERSION="v\(.*\)"$/\1/p' "$REPO_ROOT/scripts/setup-sdk.sh")"
if [[ "$sdk_version" != "$CLI_VERSION" ]]; then
  echo "setup-sdk.sh pins SDK $sdk_version but this script pins CLI $CLI_VERSION: update both together." >&2
  exit 1
fi

# The CLI: $SPACETIME_CLI if set, else the release binary, downloaded once and cached.
if [[ -n "${SPACETIME_CLI:-}" ]]; then
  cli="$SPACETIME_CLI"
else
  cache="${XDG_CACHE_HOME:-$HOME/.cache}/vela/spacetime-$CLI_VERSION"
  cli="$cache/spacetimedb-cli"
  if [[ ! -x "$cli" ]]; then
    if [[ "$(uname -sm)" != "Linux x86_64" ]]; then
      echo "No pinned CLI download for $(uname -sm): set SPACETIME_CLI to a spacetime $CLI_VERSION binary." >&2
      exit 1
    fi
    echo "Downloading spacetime CLI $CLI_VERSION..."
    mkdir -p "$cache"
    curl -fsSL -o "$cache/$CLI_ASSET" \
      "https://github.com/clockworklabs/SpacetimeDB/releases/download/v$CLI_VERSION/$CLI_ASSET"
    echo "$CLI_SHA256  $cache/$CLI_ASSET" | sha256sum -c --quiet
    tar -xzf "$cache/$CLI_ASSET" -C "$cache" spacetimedb-cli
    rm "$cache/$CLI_ASSET"
  fi
fi
if ! "$cli" --version | grep -q "tool version $CLI_VERSION;"; then
  echo "$cli is not spacetime $CLI_VERSION:" >&2
  "$cli" --version >&2
  exit 1
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Fetching $MODULE's schema..."
curl -fsS "$SERVER/v1/database/$MODULE/schema?version=10" | jq '{V10: .}' > "$work/module-def.json"

echo "Generating bindings..."
# The CLI checks for a module directory even with --module-def (a hidden option).
# -y lets it delete files for tables and types the module no longer has.
mkdir "$work/spacetimedb"
(cd "$work" && "$cli" generate --lang csharp --module-def module-def.json \
  --out-dir "$REPO_ROOT/src/Vela/Bindings" -y)

cd "$REPO_ROOT"
git add -N src/Vela/Bindings
if git diff --quiet -- src/Vela/Bindings; then
  echo "No changes: the bindings already match $MODULE's schema."
else
  echo "Changed bindings:"
  git diff --stat -- src/Vela/Bindings | cat
fi

if [[ "$BUILD" == 1 ]]; then
  if [[ ! -f src/SpacetimeDB.ClientSDK/SpacetimeDB.ClientSDK.csproj ]]; then
    echo "The SDK submodule isn't set up: run scripts/setup-sdk.sh, then build and test." >&2
    exit 1
  fi
  dotnet build vela.sln -m:4
  dotnet test src/Vela.Tests --no-build
fi
