# Installer 1.1.12: the game list receives catalog updates again (2026-12-07)

The guided window gave the online catalog check 3 seconds. The catalogs are about 1 MB per channel and
were downloaded one after another (about 3.7 s for four channels on the build machine), so the check was
cancelled and the window kept the catalog shipped with the installer. Channels are now downloaded
together, the limit is 20 s, and the cached envelope is the chosen catalog.

Affected: installers with several channels on slower connections. Their Maintenance window had no such
limit. Catalogs unchanged (1.1.65 / c2 1.1.66 / c3 1.1.67 / c4 1.1.68).

Checks: 123/123 tests; live refresh cached catalog 1.1.68; smoke tests; self-update from 1.1.11.
Rollback: mark `installer-1.1.11` as Latest.
