# Borderlands 3 VR for Steam and Epic Games Store

1. Choose DirectX 11 or DirectX 12 in the game's graphics settings. Remove
   any conflicting launch option, restart once to save the change and exit.
2. In Trilex Mod Installer, select **Borderlands 3 VR**. Use the detected
   Steam or Epic folder, or browse to the folder for the store you own.
   The installer checks the executable and selects its matching module.
3. Start SteamVR and launch Borderlands 3 from your store's launcher.
   If the game opens in SteamVR cinema, try the launch options
   `-dx11 -emulatestereo` or `-dx12 -emulatestereo` to match your selection.

## Updating to 2026.12.18

In Trilex Mod Installer 1.1.14, refresh the catalog and update Borderlands 3 VR
for your store. The [release notes](releases/bl3-20261218.md) cover the
currency, inventory and wrist HUD changes.

To follow SteamVR resolution on PSVR2, use **VR Settings → Graphics →
Resolution → Auto (100%)**. Restart the game and check **Active now** on the
same page. Auto uses the active OpenXR runtime's recommended size. If you
select a specific pixel width, the mod keeps that width instead. The
2026.12.18 profile used 2750 px per eye. The 2026.12.18b profile switches
that managed default to Auto. An edited width that differs from the previous
managed value is preserved. If you manually chose exactly 2750, reselect it
after updating.

On supported NVIDIA hardware with the DLSS package, select **DLAA** under
**VR Settings → Graphics**. Switch on **DLAA Foveation**, pick the area per
eye (20–60%) and restart. Without valid gaze data the area stays centered.
On DX12, variable rate shading requires Tier 2 with 16-pixel tiles. It can run
independently of DLAA foveation and frame generation.

Hold L3+R3 to recenter. The installer's PSVR2 Toolkit setup enables optional
gaze and Sense trigger features on supported hardware. Frame Generation can be
enabled in VR Settings. Restore or uninstall from Trilex Mod Installer.

Two-player LAN tests on Steam covered joining, combat, revives, reconnecting
and Iron Bear's rear turret. The Epic module is a preview. Its native build
and installer checks do not establish gameplay, headset or co-op acceptance.
