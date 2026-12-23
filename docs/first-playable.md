# First playable · The Bell Tolls

This plan tests the [game design](game-design.md). Milestone 1 proves one rescue in a headless simulation. Milestone 2 makes it playable. The larger prototype tests whether the same people are worth developing across different fights.

## Start with a rescue

Deploy a Knight and a Cleric against a bell keeper and a guard. The keeper advertises a heavy strike on the Knight at 3.00 seconds. An ordinary hit at 2.50 leaves the Knight at 40 of 100 HP. The strike deals 60. Mend restores 30 and takes 0.75 seconds. A healer waiting for HP below 50% finishes at 3.25, too late.

Give the Cleric Premonition and an order to Mend an ally facing lethal damage within one second. With the Cleric idle and the strike already committed, the forecast at 2.00 sees both hits. Mend lands at 2.75 and the Knight survives with 10 HP. Record the predicted death and the actual rescue side by side. Keep this as a fixed regression fixture.

Give both test Clerics an explicit Wait rule after their healing rules so the default attack cannot lock them into recovery. Start both incoming hits as scheduled events. At 20 ticks per second assert a forecast at tick 40, first hit at 50, predictive heal at 55 and heavy hit at 60. The reactive cast due at 65 fails because the target died. Stop the fixture after checking that outcome. Survival here is distinct from winning a complete fight.

The playable version also permits interrupting the windup or mitigating the strike. A player who figures out a simpler solution has succeeded. Repeat the threat on a visible schedule so the party still needs to finish the fight.

## Fixed formations and proposed targeting

Begin with two opposing 3×2 formations, mirrored and fixed after deployment. Treat each side as three lanes sharing a center line. The player's left lane faces the enemy on screen left. Use orthogonal adjacency within a formation. A diagonal cell never counts.

- A front-rank melee unit attacks the nearest occupied enemy lane, preferring its own. A front unit screens the back unit in that lane. Resolve equal distances from screen left to right.
- A back-rank melee unit can attack through an empty friendly front cell in its lane. Otherwise it needs Reach. Ranged attacks can select either enemy rank.
- Guard protects an orthogonally adjacent ally. Interception redirects damage without moving either unit. Preview the exact covered cells.
- If no legal action exists, wait and explain why. Warn before deployment if a character has no usable offensive action. Cap fights at 90 simulated seconds and show a timeout as a failed objective.

This makes an empty cell a real choice. Test whether changing one cell can save a fight. Revisit movement if too many fights collapse into static damage races.

## Technical architecture

Use a pure C# simulation and test suite with a Godot .NET desktop client. Start the standalone projects on .NET 10. Verify the client can reference the core in a tiny build and export test before investing in UI. Use a mutually supported target for the shared library. The standard Godot installation in this workspace needs a .NET-enabled counterpart for that test.

| Component | Owns | Boundary |
| --- | --- | --- |
| Core simulation | Battle state, timeline, targeting, actions, effects, forecasts | No engine types, real-time clock, file access or presentation callbacks |
| Content | Stable IDs, job, personal trait and ability definitions, encounter setups, keyword links | Validate references and combinations before a battle. Start with typed definitions and a small set of reusable effects. |
| Campaign | Roster, job points, named builds, scenario limits, attempt records | Constructs an immutable battle input. Only this layer applies rewards. |
| Replay and inspection | Snapshots, events, decision traces, predicted outcomes | Read-only queries by tick and unit, shared by the client and test runner |
| Godot client | Orders editor, formation, playback, tooltips, audio and animation | Requests a battle, then presents recorded facts at any speed |

At deployment, validate the loadout against the scenario's limits and resolve jobs, personal traits and learned skills into actions, triggers and modifiers. Each contribution carries a source ID for tooltips and traces. For example, Riposte invokes the same basic attack operation as the fallback, so a support that applies poison on basic hits works in both paths. A later equipment system can contribute through this same step. Leave inventory, gear slots, item definitions and loot out of the prototype.

Build a simple command-line runner first. Feed the same battle input to it and the client. Compare their event streams. Keep the simulation single-threaded until profiling gives a reason to change it.

### One authoritative timeline

Use 20 ticks per second. Use integer ticks, integer health and basis points for fractional modifiers with an explicit rounding rule. Keep stable IDs and iteration order. Version the random algorithm and record its seed. Start with fixed damage and deterministic targeting. Use the seed for any later rolls and never draw gameplay randomness for visual effects.

1. Resolve scheduled events in a documented order. Start with expirations, interrupts and protection, healing, then damage. Within a phase use stable source ID and event sequence. Apply deaths immediately. Cancel interrupted or dead actors' pending casts.
2. Process immediate reactions in causal order. Allow each reaction once per actor per originating action, including follow-up hits. Fail loudly on a runaway chain in tests.
3. Freeze the resulting state. All ready units read the same snapshot, evaluating orders from top to bottom. Break equal target scores by stable unit ID unless the selector specifies a formation tie-break.
4. Commit chosen actions together. Schedule impact at least one tick later. Recheck target legality at impact and log a miss or cancellation if invalid. Retry waiting units next tick.
5. Record state and explanations. Repeat until a side is defeated or the clock expires.

The exact tie order is a balance choice. Pin it in tests, show it to players and review whether one side systematically wins ties.

### Foresight without recursion

At step 3, lazily fork the decision snapshot once if a future condition is reached. In that fork, finish the current decision phase and simulate 20 ticks using the same rules with all forecast-dependent rules skipped. Preserve committed actions and ordinary decisions. Clone the random state. Never mutate the live battle or generate another forecast inside the fork.

Share the projection among all observers for this tick. Query the earliest lethal event within the horizon, including its target, source and tick. Keep that evidence with the chosen order. Two healers may both try to save the same person. Let the player see the duplication before adding coordination tools. Test that asking for a forecast without acting leaves the real trace identical.

### Replay, disclosure and stakes

Precompute the fight after deployment. Start with compact state snapshots every tick and a separate event log. At 90 seconds that is 1,800 transitions. Measure memory and latency with four units per side before optimizing. Store repeated waiting decisions as ranges if necessary.

Each consequential event links to its parent action, rule, source, target, tick and numeric breakdown. Each decision records skipped rules and their reasons. Tooltips and inspectors read the same definitions and resolved values as the simulator. Scrubbing reads the recording without running tactics again.

Keep the complete simulation trace for tests. Give the client a filtered view that exposes friendly decisions and observed enemy events. A replay at tick 40 must not reveal an unseen cast at tick 60 through a tooltip, future timeline marker or forecast explanation. Keep prior sightings separate from current facts. Apply the same visibility rules to both sides' predictive conditions so simulation access cannot become a way to query hidden enemy orders.

For default play, persist the committed input, rules version, seed and attempt ID before simulation. Save the outcome once, keyed by attempt ID. A restart resumes the same attempt or its recording. Practice copies the encounter into isolated state and never grants rewards. Initially allow practice of resolved contracts and standalone fixtures. Whether to allow rehearsal of a pending contract remains a design decision.

## Delivery sequence

| Milestone | Deliverable | Exit test |
| --- | --- | --- |
| 1 · Headless rescue | Two scripted teams, casts, damage, Mend, ordered conditions, bounded forecast and readable trace | Reproduce the death and rescue at the stated ticks. Repeat with the same input and compare every event. |
| 2 · First playable | The Bell Tolls in practice, editable orders and positions, selectable support, playback controls, nested keyword panels and decision inspector | A fresh player can explain the loss, change one thing, win and point to the decisive tick. Verify a second win without foresight. |
| 3 · Character workshop | Four named recruits, six jobs, transferable skills, free respec, saved builds, repeatable personal traits | Take the same recruit into two fights in different roles. Save, reload and verify identical behavior. |
| 4 · Five-contract prototype | Five authored encounters, job rewards, a persistent roster, default and practice modes | Complete a short series, recover after a default loss without retrying it and verify practice never changes the guild. |

For milestone 4, try a fixed series that advances after either result. Grant job points for participation and record victories. Show a final company record. This lets us test the cost of a loss without building an economy.

### Content budget for the five-contract prototype

Six jobs with three actives, one reaction and one support each give 30 learnable abilities. Add six defining innates, basic attacks and a small pool of personal traits. Start with one usable active per job and supply a few learned options on the recruits so early builds can differ.

| Job | Actives to try | Reaction | Support |
| --- | --- | --- | --- |
| Squire | Rally, Brace, Quick Strike | Cover | Steady Hands |
| Knight | Guard, Bash, Challenge | Retaliate | Stand Firm |
| Rogue | Venomous Thrust, Feint, Backstab | Riposte | Exploit Weakness |
| Cleric | Mend, Cleanse, Ward | Last Rites | Overflow |
| Mage | Spark, Chain Lightning, Silence | Static Discharge | Concentration |
| Chronomancer | Hasten, Delay, Borrowed Time | Rewind Wound | Premonition |

These names reserve design space. Implement only what each milestone exercises. Use ordinary player builds for opponents and identify any exceptional encounter rule in the briefing.

| Contract | Question | Answers to demonstrate |
| --- | --- | --- |
| The Bell Tolls | Can you survive a telegraphed hit? | Predict, interrupt or protect |
| Fungal Grotto | Can you outlast stacking poison? | Cleanse, sustain or focus the applier |
| Glass Choir | Can you break synchronized casts? | Silence, stagger or burst down one caster |
| Iron Phalanx | Can you crack adjacency-based defense? | Bypass armor, pick off a support or break a link |
| The Last Watch | Can you handle poison while protecting someone from the bell? | Split duties or race one threat with concentrated damage |

Defer route generation, buildings, recruitment economy, permadeath, all equipment, free movement and advanced time manipulation. Keep the causal explanations, nested tooltips and replay in the first playable. They are how a player learns to author better orders.

## Milestone 1 completion checks

- Run the two rescue cases from the command line. Print the tick, actor, rule, target, effect and resulting HP. Show why the reactive cast failed.
- Compare canonical event sequences across fresh runs with the same input and seed. Include equal-tick healing and damage, plus deterministic target ties.
- Test two forecasters. Both see ordinary actions and already committed casts, neither sees the other's new forecast-based decision. Both can choose the same rescue. Verify a forecast never advances live random state or creates another forecast.
- Leave the roster, full job editor, discovery journal, persistence, client and wider ability catalog for subsequent milestones.

## Playtest questions

1. Can someone predict who will be attacked before pressing Start?
2. Can they explain a failure without reading a raw log or asking the designer?
3. Did a job learned earlier change a later decision? Did any support feel compulsory?
4. After a win, do they voluntarily try a different solution in practice?
5. Does a one-attempt loss feel like a consequence of their plan, or a rule the game failed to explain?
