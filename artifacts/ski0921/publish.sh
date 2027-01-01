#!/bin/bash
# Run ONLY after the user has said their own test of 0.9.2.2 went well. Order: game -> installers -> update channel.
set -euo pipefail
R=trilex07/TrilexModInstaller; W=/d/projekty/installer-ski-0921; P=/d/skijumping/Builds/TX-450/QA/V100/Wydanie0922; U=$W/artifacts/ski0921/up
check(){ # tag, folder: every uploaded file has the local SHA-256
  gh release view "$1" -R $R --json assets -q '.assets[]|[.name,.digest]|@tsv' | tr -d '\r' | while IFS=$'\t' read -r n d; do
    [ "sha256:$(sha256sum "$2/$n" | cut -c1-64)" = "$d" ] || { echo "MISMATCH $n"; exit 1; }; done; echo "checked $1"; }
[ "$(gh release view -R $R --json tagName -q .tagName | tr -d '\r')" = installer-1.1.36-kf3-20270101 ] || { echo "Latest changed: rebuild on top of it first"; exit 1; }
[ "$(gh api repos/$R/branches/ski-tx-feed -q .commit.sha | tr -d '\r')" = 8a561a4e220502b58db879dce3714edce61d93a4 ] || { echo "Feed changed"; exit 1; }
cd $W; git push origin claude/ski-tx-0921; C=$(git rev-parse HEAD)
gh release create ski-tx-9.2.2 -R $R --draft --latest=false --target $C -t "Ski Jumping TX 0.9.2.2" -F docs/releases/ski-tx-0922.md $P/Packages/*.zip $P/Packages/*.sha256 $P/Packages/*.txp
check ski-tx-9.2.2 $P/Packages; gh release edit ski-tx-9.2.2 -R $R --draft=false --latest=false
gh release create installer-1.1.37 -R $R --draft --target $C -t "Trilex Mod Installer 1.1.37 | Ski Jumping TX 0.9.2.2" -F docs/releases/installer-1.1.37.md $U/*
check installer-1.1.37 $U; gh release edit installer-1.1.37 -R $R --draft=false --latest
echo "Now: SKITX_TEST_REMOTE=1 fresh install from GitHub, then push feed/v1.txt to ski-tx-feed"
