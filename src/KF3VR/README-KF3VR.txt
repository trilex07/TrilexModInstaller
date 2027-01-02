Killing Floor 3 VR  |  Steam 1430190, build 27276566  |  Preview

READ THIS FIRST
- Offline solo only. The mod runs without the game's anti-cheat. It switches
  itself off, and the game closes, as soon as the game connects to a server.
- To play online, start the game from Steam as usual. That start has nothing
  to do with the mod, and no file of the game is changed.
- The game's license does not allow mods. You use this at your own risk,
  including the risk for your account. The mod does not hide from the
  anti-cheat and does not work while it is active.
- Not made or supported by Tripwire Interactive.

START
1. Start Steam. Close web browsers: a page in them can make the picture stop.
2. Connect the headset:
   Quest 3  through Virtual Desktop, or through SteamVR.
   PS VR2   switch it on with both controllers and start SteamVR.
3. Use "Run the game" in the Trilex Mod Installer, or Play-KF3VR.cmd in this
   folder. You can make a desktop shortcut to that file.
A window opens and says which headset it has found. If none is there yet, it
waits for up to three minutes. Keep the window open while you play.
Look straight ahead for a second after you put the headset on.

Sometimes, about once in ten starts, the game stays on "loading profile data".
The window notices that after 40 seconds and starts the game again by itself.

CONTROLS (Quest 3, in brackets PS VR2)
Hold the right grip: a card with all the buttons appears at your hand.
Both grips + Menu (L1 + R1 + Options)   VR settings
Menu (Options)                          menu of the game
Left stick                              walk, pressed: sprint
Right stick                             turn, up: knife, down: trader
Both sticks pressed                     look straight ahead again
Right trigger                           fire. Raise the gun to your eye to aim
Left trigger                            grenade with one gun in your hands,
                                        left gun with two guns, block with a
                                        blade
A (Cross)                               jump
B (Circle)                              next weapon, held: knife
X (Square)                              magazine out, use. Twice: whole reload.
                                        Held: heal
Y (Triangle)                            dash, held: crouch unless reserved for Menu
Right grip + B (R1 + Circle)            grenade, with every weapon
Right grip + left trigger (R1 + L2)     gadget of your class, in any order
Right grip + right stick down           gadget even when the trigger is busy
Right grip + Y (R1 + Triangle)          flashlight
Right grip + A (R1 + Cross)             fire mode
Right grip + left stick pressed         sprint
Right grip + Menu (R1 + Options)        missions
Left or right grip in a menu            page before or after, with a short press
The game shows the buttons of your own headset. Left-handed mode swaps the grips
and the triggers.

WITH YOUR HANDS
Reload     the hints at the gun show each step. Take the new magazine at your
           belt. Without gestures: press X twice
Two hands  hold the front of the gun with the grip of your left hand
Grenade    grip at the buckle of your belt, swing and let go
Heal       grip at the middle of your chest, then touch your other hand
Knife      right grip at the left side of your chest. Swing to hit
Light      squeeze the grip of your free hand beside your head
Mission    turn the palm of your left hand up to see the wave and the mission
Left-handed mode, turning, height, comfort and picture are in the VR settings.
The page Image there shows the frames per second and says what to turn down when
the game is too slow for your headset.
The chat of the game is hidden in the headset, because the mod is solo only.

PLAYING SOLO (VR settings > Solo)
Solo health     100 to 300 percent of the normal health. Starts at 100 percent,
                which is the game's own
AI team mates   none, one, two or three soldiers who fight beside you in every
                wave and help you up. Starts at none
Solo progress   The mod asks once, in the main menu. You can change it here.
                The mod keeps each kind apart, on this PC only. It never writes
                to your game account or to the saves of the game.
  Like the game materials, weapon parts, class levels and skills by the rules
                of the game. You start from zero and earn them in missions
  Simple        levels and parts of the mod. They improve the damage, spread
                and bash of the gun in your hand
  No progress   nothing is counted and no gun is changed

Know before you use them: team mates act on your own account. When one of them
helps you up, Steam unlocks the achievement "Designated Revivor". Others may be
possible, we have not tested that. Solo missions count in the game's own
statistics, and so does the extra damage of levels, parts and upgrades, also
without team mates. "No progress" turns that extra damage off.

Automatic reload (VR settings > Hands) reloads an empty gun by itself while you
keep moving. It starts at no.

THE START WINDOW CAN DO MORE
Launch-KF3VR.ps1 -CheckOnly          checks the files and the headset only
Launch-KF3VR.ps1 -Headset quest3     uses the settings for Quest 3
Launch-KF3VR.ps1 -Headset psvr2      uses the settings for PS VR2
Play-KF3VR.cmd -Clarity              uses a separate picture profile

Both launch modes spread periodic settings checks over multiple frames and
reduce CPU work when finding nearby lights. Normal launch keeps your profile.

Clarity starts with your normal controls. It uses 54% render scale on Quest 3
and 34% with a wider high-quality region on PS VR2. Both use 15% sharpening.
Set 72 Hz or 90 Hz respectively in your headset software. These targets were
tested in a simulator. Launch without -Clarity to use your usual profile.
Clarity settings are kept in kf3vr_quest3_clarity.ini or kf3vr_psvr2_clarity.ini.

EYE TRACKING AND PS VR2 EXTRAS
Steam Frame, compatible Pimax headsets and Quest Pro give their eye tracking to
the mod through OpenXR, when their software allows it for the PC.
On PS VR2 eye-tracked foveation and the resistance of the triggers need the
PSVR2 Toolkit. The game plays without it.

YOUR FILES
%LOCALAPPDATA%\KF3VR\kf3vr_quest3.ini and kf3vr_psvr2.ini   your VR settings
%LOCALAPPDATA%\KF3VR\kf3vr_buttons.ini   your own buttons, if you put a copy of
                                         kf3vr_buttons.ini there and change it.
                                         An unchanged copy from an older version
                                         is skipped, so that updates reach you
%LOCALAPPDATA%\KF3VR\kf3vr_solo.ini      your progress "Like the game", copy: .bak
%LOCALAPPDATA%\KF3VR\kf3vr_career.ini    your progress "Simple", copy: .bak
%LOCALAPPDATA%\KF3VR\Logs                logs of the last ten starts
Updates, repairs and uninstalling leave them alone. Look through a log before
you share it: it can contain folder names of your PC.

WHAT THE MOD DOES TO YOUR PC
The game runs from KF3VR\session, a folder of links to the installed files. It
exists only while you play. The active OpenXR runtime of Windows, SteamVR's
settings and Virtual Desktop stay as they are.
To remove the mod, use Uninstall in the Trilex Mod Installer.

LIMITS OF THIS PREVIEW
- It fits one build of the game. After a game update the window says so and
  does not start the game. Wait for a new version of the mod then.
- With more solo health the hub can still show 100. In a mission it is right.
- Whole missions with the trader and a boss are not confirmed in a headset yet.
- This version has been tested in a simulator only, not in a headset yet.
- AI team mates have been seen in waves 1 and 2 only, not with a boss.

TACTSUIT (OPTIONAL)
Connect the vest in bHaptics Player. Open VR Settings > Hands > bHaptics.
The setting starts at Off. Try 25% first. The vest pulses when health or
armor drops, independently of controller vibration. Physical testing pending.
