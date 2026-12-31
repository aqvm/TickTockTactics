# First playable · The Bell Tolls

This plan tests the [game design](game-design.md). Milestone 1 proves one rescue in a headless simulation. Milestone 2 makes it playable. The larger prototype tests whether the same people are worth developing across different fights.

## Start with a rescue

The tutorial preserves a fixed 1000 HP Knight without Plate Armor. The workshop uses the [full Knight profile](game-design.md#knight-in-the-workshop). The guard hits for 400 at ticks 25 and 50, then the bell keeper hits for 400 at tick 60. The Cleric first acts at tick 40. Her next turn comes at tick 80.

At 600 HP the Knight is above the ordinary healing threshold. The Cleric fires Light Bolt. The Knight falls to the bell. With Prescience the Cleric predicts the death one second ahead and uses Mend immediately. The Knight has 900 HP after Mend and survives with 100. A broader healing rule also wins without foresight.

Stop the regression scenario after tick 60. In practice continue until one side falls or time runs out. The original cast-based milestone is preserved in commit 25c3361.

## Formations and targeting

Begin with two opposing 3×2 formations, mirrored and stationary except for explicit displacement. Smoke Bomb swaps two allies in the same lane. Record each cell in replay frames and use live positions for reach and adjacency. Treat each side as three lanes sharing a center line. The player's left lane faces the enemy on screen left. Use orthogonal adjacency within a formation. A diagonal cell never counts.

- A front-rank melee unit attacks the nearest occupied enemy lane, preferring its own. A front unit screens the back unit in that lane. Resolve equal distances from screen left to right.
- A back-rank melee unit can attack through an empty friendly front cell in its lane. A screened Thief switches to throwing knives. Other screened melee units need a legal learned alternative or forfeit their turn. Ranged attacks can select either enemy rank.
- Interpose protects an orthogonally adjacent ally. It splits the Hit without moving either unit. Preview the exact covered cells.
- Cap fights at 90 simulated seconds and show a timeout as a failed objective.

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

At deployment, validate the loadout against the scenario's limits and resolve jobs, personal traits and learned skills into actions, triggers and modifiers. Each contribution carries a source ID for tooltips and traces. Validate a technique's declared delivery against the primary basic attack before borrowing its effects. Crosscut requires melee. Shield Bash supplies its own melee attack. A later equipment system can contribute through this same step. Leave inventory, gear slots, item definitions and loot out of the prototype.

Build a simple command-line runner first. Feed the same battle input to it and the client. Compare their event streams. Keep the simulation single-threaded until profiling gives a reason to change it.

### Next major UI pass

- [ ] Before committing to a character art pipeline, prototype [a visible sprite cue for every equipped active, passive and reaction](game-design.md#future-ui-and-sprite-pass) on both teams. Include the Mage's buckler with a two-handed weapon and the Herald's three supports with the flag lowered.
- [ ] At normal battle zoom, ask experienced players to identify complete friendly and enemy loadouts before anyone acts. Swap just one passive or reaction and repeat. Changing only the tactics should leave the starting appearance unchanged.

### One authoritative timeline

Use 20 ticks per simulation second. The client plays each tick in 150 ms at 1× and labels times accordingly. Use integer ticks, integer health and fixed-point modifiers with an explicit rounding rule. Keep stable IDs and iteration order. Version the random algorithm and record its seed. Start with fixed damage and deterministic targeting. Use the seed for any later rolls and never draw gameplay randomness for visual effects.

1. Gain Speed Readiness per second, normally starting at zero. Internally add Speed each tick in twentieths of a point. Spend 2,000 internal units per turn and retain surplus.
2. Sort the ready actors by descending Speed, drawing seeded ties in stable ID order. Freeze this list, then resolve due Poison pulses in unit ID order before turns. Newly eligible actors from Benediction enter on the next tick. Forecasts fork after the pulses and process them normally on future ticks.
3. Skip dead actors. Recheck Readiness before choosing a target. Shield Bash may have displaced a turn. Otherwise evaluate tactics, then try the basic attack, then forfeit if necessary.
4. Spend 100 Readiness and refresh the actor's reaction even on a forfeit. Resolve the action and triggered reactions before advancing to the next unit.
5. Record the frame. Stop after resolving the last tick or when one team is defeated.

### Foresight without recursion

Fork lazily once per decision at the first predictive order. Preserve the remaining initiative list and copy mutable state and the random stream. From the current moment through the instant before the observer’s next eligible turn, sample conditions between events. Stop at death or battle end, including timeout. All units with predictive orders on either side pass every turn and cannot react. Other units act normally. Save the first witness per rule, then apply live rule priority and present target legality. Discard the fork. A later healer sees earlier interventions already made in the live battle.

### Replay, disclosure and stakes

Precompute the fight after deployment. Start with compact state snapshots every tick and a separate event log. At 90 seconds that is 1,800 transitions. Measure memory and latency with four units per side before optimizing.

Each consequential event links to its parent action, rule, source, target, tick and numeric breakdown. Each decision records skipped rules and their reasons. Tooltips and inspectors read the same definitions and resolved values as the simulator. Scrubbing reads the recording without running tactics again.

Keep the complete simulation trace for tests. Give the client a filtered view that exposes friendly decisions and observed enemy events. A replay at tick 40 must not reveal an unseen action at tick 60 through a tooltip, future timeline marker or forecast explanation. Keep prior sightings separate from current facts. Apply the same visibility rules to both sides' predictive conditions so simulation access cannot become a way to query hidden enemy orders.

For default play, persist the committed input, rules version, seed and attempt ID before simulation. Save the outcome once, keyed by attempt ID. A restart resumes the same attempt or its recording. Practice copies the encounter into isolated state and never grants rewards. Initially allow practice of resolved contracts and standalone fixtures. Whether to allow rehearsal of a pending contract remains a design decision.

## Delivery sequence

| Milestone | Deliverable | Exit test |
| --- | --- | --- |
| 1 · Headless rescue | Two scripted teams, gauges, damage, Mend, ordered conditions, bounded forecast and readable trace | Reproduce the death and rescue at the stated ticks. Repeat with the same input and compare every event. |
| 2 · First playable | The Bell Tolls in practice, editable orders and positions, selectable support, playback controls, nested keyword panels and decision inspector | A fresh player can explain the loss, change one thing, win and point to the decisive tick. Verify a second win without foresight. |
| 3 · Character workshop | Four named recruits, six jobs, transferable skills, free respec, saved builds, repeatable personal traits | Take the same recruit into two fights in different roles. Save, reload and verify identical behavior. |
| 4 · Expeditions | Authored waves, boss fights, a company map, job rewards and practice | Adapt a locked party between waves and use an unlock from one expedition to solve another. |

The [Company Hall](expeditions.md) links the Bell Foundry, the Shifting Sands and the Rot Garden with a six-person roster, individual job points and company-wide unlocks. The field journal supports repeatable practice and recall. The exported smoke check covers training and alternate expedition order as two ways through a difficult fight.

### Milestone 3 sequence

- **3A** covers sequential targeting, simplified initiative, forfeits and automatic reactions.
- **3B** covers identity, aptitudes, career, job points, learning, loadouts and validation.
- **3C** covers the workshop, named builds, tactics editor and local save files. Use test definitions until joint content design.
- **3D–3F** design and playtest Knight and Cleric, Herald and Thief, then Mage and Chronomancer with the player.
- **3G** jointly design traits after establishing the shared mechanics.
- **3H** add practice encounters and run a half-hour experimentation session with the populated workshop.

### Content budget for the five-contract prototype

Five conventional jobs teach five abilities each. The [Herald](game-design.md#herald-in-the-workshop) teaches three supports and one reaction, bringing the draft total to 29. Add six defining innates, six basic actions plus a ranged alternative for Thief and a small pool of personal traits. Give each recruit a usable starting loadout.

| Job | Actives to try | Reaction | Support |
| --- | --- | --- | --- |
| Herald | None. Plant the Flag! is automatic. | Rally to Me! | Defend the Standard!, Lead by Example, Take Cover! |
| Knight | Shield Bash, Crosscut, Defensive Formation | Interpose | Tempered Steel |
| Thief | Exploit Opening, Smoke Bomb, Caltrops | Opportunist | Hooded Figure |
| Cleric | Mend, Purify, Sanctuary | Mercy | Divine Triage |
| Mage | Arcane Battery, Aether Rupture, Feedback | Spell Snare | Focal Point |
| Chronomancer | Hasten, Future Focus, A Stitch in Time | Time Stop | Prescience |

The Knight, [Cleric](game-design.md#cleric-in-the-workshop), [Herald](game-design.md#herald-in-the-workshop), [Thief](game-design.md#thief-in-the-workshop) and [Mage](game-design.md#mage-in-the-workshop) are playable. The Shifting Sands tests two-lane targeting, chains and movement reactions against a Guard, Magus, Thief and Dancer. The Dancer swaps ranks with the Guard on odd turns, then attacks if still alive. Passing Step is an encounter prototype. Arrow Storm tests Take Cover! against a single 120-damage Volley and a Double volley of two 70-damage waves. Fungal Grotto is a workshop practice encounter. The Root guard delivers a 550-damage melee Hit at Speed 30. The Sporecap fires an 80-damage physical dart at Speed 90 that adds two Poison stacks. Compare Purify, healing through damage and stopping the source. The [Chronomancer](game-design.md#chronomancer-in-the-workshop) completes the set. See the [playtest report](six-job-playtest.md) for the first round of trials.

| Contract | Question | Answers to demonstrate |
| --- | --- | --- |
| The Bell Tolls | Can you survive a telegraphed hit? | Predict or change the healing threshold |
| Fungal Grotto | Can you outlast stacking poison? | Purify, sustain or focus the applier |
| Arrow Storm | Can you withstand successive waves? | Take Cover!, healing or an early kill |
| The Shifting Sands | Can you punish movement? | Spell Snare or wide deployment |
| The Ninth Bell | Can you interrupt the Chronomage? | Reach the back rank or spend wards with rapid Hits |
| Glass Choir (proposed) | Can you break synchronized attacks? | Silence, stagger or burst down one caster |
| Iron Phalanx (proposed) | Can you crack adjacency-based defense? | Bypass armor, pick off a support or break a link |
| The Last Watch (proposed) | Can you handle poison while protecting someone from the bell? | Split duties or race one threat with concentrated damage |

Defer route generation, buildings, recruitment economy, permadeath, all equipment, free movement and advanced time manipulation. Keep the causal explanations, nested tooltips and replay in the first playable. They are how a player learns to author better orders.

## Milestone 1 completion checks

- Run the two rescue cases from the command line. Print the tick, actor, rule, target, effect and resulting HP. Show why the reactive Cleric attacked.
- Compare canonical event sequences across fresh runs with the same input and seed. Test Speed, sequential decisions, seeded draws and cancellation on death.
- Test two forecasters. The second sees the completed rescue and can spend its turn differently. Verify a forecast never advances live random state or creates another forecast.
- Leave the roster, full job editor, discovery journal, persistence, client and wider ability catalog for subsequent milestones.

## Playtest questions

1. Can someone predict who will be attacked before pressing Start?
2. Can they explain a failure without reading a raw log or asking the designer?
3. Did a job learned earlier change a later decision? Did any support feel compulsory?
4. After a win, do they voluntarily try a different solution in practice?
5. Does a one-attempt loss feel like a consequence of their plan, or a rule the game failed to explain?
