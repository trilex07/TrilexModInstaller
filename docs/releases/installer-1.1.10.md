# Installer 1.1.10: version in the window and self-update (2026-12-07)

The guided window shows the installer version in the top right corner and whether a newer release
exists. "Update now" asks for confirmation, downloads the new package, replaces the installer in
place and restarts it. Manual kits are not updated. Installers up to 1.1.9 have no such button and
must be downloaded by hand once.

Trust: the release asset `installer-update.signed.json` (publisher key, same envelope as the
catalogs) names the package, its size and SHA-256. The installer accepts only a version newer than
itself that matches the release tag, a download URL in this repository, and matching bytes. Files
are swapped by rename and restored if any step fails. Beside the EXE only files that already exist
(`catalog.signed.json`, `packages/vr-core.zip`, `SHA256SUMS.txt`, licences) are replaced.

**Every later release must carry `installer-update.signed.json`** (otherwise "Update now" fails and
points to the release page):

    Trilex.Installer.Tools sign-update installer-update.json <publisher key> installer-update.signed.json

with `{"schemaVersion":1,"version":"X.Y.Z","downloadUrl":".../releases/download/installer-X.Y.Z/TrilexModInstaller-win-x64.zip","downloadBytes":N,"sha256":"..."}`.

Catalogs unchanged: 1.1.65 / c2 1.1.66 / c3 1.1.67. Rollback: mark `installer-1.1.9` as Latest
(already updated installers stay on 1.1.10).
