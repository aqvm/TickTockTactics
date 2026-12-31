# Tick Tock Tactics

A single-player tactical autobattler about teaching a persistent company of mercenaries how to fight together.

- [Game design document](docs/game-design.md) covers the player experience, settled decisions and proposed character rules.
- [First playable](docs/first-playable.md) covers the architecture, encounter plan and playtest criteria.

## Milestone 4 · Company Hall

Run `Builds/Milestone4/TickTockTactics.exe`. Select **Campaign** in the workshop for the persistent six-person roster. Select a recruit in the hall to train them, **Career** to change jobs, or **Formation** to swap a reserve into the party. **Save & return to hall** keeps roster edits. Select **Set out** under any of the three expeditions. The workshop's **Try Relay** shortcut is separate from the campaign.

Select **Field journal** under an expedition to review enemy actions and winning plans or practice a discovered wave. Press **R** at the end of a practice replay to revise the same wave. **Recall win** restores positions and rotations for compatible parties. Run `dotnet run --project Lab -c Release -- expeditions` for the [opening lineup study](docs/expeditions.md).

Export with `--headless --export-release Windows ../Builds/Milestone4/TickTockTactics.exe` after creating `Builds/Milestone4/`. Run the executable with `-- --smoke` to exercise both unlocks and campaign persistence using separate test files.

### The Bell Foundry · Standalone trial

Choose **Bell Foundry** in the workshop. Bring two to four recruits. Rearrange slots and formation before each wave. Press **R** to skip playback and again to advance. A loss ends the attempt. See [expeditions](docs/expeditions.md) for the rules and remaining campaign work.

To export this version separately, create `Builds/Foundry/` and use `--headless --export-release Windows ../Builds/Foundry/TickTockTactics.exe` with the editor invocation below.

## Four-beat rotations

Four-slot rotations are the primary design. The client opens directly in the workshop. See the [reaction budget](docs/reaction-budget.md) for the Opportunist, Mage and Mercy changes. The [experiment notes](docs/rotation-experiment.md) cover controls, design decisions, the timing puzzle and results. The original tactics client and walkthrough remain in the history at `3457b07`. Earlier milestone documents describe that design.

Run `Builds/Rotations/TickTockTactics.exe` with the pack and data directory beside it. Local builds are ignored by Git. Choose **Try teams** to play the timing challenge. For your own recruits, use **Career**, **Abilities**, **Rotation** and **Formation**, then **Test formation**. Drag or click two slots to swap. Press **T** for observed turns and **R** to revise. Save company writes to `user://rotations.json` separately from the tactics client.

### Build the practice client

Use .NET 10 and Godot 4.8 stable .NET for Windows x64. Extract the editor under `.tools/Godot_v4.8-stable_mono_win64/` so [the local package source](Client/NuGet.Config) can read the bundled SDK packages. From the repository root run

```powershell
dotnet build Client/Client.csproj -m:1
& .tools/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64.exe --path Client
```

For Windows export, extract `templates/windows_release_x86_64.exe` from the matching mono export templates into `.tools/`, create `Builds/Rotations/` and add `--headless --export-release Windows` to the editor invocation. The editor uses its own [solution](Client/Client.sln) to leave the standalone simulation independent of Godot.

Run `Builds/Rotations/TickTockTactics.exe -- --smoke` for a scripted rendering and input check. The game saves test frames under its Godot user data directory and exits. Use `dotnet test Tests -m:1` to test the battle rules and both winning plans independently.

## Milestone 1 · The Bell Tolls

Run the headless demonstration from the repository root with the .NET 10 SDK. Godot is unnecessary for this milestone.

```powershell
dotnet run --project Demo
```

Both teams start with the same positions and incoming strikes. In the second run the Cleric has Prescience and one extra order above her ordinary heal. Watch what she does while the Knight is still above half health.

| Tick | Seconds | Reactive | Prescience |
| ---: | ---: | --- | --- |
| 25 | 1.25 | 600 HP | 600 HP |
| 40 | 2.00 | Light Bolt, Knight at 600 HP | Predict death and Mend to 900 HP |
| 50 | 2.50 | 200 HP | 500 HP |
| 60 | 3.00 | Knight dies | Knight survives with 100 HP |

The command-line exercise ends here. The practice client plays through to a victory, defeat or timeout.

## Inspect and verify

```powershell
dotnet run --project Demo -- --all
dotnet run --project Demo -- --json
dotnet test Tests -m:1
```

The default view hides skipped rules. Use `--all` to see each decision, or `--json` for both complete recordings including battle inputs, version, seed, per-tick frames and ordered events. This developer view includes enemy decisions. Follow a `ActionId` to its impacts and a cancellation's `CausedBy` to the action responsible.

## Code map

- [Scenario](Simulation/BellTolls.cs) defines both teams and starting speeds. Change the healing threshold from 50 to 75 to save the Knight without foresight.
- [Model](Simulation/Model.cs) defines immutable battle inputs and recordings. Rule zero is the automatic basic attack.
- [Timeline](Simulation/Simulation.cs) resolves turns by Speed and seeded draw. Reactions finish before the next decision.
- [Orders](Simulation/Decisions.cs) evaluates one actor at a time. Each seer projects the remaining turns from current state. The [projection](Simulation/Foresight.cs) lasts until the observer’s next turn, death or the end of battle. All units with predictive orders remain passive.
- [Rescue tests](Tests/RescueTests.cs) and [timeline tests](Tests/TimelineTests.cs) pin the timing, causality, forecast isolation, target selection and tie rules.
