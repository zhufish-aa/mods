#!/usr/bin/env bash
set -euo pipefail

TML_VERSION="${TML_VERSION:-v2026.10.3.1}"
BASE="${AFTERTIDES_BASE:-$HOME/.aftertides}"
REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# 1. Ensure .NET 8 SDK, curl, and unzip are installed
if ! command -v dotnet >/dev/null 2>&1 || ! dotnet --list-sdks 2>/dev/null | grep -q '^8\.'; then
  sudo DEBIAN_FRONTEND=noninteractive apt-get update -qq
  sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq dotnet-sdk-8.0 curl unzip
elif ! command -v unzip >/dev/null 2>&1 || ! command -v curl >/dev/null 2>&1; then
  sudo DEBIAN_FRONTEND=noninteractive apt-get update -qq
  sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq curl unzip
fi

# 2. Download and unpack tModLoader release idempotently
mkdir -p "$BASE/tml" "$BASE/lab/Mods" "$BASE/lab/Worlds" "$BASE/lab/Players" \
         "$BASE/lab/EmptyWorkshop" "$BASE/lab/ModConfigs" "$BASE/dotnet_home/nuget"

if [ ! -f "$BASE/tml/tModLoader.dll" ] || [ "$(cat "$BASE/tml/.version" 2>/dev/null || true)" != "$TML_VERSION" ]; then
  ZIP_PATH="$BASE/tModLoader-${TML_VERSION}.zip"
  if command -v gh >/dev/null 2>&1 && gh release download "$TML_VERSION" -R tModLoader/tModLoader -p tModLoader.zip -O "$ZIP_PATH" --clobber 2>/dev/null; then
    true
  else
    curl -fsSL "https://github.com/tModLoader/tModLoader/releases/download/${TML_VERSION}/tModLoader.zip" -o "$ZIP_PATH"
  fi
  unzip -q -o "$ZIP_PATH" -d "$BASE/tml"
  rm -f "$ZIP_PATH"
  printf '%s\n' "$TML_VERSION" > "$BASE/tml/.version"
fi

# 3. Write activate.sh and mod.sh helpers
cat > "$BASE/activate.sh" << EOF
export AFTERTIDES_BASE="${BASE}"
export TMLRoot="\${AFTERTIDES_BASE}/tml"
export DOTNET_CLI_HOME="\${AFTERTIDES_BASE}/dotnet_home"
export DOTNET_NOLOGO=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export NUGET_PACKAGES="\${AFTERTIDES_BASE}/dotnet_home/nuget"
export LD_LIBRARY_PATH="\${TMLRoot}/Libraries/Native/Linux:\${LD_LIBRARY_PATH:-}"
EOF

cat > "$BASE/mod.sh" << EOF
#!/usr/bin/env bash
set -euo pipefail
base=\${AFTERTIDES_BASE:-${BASE}}
source "\$base/activate.sh"
cmd=\${1:-build}
name=\${2:-Aftertides}
repo=\${3:-${REPO_ROOT}}
save="\$base/lab"
mkdir -p "\$save"/{Mods,Worlds,Players,EmptyWorkshop,ModConfigs} "\$DOTNET_CLI_HOME" "\$NUGET_PACKAGES"
case "\$cmd" in
  build)
    (cd "\$TMLRoot" && dotnet tModLoader.dll -server -nosteam \\
      -tmlsavedirectory "\$save" \\
      -steamworkshopfolder "\$save/EmptyWorkshop" \\
      -modpath "\$save/Mods" \\
      -build "\$repo/\$name")
    ;;
  check)
    test -s "\$save/Mods/\$name.tmod"
    ls -lh "\$save/Mods/\$name.tmod"
    ;;
  *)
    echo "Usage: mod.sh [build|check] [ModName] [RepoPath]" >&2
    exit 1
    ;;
esac
EOF
chmod +x "$BASE/activate.sh" "$BASE/mod.sh"

# 4. Persist shell exports idempotently for non-interactive shells
if [ -f "$HOME/.bashrc" ]; then
  sed -i '/case \$- in/,/esac/d' "$HOME/.bashrc" 2>/dev/null || true
  LINE_ACT="source ${BASE}/activate.sh 2>/dev/null || true"
  LINE_PATH="export PATH=\"${BASE}:\$PATH\""
  grep -qxF "$LINE_ACT" "$HOME/.bashrc" || echo "$LINE_ACT" >> "$HOME/.bashrc"
  grep -qxF "$LINE_PATH" "$HOME/.bashrc" || echo "$LINE_PATH" >> "$HOME/.bashrc"
fi

echo "tModLoader ${TML_VERSION} ready at ${BASE}/tml"
