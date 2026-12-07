# The Valley (working title)

First-person co-op game about clearing a neglected plot and building it up —
holiday cabin, guesthouse, hotel, resort — layer by layer, then running a pierogi
restaurant and factory until the valley has eaten a million pierogi.

**Status: pre-production.** The repo currently contains the design document and
the project skeleton (folder layout + core architecture scripts). There is no
playable game yet.

- Full design: [`Docs/GAME_DESIGN.txt`](Docs/GAME_DESIGN.txt)
- Art / asset pipeline: [`Docs/ASSET_PIPELINE.md`](Docs/ASSET_PIPELINE.md)

## Plan

| | |
|---|---|
| Engine | Unity 6.6 (`6000.6.x`) |
| Render pipeline | Built-in for the prototype, URP before the hotel tier |
| Multiplayer | Netcode for GameObjects + Unity Transport, host-authoritative, 1–4 players |
| Assets | Modelled in Roblox Studio, exported to FBX/OBJ, re-materialed in Unity |

## Opening the project

`ProjectSettings/ProjectVersion.txt` pins Unity `6000.6.12f1` (Unity 6.6) —
the exact patch installed on this machine, so Hub opens it without an
upgrade/downgrade warning. In Unity Hub: **Add → Add project from disk → this
folder.**

- If that exact patch is not installed, Hub will offer to open with another
  version — open with any `6000.6.x` and let Unity upgrade the project.
- If Hub refuses to recognise the folder, create a new **Unity 6.6 → 3D
  (Built-In Render Pipeline)** project elsewhere, then copy `Assets/`,
  `Packages/` and `ProjectSettings/ProjectVersion.txt` into it.

6.6 is a **Supported** release (same QA as LTS, weekly patches) supported until
Unity 6.7 ships; 6.7 is the next LTS. If we ever need a two-year support floor,
6.3 LTS is the fallback and this project opens in it unchanged.

Netcode is intentionally **not** in `Packages/manifest.json` yet: the package
version has to match the editor. Add it from Window → Package Manager when we
reach milestone M5 (see the roadmap in the design doc).

Input is the **Input System** package (`com.unity.inputsystem` 1.20.1) with
`activeInputHandler: 1` in `ProjectSettings.asset`, so the legacy Input Manager
is off. `InputSystemPlayerInput` builds its action map in code — no
`.inputactions` asset to lose, and rebinding can be added later without touching
the motor.

## The map (where to build)

A Unity "map" is just a scene, and a scene's contents are the **Hierarchy**
window (Window → General → Hierarchy, `Ctrl+Shift+1`). The yard lives at
`Assets/_Project/Scenes/Yard.unity`.

Generate the first greybox from the menu bar: **Building Game → Create Greybox
Yard Scene**. It writes `Scenes/Yard.unity`, adds it to the build settings and
creates:

- `Yard` — ground, fence, cabin blockout, three `ClearablePatch` cubes
- `Player` — CharacterController, motor, look, Input System input, interactor,
  inventory, with a `PlayerCamera` child at eye height
- `Sun` — directional light

`Building Game → Open Greybox Yard Scene` reopens it. The builder is a
generator: re-running it replaces the scene, so hand-edited geometry belongs in
a copy (or in prefabs).

## Wiring and the HUD

The electrics layer is built as it is wired: cable is a consumed length, every
socket is landed and screwed, and a rushed landing can put the live on the
neutral. The multimeter reads the circuit and names the fault instead of showing
a number. One circuit drives one section's Electrics layer through `WiringJob`,
so construction and electricity never import each other.

```
BreakerPanel (supply, slots)  ->  ElectricalCircuit (run, fixtures, faults)
                                      |
                                  WiringJob
                                      |
                            BuildSection.Electrics
```

The HUD is UI Toolkit: `Assets/_Project/UI/Hud/Hud.uxml` and `Hud.uss`, bound by
`HudController` through `HudModel`. The greybox builder generates the document,
its `PanelSettings` asset, a demo breaker panel, one socket and the run between
them, plus a `Game` object holding `EconomyManager`.

Details: [`Docs/WIRING_AND_UI.md`](Docs/WIRING_AND_UI.md).

## Layout

```
Assets/_Project/
  Scripts/
    Core/           GameConstants, GameFlow (tiers, tuning values)
    Building/       BuildLayer, LayerState, BuildSection, PropertyRating
    Tools/          ToolDefinition, IInteractable, PlayerInteractor
    Field/          ClearablePatch, MaterialInventory
    Economy/        EconomyManager (cash, loan, seasons, heating bill)
    Contracts/      ContractDefinition (area / rooms / budget / deadline)
    Cooking/        PierogiRecipe (unlock by pierogi sold)
    Progression/    ProgressionState (tools, layers, rebirth)
    Electrical/     CableSpool, CableRun, WiringFixture, ElectricalCircuit,
                    BreakerPanel, Multimeter, WiringJob
    UI/             HudModel, HudController
    Player/         input contract, Input System source, motor, look, driver
  Editor/           editor-only tooling (greybox scene builder)
  UI/Hud/           Hud.uxml + Hud.uss (UI Toolkit, runtime HUD)
  Art/              imported Roblox exports (mesh + textures)
  Audio/  Materials/  Prefabs/  Scenes/  Settings/  UI/
Docs/               design doc + asset pipeline notes
```

`Assembly-CSharp` (no asmdefs yet) so everything compiles out of the box; we
split into asmdefs when the script count justifies it.

## First three things to build

1. A grey-box yard with one overgrown patch that can be cleared with the axe.
2. One 4×4 m section with **foundation** and **structure** layers, work
   progress and a quality number.
3. The same section finishable end-to-end (all nine layers) with placeholder
   art — that becomes the M3 "playable cabin" milestone.

## Conventions

- C# in `Assets/_Project/Scripts`, namespace `BuildingGame.<Module>`.
- Every tunable number lives in `GameConstants.cs`, not inline.
- Layer/tool/recipe/contract data is `ScriptableObject`-driven.
- Unity `.meta` files are committed. Binary assets (FBX, textures, audio) should
  go through Git LFS — see the commented block in `.gitattributes`.
