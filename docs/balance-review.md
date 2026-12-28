# Offensive tactics and the first balance pass

Rules version 10 follows the [milestone 3 playtest](six-job-playtest.md). The design goal is that **the attack you want to open with sometimes becomes the wrong attack before the fight ends**. An easy fight can still be solved with one order.

## Play the experiment

In Character workshop → Try teams → **10. Switch point**, leave Mathilde and Benedict alone. Change only Agnes’s first threshold. In The Shifting Sands, try two enemies, then three. Compare tick 84 (12.60s at 1×).

At three on seed 42, Agnes hits a cluster twice. Mathilde finishes the enemy Magus at tick 83. Agnes now switches to Arcane Battery, which concentrates five attacks on the lowest-health legal target and chains via Arcane Mastery. She finishes the fight at tick 262. At two she keeps casting Rupture too long and loses. Either spell on its own also loses.

This is a deliberately selected teaching example. I searched 121 pairs of partners, three attacker jobs, four plans and two encounters on seed 42. Only two of the 726 team/encounter combinations won with exactly one of the two conditional policies and lost with both fixed attacks. Across 128 seeds this particular trio won 17 times at each of the two thresholds and zero times with either single spell. **Three is a solution to this seed. The wider finding is that switching can work where either fixed attack fails.** The low overall success rate makes this a test case for designers, not a recommended introduction for beginners.

## What changed

* Each fighter can initiate Smoke Bomb once per battle. Only a successful swap spends it. Both allies still hide. A second fighter can swap back, but that cannot replenish either bomb. A spent order falls through, preserving ordinary tactics, the basic attack and the existing forfeit rules. A future movement job may warrant a different replenishment rule.
* Aether Rupture deals 50% Power per target, down from 75%. Focal Point still doubles one target, even a lone one. Its combined raw output against one, two, three and four targets is now 100%, 150%, 200% and 250% Power before defenses. Arcane Battery concentrates 125% Power on one target and a primary Mage can chain half as much again. Crosscut offers 150% in melee. Compare kills, reach, damage type, mitigation and reactions before treating those totals as equal.
* Knight stats, job access, portable skill strength, reaction refresh and the six-order editor are unchanged. No new mana cost, accuracy roll or cooldown.

## What the trials say

Each four-unit team faced the same 15 rival templates at seeds 42–65. Both sides use the tested rules. Outcomes measure the whole environment. They do not isolate a single coefficient against frozen opponents.

| Measurement | Milestone 3 | 50% patch | 40% experiment |
| --- | ---: | ---: | ---: |
| Cannons league wins out of 360 | 360 | 326 | 300 |
| Volley, four Mages, wins | 261 | 167 | 121 |
| Council, three Heralds and one Knight, wins | 111 | 71 | 65 |
| Smoke timeouts | 216 | 0 | 0 |
| Knights using Rupture for three or more, then Battery, wins | untested | 334 | 301 |

The 50% patch cut total league timeouts from 776 to 350 out of 5,760. The Knight problem remains. The 40% experiment cut the advantage of switching from eight wins to one and hurt the all-Mage team further. I kept 50% because the objective was to reward choosing an attack. At 50%, always casting Battery won 288, always casting Rupture won 326, switching at two won 333 and switching at three won 334. Adding Crosscut between the last two orders won 332. All five plans swept the five authored encounters. Those fights do little to distinguish these four-person plans.

The offensive comparisons use identical training, equipped abilities, reactions, supports, positions and opponents. The original Cannons loadout differs but produces the same Always result. Four Knights all casting spells still perform extremely well. **Do not keep reducing all spells until Knights feel right.** First test two different sources of opportunity cost.

1. Put an exposed high-value target behind an armored front. Let area damage reach both. A cast aimed at the channeler should buy time that distributed damage cannot. A Knight may rationally stay a caster here.
2. Give a second foe a visible window in which a melee attack is unusually valuable. For example, after a protector spends Interpose, it briefly loses its physical mitigation. Test whether players voluntarily add Crosscut before imposing weapon restrictions. This is a proposal, not a live rule.

If repeated tests still select Knight over Mage for nearly every offensive job, try moving part of Knight’s offensive budget into its native weapon on an experimental branch. Check Crosscut, Opportunist, Hasten and borrowed spells together. That would change the original Power design and warrants a separate decision.

## Two encounters to prototype

**The Bell Foundry** can use existing combatants. Put a protected Stitch caster in a three-unit cluster with a Knight and a fast support. Open with area pressure to interrupt preparation. After the support falls, concentrate on one target. Let the opposite plan work too, by bursting the caster early or spending completed wards with Battery. The key replay question is whether the player can identify the last turn on which the area attack was useful.

**The Open Gate** would add one public condition, “Reaction available,” on a visible defender. Arrange two adjacent Interpose users, a vulnerable attacker and a ticking threat. A cheap Hit can draw protection before the finisher acts. Shield Bash can extend the window until a defender refreshes. Different positioning, direct area pressure or delaying one protector should all remain credible solutions. Expose the readiness of a reaction once discovered without disclosing its owner’s entire tactics list.

## Review heuristics for future content

These are proposed investigation triggers, not automatic balance changes.

1. **Price one action.** Compare single-target damage, total damage at one through four targets, time to first kill, attacks per turn, and which defenses each Hit triggers. Also check damage per simulated second at the slowest and fastest legal Speed.
2. **Find the crossover.** Write down a plausible board where the ability is the best choice and one where another available action wins. If a single Always rule beats 90% of a diverse league, inspect it even if a specialized counter exists.
3. **Change only the orders.** Compare each unconditional action, the intended conditional plan and each single-rule deletion. Track wins gained and lost by seed, timeouts, first kills and rules never reached. A longer plan need not win by default.
4. **Test what can repeat.** For every swap, revive, freeze, reaction refresh or immunity, ask what the pair or team consumes. Try two and four copies. A repeatable defensive exchange that restores all of its inputs and never advances the objective is a design defect even if it loses on timeout.
5. **Test portability.** Cross the strongest weapon, fastest body, toughest body, multi-Hit user and an ordinary mixed team. Test every new scaling skill on a primary from another school. Keep at least one intentionally strange successful build in the test set.
6. **Challenge the explanation.** Check a win, a loss and a timeout in the replay. Require at least two viable approaches to a featured mechanic. Validate discoveries on fresh seeds and unfamiliar players. A metric measures play, not enjoyment.

## Where the ideas came from

* Riot describes the effect of replacing complete immunity and healing denial with partial counters. Apply this by making an order less efficient during a phase while leaving some value in it. [TFT Set 1 Learnings](https://teamfighttactics.leagueoflegends.com/en-au/news/dev/dev-tft-set-1-learnings/)
* Riot also discusses the frustration of deleting a backline carry and the value of flexible champions. Count access to protected targets in a spell’s budget. [Monsters Attack! Learnings](https://teamfighttactics.leagueoflegends.com/en-us/news/dev/dev-teamfight-tactics-monsters-attack-learnings/)
* Valve changed Cleave to respect each recipient’s armor and adjusted its damage and geometry together. Our equivalent is checking each recipient’s defenses, shape and target count together. [Dota 2 update 7.20](https://www.dota2.com/720/)
* Mark Rosewater describes how straightforward cards can expose more depth to experienced players. A simple target-count condition can reward knowledge of armor, chains and enemy timing. His historical discussion of loops also illustrates why a game needs an explicit way out. [Lenticular Design](https://magic.wizards.com/en/news/making-magic/lenticular-design-2014-03-31) and [To Infinity and Beyond](https://magic.wizards.com/en/news/making-magic/infinity-and-beyond-2002-11-04)
* Ian Schreiber’s free course explains cost curves and situational advantages. In our resource-free system the scarce resources include the turn, the slot and the position. [Game Balance Concepts, Level 3](https://gamebalanceconcepts.wordpress.com/2010/07/21/level-3-transitive-mechanics-and-cost-curves/)
* Mega Crit’s GDC session description pairs metrics with community feedback and game feel. Use automated sweeps to find observations worth testing with people. [Slay the Spire, Metrics Driven Design and Balance](https://www.gdcvault.com/play/1025731)

## Reproduction

Run these separately from the repo root. Compare CSVs by team, opponent and seed. The trace command prints one fight. The 40% experiment was temporary and is not a live mode.

```powershell
dotnet build Lab -c Release
dotnet run --project Lab -c Release --no-build -- league 24 > league-v10.csv
dotnet run --project Lab -c Release --no-build -- offense 24 > offense.csv
dotnet run --project Lab -c Release --no-build -- duoorders 24 > duos.csv
dotnet run --project Lab -c Release --no-build -- windows 1 > windows.csv
dotnet run --project Lab -c Release --no-build -- lesson 128 > lesson.csv
dotnet run --project Lab -c Release --no-build -- trace Battery-Flag-Mage-3 Sands 42
```

In the window search suffix 1 always casts Rupture when the square is occupied, 2 and 3 set the minimum group size and 5 uses only Battery. The original [six-job report](six-job-playtest.md) records the version 9 baseline.
