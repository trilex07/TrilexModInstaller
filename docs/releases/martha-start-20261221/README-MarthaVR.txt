Martha Is Dead VR  |  Steam 515960  |  Preview 0.1.1-20261221

Connect your headset before launching the game. Use Run the game in the
installer or set these Steam launch options and press Play.

-dx11 -nohmd -windowed -ResX=1280 -ResY=720

If Steam asks which version to start, you can pick either one. The mod
always runs the game in DirectX 11.

Subtitles and other on-screen text use the language chosen in the game
and appear in front of you in both eyes.

The mod starts its own OpenXR session. The startup window size does not
set the eye resolution. Keep mvr_openxr_loader.dll under its original
name. Do not mix other OpenXR injectors with this build.

For Quest 3, use VirtualDesktopXR at 72 Hz and set Synchronous Spacewarp
to Disabled under Streaming in Virtual Desktop. The profile uses OpenXR
resolution at 88% per axis, capped at 80% on direct VirtualDesktopXR.
DLAA covers the central 25% by default. The game supplies its NVIDIA
plugin. No frame generation is included. The PS VR2 path still needs
extended headset tests. Use SteamVR as your OpenXR runtime for PS VR2.

Hold both stick buttons for 0.75 seconds or press F9 to recenter.
Hold Triangle or Y to pause. Open VR Settings or Controls in the pause
menu to adjust movement, comfort, rotation and graphics.

The log is MID/Binaries/Win64/MarthaVR.log. User preferences in
%LOCALAPPDATA%/MarthaVR take precedence over profile defaults.
Remove the Steam launch options after uninstalling. A managed uninstall
restores the state before installation, including any previous manual mod.
