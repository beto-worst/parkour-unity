# Parkour — Zombie Survival (Unity 6 · C#)

Third-person survival game: cross a zombie-infested city, power the generators, rescue the doctor from the clinic and escort him to the safe zone.

Juego de supervivencia en tercera persona: cruza una ciudad llena de zombies, enciende los generadores, rescata al doctor de la clínica y llévalo a la zona segura. *(Versión en español abajo.)*

| Combat | City (day/night) | Night mission |
|---|---|---|
| ![Combat](docs/parkour.gif) | ![City](docs/ciudad.gif) | ![Night](docs/escape.gif) |

**Developer:** Alberto Vázquez · [CV](https://beto-worst.github.io/cv/) · [LinkedIn](https://www.linkedin.com/in/alberto-vazquez-590a5a43b/)

---

## What I built

### Enemy AI — [`Zombie.cs`](Assets/Scripts/Zombie.cs)
A finite state machine on top of Unity's **NavMesh**:

| State | Behaviour |
|---|---|
| **Patrol** | Walks between `PatrolPoint`s on the NavMesh with random waits |
| **Detect** | Spots the player with a **view cone + line-of-sight raycast**, or hears them up close; stops and reacts |
| **Chase** | Follows the player around obstacles |
| **Attack** | Deals damage on a cooldown when in range |
| **Search** | Goes to the last known position, then returns to patrol |

Gunshots alert nearby zombies. A coloured icon over each zombie shows its current state, matching the HUD legend.

### Mission and NPCs
- [`DoctorNPC.cs`](Assets/Scripts/DoctorNPC.cs): doctor with its own states (*Waiting → Following → Arrived*) who follows the player and updates the on-screen objective.
- [`PowerSwitch.cs`](Assets/Scripts/PowerSwitch.cs) + [`SafeZoneGate.cs`](Assets/Scripts/SafeZoneGate.cs): power 3 generators to open the safe zone.
- [`AmmoNPC.cs`](Assets/Scripts/AmmoNPC.cs), [`InteractTrigger.cs`](Assets/Scripts/InteractTrigger.cs): NPC that gives ammo; generic trigger-based interactions.

### Player and combat
- [`PlayerController.cs`](Assets/Scripts/PlayerController.cs), [`ThirdPersonCamera.cs`](Assets/Scripts/ThirdPersonCamera.cs): third-person movement, jumping, stamina and camera.
- [`PlayerGun.cs`](Assets/Scripts/PlayerGun.cs), [`MuzzleFlash.cs`](Assets/Scripts/MuzzleFlash.cs): shooting, magazine and reload.
- [`PlayerHealth.cs`](Assets/Scripts/PlayerHealth.cs), [`ZombieHealth.cs`](Assets/Scripts/ZombieHealth.cs), [`HealthPickup.cs`](Assets/Scripts/HealthPickup.cs), [`AmmoPickup.cs`](Assets/Scripts/AmmoPickup.cs), [`Coin.cs`](Assets/Scripts/Coin.cs): health, damage and pickups.
- [`Destructible.cs`](Assets/Scripts/Destructible.cs), [`Debris.cs`](Assets/Scripts/Debris.cs): breakable wood and metal props.

### World and atmosphere
- [`DayNightCycle.cs`](Assets/Scripts/DayNightCycle.cs): sun, sky and ambient light over time; building windows and [`StreetLamp`](Assets/Scripts/StreetLamp.cs)s turn on at night.
- [`WeatherSystem.cs`](Assets/Scripts/WeatherSystem.cs): Clear / Cloudy / Rain / Storm, with rain particles and splashes.
- [`WindController.cs`](Assets/Scripts/WindController.cs), [`WindSway.cs`](Assets/Scripts/WindSway.cs), [`ReactiveFog.cs`](Assets/Scripts/ReactiveFog.cs): wind on trees and grass, fog that reacts to the weather.
- [`VFX.cs`](Assets/Scripts/VFX.cs), [`ScreenFX.cs`](Assets/Scripts/ScreenFX.cs): impact effects and screen feedback (damage, healing).

### Editor tools (procedural level building)
- [`ParkourSceneBuilder.cs`](Assets/Editor/ParkourSceneBuilder.cs): builds the full game scene from a menu item.
- [`CityBuilder.cs`](Assets/Editor/CityBuilder.cs): generates the city block — buildings, streets, lamps, cars, trees, grass, post-processing.
- [`ProceduralTextures.cs`](Assets/Editor/ProceduralTextures.cs): generates the textures and normal maps in code (`Assets/Textures/Generated`).

## How to open
1. Unity **6000.5.3f1** (Unity 6) with URP.
2. Open the project folder in Unity Hub and load `Assets/Scenes/Parkour.unity`.
3. Controls: **WASD** move · **Shift** run · **Space** jump · **mouse** aim · **left click** shoot · **R** reload · **E** interact (generators, ammo NPC) · **Esc** pause · hold **T** to advance time of day · **Y** change weather · **F3** FPS counter.

> The character models (`Assets/Models/`) are not included in this repository. The scene still opens; the characters show up without their mesh.

---

## Español

**Qué programé:** IA de zombies con máquina de estados (patrulla, detecta, persigue, ataca y busca) sobre NavMesh, con cono de visión, línea de vista y oído; NPC doctor que te sigue; misión de generadores y zona segura; combate en tercera persona con munición, vida, estamina y objetos; ciudad con ciclo día/noche, clima, viento y niebla; y herramientas de editor que construyen la ciudad y generan las texturas por código.

**Cómo abrirlo:** Unity 6000.5.3f1 (URP) → abre `Assets/Scenes/Parkour.unity`. **WASD** moverse, **Shift** correr, **Espacio** saltar, **clic** disparar, **R** recargar, **E** interactuar, **Esc** pausa, mantén **T** para adelantar la hora, **Y** cambia el clima.

Siguiente paso: llevar este juego a **Roblox** con una invasión alienígena, modos PvP y por equipos.
