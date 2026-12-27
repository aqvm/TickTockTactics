# Six jobs, one more try

> Historical results for milestone 3, rules version 9 (commit `6e31c0b`). See [balance review](balance-review.md) for the follow-up. Some results and replay timings below have changed.

**Verdict.** The best part of this prototype is seeing an apparently sensible order lose a fight, changing one thing and knowing exactly why the rematch went differently. The weakest part is discovering that the same one-line damage plan solves so many encounters. Keep the six jobs and the slot boundaries for the next iteration. Give the player more reasons to revise a successful plan.

This was a design playtest using scripted Godot walkthroughs, replay snapshots, event traces and deterministic matchup sweeps. It tests the opportunities for discovery. It cannot tell us whether an unfamiliar human player notices those opportunities, enjoys the editor or wants to come back tomorrow.

## Four things worth playing

Open **Character workshop → Try teams**. Trial edits are temporary. **Return** restores your company, even unsaved changes. After a fight, **Revise orders** shows how often each tactic fired up to the point you watched. Change a build or move someone and those counts disappear.

### 1. The forecast was right

Try **Early ward** (trial 6) and **Early Mend** (trial 7). Each opens its own encounter with Benedict selected. Run once, revise, turn Sight off and run again.

* In The Bell Tolls at 8.10s, Mathilde has 860 of 1,500 HP. Benedict foresees 570 HP at 9.00s. He casts Sanctuary, which caps a Hit at 375. The incoming blow after mitigation is only 290. The ward saves zero HP. The Light Bolt he gave up would have allowed Crosscut to kill the Guard at 9.00s. Instead the Guard lives to kill Mathilde at 15.00s. Sight lost all 12 runs here. The ordinary rule won all 12.
* In The Shifting Sands at 7.35s, Benedict sees a hit coming at 9.00s. Healing early keeps Mathilde going and gives her Readiness through Benediction. Without Sight she falls at tick 120 on seed 42. The win counts reverse, 12 to zero.

A forecast can be true and the intervention wrong. That is a reason to care about which order gets Sight. It also gives the player a way to improve without unlocking anything.

### 2. Benedict dies for a perfectly healthy man

Choose **Backfire** (trial 2) in **The Shifting Sands**. Run it, then move only Mathilde from Front 2 to Front 3. Seed 42 goes from defeat to victory. The enemy Magus can now fit three of the company in a square instead of four, and Mathilde loses her adjacent allies.

At 20.10s Benedict protects Mathilde with Future Focus. At 21.00s he Interposes for **Oswin**, who has 725 HP against a 150-damage attack. Benedict breaks his own link and the Thief finishes him with Opportunist. Oswin receives the Interpose damage bonus. At 21.45s he casts Arcane Battery, interrupts his own volley with **his** Opportunist, leaves the Thief on exactly 1 HP with the fourth Hit, then finishes the fight with the fifth.

That heroic sacrifice was unnecessary for Oswin to survive the blow. The timing and absurdity come straight from the rules. Preserve this combination. Across all 360 placements of these same four builds, 54 cleared all five encounters on all four sampled seeds.

### 3. The committee of three

**Council** puts three Heralds in front of a lone Knight with Aether Rupture, Focal Point and Mercy. Only Oswin attacks. While the flags are up he gets Speed and nearby orders feed him Readiness. When a bearer falls, the survivors rally. In The Ninth Bell on seed 42 he breaks the first Stitch at tick 51. The first Herald falls at tick 224.

Council swept all 120 encounter runs. Remove Rally to Me! from the three Heralds and the record falls to 88 wins, including zero in The Ninth Bell. Remove only the Knight’s Focal Point instead and the record falls to 96, also with zero in The Ninth Bell. This strange composition has several genuine dependencies.

### 4. Two Thieves too many

**Smoke** puts two pairs of Thieves in the outer columns. Each front Thief hands the other the right to cast Smoke Bomb again. The team won just one of 120 authored fights and timed out 216 times in 360 league fights. The sole encounter win came in The Shifting Sands on seed 50. Spell Snare killed the Dancer on tick 71. Exploit Opening finally finished the last enemy on tick 771.

Removing Smoke Bomb only from the back pair eliminated league timeouts and yielded 74 encounter wins. **One swap** also gives the rear pair Caltrops and Opportunist, winning 120/120. The swap itself was useful. The original team kept undoing its own setup.

## What I would keep

* **One support and one reaction, with the Herald exception.** A front Knight using Crosscut beside a back Cleric won 36/60 without either slot filled. Tempered Steel alone, Interpose alone or Opportunist alone each brought that to 48/60. These are different answers to the same fight. With a Mage using Battery in that front slot, no tested pairing improved the 24/60 baseline. Look at the targeting and opposition before expanding slots.
* **Job innates stay home.** Borrowed Battery produces five opportunities for Temporal Strikes on Chronomancer and five opportunities to chain on Mage. The primary job changes the purpose of the same spell. Four Chronomancers aiming Battery at whoever acts soonest won zero of 360 league fights. Spreading delay around is expensive when nobody finishes a target.
* **Three actives, two schools and the free basic.** The compulsory primary active can sit unused while a borrowed action dominates. Requiring a primary order would just encourage writing an unreachable rule. Make that native action worth using.
* **Try five authored orders before changing the save format.** The workshop currently allows six plus fallback. No tested plan needed more. The interesting constraint for most attackers was finding a reason to branch at all.

## How much did the sixth order matter?

One Cleric plan prioritized Mend below 30%, Purify at four Poison stacks, Sanctuary on predicted death, predictive Mend below 50%, general Purify, then Mend below 75%. The last rule fired in 272 of 480 fights. Removing it changed 27 outcomes but cost only two net wins. Removing the predictive Mend changed 65 outcomes and cost 48 net wins.

I tested all 64 subsets in the same order with six different partners. Each subset faced five encounters over 16 seeds. These are the best records found at each length on that same sample. The experiment does not optimize rule order, thresholds or target selection.

| Authored orders | 0 | 1 | 2 | 3 | 4 | 5 | 6 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Cleric wins out of 480 | 212 | 262 | 273 | 276 | 277 | 277 | 271 |
| Chronomancer wins out of 160 | 99 | 110 | 110 | 110 | 110 | 110 | 108 |

The best four Cleric rules were both Purifies and the last two Mends. The separate Chronomancer experiment put three Knights around a caster with two orders each for Future Focus, Stitch and Hasten. Hasten alone when at least two allies lacked it matched the best result. With the full plan, **zero** fights produced a completed Stitch. When the caster knows six rules, players need to see which ones actually fire.

## What is too easy?

The 16 squads won 1,643 of 1,920 authored fights. Two-person parties won 4,945 of 11,560. Among 289 ordered pairs of builds, just two swept every encounter on all eight seeds. Both put a spellcasting Knight in back. Try **Two knights** for the Crosscut version. Party size changes the puzzle enough to justify occasional small contracts.

### The Knights have a problem, and it is bigger than Focal Point

**Cannons** fields four Knights with Shield Bash equipped, a single Always order for Aether Rupture, Focal Point and Mercy. They swept all 360 matches against the other 15 teams, including a balanced Knight / Cleric / Thief / Mage squad that itself won 319. They also won all 360 reverse fixtures. Changing seeds alone still leaves the same opponents.

| One change to Cannons | League wins out of 360 |
| --- | ---: |
| Remove Mercy | 360 |
| Remove Focal Point | 309 |
| Remove both | 288 |
| Change the primary to Mage, same spell and slots | 194 |
| Set only Knight Power to 160 in the lab | 333 |
| Set only Knight HP to 800 in the lab | 282 |
| Set both HP and Power to Mage values, keeping armor, Speed and everything else | 238 |

Knights get excellent output, durability, range and access to the back rank on one build. At equal Power, the Knight still wins 333/360. I would leave the job boundary open, keep magic swords possible, and first test enemies that punish a repeated area attack. Avoid making all Knights weaker to solve one interaction.

### Two counters you can play

In **Try teams** you can cycle past The Ninth Bell to play against Cannons. Trials 8 and 9 select that opponent for you.

* **Time thieves**. Four Thieves borrow Aether Rupture, Focal Point and Time Stop. Spread over the outer columns, only two can be hit at once. The Knights aim at squares, so they never target an individual Thief to shut off Backstab. At tick 30 on seed 42 a lethal Hit freezes Mathilde at 100 HP. The Thieves win on tick 114.
* **Fast friends**. Two Thieves spend every turn on Hasten. The two Mages equip Take Cover! and Opportunist. Hasten brings a Mage from 70 to 150 Speed. The buffs overlap without stacking, each Mage gets another chance to dodge after acting, and Time Stop can save a Mage when the Knights fire together. On seed 42 the last Knight falls on tick 203. No Knight, Cleric or primary Chronomancer on the winning side.

Both teams won all 24 initial matches and all 104 additional seeds. Among 256 tested pairs of outer columns, 17 swept the initial run and 13 of those also swept the additional run. All 17 used Aether Rupture themselves. That result made me wonder whether winning without the spell was realistic.

### Can you win without casting their spell back at them?

I tried a second set of 256 formations that excluded both Knights and Aether Rupture. Of these, 45 won all 24 initial matches and 35 went on to win all 128, including both examples below. Both pools deliberately emphasize counters, and the second includes many more builds with Take Cover! and Time Stop. The higher count does not establish that dropping Rupture improves a team.

An easy experiment in **Fast friends** is to equip Arcane Battery on both Mages, change their only order to use it and select the lowest HP percentage. Leave the Thieves alone. On seed 42 the Mages finish at tick 195, eight ticks earlier than the area version. The Thieves use Time Stop seven times along the way. Look for `Fire~Haste` in the results.

My favorite version drops damaging spells entirely. In the left column use two Thieves with Exploit Opening aimed at the lowest HP percentage, Opportunist and Take Cover! In the right column keep the Hasten Thieves from Fast friends. The front knife pierces armor and the rear one gains Speed. Every time the Knights try to kill one, a friend can freeze them. On seed 42 the last Knight is helpless against refreshed Take Cover! and goes down at tick 464. Look for `Bleed~Haste` in the results.

**Time Stop deserves a stress test of its own.** It can repeatedly save the same ally if enemies only deal magic damage in synchronized volleys. Test mixed physical and magical threats and staggered attacks before adding immunity timers.

## What to work on next

1. **Make one encounter that changes the best order mid-fight.** Try a fragile enemy that retaliates against area Hits until its partner dies. An unconditional Rupture should have a visible price. Focused attacks, delaying the retaliation, healing through it and taking the risk for a quick kill should all be plausible. Test whether the same roster wants different priorities.
2. **Keep the slower default and the quick way out.** Median authored duration for the four-person league was 108 ticks, or 16.2 seconds. The league median was 209 ticks, or about 31 seconds. A timeout takes 270 seconds at 1×. There were 776 timeouts in 5,760 league matches. A repeated exchange of wards or Smoke Bombs needs an earlier visible stalemate cue.
3. **Watch an unfamiliar player.** Give them Early ward without the explanation. See if they can tell why a correct prediction lost. Then offer a rematch and watch whether they voluntarily change the condition, try a different support or reach for a different team. That decision is the fun test the simulator cannot answer.

## Reproduce the playtest

The [team library](../Lab/Teams.cs) uses ordinary recruits with Plain traits, neutral aptitudes, four JP per job, validated training and the normal slot limits. The client uses the same sample definitions. [Trials](../Lab/Trials.cs) constructs variants. Only the explicitly labeled [stat probes](../Lab/Program.cs) override live stat lines. No balance changes from these experiments were applied to the game.

The 12 tables contain 173,796 simulation results. Each run starts at seed 42. Rows are parallel and can arrive in different orders. Compare by team, opponent and seed. League opponents have distinct IDs and use their actual orders. An ordered matchup and its reverse can differ. A timeout is a failed objective. Counts below include repeated controls and overlapping plans. The builds were handpicked to stress mechanics. Seed sweeps are robustness checks on those matchups, not independent player opinions or estimates of campaign win rates.

```powershell
dotnet build Lab -c Release
dotnet run --project Lab -c Release --no-build -- trace Backfire2403 Sands 42
dotnet run --project Lab -c Release --no-build -- trace Cover+Boost Cannons 42
dotnet run --project Lab -c Release --no-build -- trace "Bleed~Haste" Cannons 42
dotnet run --project Lab -c Release --no-build -- league 24 > league.csv
```

| Run instead of league 24 | Rows | Question |
| --- | ---: | --- |
| league 24 | 7,680 | 16 teams against five encounters and each other |
| variants 24 | 16,800 | Change slots, orders or positions against a baseline’s opponents |
| pairs 8 | 11,560 | 17 front builds × 17 back builds |
| sight 12 | 6,480 | Toggle Sight for Mend, Sanctuary or Future Focus at three thresholds |
| orders 16 | 3,360 | Full Cleric plan and six single deletions |
| subsets 16 | 30,720 | All 64 Cleric subsets |
| slots 12 | 11,340 | Three front roles × nine support options × seven reaction options, including empty slots |
| positions 4 | 7,200 | Every placement of Backfire |
| clocks 8 | 10,240 | All 64 Chronomancer subsets against five encounters and 15 rivals |
| probes 24 | 2,880 | Six hypothetical Knight stat lines |
| counters 128 | 32,768 | 256 challenger formations, seeds 42–65 for discovery and 66–169 for the follow-up |
| singles 128 | 32,768 | Same opponent and seeds, 256 formations without Knights or Aether Rupture |

For subsets and clocks, bit zero selects the first rule, bit one the second, and so on. Mask 63 keeps all six. In position names, 0–2 are Front 1–3 and 3–5 are Back 1–3, in recruit order. The workshop uses seed 42.
