# Why Battery wins

Historical study under rules 11. See the [reaction budget](reaction-budget.md) for the follow-up. Running the study with current rules measures the patched game.

**Opportunist is the largest contributor.** Two ranged Mages turn damage from anyone into extra attacks against the same weakened target. Their basics also put damage on a second target through Arcane Mastery. The Cleric buys additional turns. Removing the namesake spell leaves this entire sequence intact.

## Matched comparison

Rotation rules at f6329d8. Battery was the home team against all 15 other league teams. Seeds 42–65 reproduce the prior league and 66–89 are a second set. Each row covers the same 720 matchups. Only the home team changes. A timeout counts as a non-win. Repeated seeds need not produce distinct fights, and changed actions may shift later random draws.

| Change from stock | Original 360 | Fresh 360 | Wins / 720 |
| --- | ---: | ---: | ---: |
| None | 344 | 346 | 690 |
| Both Mages use basics exclusively | 336 | 327 | 663 |
| Remove both Take Cover supports | 338 | 338 | 676 |
| Remove both Arcane Mastery innates | 296 | 292 | 588 |
| Remove one Opportunist, front Mage | 299 | 300 | 599 |
| Remove both Opportunists | 203 | 205 | 408 |
| Remove both Masteries and both Opportunists | 187 | 184 | 371 |
| Replace both Opportunists with Mercy | 278 | 272 | 550 |
| Remove the Cleric’s Mercy | 302 | 299 | 601 |
| Replace Mend with a basic | 306 | 309 | 615 |
| Both Mages in front, flanking Knight | 357 | 354 | 711 |

Across all 16 combinations of Mastery, Opportunist, Cover and the spell on both Mages, the eight paired comparisons per component give mean win gains of **245.25 for Opportunist**, 69.25 for Mastery, 31 for the spell and 15.5 for Cover. Opportunist adds 184–305 wins across these pairs. With everything else equipped, Mastery adds 102 wins with Opportunist and 37 without. Their interaction is substantial even though the spell is dispensable. These differences are conditional on the chosen field and cannot be added as independent effects.

## What actually happens

The Knight and Cleric occupy the center. Each Mage has a single active, then three Magic Bolts. A Bolt deals 160 magical damage before mitigation and can chain for 80. Opportunist uses that weapon at full strength against a surviving legal target below 30% HP after any damaging wave. Both Mages can reach it. At 1,050 max HP that window opens below 315 HP. Two unmitigated attacks deal 320 to the target plus up to 160 elsewhere. Healing, prevention, stealth and spent reactions all matter.

In 720 stock fights the Mages took 8,306 scheduled actions and fired 4,744 Opportunists. That is 57 extra attacks per 100 scheduled Mage actions. Opportunist dealt 24.9% of team damage and delivered **1,422 of 2,806 kills**, including 349 of Battery’s first kills. The Mages together dealt 73.7% of the team’s damage. Basic turns contributed 31.6%, the spell 17.2%, and Opportunist the rest of the Mage share. Totals include chains and redirected damage, exclude overkill and can include HP restored between hits. Kill credit is expected to favor an execute. The matched removals establish its effect on wins.

Battery killed first on an earlier tick than its first casualty in 577 fights. Removing both Opportunists reduced this to 302. Against Guild the same change took Battery from 48 wins to zero. Against six other rivals it still won all 48. The field contains several easy matchups.

### Replay this in the workshop

In the rules 11 build, choose Try teams → Battery, encounter Guild, seed 42. Inspect tick 86 (12.90 seconds). The opposing Knight has 1,500 max HP.

| Event at tick 86 | Knight HP after |
| --- | ---: |
| Agnes hits with an empowered Magic Bolt | 436 |
| Oswin fires Opportunist | 276 |
| Enemy Mercy with Divine Triage heals 225 | 501 |
| Oswin’s scheduled turn refreshes his reaction and fires Magic Bolt | 341 |
| Agnes fires Opportunist | 181 |
| Oswin fires Opportunist again | 21 |

The Knight survives to act at tick 87. Two turns produced five attacks before counting chains. This follows the turn-based refresh rule. It is spectacular but secondary. The same Mage triggered twice on one tick in 185 of 720 fights. Allowing at most one per Mage per tick still won 689.

## Separate rule probes

These diagnostics ran on isolated copies of the simulation, with Battery-side changes only. Stock controls reproduced 690 wins in each batch. The playable rules were untouched.

| Diagnostic | Wins / 720 |
| --- | ---: |
| Disable Mastery chains on Opportunist alone | 681 |
| Disable chains on scheduled Magic Bolt alone | 591 |
| Disable chains on Arcane Battery alone | 671 |
| Forbid Opportunist triggering another Opportunist | 690 |
| Allow one Opportunist per damage recipient per wave | 690 |
| Apply both of the preceding restrictions | 688 |
| Apply both and require crossing the 30% line from above or exactly 30% | 627 |
| Require threshold crossing alone | 674 |
| Allow one use per Mage in the entire fight | 533 |
| Move trigger to below 25% / 20% / 10% | 656 / 612 / 482 |
| Allow reactions on alternating turn counts including zero | 602 |

A second Mage can answer the original damage after the first reaction resolves, or respond to the new damage from the first reaction. Forbidding either route alone has little impact. Even blocking both routes leaves many later damage waves. The chains on ordinary attacks matter much more than the chains on the reaction. The evidence points toward repeated access to a full ranged basic at low HP, aided by sustained pressure from the Mages. The threshold probes also changed timeout rates. Using a 20% threshold produced ten timeouts versus zero for stock.

## Does it generalize?

Remove every home Opportunist from each team that uses one. Keep all opponents intact. Wins out of 720 for each home team follow.

| Team | Stock | Removed |
| --- | ---: | ---: |
| Volley | 515 | 194 |
| Battery | 690 | 408 |
| Guild | 626 | 382 |
| Rush | 482 | 336 |
| Ward | 540 | 431 |
| Knives | 144 | 57 |
| Clever | 377 | 296 |
| Watch | 48 | 0 |
| Backfire | 245 | 240 |
| Parade | 53 | 49 |
| Citadel | 315 | 333 |

Counts of equipped reactions differ. The Citadel reversal deserves caution about treating this as a universal upgrade. If pursuing balance next, test substitutions across several teams on both sides, track timeouts and first deaths, and include a player evaluation of whether the reaction still feels exciting. Leave Arcane Battery alone pending stronger evidence.

## Reproduction

Run from the project root. These commands cover the loadout study, cross-team comparison and replay. The temporary rule probes are summarized separately in the [results](battery-results.csv). Their experimental rules are absent from the regular Lab executable.

```powershell
dotnet build Lab -c Release -m:1
dotnet Lab/bin/Release/net10.0/Lab.dll battery 42 48
dotnet Lab/bin/Release/net10.0/Lab.dll opportunist 42 48
dotnet Lab/bin/Release/net10.0/Lab.dll --rotations trace Battery Guild 42
```

The first command after build emits one row per variant, rival and seed. The removal mask sums 1 for Mastery, 2 for Opportunist, 4 for Take Cover and 8 for Arcane Battery. A value of −1 for first kill or loss means none. CSV rows may arrive in different orders. The second study emits paired outcomes per matchup. The third prints the combat trace.

In the results CSV, rulesA includes a one-Mage control (locked), one responder per recipient, disabling triggers from secondary targets (noChainTrigger), and reaction effectiveness of 63% and 78% (magic100 and magic125). In rulesB, both combines one responder with no cascade. noMasteryBoth also disables Mastery. noFocus restores default targeting on the spell. lowPower sets Mage Power to 125. In rulesC, offset gives the front Mage 50 opening Readiness, sync gives it to both, and bothOnce adds a per-tick cap to both. These probes isolate mechanisms and are not balance proposals.
