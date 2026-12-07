# Discord Announcement Posts — Trepang2 VR (Trilex Mod Installer 1.1.8)

## Wersja polska (PL)

🚀 **Trilex Mod Installer 1.1.8 — Trepang2 VR (Preview) już dostępny!**

Pobierz instalator:
👉 https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip
Strona wydania:
👉 https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.8

**Trepang2 VR** to natywny mod VR dla Trepang2 (Unreal Engine 4.27 x64, bez UEVR) — osobny injector `xinput1_3.dll` sterujący OpenXR i natywnym renderingiem stereo silnika:

- **Natywne stereo 6DoF (DX12 / DX11)** ze stabilizacją szybkich ruchów głowy (`HeadTurnGate` 90 Hz) i kinowym trybem cutscenek
- **Pełne sterowanie ruchowe (motion controls)**: celowanie bronią w dłoni, naturalne IK ramienia, chwyt dwuręczny oraz niezależna lewa dłoń (także podczas dual-wielda)
- **Interakcja i laser z kontrolera**: promień podnoszenia obiektów i wskaźnik laserowy podążają za kontrolerem dłoni, a nie za kamerą głowy
- **Taktyczny Wrist HUD na lewym nadgarstku** (wysuwany po podniesieniu ręki przed oczy): kompas, HP, pancerz, Focus, Cloak, amunicja, granaty oraz tarcza `OBJ` ze strzałką kierunku i dystansem do aktywnego celu misji
- **Winieta obwodowa zamiast płaskich kwadratów**: efekty obrażeń, maskowania i spowolnienia czasu rysowane jako półprzezroczysta winieta na obrzeżach pola widzenia
- **Wydajność na RTX (DX12)**: wbudowany **DLSS 4.5 / DLAA**, generator klatek **TXRFG** oraz **Eye-Tracked Foveated VRS** (przez PSVR2 Toolkit) + opcjonalne adaptacyjne triggery PS VR2 Sense

**Szybki start:**
1. Zainstaluj **Trepang2 VR** w Trilex Mod Installerze 1.1.8 (instalacja jest w pełni odwracalna).
2. Uruchom SteamVR.
3. W opcjach uruchamiania gry na Steamie dopisz `-dx12` (albo kliknij **Uruchom grę** bezpośrednio w instalatorze).

**Dodatkowo w katalogu `1.1.63`:**
- Instalator zawiera też najnowsze aktualizacje z katalogu `1.1.62` — m.in. opcjonalną **strzałkę celu misji** dla **Borderlands 3 VR** (`VR Settings -> Comfort -> Mission arrow`) i **Tiny Tina's Wonderlands VR** (`VR Settings -> HUD / screens -> Mission arrow`) — dla nich wystarczy kliknąć **Aktualizuj** w instalatorze!

**Uwagi do wersji Preview:**
- Wskaźnik celu `OBJ` na nadgarstku Trepang2 działa na żywych markerach misji (`BP_ObjectiveIcon_C`) i może wymagać jeszcze testu w kolejnych etapach kampanii na goglach (w pierwszych minutach potyczek na mapie bez aktywnego markera pokazuje `NO OBJ`).

---

## English version (EN)

🚀 **Trilex Mod Installer 1.1.8 — Trepang2 VR (Preview) is live!**

Download installer:
👉 https://github.com/trilex07/TrilexModInstaller/releases/latest/download/TrilexModInstaller-win-x64.zip
Release page:
👉 https://github.com/trilex07/TrilexModInstaller/releases/tag/installer-1.1.8

**Trepang2 VR** is a standalone native OpenXR VR mod for Trepang2 (Unreal Engine 4.27 x64, not UEVR), driving the engine's own same-frame stereo pipeline via `xinput1_3.dll`:

- **Native same-frame stereo & 6DoF** (DX12 recommended / DX11 fallback) with 90 Hz head-turn stabilization (`HeadTurnGate`) and 3D cinema cutscenes
- **True VR weapon handling**: right-hand aiming with natural arm IK, two-handed grip, independent left hand (plus dual-wield trigger/hand support)
- **Controller-aligned interaction & weapon laser/reticle**: pickup trace and aiming beam follow your hand controller rather than your head
- **Tactical Wrist HUD** (shows when you raise your left wrist toward view): compass, HP, armor, Focus, Cloak, ammo, grenades, and an `OBJ` mission dial with relative arrow & distance (`^NM` / `vNM`)
- **Peripheral color vignette** replacing flat damage/cloak/focus screen washes in VR
- **DX12 performance stack**: bundled **DLSS 4.5 / DLAA**, **TXRFG** frame generation, and **Eye-Tracked Foveated VRS** + optional **PS VR2 Sense adaptive triggers** via PSVR2 Toolkit

**Quick start:**
1. Install **Trepang2 VR** using Trilex Mod Installer 1.1.8 (fully reversible).
2. Start SteamVR.
3. Add `-dx12` to Trepang2 Steam Launch Options (or click **Run the game** from the installer).

**Also included in catalog `1.1.63`:**
- Includes the latest updates for **Borderlands 3 VR** (head-tracked audio listener + optional `Mission arrow` in VR Settings -> Comfort) and **Tiny Tina's Wonderlands VR** (optional `Mission arrow` in VR Settings -> HUD / screens) — existing users can simply hit **Update** in the installer!

**Preview notes:**
- The Trepang2 Wrist HUD objective arrow was verified in offline unit tests and live UE4 actor reflection on the OpenXR simulator; active in-mission waypoint progression still needs more headset testing (`NO OBJ` is shown when no mission waypoint is active).
