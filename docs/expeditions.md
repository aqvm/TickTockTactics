# Milestone 4 · Expeditions

The player chooses which problem to tackle on the campaign map. Inside an expedition, the designer controls the order of the lessons. The goal is a complete attempt in under ten minutes, including planning.

## Company Hall

Select **Campaign** from the workshop. This is a choice of contracts on a single screen. Each expedition is available immediately. The three routes test different reasons for revisiting a fight.

| Expedition | Waves | First victory |
| --- | --- | --- |
| The Bell Foundry | Four waves of charged strikes and armor | Chronomancer |
| The Shifting Sands | Passing Steps introduces the swap, The Ambush adds a hidden attacker, The Glass Court adds a Magus and the Glass Queen | Thief |
| The Rot Garden | First Spores shows stacking Poison, Tangled Roots screens the source, Heartbloom mixes darts and a heavy lash | Campaign credit and normal JP |

The Sands reuse the practice opponents. The Glass Queen is a tougher Dancer with the same movement rule. Her allies use existing jobs. The workshop trial and practice fights never pay campaign rewards.

### Prototype decisions

- Six fixed recruits start with seeded balanced aptitudes and traits. This keeps the opening reproducible. Four deploy and two wait on the bench. Select a reserve, open Formation and click an occupied cell to swap.
- Knight, Cleric, Herald and Mage are available immediately. The company unlocks the other jobs together. A new job comes with its free starter. Skills bought with points belong only to the person who trained them.
- Every won wave awards one point in each deployed recruit's primary job, including fallen recruits. Repeat victories count. Points stop at the cost of learning every skill in that job. Benched recruits gain nothing. This deliberately fast pace tests whether people will try a new job without fearing a long grind.
- Returning to the hall saves roster edits. Resolved waves save immediately, including losses. Losing or withdrawing keeps earned points. Field edits and in-progress attempts are temporary. The campaign uses `user://campaign.json` with a previous-save backup, separate from the workshop.
- Compare the same Foundry loss after training and after unlocking Thief. The starting company can win with a single paid skill per person. Another path changes Benedict and Oswin to Thieves after clearing the Sands and spends no points. These are regression scenarios, not required solutions.

## Workshop trial · The Bell Foundry

Choose **Bell Foundry** from the workshop or from a trial team. The field screen shows the current opposition, a short warning and your company's opening timeline. Later waves and enemy rotations stay hidden. Right-click a skill to inspect it.

- Take two to four deployed recruits. Jobs, skills, passives, reactions and membership lock at departure. Heralds keep planting automatically.
- Click a name beside the rotations and then a formation cell. Occupied cells swap. Drag or click two slots in one row to reorder them. The friendly timeline updates immediately.
- Fight, pause, scrub and inspect. **T** toggles observed turns. **R** skips to the end during playback and advances from the end. Replaying a recording never changes the result.
- After victory, keep the planned formation and slot order. Everyone returns at full HP with fresh combat state. Movement during the fight does not rewrite the plan.
- Defeat, timeout or withdrawal ends the attempt. Start again at wave one. Leaving restores the original workshop or trial team. No rewards or mid-run saves in this slice.

### Encounter notes and spoilers

| Wave | What the player can learn |
| --- | --- |
| The Stamp Mill | Stoke doubles the next offensive action. Hammerfall hits everyone in the front rank, or the back if the front is empty. One sturdy target can spare three allies. |
| The Cooling Pit | Brace reduces incoming hits to a quarter. Vent doubles them. Each replaces the previous stance and lasts until the other is used. A delay can keep a shell open or closed longer. |
| Twin Hammers | The two constructs cycle at different speeds. A Spark adds ranged magic pressure. |
| The Bellmaker | Brace, Stoke, Hammerfall, Vent. Survive the charged strike and exploit the brief opening. A Spark competes for your damage. |

The wave seed is 42 plus the zero-based wave index. This keeps experiments reproducible across workshop trials. Stance multipliers apply to the original hit before Interpose and ordinary defenses. They do not affect damage over time. All numbers are provisional.

### First checks

Opening cleared unchanged in 181.65 seconds of normal-speed combat. This excludes time spent thinking. Relay cleared three waves and lost the fourth. On that last wave alone, swapping Agnes's slots 1 and 3 or moving Mathilde to the back left independently won the fight. The exported client's smoke test checks both solutions. Some defensive parties reach the normal battle timeout. Check real planning time and stalemates before committing to a campaign pace.

## Field journal and practice

Choose **Field journal** under a contract. An unexplored wave stays hidden until the party fights it. Campaign resolution records attempts, wins and the distinct enemy actions and reactions performed. The simulation resolves before playback, so skipping counts. The journal omits unused slots and future decisions. Enemy IDs are local to a wave. Records use stable contract IDs and zero-based wave indices. Migrate those keys if the wave order changes.

**Practice this wave** uses the current campaign party and the original wave seed. Press **R** at the end to revise the field plan and run again. Ending practice discards the changes. No campaign save, sightings, points or rewards change. Return to the hall to change jobs, skills or party members.

The latest winning positions and rotations survive losses. **Recall win** in planning applies both in one click if recruit IDs, jobs, actives, supports and reactions match. It never spends points or equips a missing skill. Changed names are fine. The journal still shows the earlier build if recall is unavailable.

Version 2 saves load earlier campaign files. Prior job unlocks count as proof of a clear and allow practice of those waves. Older saves have no record of individual actions or plans, so those entries start empty. Use the new build going forward. The old client cannot read version 2.

## Milestone 4 playtest

Run `dotnet run --project Lab -c Release -- expeditions` from the repository root. For each contract, try every ordered assignment of the four starting jobs to the four deployed recruits, including repeats. Keep formation, aptitudes, free starter rotations and seeds fixed. Do not train or replan. These are deterministic coverage checks. They do not estimate player win rates.

| Expedition | Clears out of 256 | Losses in wave order | Median winning combat | Longest winning combat |
| --- | ---: | --- | ---: | ---: |
| Bell Foundry | 7 | 18, 0, 61, 170 | 118.05 s | 129.90 s |
| Shifting Sands | 48 | 4, 19, 185 | 100.88 s | 169.20 s |
| Rot Garden | 97 | 6, 17, 136 | 73.65 s | 114.30 s |

No timeouts occurred in these 768 attempts. Opening teams with trained defensive skills can still time out. Most failures happened at the boss. The Cooling Pit eliminated no party that reached it in this study. Watch whether players actually notice its lesson before the Bellmaker.

The default party clears the Sands unchanged. In eight targeted trials the Glass Queen swapped three or four times per boss fight. The Garden starter party loses at Heartbloom, then wins with one survivor after adding Purify. A second winning build uses Crosscut, Tempered Steel, Aether Rupture, Focal Point, Lead by Example and Mercy without cleansing. Substituting one to three starter Chronomancers for backliners alone did not clear Heartbloom.

The exported smoke check covers a defeat, reload, repeated practice with a byte-identical save, training, both unlocks, recall and all three victories. It uses a separate test file. Timing above excludes planning and reading. Human playtesting still needs to establish the ten-minute target, whether players can explain losses and how easily they find the journal and rebuild after changing skills or jobs.
