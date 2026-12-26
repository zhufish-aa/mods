#!/usr/bin/env bash
# Rebuild the clips and site on the Aftertides Linux cloud environment.
set -euo pipefail
cd "$(dirname "$0")"
base=/workspace/.aftertides
bash "$base/mod.sh" build
bash "$base/mod.sh" check
python3 viewer/build.py
bash capture.sh bosses,weapons full
python3 publish.py --offline
