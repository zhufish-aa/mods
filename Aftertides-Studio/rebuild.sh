#!/usr/bin/env bash
# Rebuild the clips and site on the Aftertides Linux cloud environment.
set -euo pipefail
cd "$(dirname "$0")"
base=/workspace/.aftertides
bash "$base/mod.sh" build
bash "$base/mod.sh" check
python3 viewer/build.py
# Keep the multiple 60 Hz takes and attack timings imported by Stormtide.
bash capture.sh weapons,b15,b16,b17,b18,b19,b20,b21 full
python3 ../Tools/Stormtide/album.py
python3 publish.py --offline
