# DynaK

2D missile "design" game (Unity 2022.3.62f2, Built-in Render Pipeline). The player lays out throttle and
lateral-force nodes on a timeline in a planning mode, then a deterministic simulation replays the plan.
The goal is to fly through a maze and hit the target at or above a minimum impact speed.

The simulation is a **dense discrete** model (integer fixed-point state, fixed `dt = 1/120 s`, quantised
controls), not precise continuous physics. See the overall plan for the full design.

## Open the project

1. Install Unity Hub and Unity Editor **2022.3.62f2**.
2. In Unity Hub choose *Add project from disk* and select this folder.
3. Open `Assets/Scenes/SampleScene.unity`.

Unity regenerates `Library/`, `Temp/`, `Logs/` and `Packages/packages-lock.json` on first open (the first three are git-ignored). Commit the resulting `packages-lock.json`.

Always commit `.meta` files together with their assets.

## Layout

```
Assets/DynaK/
  Sim/    DynaK.Sim    pure C# (noEngineReferences): fixed-point math, Plan, Simulator,
                       CollisionGrid/GridMarch, LevelSpec+JSON, trajectory + hash
  Game/   DynaK.Game   Unity gameplay layer (references Sim): LevelData SO, LevelLoader,
                       LevelScenePreview gizmos, SimToWorld
  Game/Editor/         DynaK.Game.Editor: LevelData JSON import/export inspector
  UI/     DynaK.UI     Unity UI layer (references Game + Sim)
  Levels/              authored levels (dogleg.json + Dogleg.asset)
  Tests/EditMode/      DynaK.Tests (NUnit); Sim/ holds engine-free tests shared with dotnet
Assets/Scenes/         scenes
dotnet/                csproj files that compile Assets/DynaK/Sim and its tests without Unity
tools/                 one-off generators (e.g. the sine lookup table)
```

`DynaK.Sim` must never reference `UnityEngine`, use `float`/`double` in simulation state, or call
`Math.Sin/Cos`. Simulation rules live in `Assets/DynaK/Sim` and are covered by tests in
`Assets/DynaK/Tests/EditMode/Sim`.

## Levels (M4)

- Authoring source of truth for CI: `Assets/DynaK/Levels/*.json` (parsed by `LevelSpecJson` in `DynaK.Sim`).
- Unity: create/edit a `LevelData` asset (`Create > DynaK > Level Data`), or import JSON from the LevelData inspector.
- Scene gizmos: add a `LevelScenePreview` component, assign the LevelData, enable **Show Collision Grid**.
  Walls/target/start/bounds draw on the ground plane (XZ); dilated collision cells overlay as quads.
  Local Unity verification is required for the gizmo view (cloud CI has no Unity license).

## Planning sandbox (M5–M8)

Local Unity check (cloud has no Unity license):

1. Open Unity **2022.3.62f2**, create/open a scene.
2. Add an empty GameObject → `PlanningSandbox`. Assign `Level` = `Assets/DynaK/Levels/Dogleg`, and optionally fill `Levels` with Dogleg / Straight / Hairpin / Corridor / Thrifty.
3. Press Play. You should see extruded walls, ground, missile + ghost, speed-coloured trajectory, impact marker, orbit camera, bottom timeline, Execute button, propellant bar, min-speed badge, and level select.
4. Controls: RMB / Alt+LMB orbit, MMB pan, scroll zoom, `1` top-down, `2` oblique, `3` follow missile, Ctrl+Z/Y undo/redo, Delete remove node, double-click ground to re-focus. Touch: one-finger orbit, two-finger pinch-zoom / pan (above the timeline).
5. Scrub the timeline playhead to move the ghost missile; the playhead HUD shows speed / fuel / controls at that tick. An orange mark on the timeline is propellant exhaustion (if any).
6. **Execute** (or `Space` in Planning): locks the plan, hash-checks preview vs a fresh `Simulator.Run`, plays back, then shows Result. **Adjust plan** / **Retry** (`R`) return to Planning with the same Plan.
7. During Executing: `Space` pauses/resumes; `1×` / `2×` change speed; optional camera follow via `FollowOnExecute`.

Example levels (JSON + LevelData): `dogleg`, `straight`, `hairpin`, `corridor`, `thrifty` (reduced propellant).

Engine-free pieces covered by `dotnet test`: trajectory thinning/sampling, plan editing + undo, execution consistency gate, trajectory insights (propellant / impact), sample level JSON bake.

## Running the simulation tests (no Unity needed)

Requires the .NET 8 SDK.

```bash
dotnet test dotnet/Tests/DynaK.Tests.csproj
```

`dotnet/Sim/DynaK.Sim.csproj` compiles the same source files Unity compiles through
`DynaK.Sim.asmdef`; the test project compiles the same NUnit tests Unity's EditMode runner uses.
The csproj files live in `dotnet/` (not the repo root) so they do not collide with the project files Unity
generates for each asmdef.

In Unity, open the project with 2022.3.62f2 and run EditMode tests from Window > General > Test Runner.
