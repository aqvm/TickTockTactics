# Tick Tock Tactics

A single-player tactical autobattler about teaching a persistent company of mercenaries how to fight together.

- [Game design document](docs/game-design.md) covers the player experience, settled decisions and proposed character rules.
- [First playable](docs/first-playable.md) covers the architecture, encounter plan and playtest criteria.

## Milestone 2 · Practice build

On the development machine, launch `Builds/Windows/TickTockTactics.exe`. Keep the executable, pack and data folder together. Local builds and tool downloads are ignored by Git.

Try the opening plan first. Space starts or pauses combat. Select a character to inspect its latest decision or observed action. Drag the timeline, step with the arrow keys or select an event in the log. Gold gauges show unit readiness. The inspector lists resolution order and Speed. Press R for another attempt.

In setup, select an ally and use **Move unit** to relocate or swap. Click an order to cycle through the available condition and action pairs. **Up** moves it earlier. The first matching order wins. If none matches, the unit makes its basic attack. Equipping Premonition inserts a predictive Mend if a slot is free. Right-click a highlighted rule to pin its explanation, Enter to follow a link and Esc to go back.

The current editor offers a small set of preset rules. There is no mid-fight intervention. Practice does not save progress. The full fight continues beyond the short regression scenario below.

### Build the practice client

Use .NET 10 and Godot 4.8 stable .NET for Windows x64. Extract the editor under `.tools/Godot_v4.8-stable_mono_win64/` so [the local package source](Client/NuGet.Config) can read the bundled SDK packages. From the repository root run

```powershell
dotnet build Client/Client.csproj -m:1
& .tools/Godot_v4.8-stable_mono_win64/Godot_v4.8-stable_mono_win64.exe --path Client
```

For Windows export, extract `templates/windows_release_x86_64.exe` from the matching mono export templates into `.tools/`, create `Builds/Windows/` and add `--headless --export-release Windows` to the editor invocation. The editor uses its own [solution](Client/Client.sln) to leave the standalone simulation independent of Godot.

Run `Builds/Windows/TickTockTactics.exe -- --smoke` for a scripted rendering and input check. The game saves test frames under its Godot user data directory and exits. Use `dotnet test Tests -m:1` to test the battle rules and both winning plans independently.

## Milestone 1 · The Bell Tolls

Run the headless demonstration from the repository root with the .NET 10 SDK. Godot is unnecessary for this milestone.

```powershell
dotnet run --project Demo
```

Both teams start with the same positions and incoming strikes. In the second run the Cleric has Premonition and one extra order above her ordinary heal. Watch what she does while the Knight is still at full health.

| Tick | Seconds | Reactive | Premonition |
| ---: | ---: | --- | --- |
| 25 | 1.25 | 60 HP | 60 HP |
| 40 | 2.00 | Light Bolt, Knight at 60 HP | Predict death and Mend to 90 HP |
| 50 | 2.50 | 20 HP | 50 HP |
| 60 | 3.00 | Knight dies | Knight survives with 10 HP |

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
- [Timeline](Simulation/Simulation.cs) resolves shared turns by Speed, tactic position and seeded draw. Death cancels unresolved actions.
- [Orders](Simulation/Decisions.cs) evaluates every ready actor before committing any choice. All seers share one projection per tick. The projection simulates ordinary decisions through the next 20 ticks or the scenario end, whichever comes first.
- [Rescue tests](Tests/RescueTests.cs) and [timeline tests](Tests/TimelineTests.cs) pin the timing, causality, forecast isolation, target selection and tie rules.
