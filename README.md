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
