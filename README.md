# Tick Tock Tactics

A single-player tactical autobattler about teaching a persistent company of mercenaries how to fight together.

- [Game design document](docs/game-design.md) covers the player experience, settled decisions and proposed character rules.
- [First playable](docs/first-playable.md) covers the architecture, encounter plan and playtest criteria.

## Milestone 1 · The Bell Tolls

Run the headless demonstration from the repository root with the .NET 10 SDK. Godot is unnecessary for this milestone.

```powershell
dotnet run --project Demo
```

Both teams start with the same positions and incoming strikes. In the second run the Cleric has Premonition and one extra order above her ordinary heal. Watch what she does while the Knight is still at full health.

| Tick | Seconds | Reactive | Premonition |
| ---: | ---: | --- | --- |
| 40 | 2.00 | Wait | Predict death at tick 60 and begin Mend |
| 50 | 2.50 | 40 HP, begin Mend | 40 HP, already casting |
| 55 | 2.75 | 40 HP | 70 HP |
| 60 | 3.00 | Knight dies | Knight survives with 10 HP |
| 65 | 3.25 | Mend loses its target | Knight still has 10 HP |

The exercise ends here. A complete playable encounter, other solutions and the graphical inspector belong to milestone 2.

## Inspect and verify

```powershell
dotnet run --project Demo -- --all
dotnet run --project Demo -- --json
dotnet test Tests -m:1
```

The default view hides repeated waiting and skipped rules after the opening tick. Use `--all` to see each decision, or `--json` for both complete recordings including battle inputs, version, seed, per-tick frames and ordered events. This developer view includes enemy decisions. Follow a `CastId` to its impacts and a cancellation's `CausedBy` to the cast responsible.

## Code map

- [Scenario](Simulation/BellTolls.cs) defines both teams, their orders and the two opening attacks. Try changing Mend's cast time from 15 to 10 ticks. The reactive heal will land on the same tick as the strike and resolve first.
- [Model](Simulation/Model.cs) defines immutable battle inputs and recordings. Rule zero is the automatic basic attack.
- [Timeline](Simulation/Simulation.cs) resolves interrupts, healing and damage in that order, then checks for defeat or the time limit before taking new decisions. A cancelled cast keeps its original recovery deadline.
- [Orders](Simulation/Decisions.cs) evaluates every ready actor before committing any choice. All seers share one projection per tick. The projection retains committed casts and simulates ordinary decisions through the next 20 ticks or the scenario end, whichever comes first.
- [Rescue tests](Tests/RescueTests.cs) and [timeline tests](Tests/TimelineTests.cs) pin the timing, causality, forecast isolation, target selection and tie rules.
