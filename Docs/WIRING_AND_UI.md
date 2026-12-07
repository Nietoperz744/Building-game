# Wiring and the interface

Two systems that have to feel built by hand: the electrics layer and the
interface that reports on it.

## 1. Wiring

Design intent (GAME_DESIGN 12.4): the electrics layer is not one action. It is a
small, fixed sequence of real interactions, and its numbers are always visible.

### 1.1 Object model

| Type | Owns | Talks to |
|---|---|---|
| `CableSpool` | metres of cable left on the reel | `CableRun.Pull` |
| `CableRun` | route, length, pulled/terminated, termination screws | `BreakerPanel`, `ElectricalCircuit` |
| `CableRunRenderer` | the drawn spline only | `CableRun` |
| `WiringFixture` | one point: landed core, screws | `ElectricalCircuit` |
| `ElectricalCircuit` | run + fixtures + faults + kW, per section | `BreakerPanel`, `WiringJob` |
| `BreakerPanel` | supply, slots, allocation, brownouts | every circuit |
| `Multimeter` | reads a circuit and names the fault | `ElectricalCircuit` |
| `WiringJob` | pushes wiring progress into `BuildLayer.Electrics` | `BuildSection` |

`WiringTypes.cs` holds the shared enums, the `WireFault` struct and the maths
(`Wiring.DrawKw`, `Wiring.ScrewsFor`, `Wiring.Kw`).

The split is deliberate: a circuit never knows about input or UI, and the
construction system never knows about electricity. `WiringJob` is the only seam.

### 1.2 The sequence for one room

1. **Breaker slot** — a `WiringFixture` of kind `PanelSlot`, seated in the panel.
2. **Pull the run** — measured panel-to-room; the spool gives up
   `length x 1.06` metres. Short of cable? The pull does not happen.
3. **Land the cores** at each fixture — one action per point, L/N/PE.
4. **Screw each plate** — two screws per socket/switch (one action each, two with
   a powered driver).
5. **Terminate at the panel** — four screws.
6. **Test with the multimeter** — completes the layer and clears `Tested`.

Steps cannot be skipped: a fixture needs its cores landed before it will take a
screw, and a run must be terminated before its circuit counts as wired.

### 1.3 Collapse as tools improve

Depth is between "one action per room" and "every screw by hand": the *set* of
steps is fixed, but each tool removes interactions, never adds them.

| Tool | Effect |
|---|---|
| Hand screwdriver | 1 screw per action |
| Powered driver (`powerTool`) | 2 screws per action, quality x0.9 |
| Cable reel | turns a route into one pull, and it is the only tool that can |
| Multimeter | the only way to see a fault |

Tool quality is data (`ToolDefinition.qualityMultiplier`), so the same code path
covers the whole game; no separate "hotel mode".

### 1.4 Faults

Faults are data, not exceptions, and they are deterministic:

- `LooseScrew` — bare cores, missing plate screws, unterminated run.
- `WrongTerminal` — live landed on the neutral (a rushed landing).
- `ReversedSwitch` — a switch landed on the neutral.
- `BrokenRun` — no run, or no cable pulled.
- `Overloaded` — wired, but the panel has no supply left for it.

Landing below `GameConstants.WireFaultQualityThreshold` lands the live on the
neutral. No randomness: the same tool always produces the same result, so a
reported bug is reproducible.

`ElectricalCircuit.Diagnose()` returns the multimeter readout — `NO CONTINUITY`
plus one line per fault, or `CONTINUITY OK` with the connected load.

### 1.5 Power accounting

`BreakerPanel.Allocate()` walks circuits in slot order and energises the ones
that fit inside `supplyKw`. Everything wired but unfunded stays
`Energised == false` and is reported as "without supply" — the arithmetic from
design doc 8.1, made literal.

Supply tiers live in `GameConstants` (`SupplyKwTierOne` … `TierFour`); upgrading
the mains is `panel.SetSupply(kW, slots)`.

## 2. Interface

UI Toolkit, not uGUI: the HUD is a document, styled by a real stylesheet, with no
prefab wiring to lose.

```
Assets/_Project/UI/Hud/
  Hud.uxml      layout, named elements, no logic
  Hud.uss       warm paper & ink, plus the blueprint variant
Assets/_Project/Scripts/UI/
  HudModel.cs   plain view data, raised once per batch of changes
  HudController.cs   reads the world, writes the model, pushes to the tree
```

`HudController` polls the real systems (`EconomyManager`, `PlayerInteractor`,
`MaterialInventory`) and updates only the labels whose values changed. It needs no
knowledge of wiring; a circuit's numbers reach it later through the panel card.

### 2.1 What is on screen

- Cash, with the currency suffix from the inspector.
- Day and season.
- Rating as five pips (0 = null/inspected, filled = stars).
- Pierogi per second, or "not selling".
- Held tool and its quality word (clean / fair / rough / powered).
- Carry load as units and a hairline bar.
- Crosshair.
- The interact prompt: the `IInteractable` line verbatim, the held tool, and a
  hold-to-work hairline.

The prompt stays a single line on purpose: whatever the interactable says is
what the player reads.

### 2.2 The blueprint variant

`hud--blueprint` on the root swaps the paper palette for cyan on navy. It is for
off-plan work that pays extra, so the HUD never implies a signed contract is
being measured. Toggle it with `HudController.SetBlueprintMode(true)`;
`EXTRA WORK` only appears in that mode.

### 2.3 What the HUD does not do yet

The Build Book, the phone, the inspector sheet and the monthly statement are not
built. The panel card (slots, load, faults) is the next UI piece, because it is
where the wiring arithmetic becomes visible.
