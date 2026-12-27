---
name: tml-linux-build
description: Build and verify Aftertides and SoundingLab tModLoader mods on Linux using the preinstalled tModLoader v2026.10.3.1 toolchain and headless server checks.
---
# Linux tModLoader Build & Verification

This repository's `.agents/environment.json` runs `.agents/setup-tml.sh`, installing **tModLoader `v2026.10.3.1`** and helper scripts under `${AFTERTIDES_BASE:-$HOME/.aftertides}`.

## Building Mods on Linux

On Windows, use `BuildMod.ps1`. On Linux cloud environments, use `mod.sh`:

```bash
# Build and package Aftertides.tmod
mod.sh build Aftertides
mod.sh check Aftertides

# Build and package SoundingLab.tmod (QA companion mod)
mod.sh build SoundingLab
mod.sh check SoundingLab
```

Compiled `.tmod` artifacts are written to `${AFTERTIDES_BASE:-$HOME/.aftertides}/lab/Mods/`.

## Notes

- `Aftertides/Aftertides.csproj` reads `$(TMLRoot)` automatically; `activate.sh` exports `TMLRoot="$AFTERTIDES_BASE/tml"` so no edits to `.csproj` are required on Linux.
- tModLoader's `-build` pass may auto-reformat untouched `.hjson` localization files (for example `Aftertides/Localization/Othersea/*.hjson`); inspect `git status` after building and restore unrelated formatting diffs before committing.
- For headless runtime verification, launch `dotnet tModLoader.dll -server -nosteam` from `$TMLRoot` with an isolated `-tmlsavedirectory` and `-modpath`.
