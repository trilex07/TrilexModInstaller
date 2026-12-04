# Singularity VR Centurion pickup, December 4, 2026

Trilex Mod Installer 1.1.5 now uses signed catalog 1.1.40. Singularity
VR Core `v14-20261204-centurion` includes the foreground mesh recognition
fix from SingularityVR commit `11e2c89c`. With the player's INI, the
simulator recognized the Centurion on the first pickup in two runs.
Two physical gesture reloads completed with one pair of hands visible in
the inspected stereo frames. The original stock reload sequence is
pending a separate check.

- DLL SHA-256 `69855D1622B1C07DFBA2F67E82F82E90C25BCF160DBEBF8522EF56C4991C8AE4`.
- `singularity-vr-core-20261204-centurion.zip`, 1,123,900 bytes, SHA-256
  `F09A9A57F694ADEAF8E81982DADD905147160646E79CEF61E3E4BA95FC063D33`.
- Canonical and versioned signed catalog SHA-256
  `6BA4CD7BF0CDA3C7E552FE94583C81B6395D3FD783F2B2EDDC76BE2891F0879F`.
- Canonical and versioned installer ZIP, 190,135,021 bytes, SHA-256
  `48FEBE197D3C1C0EC3B202E03DF548CC047AD99DBA5F0C24F0AF7A6167F0B6F7`.

The archive changes only the Singularity DLL. All other entries match the
previous signed archive. The signed catalog changes only Singularity VR Core
and the catalog version. The canonical ZIP uses the published 1.1.5
executable plus the signed catalog and Singularity Core alongside it.
Other packages can still be downloaded by the installer.

The package passed install, verify, reinstall, repair and uninstall in an
isolated fixture. Verified the public download through the installer downloader,
both catalog signatures against the pinned publisher key, the public latest
ZIP by SHA-256 and 8/8 WPF render cases from the new ZIP. The broad offline
guided smoke reached the new catalog and stopped at the uncached Borderlands 3
module, which the standard online ZIP does not carry.

[Installer download](https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip)
