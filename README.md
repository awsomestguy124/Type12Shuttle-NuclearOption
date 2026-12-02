# Type-12 Tactical Shuttle (Nuclear Option Mod)

A custom Starfleet **Type-12 Tactical Shuttle** aircraft and weapon systems mod for *Nuclear Option*, built with **NuclearOptionBlueprinter** (Unity 2022.3) and **BepInEx / Harmony**.

## Features

- **Type-12 Tactical Shuttle Airframe**: Custom Unity Blueprinter aircraft assets (`NuclearOptionBlueprinter/Assets/Blueprinter/Mods/Type12Shuttle`).
- **Deflector Shield System (`Type12ShieldVisuals`)**:
  - Configurable STO-inspired shield presets (`Standard_Deflector`, `Covariant_Heavy`, `Regenerative_Rapid`, `Resilient_Tactical`, `Adaptive_MACO`, `Custom`).
  - Dual geometry modes: **Ellipsoid Bubble** and **Hull-Hugging** per-part energy wrap (automatically drops shield wraps on detached/destroyed parts).
  - Independent **Base Opacity**, **Emissive Glow Intensity**, **Impact Flash Intensity**, color presets, collapse effects, landing gear power-down protocol, and aircraft power draw integration.
- **Phaser Cannon Controller (`Type12PhaserController`)**: Configurable Starfleet/Disruptor beam presets, custom RGB colors, gimbal tracking, sweeping/shearing mechanics, and dynamic glow.
- **Photon Torpedoes (`HybridPhotonSeeker`, `TorpedoPlasmaEffect`, `ExplosionScaleController`)**: Hybrid seeker logic, procedural plasma corona visuals, and configurable explosion yield/visual scaling.
- **BepInEx Configuration (`Type12ShuttlePlugin`)**: Full live-configurable settings via BepInEx ConfigurationManager.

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

## Setup (for Contributors / Building from Source)

1. Install **Unity 2022.3.62f3** and **Nuclear Option** with **BepInEx 5**.
2. Open `NuclearOptionBlueprinter/` in Unity and run the NuclearOptionBlueprinter setup so it generates the local game package (`Packages/nuclearoption/` and `_donotship/` placeholders — both are gitignored and never committed).
3. Compile `SourceScripts/` into:
   - `Type12ShuttleMod.dll` (pure Unity MonoBehaviours — also placed in `NuclearOptionBlueprinter/Assets/Plugins/`)
   - `Type12ShuttlePlugin.dll` (BepInEx plugin + Harmony patches)
4. Copy `Type12ShuttleMod.dll`, `Type12ShuttlePlugin.dll`, and your built `.nobp` blueprint into:
   `Nuclear Option/BepInEx/plugins/Type-12/`


## AI ASSISTED CONTENT WARNING
The scripting was originally done via translating pseudo-code to C# using Gemini, but was then rewritten partially by myself, all models, sounds, documentation, and writing in general was done by a human, including in the future.
