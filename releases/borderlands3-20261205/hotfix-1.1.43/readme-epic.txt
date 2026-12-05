# Borderlands 3 VR for Epic Games Store (preview)

1. In Borderlands 3, select DirectX 12 under graphics settings (recommended,
   this is the tested setup). Restart once to save it, then close the game.
   DirectX 11 still starts, but the new presenter and DLSS path were tested
   on DirectX 12 only.
2. In Trilex Mod Installer, select **Borderlands 3 VR** and install to the
   detected Epic folder (or browse to it).
3. Start SteamVR and launch Borderlands 3 from the Epic launcher. If it opens in SteamVR
   cinema, try the launch options `-dx12 -emulatestereo`.

Hold L3+R3 to recenter. VR Settings > Controls has three pages: on foot,
menus and support, and hand gestures.

Both wheels are on R3: hold R3 for the D-pad wheel, keep holding (about
1 s) for the weapon wheel, tap R3 to close it. L3 is sprint only. Reach
behind your right shoulder to switch weapons (no button). Grenades: hand on
the belt marker, hold L1, swing forward and release.

Manual reloading (VR Settings > Comfort) is on by default: Square ejects the
magazine, take a fresh one from the hip pouch marker with L1 and push it into
the mag well. The game has a huge number of weapons and manual reloading
still needs more testing. If a weapon misbehaves, switch Manual reload off.

The installer's PSVR2 Toolkit setup enables optional gaze and Sense trigger
features on supported hardware. Frame Generation can be enabled in VR
Settings. Restore or uninstall from Trilex Mod Installer.

SteamVR is the VR runtime for the Epic copy too. This Epic build uses the same
features as the Steam release, with its native addresses re-mapped and checked
against the Epic executable. It has not been tested in a headset on Epic yet;
any feature that cannot verify the Epic executable switches itself off.
