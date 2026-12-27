# Technical Mini-Report — SkyRoads: Turbo Rivals (Multiplayer Racing Game)

**Course:** Unity Game Development – Project 2  
**Department / Section:** CS (General) – Section 4  
**Assigned Reference Levels:** Track 1: World 5 - Level 2 (`Misty - Road 2`) | Track 2: World 6 - Level 2 (`Asteroid Belt - Road 2`)  

---

## 1. 3D Models & Audio Asset Sources (CC0 Public Domain)

All 3D vehicle models, modular track pieces, obstacles, and sound effects are sourced from **Kenney.nl** under the CC0 1.0 Public Domain license:

- **3D Racing Cars & Mystery Power-Up Boxes:** Kenney *Toy Car Kit* — `https://kenney.nl/assets/toy-car-kit` (`Assets/Models/ToyCarKit/`)
- **Additional Vehicles:** Kenney *Car Kit* — `https://kenney.nl/assets/car-kit` (`Assets/Models/CarKit/`)
- **Space Platforms, Tunnels & Asteroids:** Kenney *Space Kit* — `https://kenney.nl/assets/space-kit` (`Assets/Models/SpaceKit/`)
- **Barriers, Checkpoints & Finish Gates:** Kenney *Racing Kit* — `https://kenney.nl/assets/racing-kit` (`Assets/Models/RacingKit/`)
- **Engine, Thruster, Shield & Explosion SFX:** Kenney *Sci-Fi Sounds* — `https://kenney.nl/assets/sci-fi-sounds` (`Assets/Audio/SciFi/`)
- **Collision & Impact SFX:** Kenney *Impact Sounds* — `https://kenney.nl/assets/impact-sounds` (`Assets/Audio/Impact/`)

---

## 2. Custom C# Scripts & Roles (`Assets/Scripts/`)

| Script | Role |
| :--- | :--- |
| `Core/GameEnums.cs` | Defines `PlayerSlot`, `TrackSurfaceType`, `PowerUpType`, and `RaceState` enums. |
| `Core/RaceManager.cs` | Manages race countdown, lap & checkpoint validation, live rankings, pause, and win/restart flow. |
| `Vehicle/PlayerKeyboardInput.cs` | Reads shared-keyboard Input System controls for Player 1 (`WASD + Space + L-Shift`) and Player 2 (`Arrows + Ctrl/Enter + R-Shift`). |
| `Vehicle/SkyCarController.cs` | Arcade 3D car physics: self-centering SkyRoads steering, coyote-time jumping, special tile effects, power-ups, and respawn. |
| `Vehicle/CarWheelVisuals.cs` | Rotates all four wheels with forward speed and turns front wheels with steering input. |
| `Vehicle/CarAudioVfx.cs` | Drives engine pitch, jump/pickup/collision/respawn SFX, and Unity Particle Systems (Nitro flames, Tire smoke, Power-Up aura). |
| `Vehicle/SplitScreenFollowCamera.cs` | Configures 2-player vertical split-screen viewports, smooth damped follow, speed FOV, and turn banking. |
| `Track/TrackTileEffect.cs` | Applies SkyRoads tile effects (`SpeedBoost`, `SlowTrap`, `Slippery`, `Hazard`, `Recharge`, `JumpPad`) on contact. |
| `Track/PowerUpPickup.cs` | Rotates/bobs collectible Power-Up boxes and grants `NitroBoost`, `Shield`, or `SlowOpponent` with timed respawn. |
| `Track/RaceCheckpoint.cs` | Trigger gate that reports checkpoint/finish-line passes to `RaceManager` and updates respawn points. |
| `UI/RaceHudController.cs` | Updates split-screen speedometer gauges, ranks, laps, active power-up bars, live progress mini-map, pause, and winner screens. |
| `UI/MainMenuController.cs` | Controls Main Menu navigation, Track Selection (`5-2` & `6-2`), and the "How to Play / Controls" screen. |
| `UI/MenuCameraOrbit.cs` | Orbits the Main Menu 3D showcase camera smoothly around the display vehicles and track. |

---

## 3. Team Member Contributions

- **Member 1 (Name / ID):** *Track 1 (`5-2 Misty`) & Track 2 (`6-2 Asteroid Belt`) Manual Scene Design, Checkpoints & Respawn Testing*
- **Member 2 (Name / ID):** *3D Car Physics, Input System Split-Screen Controls, Camera & Power-Up Mechanics*
- **Member 3 (Name / ID):** *UI Menus, Split-Screen HUD, Audio/Particle VFX Integration & Documentation*
