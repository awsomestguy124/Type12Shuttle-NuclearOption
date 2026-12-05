# Type-12 Tactical Shuttle (Nuclear Option Mod)

A custom Starfleet **Type-12 Tactical Shuttle** aircraft and weapon systems mod for *Nuclear Option*, built with **NuclearOptionBlueprinter** (Unity 2022.3) and **BepInEx / Harmony**.

![Type-12 Tactical Shuttle firing twin phasers with hull-hugging deflector shields active](docs/img/shield_phaser_combat.png)

## Features

- **Type-12 Tactical Shuttle Airframe**: Custom Unity Blueprinter aircraft assets (`NuclearOptionBlueprinter/Assets/Blueprinter/Mods/Type12Shuttle`).
- **Deflector Shield System (`Type12ShieldVisuals`)**:
  - Configurable STO-inspired shield presets (`Standard_Deflector`, `Covariant_Heavy`, `Regenerative_Rapid`, `Resilient_Tactical`, `Adaptive_MACO`, `Custom`).
  - Dual geometry modes: **Ellipsoid Bubble** and **Hull-Hugging** per-part energy wrap (automatically drops shield wraps on detached/destroyed parts).
  - Independent **Base Opacity**, **Emissive Glow Intensity**, **Impact Flash Intensity**, color presets, collapse effects, landing gear power-down protocol, and aircraft power draw integration.
- **Phaser Cannon Controller (`Type12PhaserController`)**: Configurable Starfleet/Disruptor beam presets, custom RGB colors, gimbal tracking, sweeping/shearing mechanics, and dynamic glow.
- **Photon Torpedoes (`HybridPhotonSeeker`, `TorpedoPlasmaEffect`, `ExplosionScaleController`)**: Hybrid seeker logic, procedural plasma corona visuals, and configurable explosion yield/visual scaling.
- **BepInEx Configuration (`Type12ShuttlePlugin`)**: Full live-configurable settings via BepInEx ConfigurationManager.

## Gallery

![Night photon torpedo salvo and phaser strike](docs/img/photon_torpedo_salvo.png)
*Night engagement launching a triple photon torpedo salvo alongside phaser fire.*

![Symmetrical hull-hugging deflector shields in flight](docs/img/hull_hugging_shields.png)
*Hull-hugging Starfleet deflector shield envelope active in flight.*

## Repository Structure

```text
.
├── SourceScripts/                 # C# source for Type12ShuttleMod.dll & Type12ShuttlePlugin.dll
│   ├── Type12ShuttlePlugin.cs     # BepInEx plugin entry point, configs, and Harmony patches
│   ├── Type12ShieldVisuals.cs     # Procedural deflector shield visuals, physics, and absorption
│   ├── Type12PhaserController.cs  # Phaser beam controller & VFX
│   ├── HybridPhotonSeeker.cs      # Photon torpedo guidance
│   ├── TorpedoPlasmaEffect.cs     # Torpedo plasma orb & corona visuals
│   └── ExplosionScaleController.cs
└── NuclearOptionBlueprinter/      # Unity Blueprinter project (excludes local cache & _donotship)
    ├── Assets/Blueprinter/Mods/Type12Shuttle/
    ├── Assets/Plugins/Type12ShuttleMod.dll
    ├── Packages/
    └── ProjectSettings/
```

## Install (Players)

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) (Mono x64) into your *Nuclear Option* game folder.
2. Install [NOBlueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) into `BepInEx/plugins/`.
3. Download the latest release `.zip` from [Releases](https://github.com/awsomestguy124/Type12Shuttle-NuclearOption/releases) (or install via [NOMM](https://github.com/Combat787/NuclearOptionModManager/) once listed) and extract its contents (`.nobp`, `Type12ShuttleMod.dll`, and `Type12ShuttlePlugin.dll`) into `BepInEx/plugins/Type-12/`.
4. *(Recommended)* Install [BepInEx ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) and press `F1` in-game to customize shield, phaser, and torpedo settings live.

> **Multiplayer:** Requires both host and clients to have the mod installed (`Client + Server`).

## Setup (for Contributors / Building from Source)

1. Install **Unity 2022.3.62f3** and **Nuclear Option** with **BepInEx 5**.
2. Open `NuclearOptionBlueprinter/` in Unity and run the NuclearOptionBlueprinter setup so it generates the local game package (`Packages/nuclearoption/` and `_donotship/` placeholders — both are gitignored and never committed).
3. Compile `SourceScripts/` into:
   - `Type12ShuttleMod.dll` (pure Unity MonoBehaviours — also placed in `NuclearOptionBlueprinter/Assets/Plugins/`)
   - `Type12ShuttlePlugin.dll` (BepInEx plugin + Harmony patches)
4. Copy `Type12ShuttleMod.dll`, `Type12ShuttlePlugin.dll`, and your built `.nobp` blueprint into:
   `Nuclear Option/BepInEx/plugins/Type-12/`

## AI ASSISTANCE DISCLOSURE
C# scripting, build tooling, and initial documentation *scaffolding* were created with AI assistance (Gemini and OpenAI Codex) and directed/edited by the author. A complete human rewrite of the C# scripts is planned.

## Credits & Licensing

- **Source Code (`SourceScripts/`):** Licensed under the [MIT License](LICENSE).
- **Sound Effects (`PhotonTorpedo_Launch.mp3`, `Type12_Phaser_Loop.mp3`):** Sourced from [TrekCore.com Audio Archive](https://www.trekcore.com/audio/). Original *Star Trek* audio, names, and trademarks are copyright © CBS Studios Inc. / Paramount Pictures and are **not** covered under the MIT License; included for non-commercial fan-mod use only. **ONLY PRESENT IN V1.0.0, ALL VERSIONS AFTER THAT USTILLIZE PROCEEDURALLY GENERATED SOUNDS USING C# SCRIPTS COVERED UNDER MIT**
- **Framework:** Built for [Nuclear Option](https://store.steampowered.com/app/2168680/Nuclear_Option/) using [NOBlueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) by nikkorap and [BepInEx 5](https://github.com/BepInEx/BepInEx). [Nuclear Option EULA](https://store.steampowered.com/eula/2168680_eula_0)

*Disclaimer: This is an unofficial, non-commercial modification and is not affiliated with or endorsed by Shockfront Studios, CBS Studios Inc., or Paramount Pictures.*
