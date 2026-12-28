# Reaction budget

**Start at a quarter of a comparable action for a frequent reaction.** Four opportunities in one rotation could deliver a full action for free. Check triggers per four turns and useful value per trigger. Count side effects like feeding a chain, spending Steel or granting Readiness. For an active, subtract what the displaced basic would have done. A rare trigger can justify a larger payoff. These are starting estimates for design.

## Current decision · rules 13

Mercy restores 75 HP, one quarter of Mend. Divine Triage raises this to 113 after rounding. The trigger, refresh and Benediction interactions are unchanged. Keep these values stable while developing encounters. The measurements below predate this adjustment.

## First pass · rules 12

- Opportunist requires damage taking a living enemy from at least 30% HP to strictly below it. It can trigger again after healing to the line or higher. Check reach and current health again after faster reactions. Mercy keeps the ability to respond to repeated damage below 25%.
- Opportunist uses the job’s basic at 25% effectiveness. The normal flat Tempered Steel bonus is still spent and added in full. Multipliers, chains and mitigation work normally. At 150 Power the Mage deals 38 plus a possible 19 before mitigation. An unboosted Knight deals 50, entirely absorbed by another Knight’s Plate Armor.
- Mage Power falls from 160 to 150. This affects attacks, spells and Hasten received. No other reaction values changed.

## Short comparison

Each column uses the same 16 templates, both sides on the indicated rules, seeds 42–65. Each row counts wins when that team was home in 360 matches. The original baseline comes from the previous rotation experiment. The two single-change columns used temporary builds.

| Team | Original | Mage only | Opportunist only | Both |
| --- | ---: | ---: | ---: | ---: |
| Battery | 344 | 350 | 304 | 299 |
| Cannons | 251 | 259 | 329 | 330 |
| Relay | 242 | 240 | 306 | 305 |
| Choir | 182 | 183 | 276 | 271 |
| Guild | 313 | 307 | 263 | 264 |
| Volley | 256 | 239 | 154 | 118 |
| Knives | 73 | 77 | 44 | 54 |
| League timeouts across 5,760 matches | 84 | 94 | 154 | 154 |

Mage Power alone did little to Battery. The counter change drives most of the shift. Volley pays for both changes. Weaker finishing blows also give healers more chances to recover. Seeded matchups can repeat and this field has many related teams.

## Next thing to watch

For the following checks only the home team changed. These are diagnostic removals, not proposed balance settings.

- Cannons without its four Mercy reactions won 240 instead of 330. Without Plate Armor it won 273. Without Aether Rupture it won 247. Several components matter.
- Relay without reactions won 240 instead of 305. Removing Hasten alone actually raised wins to 316, so a high rank alone is weak evidence against Hasten.
- Choir without Mercy won 50 instead of 271. Removing Mend instead raised wins to 288 and cut home timeouts from 80 to one. An extra basic can help finish a fight while Mercy handles emergency healing.

At the time of this comparison, Mercy restored 150 against Mend’s 300. Its repeatable trigger and the stall results motivated the move to 75.

## Play and verify

The local rules 13 export is `Builds/FourBeat/TickTockTactics.exe`. It shares the rotation company save. The original timing trial became unwinnable with its old swap on all 24 seeds. The revised trial gives Oswin Mercy and uses seed 45. The league Ward template is unchanged.

```powershell
dotnet test Tests -c Release -m:1
dotnet run --project Lab -c Release -- --rotations league 24
dotnet run --project Lab -c Release -- --rotations timing 24
```
