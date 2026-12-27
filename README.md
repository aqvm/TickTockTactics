# Tick Tock Tactics

A single-player tactical autobattler about teaching a persistent company of mercenaries how to fight together.

- [Game design document](docs/game-design.md) covers the player experience, settled decisions and proposed character rules.
- [First playable](docs/first-playable.md) covers the architecture, encounter plan and playtest criteria.

## Milestone 3F · Six playable jobs and The Ninth Bell

Open the Windows build and select **Character workshop** from the tutorial. The six jobs are available immediately. The [Knight](docs/game-design.md#knight-in-the-workshop), [Cleric](docs/game-design.md#cleric-in-the-workshop), [Herald](docs/game-design.md#herald-in-the-workshop), [Thief](docs/game-design.md#thief-in-the-workshop), [Mage](docs/game-design.md#mage-in-the-workshop) and [Chronomancer](docs/game-design.md#chronomancer-in-the-workshop) have their full kits. Personal traits remain provisional. The workshop and tutorial share the simulation. Tutorial characters use their original fixed profiles.

Choose **Try teams** to experiment with the [six-job playtest](docs/six-job-playtest.md) builds. **Next team** and **Previous** discard trial edits. **Return** restores your original company, including unsaved changes. Trial mode never writes your company save. Trials 6 and 7 demonstrate the risk and reward of Sight. Trials 8 and 9 face the rival company **Cannons**, which you can also select after The Ninth Bell in trial mode. Return from a fight to see per-order use counts through the last tick you watched.

### Try the offensive tactics puzzle

In **Try teams**, go to trial 10, **Switch point**. Agnes opens with Aether Rupture against two or more targets. Fight The Shifting Sands, then change only the minimum target count. Inspect her choice at tick 84. [Balance notes and spoilers](docs/balance-review.md) cover the outcome and explain the changes since the original playtest.

### Race The Ninth Bell

1. From the starting workshop, put Benedict on Chronomancer. Learn and equip Future Focus, A Stitch in Time, Time Stop and Prescience. Keep Hasten.
2. In **Tactics** remove any obsolete orders. Add Future Focus with **HP below 50%** and **Sight** on. Then add A Stitch in Time and Hasten in that order with **Always** and Sight off.
3. Cycle the encounter to **The Ninth Bell**. Test the formation. Both sides can finish nine wards at tick 67. Inspect a warded Hit and watch the counts beside the back ranks.
4. Give Mathilde a way to hit the enemy Chronomage during preparation. Compare a single Aether Rupture against a five-Hit Arcane Battery once the wards are up.

Normal playback takes 0.15 seconds per tick. A Speed 60 unit takes about five seconds per action. Speed controls and Skip change how you watch the recording. The sim still uses 20 ticks per simulated second, so the command-line timestamps below run three times faster.

### Try Oswin in The Shifting Sands

1. Keep Mathilde and Benedict in the center lane. Place Oswin in Back 1 and Agnes in Back 3. Cycle **Encounter** to **The Shifting Sands**.
2. On Oswin's **Abilities** page, learn and equip Aether Rupture, Feedback, Spell Snare and Focal Point for 1 Mage point each. Arcane Battery starts equipped.
3. Under **Tactics**, add an order. Cycle its action to Aether Rupture, leave **Most enemies** selected and choose **Enemies in area ≥ 3**. Add Arcane Battery below it with **Always**.
4. Test formation. Pause at tick 24 to see the Dancer swap with the Guard. Spell Snare fires at the Dancer and chains. At tick 29 inspect a focused Hit and its highlighted 2×2 square.
5. Remove the first order to try Battery alone. Compare the five attacks and their chains with the area damage. Try Feedback below a Battery order with **Feedback ≥ 50%**. Watch for Spell Snare spending the bonus before Oswin's turn.

All combat HP and flat damage, healing and armor now use ten times the old units. Power drives basic attacks and scaling spells. Speed, percentages, Readiness and timing retain their old units. Existing workshop builds keep their spell slots. Flare becomes Arcane Battery and Firebolt becomes Aether Rupture, returning one point for learned Firebolt.

### Disappear in The Bell Tolls

1. Start with Mathilde directly in front of Benedict. In **Career**, switch Mathilde's primary job to Thief. Exploit Opening comes equipped.
2. Learn and equip Smoke Bomb, Caltrops, Opportunist and Hooded Figure for one Thief point each.
3. In **Tactics**, add an order and click its action once to select Smoke Bomb. Add another order for Exploit Opening. Leave both on Always.
4. Test the formation. At 3.00s both allies hide and trade places. At 3.75s the Guard forfeits. At 6.00s click Mathilde's damage entry to inspect Throwing Knife and Backstab.
5. Replace Smoke Bomb with Caltrops and set its condition to **No Caltrops**. Compare enemy turn timing. For another experiment, give a Knight Opportunist and Tempered Steel together.

### Fly the standard in Arrow Storm

1. Start with Mathilde and Benedict in their original positions. Select **Agnes**. In **Abilities**, learn and equip Lead by Example, Take Cover! and Rally to Me! for one Herald point each. Defend the Standard! is already equipped.
2. In **Formation**, place Agnes in Back 1, beside Benedict. Cycle **Encounter** to **Arrow Storm**. Choose **Test formation** and select Agnes.
3. At tick 25 she plants the flag and gives Benedict 5 Readiness. At tick 34 she avoids Volley. At tick 65 the second wave of Double volley lowers the flag. At tick 75 she replants it.
4. Try benching Benedict and removing Take Cover! from Agnes. At tick 259, select Rally to Me! in the log. Mathilde gains 150 current and maximum HP when Agnes falls. The next Hit arrives on the same tick.
5. Try borrowed supports on the **Standard** page. A Herald can carry three distinct supports from any jobs. An ordinary job can use one Herald support without a flag. When changing away from Herald, the first support stays equipped. Save a named build before switching to keep the full setup.

Workshop saves now use version 3. Older Rogue jobs become Thief, including secondary jobs, point balances and presets. Slice becomes Exploit Opening and Counter becomes Opportunist. Loading a version 1 company converts single supports and named builds, retires the placeholder Aid and Rally spells and associated orders, and refunds their training points. Existing Herald builds start with Defend the Standard! and retain portable supports and reactions. The next manual save keeps the previous file as a backup.

### Try Benedict in Fungal Grotto

1. In the workshop, click **Encounter** at the bottom right to switch from The Bell Tolls to **Fungal Grotto**. Start with Mathilde and Benedict in their original positions. Try the starting plan once.
2. Select Benedict. Under **Abilities**, learn and equip Purify. Under **Tactics**, keep Mend below 50% first. Add a second order, click its action to cycle from Mend to Purify and leave **Always** selected. Purify skips allies with nothing to remove. Test again.
3. Learn and equip Sanctuary, Mercy and Divine Triage. Keep the same two orders. At tick 134 (20.10s), click **Mercy + Triage** in the log to inspect the heal and the Readiness gain.
4. Try changing Purify to **Poison stacks ≥ 4**. Compare how often Benedict fires Light Bolt and how much damage Mathilde takes. To try Sanctuary, add it with **No Sanctuary** and compare which Hit spends the ward.

The encounter choice is local to the workshop session. A saved Recover reaction now equips Mercy and costs one fewer Cleric point.

### See Interpose at nine seconds

1. With the starting roster, select Mathilde. In **Abilities** learn and equip Crosscut, Defensive Formation, Interpose and Tempered Steel for 1 Knight JP each. Shield Bash starts equipped.
2. In **Tactics**, put Formation with **No protection** first and Crosscut with **Always** second. Click each field to cycle it.
3. Select Benedict and move him to Front 3 beside Mathilde in Front 2. Select **Test formation**.
4. Pause at tick 60 and click **Bell strike → Mathilde**. Of the 400 damage aimed at Benedict, she takes a share of 200. Formation prevents 30 and Plate Armor prevents 50. She loses 120 HP and banks 20 damage. Benedict loses 170 HP.
5. Try moving Benedict back behind Mathilde. Alternatively, put Shield Bash above Crosscut with a Readiness threshold and watch the enemy's next turn move.

### Try a screened Knight from a fresh build

1. Select Mathilde. In Career pick Mage as her secondary job.
2. Under Abilities choose Mage, learn Aether Rupture and equip it. In Tactics add an order, cycle its action to Aether Rupture and condition to **Basic out of reach**.
3. In Formation move Mathilde into Benedict's back cell. They swap. Test formation and inspect Mathilde's first action. Remove the Aether Rupture order for comparison.
4. Under Abilities you can also learn Opportunist from Thief and equip it independently of both jobs. Watch the gold reaction dot and the reaction status in the inspector.

**Save build** stores slots and orders under the current recruit. Click the build name to cycle saved builds, then Apply build. Training and personal aptitudes stay with the recruit. Refunds preserve named builds and flag missing skills. **Save company** writes the whole workshop including named builds to `%APPDATA%/Godot/app_userdata/Tick Tock Tactics/workshop.json`. It keeps the previous file as a .bak. Reload discards unsaved changes. The smoke test uses a separate file.

The [workshop library](Workshop/Company.cs) compiles validated builds into combatants. [Catalog](Workshop/Catalog.cs) defines job profiles and skills. Four recruits can be edited freely, including combinations outside the sampler's point budget.

## Milestone 2 · Practice build

On the development machine, launch `Builds/Windows/TickTockTactics.exe`. Keep the executable, pack and data folder together. Local builds and tool downloads are ignored by Git.

Try the opening plan first. Space starts or pauses combat. Select a character to inspect its latest decision or observed action. Drag the timeline, step with the arrow keys or select an event in the log. Gold gauges show unit readiness. The inspector lists resolution order and Speed. Press R for another attempt.

In setup, select an ally and use **Move unit** to relocate or swap. Click an order to cycle through the available condition and action pairs. **Up** moves it earlier. The first matching order wins. If none matches, the unit makes its basic attack. Equipping Prescience inserts a predictive Mend if a slot is free. Right-click a highlighted rule to pin its explanation, Enter to follow a link and Esc to go back.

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
