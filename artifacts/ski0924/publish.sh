#!/bin/bash
# Approved by the user on 2 Jan 2027 (with the online beta shortcut). publish.sh game, then publish.sh installers, then the update channel by hand.
set -euo pipefail
R=trilex07/TrilexModInstaller; W=/d/projekty/installer-ski-0921; P=/d/skoki-robocze/wydanie-0924; U=$W/artifacts/ski0924/up
check(){ # tag, folder: every uploaded file has the local SHA-256
  gh release view "$1" -R $R --json assets -q '.assets[]|[.name,.digest]|@tsv' | tr -d '\r' | while IFS=$'\t' read -r n d; do
    [ "sha256:$(sha256sum "$2/$n" | cut -c1-64)" = "$d" ] || { echo "MISMATCH $n"; exit 1; }; done; echo "checked $1"; }
LATEST=installer-1.1.38
[ "$(gh api repos/$R/branches/ski-tx-feed -q .commit.sha | tr -d '\r')" = 3743eb4515ef6505aaa84f3e7c714d04ea7799a0 ] || { echo "Feed changed"; exit 1; }
cd $W; [ -z "$(git status --porcelain -uno)" ] || { echo "Uncommitted changes"; exit 1; }
git push origin claude/ski-tx-0924; C=$(git rev-parse HEAD)
case "$1" in
game)
  gh release create ski-tx-9.2.4 -R $R --draft --latest=false --target $C -t "Ski Jumping TX 0.9.2.4" -F docs/releases/ski-tx-0924.md $P/Packages/*.zip $P/Packages/*.sha256 $P/Packages/*.txp
  check ski-tx-9.2.4 $P/Packages; gh release edit ski-tx-9.2.4 -R $R --draft=false --latest=false; echo GAME OK;;
installers)
  [ "$(gh release view -R $R --json tagName -q .tagName | tr -d '\r')" = "$LATEST" ] || { echo "Latest changed: rebuild on top of it first"; exit 1; }
  gh release create installer-1.1.39 -R $R --draft --target $C -t "Trilex Mod Installer 1.1.39 | Ski Jumping TX 0.9.2.4" -F docs/releases/installer-1.1.39.md $U/*
  check installer-1.1.39 $U
  [ "$(gh release view -R $R --json tagName -q .tagName | tr -d '\r')" = "$LATEST" ] || { echo "Latest changed during the upload: 1.1.39 stays a draft"; exit 1; }
  gh release edit installer-1.1.39 -R $R --draft=false --latest; echo INSTALLERS OK;;
*) echo "game or installers"; exit 1;;
esac
