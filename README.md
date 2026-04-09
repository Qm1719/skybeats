# Skybeats

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)

## Assignment report

**Skybeats** is a Unity game developed for **Assignment 3: Infinite Flyer** (Game Programming / Game Development course, **HCMUT**). The assignment targets an endless survival flyer (Flappy Bird / Jetpack Joyride style). In this repo, the spec topics map to these concrete game systems:

- **Infinite scrolling / parallax**: gameplay is “moving forward” by scrolling the world. `Assets/ScrollingBackground.cs` loops the background seamlessly by keeping **two stacked background copies** and wrapping them. Decorative map content is aligned to a **tile grid** via `Assets/BackgroundMapSpace.cs` (30×60 tile space), then kept in sync with the looping background using `Assets/BgScrollWrapWithBackground.cs`. The background “map” includes **static sprites** and moving **war ships** defined/spawned by `Assets/BgActorsList.cs` (war ships use directional sprites and move along tile-to-tile paths).
- **Procedural obstacles + powerups + memory management**: obstacles and collectibles are spawned from pools (so objects can be reused instead of constantly allocating/destroying). See `Assets/ObstacleSpawner.cs` and `Assets/CollectibleSpawner.cs` (coins + powerups like extra life/shield), plus `Assets/LevelGameplaySchedule.cs` for timed spawns on a shared level clock. Off-screen cleanup/pooling is handled by the shared pooling components (`GameObjectPool` / `PooledObject`).
- **Player control + physics + extensions**: the player controller is in `Assets/PlayerController.cs`. One extension implemented from the spec’s examples is **gravity shift** using `Assets/GravityFlipEffect.cs` (temporary gravity inversion behavior while keeping the run readable).
- **Sprite sheets / multi-sprite frame animation (deltaTime-driven)**: the project uses frame-swapped sprite sequences for animated effects. For example, `Assets/LightningStrike.cs` supports a `Sprite[]` strike frame list and advances frames at a configurable **frame rate** (deltaTime-driven), and various pickups/hazards are expected to use multi-sprite “flipbook” style visuals (e.g., rotating coin-style pickups, lightning strike frames, and fireball warning → projectile visuals in `Assets/FireballProjectile.cs`).
- **Collision + scoring**: collisions with hazards/obstacles end the run (game-over handled by the life system), while collectibles increase the run’s score via `Assets/Collectible.cs` → `Assets/CoinCounter.cs`.

Play-first repo: **if you just want to play, go to `built/`**. If you want to modify the game, open the project in Unity.

Built with **Unity 6** (`6000.4.0f1`). The game is designed for **portrait**.

## Play (no Unity required)

### Windows

1. Open `built/windows/`.
2. Run `RhythmPlaneGame.exe` (it must sit next to `RhythmPlaneGame_Data/` and `MonoBleedingEdge/`).

If you don’t see `RhythmPlaneGame.exe`, the build wasn’t included in your copy of the repo. See [Build it yourself](#build-it-yourself).

### Android

An Android build is **not included yet**.

When available, it will be placed under `built/android/` as either:

- `*.apk` (easy local install / testing)
- `*.aab` (Google Play app bundle)

## Controls

**PC (Windows build)**

- **Pause**: `Esc`
- **Pause menu**: **Continue**, **Restart**, **Quit**

**Mobile (Android build)**

- **Pause menu**: **Continue**, **Restart**, **Quit**

TODO: fill in movement + lift/flap input once Android build is added.

## Release builds (recommended)

For GitHub, **don’t commit large binaries** into the main repo history. Instead:

- **Windows**: zip the whole folder `built/windows/` (must include `RhythmPlaneGame.exe`, `RhythmPlaneGame_Data/`, `MonoBleedingEdge/`) and upload the zip to a **GitHub Release**.
- **Android**: upload the `.apk` (or `.aab` for Play) to a **GitHub Release** (or distribute via Play Console later).

---

## Build it yourself

### Requirements

- [Unity Hub](https://unity.com/download)
- Unity Editor **6000.4.0f1** (or compatible Unity 6.x)

### Open the project (developers)

1. Open this folder as a Unity project.
2. Main scenes:
   - `Assets/Scenes/MainMenu.unity`
   - `Assets/Scenes/SampleScene.unity`

### Build Windows (recommended output folder)

1. Unity → **File → Build Settings…**
2. Select **Windows**.
3. Click **Build** and choose output folder: `built/windows/`

### Build Android (local APK / later Play Store)

1. Unity Hub → **Installs** → your Unity Editor → **Add modules**:
   - Android Build Support
   - Android SDK & NDK Tools
   - OpenJDK
2. Unity → **File → Build Settings…** → select **Android** → **Switch Platform**
3. Unity → **Edit → Project Settings → Player (Android)**:
   - Set **Package Name** (example: `com.yourcompany.rhythmplane`)
   - Set **Target Architectures** (ARM64 recommended)
4. Unity → **Build Settings…**
   - For local testing: **Build App Bundle (Google Play)** = OFF → outputs **APK**
   - For Play Store: turn it ON → outputs **AAB**
5. Click **Build** and save to `built/android/`

### Common Android build error: “Could not resolve all artifacts”

If Gradle fails with messages like `C:\Users\<you>\.m2\repository ... (Access is denied)`, it’s a **local permissions / antivirus** issue on your Maven cache.

- Close Unity
- Fix permissions for `C:\Users\<you>\.m2\repository`
- Delete the failing subfolders (or the whole `repository`) so Gradle can re-download
- Rebuild

---

## Unity packages (registry / embedded)

Declared in `Packages/manifest.json` (versions may change after package updates):

| Package | Version (snapshot) |
|--------|---------------------|
| Universal RP | 17.4.0 |
| Input System | 1.19.0 |
| UGUI (com.unity.ugui) | 2.0.0 |
| 2D Animation, PSD Importer, Sprite, Tilemap, SpriteShape, Aseprite, etc. | see manifest |
| `com.bezi.sidekick` | embedded (`Packages/com.bezi.sidekick`) |

Full list: open **Packages/manifest.json** in the project.

---

## Third-party art & fonts (in-repo paths)

License files are next to the assets where noted. **Replace or verify product URLs** below if they change.

| Asset / pack | Project path | Source / license (edit as needed) |
|--------------|--------------|-------------------------------------|
| CraftPix — Free Space Shooter Game GUI | `Assets/samplegui/craftpix-771405-free-space-shooter-game-gui/` | [CraftPix product](https://craftpix.net/freebies/free-space-shooter-game-gui/) · [CraftPix file licenses](https://craftpix.net/file-licenses/) |
| CraftPix — Free Animated Explosion Sprite Pack | `Assets/lightning/craftpix-net-840730-free-animated-explosion-sprite-pack/` | [CraftPix product](https://craftpix.net/freebies/free-animated-explosion-sprite-pack/) · [license](https://craftpix.net/file-licenses/) |
| CraftPix — Free Clouds Pixel Art Asset Pack | `Assets/craftpix-net-801184-free-clouds-pixel-art-asset-pack/` | [CraftPix product](https://craftpix.net/freebies/free-clouds-pixel-art-asset-pack/) · [license](https://craftpix.net/file-licenses/) |
| CraftPix — Free Magic and Traps (top-down pixel art) | `Assets/lightning/craftpix-net-805745-free-magic-and-traps-top-down-pixel-art-asset/` | [CraftPix product](https://craftpix.net/freebies/free-magic-and-traps-top-down-pixel-art/) · [license](https://craftpix.net/file-licenses/) |
| Kenney — Game Icons | `Assets/Kenney_gameIcons/` | [Kenney](https://www.kenney.nl/) · [CC0](https://creativecommons.org/publicdomain/zero/1.0/) |
| Trees and bushes pack (Luis Zuno / ansimuz) | `Assets/bg/trees_and_bushes_pack/` | [ansimuz.com](https://ansimuz.com/) · CC0 (see `trees_and_bushes_pack/license.txt`) |
| Fireball VFX sprites (`Effects_Fire_*`) | `Assets/Fireball - Effect/` | **TODO**: add the original pack link + license text/URL used. |
| MiniWorld / shore / character sprites | `Assets/bg/miniworldsprites/` | **TODO**: add pack name, author, and license link (and required attribution text). |

### Fonts referenced in CraftPix readmes (GUI packs)

| Font | Link from pack readme |
|------|------------------------|
| Ethnocentric | https://www.dafont.com/ethnocentric.font |
| Moon Get! | https://www.dafont.com/moon-get.font |
| Digital Disco (preview background) | https://www.dafont.com/digital-disco.font |

---

## Audio

### `Assets/Resources/` (loaded at runtime)

| Content | Path / notes |
|---------|----------------|
| Main menu music (random pool) | `Assets/Resources/MainMenuMusic/` — e.g. `Snuggy Breeze`, `Beyond the Flute's Whispers`, `Inheritance of an Ancient Name`, `Morning Song in the Forest` (filenames include `HOYO-MiX` in metadata). |
| Audio mixer | `Assets/Resources/MainMixer.mixer` |

### `Assets/music/` (game / menu tracks in project)

Examples present in repo include `Freedom Dive - xi.mp3`, `main game - Photon of Fluctuation - Yu-Peng Chen.mp3`, and multiple tracks labeled `HOYO-MiX`.

**TODO (required before publishing a public release):**

- Add **official source links** for each track you ship (artist/album/page).
- State the **license/permission** for redistribution (or remove/replace tracks that you can’t redistribute).

### `Assets/sfx/` (sound effects)

Filenames suggest third-party IDs (e.g. lightning / fireball clips). **Add per-file source and license** before release, e.g.:

- `dragon-studio-lightning-*.mp3`
- `floraphonic-fireball-whoosh-*.mp3`
- `koiroylers-fireball-impact-*.mp3`
- `samc44-lightning-*.mp3`
- `u_*-lightning-*.mp3`

Placeholder: *Pixabay / Freesound / similar — **verify and link**.*

---

## Project layout (high level)

| Folder | Role |
|--------|------|
| `Assets/Scenes/` | `MainMenu`, `SampleScene` |
| `Assets/Settings/` | URP and build profile assets |
| `Assets/bg/` | Backgrounds, tile palettes, parallax-related art |
| `Assets/Coins/`, `Assets/PowerUp/` | Gameplay props (add credits if from asset store) |
| `ProjectSettings/` | Player settings (resolution, orientation, etc.) |

---

## License (GitHub: `GPL-3.0`)

- **Project license**: `GPL-3.0` (see [`LICENSE`](LICENSE))
- **Note**: third‑party assets (art, fonts, music, SFX) may use different licenses; see **Third-party art & fonts** and **Audio**.

---

## Maintainer checklist (before publishing a release)

- [ ] Confirm every CraftPix URL matches the exact pack you downloaded.
- [ ] Fill in missing attributions (MiniWorld / fireball pack / SFX / music) with **official** links and the **exact license text** required.
- [ ] Ensure any third‑party music is allowed for redistribution (or replace it).

---

*This file is a template: paths reflect the repo as of the last edit; links and legal text should be reviewed before publication.*
