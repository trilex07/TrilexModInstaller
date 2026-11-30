# Darkness II VR: Present watchdog (installer 1.1.5, catalog 1.1.36)

Runtime from Darkness2VR commit `19a1fc7f`. The player stayed flat on 1.1.34: one native Present reached the observer, then none, so XR never initialized. An EndScene watchdog now re-observes or routes swapchain slot 3 to the observer.
Verified on the Steam install with the simulator runtime and the lab knob TestPresentBypass=1: hook bypassed, watchdog routed, `XR session running`. The Steam files were restored by hash. Not tested on the player's EXE or a headset.

- Runtime DLL `1FC85FC9FA01D61D00E7D731E1753892685F8B5ED836FDE90E18C5964622D6B9`
- Core archive `F8B564CA3F679F539BD4744B8928D2854B5D76E855D0B83210E7EF41003B7FAD`
- Signed catalog 1.1.36 `1279569575269921FEED5971516D4BF58F3737B6661A2ACE1C6B61AFC7ECF169` (base 1.1.35 `2F48A8E7…`)
- Portable bundle `77DBA621A89668CBD36ECC8783DFD879924A5C12C03A4F072072526C3CA5B674` (base live canonical `4A6C7121…`)

All published assets were downloaded again and match. Rollback: re-upload catalog-1.1.35 as catalog.signed.json and the 4A6C7121 bundle as TrilexModInstaller-win-x64.zip.
