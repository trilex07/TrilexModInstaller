# Update button reads the mod list, and the check takes 1.5 s instead of 24 s

Branch `claude/mod-list-check-0102`, on top of the public `installer-1.1.37-crisol-20270102` (4d01b3a). Not released. The version is still 1.1.37: the release that carries it raises it.

## What was wrong in 1.1.37

- "Check installer updates" read only the release tag. The mod list was read at the start of the program, so an installer left open went on saying "Mod up to date".
- A failed read of the list went to the log only. The window said "Up to date" all the same.
- Validating one signed catalog took 2 s: for every file it names, the disk was searched for links in the folder for temporary files. Ten catalogs took about 20 s on the UI thread, with a limit of 20 s. With the processor limited to 35 % of a core, the public 1.1.37 gives up at every start and says "Up to date".

## What changed

- The button is "Check for updates" and reads both. The line beside it names a mod that has a new version, or says that the list could not be loaded. The page of a mod then says "Installed: v... · could not check for a newer version".
- `Paths.Inside` holds the rules for the text of a path, `Paths.Safe` adds the search for links. Catalogs use the first, everything that reads or writes files in a game still uses `Safe`.

## Checked

- 146 installer tests, among them links at any depth and the list of installed mods.
- `TrilexModInstaller.exe --updates-smoke NEWFOLDER OLDER.json NEWER.json` with `TRILEX_HOME` set to a test folder and the EXE alone in its folder: two public c10 catalogs (1.1.249 and the one of Crisol 0.9.5), a list that does not answer, no connection, and back again.
- The smoke checks render, martha, crisol, kf3 and ski on the public package with the new program. `--guided-smoke` stops at the Borderlands 3 package, which the public package does not hold. The public 1.1.37 stops there too.
- Real check against GitHub: 1.3 to 1.5 s, before 24.6 s. A build marked 1.1.36 updated itself to the public 1.1.37.
- Not checked: a start on another computer.

## To build it

`artifacts/psvr2-upstream` has to hold `PSVR2TK-win64-Windows.zip` and `PSVR2Toolkit.UnitySetup-Windows.zip`, or the program comes out 50 MB smaller without the Toolkit and without an error. `--ski-smoke` finds that.

## Text for players

- **Check for updates** now checks your mods too. You no longer have to close and reopen the installer to see a new version.
- The installer starts checking about 20 seconds faster. On slower PCs the check could fail without telling you, and your mods looked up to date.
- If the mod list can't be loaded, the installer now says so.
