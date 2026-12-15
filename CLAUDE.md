# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

A Unity 6 (6000.3.19f1) multiplayer game built on Photon Fusion 2, using the Universal Render Pipeline. It's a social-deduction / co-op survival game: players harvest resources and contribute them to a shared build site while a hidden "traitor" minority can sabotage progress and eliminate players; the group periodically votes to expel a suspect.

All game-specific code lives under `Assets/_scripts`. Everything else under `Assets/Photon` (Fusion SDK, FusionDemos sample, FusionMenu sample) is third-party/vendored — treat it as reference material, not code to casually modify. `Assets/ithappy`, `Assets/MR POLY`, and `Assets/PurePoly` are purchased asset packs (models/art).

There is no separate git repository initialized for this working directory.

## Working with this codebase

This is a Unity Editor project, not a CLI-buildable one — there is no npm/dotnet-CLI build, lint, or test command to run from the shell. Development happens by opening the project in Unity Editor (version **6000.3.19f1** — must match `ProjectSettings/ProjectVersion.txt`) and using Play Mode / the Test Runner window.

- **Build/compile check**: opening the project and letting Unity recompile is the practical way to verify C# changes; the generated `.csproj`/`.slnx` files at the repo root reflect Unity's assembly layout and can be used for IDE-side compilation checks (e.g. `dotnet build` against `Assembly-CSharp.csproj`), but the source of truth is the Editor.
- **Tests**: the `com.unity.test-framework` package is present but there are no project-authored tests under `Assets/_scripts` — only vendored package tests in `Library/PackageCache`. If adding tests, use Unity's Test Runner (EditMode/PlayMode) conventions.
- `builds/` and `builds.zip` are build output, not source.

## Architecture

### Networking model (Photon Fusion 2)

Fusion uses a client-server-authoritative model with tick-based simulation. Key conventions used throughout `Assets/_scripts`:

- **State authority**: gameplay-affecting mutations are gated with `Object.HasStateAuthority` checks (see `RoundManager`, `PlayerHealth`). Only the state authority (host/server) advances round phases, assigns roles, and resolves outcomes.
- **Networked properties**: game state that must sync (`RoundManager.CurrentPhase`, `PlayerInventory.Wood/Copper/Steel/Gold`, `BuildSite.CurrentStageIndex`, etc.) is exposed via `[Networked]` properties with private setters, mutated only through methods, not directly by consumers.
- **Input flow**: `InputProvider` (implements `INetworkRunnerCallbacks.OnInput`) polls raw `UnityEngine.Input` once per client and packs it into `NetworkInputData` (a `struct : INetworkInput` with `MoveDirection` + a `NetworkButtons` bitset defined by the `InputButton` constants in the same file). Networked behaviours read it via `GetInput<NetworkInputData>(...)` inside `FixedUpdateNetwork()`. Edge-triggered actions (interact, sabotage, vote) compare against a cached `_prevInputButtons` and use `WasPressed(...)` — follow this pattern for any new input-driven action rather than polling `Input` directly inside a `NetworkBehaviour`.
- **RPCs**: client → server requests use `[Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]` (e.g. `VotingSystem.RPC_Vote`, `PlayerSabotage.RPC_RequestEliminate`/`RPC_RequestSabotageBuild`). Server → all/target broadcasts use `[Rpc(RpcSources.StateAuthority, RpcTargets.All)]` with an optional `[RpcTarget]` parameter (e.g. `PlayerRole.RPC_AssignRole`). Every server-side RPC handler that performs a privileged action re-validates the caller (e.g. `PlayerSabotage` re-checks `RoundManager.IsPlayerTraitor` before acting) — do not trust client-supplied intent without that check.
- **Rendering vs. simulation**: `BuildSite.Render()` overrides `NetworkBehaviour.Render()` to react to networked state changes on every rendered frame across all clients (not just the state authority), separate from `FixedUpdateNetwork()` simulation logic.
- Cross-object lookups mostly use `FindFirstObjectByType<T>()` (e.g. to locate the singleton `RoundManager`/`VotingSystem` from player scripts) rather than injected references — there's exactly one of each per scene.

### Round/game flow

`RoundManager` (`Assets/_scripts/Game/RoundManager.cs`) drives the game loop as a simple state machine over `RoundPhase { Harvest, Voting, Resolution }`, timed with Fusion's `TickTimer`. On spawn, the state authority calls `AssignRoles()` (randomly picks `_traitorCount` players into a `HashSet<PlayerRef>`) then starts the `Harvest` phase. Phase transitions happen in `FixedUpdateNetwork()` when `_phaseTimer` expires. `VotingSystem` (separate `NetworkBehaviour`, tallies votes server-side via RPC) is queried by `RoundManager.ResolveVoting()` at the end of the `Voting` phase to determine who's expelled and whether the traitor was caught.

### Player scripts (`Assets/_scripts/Player`, `Assets/_scripts/Networking`)

Player-object behaviours are split by concern, one `NetworkBehaviour` per file, all attached to the player prefab: `PlayerMovement` (CharacterController-based, driven by `NetworkInputData.MoveDirection`), `PlayerInteract` (E key, sphere-overlap search for `FusionDemo.IInteractable`), `PlayerSabotage` (Q key, traitor-only elimination/sabotage RPCs), `PlayerVoting` (V key, sphere-overlap vote-by-proximity), `PlayerRole` (traitor flag, server-assigned), `PlayerHealth` (elimination state), `PlayerInventory` (per-material counts: Wood/Copper/Steel/Gold).

### World interactables (`Assets/_scripts/World`, namespace `FusionDemo`)

`ResourceNode` and `BuildSite` implement `FusionDemo.IInteractable` (defined in the vendored `Assets/Photon/FusionDemos/IntroSample/Sample/Scripts/IInteractable.cs`) and are invoked by `PlayerInteract`'s overlap-sphere search. `ResourceNode` grants a material per hit and depletes/respawns on a `TickTimer`. `BuildSite` is a multi-stage structure (`PlaneStage[]`) that consumes materials from a contributing player's `PlayerInventory` to fill per-material progress counters, advances `CurrentStageIndex` when a stage's requirements are met, and reveals stage visuals / material pile visuals in `Render()`. Traitors can reduce its progress via `SabotageProgress()`.

Note: `BuildSite`/`ResourceNode` are in the `FusionDemo` namespace (matching the vendored `IInteractable` interface's namespace) while every other script in `Assets/_scripts` uses the global namespace — keep this in mind when adding new `IInteractable` implementers or referencing these types elsewhere.

### UI

`HUDManager` is a plain `MonoBehaviour` (not networked) that polls the local player's `PlayerInventory`/`PlayerRole` and the scene's `RoundManager`/`BuildSite` every `Update()` via `FindFirstObjectByType` and pushes values into TextMeshPro/UI Slider fields — it does not use events despite `PlayerInventory.OnInventoryChanged` and `RoundManager.OnPhaseChanged` existing.

### Scenes

Only one scene is currently wired up: `Assets/Scenes/SampleScene.unity`.