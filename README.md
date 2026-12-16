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
