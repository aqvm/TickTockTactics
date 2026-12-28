# Four beats in the workshop

Four-slot rotations are now the primary design. The experiment started at `3457b07`, which preserves the original tactics client. The controls and puzzle below reflect rules 13. The decision log and league measurements record the original comparison.

## Try this first

Choose **Try teams**. Leave the timing test on seed 45. Fight Cannons. Press **T** to see observed turns, scrub around the second volley and watch Benedict. Press **R** and try to win by swapping just two cards. Drag or click two slots. Hover a beat for the exact time, action, speed and resolution order. Click it to select the recruit in preparation or seek in playback. **Return** restores your company, encounter and seed. Trial edits disappear on switching teams or returning.

<details>
<summary>Solution and evidence</summary>

Swap slots 1 and 4. With Hasten first, Benedict starts Stitch at tick 134 and damage unravels it at 150. The last recruit falls at 359. With Stitch first, the second cast completes at tick 67. All four survive to win at tick 424. Across seeds 42–65 the first order lost all 24, the second won 22. Seed 45 demonstrates the one-swap solution. Since rules 12 the trial has given Oswin Mercy in place of Opportunist. The original Ward team stays unchanged for comparisons.

</details>

Outside trials, change schools under **Career**, train and equip under **Abilities**, and adjust **Formation**. The bottom-right button cycles through the five encounters and sixteen rival companies. The seed button wraps from 65 to 42. **Save company** persists the roster, positions and named builds. The encounter and seed are session settings. At 1× playback a tick takes 0.15 seconds. Space pauses, arrows step, and the speed control changes playback only.

## Decision log

These are the assumptions to revisit if the experiment plays differently than intended.

### Loadouts and execution

1. **Four positions, zero to three distinct actives.** Basics can repeat and can go anywhere. Every vacancy is a basic. A recruit can bring four basics. Repeating an active would defeat the built-in limit on control such as Shield Bash.
2. **No required primary active.** Either school can supply all three, subject to existing weapon and training rules. This keeps borrowed skills first class. The primary still determines stats, innate, basic and Prescience priorities. Changing primary adds its starter if there is room and no active from that job. It preserves compatible slots. New skills take the first basic slot and removing one leaves a basic there. Refunding training can leave an invalid draft for repair, preserving the preset.
3. **One attempted slot per turn.** Select at resolution time after faster actors. If illegal, attempt the normal basic once, then forfeit if necessary. Both consume the slot, including when screened. No searching ahead, waiting or retrying. Readiness loss or Stasis that defers a turn spends nothing. This keeps timing mistakes visible.
4. **Reactions keep their original triggers and strength.** They start ready and refresh each turn, including a forfeit or a Stitch follow-up. They consume no slot. A loose trigger can outpace an individual active fourfold. Measure frequency and impact separately before weakening them.
5. **Herald stays automatic.** Four flag cards illustrate cadence. There is nothing to reorder. Giving it an attack would alter the job being compared. Prescience has no choice to make on a Herald.
6. **Stitch adds a real turn.** The follow-up takes the next opportunity, even across a cycle boundary, without advancing the rotation. Damage breaks preparation and the next turn proceeds normally. Existing shared wards block a fresh start. Completing one Stitch clears parallel preparations. This preserves the shared pool and lets opponents disrupt timing.
7. **Smoke can repeat.** It still needs a legal partner directly behind. Returning to the front and getting back to that slot are now meaningful costs. I lifted the earlier one-use restriction only for rotations. No damage, stat or reaction values changed, to isolate the new scheduling rules.

### Targeting and Prescience

8. **Fixed targeting per skill.** I interpreted option A as no configurable targeting. Basics use the existing job behavior. Melee uses the nearest legal lane, left on ties, front before back. A friendly screen can prevent melee. Thieves retain their alternate weapon. Shield Bash uses readiness within legal reach. Arcane Battery and Exploit Opening prefer the lowest enemy HP percentage. Aether Rupture takes the most occupied square, left on ties. Caltrops stays front-only. Stable IDs resolve otherwise equal candidates. These choices make positioning and skill identity matter without another editor.
9. **Support skills have minimum useful conditions.** Mend needs a wound, Sanctuary an unwarded recipient, Purify an ailment and Future Focus another ally. Prefer lowest eligible HP percentage. Purify then chooses that recipient’s longest remaining debuff, most stacks, newest application. Hasten needs at least one eligible unboosted companion. Formation needs a neighbor. Feedback can be wasted. These guards avoid empty casts while retaining mistakes like protecting the wrong person too early.
10. **Prescience compares interventions.** For every unspent slot, simulate that one choice until immediately before the caster’s next actual turn, their death or combat end. Compare the final states. The previous passive observer alone could tell us danger was coming but could not score which action best changes it. Other seers stay passive and forecasting seers cannot react inside the projection. Other units follow their normal turns. Each fork copies state and random stream. Equivalent basic outcomes share a forecast.
11. **Strict priorities, then earliest unspent slot.** No hidden weights. A later choice spends its own slot, leaving earlier slots available. Reset only after four. Completion of Stitch is mandatory. The priority list belongs to the primary job so a borrowed power never silently changes it.

| Primary | First | Second | Third |
| --- | --- | --- | --- |
| Knight | Living friends | Enemy deaths | Total allied HP |
| Cleric | Living friends | Total allied HP | Fewer allied debuff stacks |
| Chronomancer | Living friends | Fewer enemy turns taken | Total allied HP |
| Thief | Enemy deaths | Net enemy HP lost | Living friends |
| Mage | Net enemy HP lost | Enemy deaths | Living friends |

Living friends includes self. Total HP rewards damage prevented and healing together. Net enemy damage includes other units and discounts healing. Enemy turns are a proxy for disruption. This is deliberately short-sighted. A slow setup with a payoff beyond the next turn may be undervalued.

### Preview, content and scope

12. **Thirty seconds of friendly rehearsal.** The preview runs the combat clock using only the deployed recruits, selected seed and an inert front target. It includes known haste, flags, opening gauge, movement, screening and uninterrupted follow-ups. The target supplies reach and never acts during this window. No encounter data enters the preview. Starting healthy means Mend and Purify commonly show a fallback. These are assumptions, not predictions of failure. Unknown enemy effects, reactions and shared random draws can change timing and ties.
13. **Show the authored order for seers in preparation.** Scoring against a dummy would encourage misleading choices and scoring against real opponents could leak their plans. In playback show only observed turns on both sides, in a rolling window. The inspector identifies the spent slot, reasons and seer priorities. The timeline covers turns. Reactions and damage remain in the battle log.
14. **Start with a trained four-person demonstration.** This exposes timing interactions immediately. The all-basic state and job training can still be explored in the workshop. No new campaign economy or progression pacing was added. The old tactics tutorial is replaced by a short guide and the timing trial.
15. **Keep the comparison reproducible.** Separate Windows directory, separate `user://rotations.json` and smoke save, no automatic import. The client uses rotations. The headless lab retains tactics as the default comparator. Rival recruits use rotations too. Workshop-built encounter enemies use first appearance in their authored orders followed by remaining equipped skills. Bespoke monsters and the Sands Dancer keep their encounter scripts. This preserves the special encounter mechanics.
16. **Compare existing builds without optimizing them first.** Use equipped order for the old team templates. Separately vary one recruit at a time to measure what rearrangement alone buys. Include the strongest rivals because basic encounters are often too easy to distinguish plans.

## What changed in play under rules 11

These are the original rotation experiment results. See the [reaction balance pass](reaction-budget.md) for the later changes.

Both runs used 16 companies, each against the other 15 in both home/away orientations across the full pool, plus five authored encounters. Each matchup used seeds 42–65. That is 5,760 league fights and 1,920 encounter fights per ruleset. Counts below are for the home side except timeouts and duration.

| Measure | Tactics | Rotation |
| --- | ---: | ---: |
| League timeouts | 350 | 84 |
| Median league length in ticks | 198 | 209 |
| League forfeits | 764 | 4,933 |
| Reactions including Rally per 100 turns | 18.4 | 26.9 |
| Battery wins out of 360 | 312 | 344 |
| Cannons wins out of 360 | 326 | 251 |
| Smoke wins out of 360 | 47 | 48 |
| Authored encounter wins out of 1,920 | 1,681 | 1,719 |

**Keep testing rotations.** The Ward puzzle demonstrates a readable cause and a meaningful timing decision. Across 25,344 additional fights I varied one recruit’s distinct slot permutations on Opening, Guild, Ward, Volley and Citadel against Sands, Ninth Bell, Battery and Cannons. The best of those single-recruit changes against Battery reached just 5 wins in 24. Swapping skills alone cannot reliably answer that team within this sample.

**Watch the cost of a basic.** Of 191,288 resolved league actions, 91,506 were basics, including 13,635 failed active attempts that fell back. Cannons and Council together account for 3,696 of 4,933 forfeits. Their screened Knights pay for choosing a ranged spell behind an ally. Check that the player can see this cost before adding a new restriction. Teams with few equipped skills inflate the basic share.

**Watch off-turn power.** Backfire produced about 69 reactions per 100 turns and Volley about 56. These are team totals, including reactions before first turns. They measure frequency, not which reaction won a fight. Compare Opportunist and Interpose with and without their triggers before changing numbers. Battery combines a Knight, a Cleric and two Mages. Its results alone cannot isolate a spell or reaction.

Repeated seeds can produce identical fights. These are deterministic regression samples, not independent player observations. The comparison also changes enemy scheduling and Smoke availability. It cannot tell us how enjoyable the interface feels, how quickly a new player learns it, or whether long-term progression sustains interest.

## Reproduce

Run from the repository root with .NET 10. Lab emits CSV in parallel, so compare by team, enemy and seed. In the beats output the suffix gives the recruit ID and original slot numbers in their new order. Identical basics collapse to one representative.

```powershell
dotnet test Tests -c Release -m:1
dotnet build Lab -c Release -m:1
dotnet Lab/bin/Release/net10.0/Lab.dll league 24
dotnet Lab/bin/Release/net10.0/Lab.dll --rotations league 24
dotnet Lab/bin/Release/net10.0/Lab.dll --rotations beats 24
dotnet Lab/bin/Release/net10.0/Lab.dll --rotations trace Late Cannons 45
dotnet Lab/bin/Release/net10.0/Lab.dll --rotations trace Early Cannons 45
```

See [build instructions](../README.md#build-the-practice-client) for Godot. The exported smoke walkthrough checks both outcomes in the timing trial, input, persistence, all encounters and all rivals.
