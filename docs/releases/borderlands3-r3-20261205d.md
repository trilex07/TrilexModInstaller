# Borderlands 3 VR 2026.12.05d: R3 hold = D-pad wheel, double-click = weapon wheel

Integration commit 0ab1028 (Steam DLL 3EDE6716…, Epic DLL 03984E76…, Epic layout audit
1539 PASS, ctest 138/138). Simulator trial-252: a 2.5 s R3 hold keeps the D-pad wheel
(no escalation), an R3 double-click (second press 256 ms after the first) opens the weapon
wheel in the same place, a tap closes it, a single tap opens nothing; L3 sprint, shoulder
swap and cheek guard unchanged; rollback hashes verified.

Published on release installer-1.1.6:
- `catalog.signed.json` and `catalog-1.1.45.signed.json`: canonical catalog 1.1.45 with
  `2026.12.05d-steam` / `-epic-preview` (no DLSS files), accepted by installer 1.1.5.
- `catalog-c2.signed.json`: catalog 1.1.46 with `2026.12.05d-dlss-*` (DLSS), read by 1.1.6+.
- Module zips `borderlands3-vr-{steam,epic}-20261205d.zip` and `-nodlss.zip`; each passed
  fixture install/verify/reinstall/repair/uninstall. INI profile unchanged.

Rollback: re-upload catalog-1.1.43.signed.json as catalog.signed.json and the 1.1.44 c2
catalog (`borderlands3-dlss-20261205/`), and delete catalog-1.1.45.signed.json.
