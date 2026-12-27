# Tick Tock Tactics · Game design

## The moment we're building toward

Mathilde has been with the company since its first contract. You trained her as a Knight, spent a few fights teaching her healing, then gave her a rule to protect anyone about to die. For three encounters that rule has never fired.

The bell rings. Your healer's next turn is too far away. Mathilde intercepts the blow from the adjacent cell, survives by a hair and triggers a small heal that keeps the company alive. You remember teaching her that.

**The player authors the decisions. The characters get the glory.** The replay should let you trace that rescue all the way back to a choice you made at the guild.

## Design commitments

| Area | Decision |
| --- | --- |
| Player role | Single-player by design. Manage a persistent mercenary company and teach its members how to fight. |
| Deployment | Bring two to four characters. Place them in six cells, three columns across and two ranks deep. Units stay in place unless a skill explicitly moves them. Some contracts may cap deployment at two or three. There is no planned bonus for leaving slots empty. |
| Combat | Continuous simulated time advances in discrete ticks. Identical starting conditions, rules and seed reproduce the fight. Keep combat variance low. |
| Agency | All gameplay decisions precede combat. Observation controls can never change the outcome. |
| Stakes | Default play gives one attempt per encounter. Practice permits unlimited retries. Permadeath belongs to a separate harder mode. |
| Growth | Characters learn more ways to fight. Most increases in effective power come from interactions within and between builds. Allow respecialization. |
| Opposition | Ordinary enemies use combinations and decision rules a player could in principle field. Disclose exceptional boss mechanics. |
| Information | Explain visible mechanics, numbers and friendly decisions fully. Let players discover enemy behavior through observation. Highlight keywords and support pinnable, recursively nested explanations throughout. |

## Rhythms of play

**Before each fight**, inspect the enemy formation, read the threat and decide what to change. Swap a job, spend earned points, rewrite a condition, bring a different veteran or move one person a single cell. Watch the fight. Inspect the moment that mattered. Carry the lesson into the next contract or take the fight into practice.

**Across an expedition**, choose a route through authored encounters. A proposed structure is to take a subset of the company, choose who deploys each fight and earn temporary effects that invite unusual combinations. Telegraph upcoming threats early enough to plan around them. Route length, attrition and the consequences of a failed contract remain open.

**Across the life of the guild**, recruit and name mercenaries, open new jobs and save multiple configurations per person. A new contract should make you remember someone on the bench. Keep enough history to remember what they did for you.

| Inspiration | Design lesson |
| --- | --- |
| Final Fantasy Tactics | A character's previous jobs should still matter today. |
| Circadian Dice | Give each scenario a distinct mechanical question. |
| Slay the Spire | Let the player adapt a plan to a route and temporary rewards. |
| Path of Exile | Consistent rules let players discover interactions the designer never prescribed. |
| Dragon Age: Origins | Prioritized instructions let players express judgment through behavior. |
| Crusader Kings III | Let readers follow unfamiliar terms as deeply as they want without losing their place. |

## Character boundaries · prototype rules

Separate **career** (what this person knows), **loadout** (what they can use today) and **orders** (when and on whom to use it). A veteran has more valid loadouts. The primary job determines slot limits. These are the usual rules. The [Herald](#herald-in-the-workshop) is the first exception.

| Choice | Initial limit | Reason |
| --- | --- | --- |
| Personal trait | One per recruit, retained across job changes. Duplicates allowed. | Shared traits can give a whole party a theme. |
| Primary job | One. Grants an exclusive job innate and basic attack. | Switching jobs changes how the character plays even after mastering both. |
| Secondary job | Zero or one other trained job. Grants access to learned active abilities only. | Borrowing a spell doesn't confer the caster's defining trait. |
| Active abilities | Three equipped across those schools, at least one from the primary. Basic action is free. | A second school costs space. A specialist can fill all three slots. |
| Reaction | One learned trigger from any job. | Let a former profession show up under pressure. |
| Support | One learned passive from any job. | Leave room for a surprising third or fourth job interaction. |
| Orders | Up to six ordered rules plus a free default basic attack. Any active can appear in multiple rules. No cost to edit. | Give a novice useful control from the start. |

Start with one usable primary active per job that equips actions. Earn job points on the individual in their current primary. Spend them on named abilities, reactions or supports. Keep learned options when changing jobs. Allow free reallocation within the earning job between encounters. Never silently delete a saved build when a refund invalidates it. Flag the broken dependency and offer a repair before deployment. Test whether job-specific points encourage tedious training before adding prerequisites.

**Example.** Mathilde equips Knight with Cleric secondary, Defensive Formation, Shield Bash and Mend. She brings Interpose and a Chronomancer's Prescience. She can anticipate danger and use Mend before the next blow. She cannot also take Purify without dropping an active, borrow the Cleric innate, or add a second support that converts healing to armor. If simply learning every job becomes compulsory, examine the portable slots first.

**Personal identity.** Try Patient, which strengthens the next learned ability after a fallback attack. The trait is a proposal. Do not require unique traits or add conventional attributes to the prototype. Use direct quantities such as HP, Speed, Power and effect strength until a shared attribute solves a concrete design problem.

**Teaching the system.** A lesson may temporarily limit usable actives, rules and available conditions. For example, introduce Mend with one rule, then allow a second rule for that same spell. Explain each restriction, keep the basic attack free and preserve the full saved loadout outside the lesson.

## Teaching judgment

Each rule selects eligible targets, tests a condition and tries an action on the best qualifying target. If none qualify or the action is unavailable, continue down the list. Show why each rule failed. Break ties predictably. If no rule matches, use a job-appropriate basic attack. A Cleric fires Light Bolt. A screened Knight needs an explicit learned alternative. If no rule matches and the basic has no legal target the unit forfeits its action. There is no general Hold or Wait.

**Time belongs to the unit.** Each unit starts empty unless a scenario grants opening progress. Speed is Readiness gained per 20 ticks (3 seconds at normal playback). A turn costs 100 Readiness. A unit with 67 Speed acts about every 4.48 seconds. Ordinary abilities resolve instantly and have no individual cooldown, windup or recovery. A future multi-stage spell could consume several turns through explicit state.

**Shared ticks.** Faster units go first. A seeded draw settles Speed ties. Each living unit still at 100 or more Readiness chooses and resolves its entire turn against the current state. An enemy killed by the preceding actor is already gone when the next actor chooses a target. Shield Bash can delay a turn within the same tick.

**Reactions.** Each unit starts with one reaction available if equipped. A reaction has a built-in trigger and spends no Readiness. Spending a turn refreshes the reaction even on a forfeit. Unused reactions never accumulate. A delayed unit keeps its existing reaction state until its turn arrives.

| Priority | Target and test | Action |
| --- | --- | --- |
| 1 | Ally facing lethal damage before my next turn | Mend that ally |
| 2 | Reachable enemy at 75+ Readiness | Shield Bash |
| 3 | Lowest-health ally below 50% | Mend that ally |
| Fallback | Nearest reachable enemy | Use the job's basic attack |

### Attack compatibility

Abilities should keep their fictional identity across builds. Delivery (melee or ranged) determines reach. Damage type (physical or magical) determines which defenses apply. An enchanted sword can deliver a magical melee Hit, and an arrow can deliver a physical ranged Hit.

A basic attack technique requires a primary job whose basic attack matches the technique's delivery. Crosscut works with an enchanted blade and inherits its magic and secondary effects. It cannot turn Magic Bolt into two projectiles. Independent actions provide their own implements and reach. A Mage with Knight secondary can bring a buckler for Shield Bash, but still needs a legal melee target. A screened Knight can learn Arcane Battery from Mage for a ranged option.

Learning is unrestricted by delivery. Explain incompatibilities while equipping, preview removals when changing jobs and validate again before deployment. Preserve training, named builds and orders for repair.

### Power and whole numbers

The three job stats are HP, Speed and Power. Knight has 200 Power, Mage 160, Cleric, Herald and Thief 100 each, and Chronomancer 80. Personal aptitudes still affect only HP and Speed. Basic attacks usually deal 100% Power. Independent spells can scale from Power without adopting the weapon's reach, type or secondary effects. Shield Bash, Caltrops and Mend retain flat values.

Rules version 8 uses larger whole units throughout. Carry precision through multipliers, then round damage and healing to the nearest whole point, with halves up. Resolve each Hit independently. Interpose splits whole damage with both shares rounded down. Sanctuary cannot exceed a quarter of max HP. Never carry fractional health between Hits.

### Knight in the workshop

A Knight is a slow, hard-hitting armored warrior. The primary job provides 1500 HP, 67 Speed, a melee Strike for 200 physical damage and Plate Armor. Armor prevents up to 50 damage from each physical Hit after proportional defenses. A completely blocked Hit still counts. Magic bypasses Plate Armor. Damage outside a Hit bypasses both armor and Formation.

| Slot | Ability | Rule |
| --- | --- | --- |
| Starting active | Shield Bash | Deal 150 physical damage in melee and remove 25 Readiness, down to zero, even on a fully blocked Hit. Repeated delays are allowed. |
| Active | Crosscut | Requires a melee basic attack. Perform it twice at 75% damage, retaining damage type and secondary effects. Lose the second attack if the target dies. |
| Active | Defensive Formation | Each orthogonally adjacent ally gains 15% protection. The caster gains 15% per adjacent ally, up to 45%. Requires at least one neighbor. |
| Reaction | Interpose | Split an adjacent ally's incoming Hit before mitigation. Both gain +20% damage on their next offensive action. Repeated grants do not stack. |
| Support | Tempered Steel | Save 25% of damage prevented by your own defenses for your next attack, including an attacking reaction. Redirection alone earns nothing. |

Each recipient keeps the protection granted at activation for their next three Hits. Equal or stronger protection resets the count to three. Weaker grants are ignored. The **No protection** condition checks the caster.

Resolve Interpose in Speed order with seeded ties. Each protector halves the original target's remaining share, rounding both halves down. A Hit of 401 with two protectors assigns 200, 100 and 100. No one can intercept a redirected share. Each recipient applies their own protection, rounds damage to the nearest integer, then subtracts Plate Armor if applicable.

Tempered Steel retains fractions until use. Round down once and distribute whole points across attacks, earliest first for any remainder. Add these points after scaling the basic attack and before the Interpose bonus. Carry precision through multipliers until resolving the Hit. An attacking reaction spends Tempered Steel. Interpose still boosts the next ordinary offensive action. Both bonuses survive healing and other nonoffensive turns. Crosscut gets the percentage on both attacks and divides one flat bonus between them.

### Cleric in the workshop

The Cleric specializes in reactive care. Timing a rescue well helps an ally act sooner. The primary job provides 1050 HP, 75 Speed and a ranged Light Bolt for 100 magical damage.

| Slot | Ability | Rule |
| --- | --- | --- |
| Innate | Benediction | When the Cleric restores HP to someone else, grant that recipient 10 Readiness. Once per recipient per healing action, including a healing reaction. |
| Starting active | Mend | Restore 300 HP to an ally, including yourself. |
| Active | Purify | Remove every stack of one harmful effect. An explicit tactic can specify the effect. Otherwise prefer the longest remaining duration, then the most stacks, then the most recent application. Skip if no qualifying effect exists. |
| Active | Sanctuary | Cap the next Hit at 25% of the recipient's maximum HP, rounded down. Can target yourself. |
| Reaction | Mercy | After damage leaves another ally alive below 25% HP, restore 150 HP. They may already have been below the threshold. |
| Support | Divine Triage | Increase healing performed by 50% if the recipient is below half HP immediately before the heal. |

Benediction works with borrowed heals and Mercy. It requires actual HP restoration and never rewards healing yourself. Divine Triage travels with any healer. Apply the bonus before rounding. Mercy restores up to 225 HP. If several allies could respond with Mercy, resolve by Speed with seeded ties and recheck the patient before each response.

Sanctuary applies to the recipient's share after Interpose, Formation and armor. The next Hit consumes it even if fully blocked. Recasting cannot stack multiple wards. The cap can still leave a wounded unit dead. Only the first Hit of Crosscut is capped. The cap contributes nothing to Tempered Steel.

**Poison** deals 20 magical damage per stack every 20 ticks for 100 ticks (every 3 seconds for 15 seconds at normal playback). Adding stacks resets the duration and keeps the existing pulse schedule. Poison bypasses Hit defenses, leaves Sanctuary intact and can trigger Mercy. Choose **Poison stacks ≥** on Purify to target Poison specifically. A general Purify skips unaffected allies and falls through to the next order if nobody needs cleansing.

**Shared combat rules for this pass.** A healing action counts as offensive only when it also deals damage to an enemy. Keep positive Readiness beyond 100 when spending a turn. Readiness granted during resolution gives newly ready units their first opportunity on the next tick, preserving the current initiative order.

**Other jobs to revisit.** Reserve Overflow (convert excess healing to a barrier), Reprisal (retaliate when an ally drops below half health) and Last Rites (heal survivors when an ally dies) for future designs.

### Herald in the workshop

The primary job provides 950 HP and 80 Speed (3.75s per turn). Defend the Standard! is the free starting support.

**Standard Bearer** changes the loadout. Equip up to three learned support passives from any jobs, one reaction and no active abilities. Keep the personal trait. The Herald has no authored tactics or secondary job for now. Revisit the secondary slot if it gains a purpose. Other jobs can equip a Herald support in their usual slot and benefit from it without raising a standard.

**Plant the Flag!** replaces the basic attack. Start with the standard lowered. Every turn, raise or renew it, even as the last survivor. While raised, enable all equipped supports. A direct Hit lowers the standard only if it deals positive damage after mitigation. A fully blocked Hit still counts as a Hit for other rules. Poison cannot interrupt the standard. Lowering it suspends the supports until the next planting. The reaction and personal trait remain available.

| Slot | Working name | Effect |
| --- | --- | --- |
| Support | Defend the Standard! | Other allies gain 10% Speed per active bearer. These bonuses add together. |
| Support | Lead by Example | After acting, give each orthogonally adjacent ally 5 Readiness. The flag rises first, so planting, renewing and replanting all count. |
| Support | Take Cover! | Avoid the first Hit from an area ability before the bearer's next action. Only the bearer avoids it. |
| Reaction | Rally to Me! | An ally falling grants survivors +5% maximum HP, damage and Speed for the battle. The bearer falling grants +10% instead, even with a spent reaction. Add the maximum HP gain to current HP. |

Rally bonuses stack multiplicatively. Two ordinary triggers give a multiplier of 1.1025 before rounding. A survivor at 200/1000 HP goes to 250/1050 on the first trigger. A fallen bearer receives no benefit. The reaction works with the standard lowered, even before the first turn.

A normal Rally spends the reaction until the next turn. The bearer's own death always triggers the final rally, even on another primary job. A bearer who dies in the same wave as another ally gives only the final bonus. Every surviving bearer with a ready reaction can answer once. Rally preserves missing HP and cannot trigger healing bonuses. Keep full precision through stacking, then round the final value to the nearest integer with halves rounded up. Speed changes affect future Readiness gain without changing the order already drawn for the current tick.

Take Cover! avoids the Hit before Interpose or mitigation, preserving defenses that count Hits. Area attacks resolve one wave at a time. Resolve every impact in a wave before granting death bonuses or triggering heals or counters. A second wave can connect and benefits from any intervening changes. On ordinary jobs Take Cover! starts available, while the Herald must plant first.

### Conditions and foresight

Prescience adds a Sight toggle to existing orders. Check the condition now and at any time before the observer’s next turn. A slow observer sees farther. Readiness loss may extend that horizon. **Would die** always uses Sight. The first matching priority wins even when another rule sees something sooner. A response still needs a legal target now. Purify cannot remove tomorrow’s Poison.

Everyone with a predictive order, including the observer and opponents, skips actions and reactions in the projection. Their clocks and existing effects continue. A character who only equipped Prescience behaves normally. The replay keeps evidence for the selected prediction even if intervening prevents it.

### Chronomancer in the workshop

900 HP, 60 Speed, 80 Power. Temporal Pulse is a ranged magical basic attack. Hasten is free.

| Slot | Ability | Rule |
| --- | --- | --- |
| Innate | Temporal Strikes | Remove 5 Readiness per damaging enemy Hit. Arcane Battery can remove 25. Poison and redirected shares do not count. |
| Active | Hasten | Other allies gain half their own Power as Speed until their next turn. No stacking. |
| Active | Future Focus | Halve damage to the caster and one other ally until the caster’s next turn. A damaging Hit on the caster breaks both ends after that wave. |
| Active | A Stitch in Time | Cast on two consecutive turns without taking damage. The party shares nine wards. Any damage, another action or forfeiting interrupts preparation. Completing a Stitch clears competing preparations. Spend all nine before starting again. |
| Reaction | Time Stop | Prevent a lethal enemy magical Hit on another ally. They enter Stasis for seven ticks (1.05 seconds). They retain their cell, pause timers and cannot act, react, gain Readiness or receive new effects. |
| Support | Prescience | Enables Sight on tactical orders and the Would die test. |

Each positive damage instance after defenses spends a ward. When a simultaneous wave exceeds the remaining charges, compare allocations across all recipients including Interpose shares. Minimize deaths first, then total incoming damage, with seeded ties. Resolve Time Stop afterward. Future attacks cannot reserve wards. In **The Ninth Bell**, interrupt a protected Chronomage between casts or bring enough Hits to exhaust the wards.

### Thief in the workshop

The Thief starts with 850 HP and 100 Speed. A slower opening buys time in hiding. An early reaction can give that protection away.

| Slot | Ability | Rule |
| --- | --- | --- |
| Basic | Dagger or Throwing Knife | Both deal 100 physical damage. Prefer melee when it can reach the chosen enemy. Crosscut can use only the dagger. |
| Innate | Backstab | Each Hit deals 50% more damage before defenses against an enemy who has never singled this Thief out for an attack this battle. |
| Starting active | Exploit Opening | Use the primary job's basic attack. Melee bypasses Formation and Plate Armor but spends a Formation Hit. Interpose and Sanctuary still apply. Ranged grants +5 Speed until the user's next turn. |
| Active | Smoke Bomb | Once per fighter per battle, hide both units and swap with a living ally directly behind you. Only the initiator spends a bomb. Health and forecast conditions check the user. |
| Active | Caltrops | Deal 40 physical area damage to the enemy front rank. Each Hit lowers Speed by 5 for that unit's next three turns. Reapply to refresh. |
| Reaction | Opportunist | When damage leaves a living enemy below 30% HP, use a legal basic attack against that enemy. Keep the reaction if the enemy is out of reach. |
| Support | Hooded Figure | Start in Stealth if another ally is alive. This opening benefit works before a Herald's first planting and never renews. |

**Stealth** prevents direct enemy targeting. Allies can still help you. Area Hits and Poison can still damage you without revealing you. Hidden enemies do not screen visible enemies behind them. A friendly unit in front still blocks your own melee attacks. Stealth ends independently for each unit upon spending a turn, reacting or becoming the last survivor. A faster unit can swap with a partner who acts and reveals themselves later on the same tick. Each replay frame records the resulting formation.

**Backstab** tracks each attacker separately. A targeted attack counts even if fully blocked, including an attacking reaction. Area attacks, redirected damage and Poison pulses never close an opening. Check each area victim separately for bonus damage. Hiding again does not erase history.

**Opportunist** and Mercy check after damage, including Poison pulses and individual Crosscut Hits. Recheck after each responder in Speed order with seeded ties. Mercy can heal the victim out of danger first. Opportunist can kill them first. A Herald lacks an attack to make this reaction work.

**Caltrops** applies even on a fully mitigated Hit. Take Cover! avoids the entire Hit. Purify can select Caltrops directly or compare its projected remaining duration at current Speed and Readiness with Poison. A front-rank condition needs only one qualifying enemy to trigger the whole wave. Apply flat Speed changes after multipliers and keep existing Readiness.

### Mage in the workshop

The Mage manipulates how non-elemental magic travels and concentrates. Elemental specializations belong to future jobs. Start at 800 HP, 160 Power, 70 Speed and zero Readiness.

| Slot | Ability | Rule |
| --- | --- | --- |
| Basic | Magic Bolt | Deal 100% Power as ranged magical damage. |
| Innate | Arcane Mastery | Each single-target magical attack adds one Hit at 50% pre-defense damage to the nearest other enemy, even if the primary dies. |
| Starting active | Arcane Battery | Five ranged magical attacks at 25% Power each. Stop on the original target's death. |
| Active | Aether Rupture | Hit both ranks in two adjacent lanes for 50% Power as magical area damage. |
| Active | Feedback | Until your next turn, each instance of positive damage adds 25% to your next offensive magical ability. |
| Reaction | Spell Snare | Perform a legal basic attack against an enemy who moves. |
| Support | Focal Point | Double damage to one seeded random victim of each magical area attack. A lone victim always receives the bonus. |

Chains share the original attack and cannot recurse. Count orthogonal steps for distance and use seeded ties. Hidden enemies can receive chains. The secondary Hit applies its own defenses, never counts as direct targeting for Backstab and never triggers Take Cover! Reactions can chain. Poison cannot.

Aether Rupture can choose the most enemies, fewest enemies in a nonempty area, lowest or highest HP percentage included, or a fixed left or right square. Favor more enemies on tied HP scores, then left. Check the minimum enemy count against the chosen area. Roll Focal Point before Take Cover! and never transfer a wasted bonus.

Feedback stacks additively across repeated casts. Poison and redirected damage count. Collection ends on the next turn, including a forfeit. Banked bonuses last until spent by a qualifying action or reaction. Apply the bonus to the entire ability, including all projectiles and chains. A heal or physical attack preserves it.

Smoke Bomb hides both allies before exchanging their positions. Other voluntary swaps expose only the initiator. Forced rank changes expose the displaced enemy. Spell Snare checks reach and visibility after the movement and keeps its charge if there is no legal attack. Passing Step in The Shifting Sands tests this sequence before the Dancer's follow-up attack.

## Making combinations trustworthy

Give effects precise terms and show them in context. A **Melee Attack** may cause a **Hit** that applies **Poison**. Subsequent poison ticks deal damage. They are neither attacks nor hits. If Riposte explicitly performs a basic attack, it inherits any applicable on-hit effect. Show the entire chain in the event history.

Aim for interactions that change who you bring or where they stand. A support that poisons on basic hits paired with Riposte might make a lane full of quick, weak attackers the safest place for that character. Make trigger limits visible so players can reason about loops.

## Reading a fight

On the formation screen, preview legal targets, protection, adjacency and the consequences of moving a unit. Show a short threat summary first. During playback, prioritize action gauges, resolution order, targets and consequential reactions. Support pause, speed changes, stepping and scrubbing. Keep a selected character and their observed action history in view while moving through time.

A player should be able to pin **Venomous Thrust**, open **Poison**, inspect the next tick's amount and timing, then follow **Purify** back to available answers. Show base values, modifiers, rounding and final values. Preserve the parent panels and provide keyboard navigation. Use text and icons alongside color.

After defeat, answer three questions. Who died first? What did their protector decide? Which change could plausibly have saved them? Let players investigate without prescribing a single winning build.

### Future UI and sprite pass

**Every equipped active, passive and reaction must be identifiable on the character's sprite.** Apply the same visual language to recruits and enemies, including first encounters. An experienced player should be able to read the full loadout at battle scale before anyone acts. Keep tactics, priorities, thresholds and targeting choices private. Two characters with identical loadouts and different orders should look identical at rest.

Plan for this when building character creation and choosing the sprite pipeline. Prototype modular layers or attachment points keyed by ability ID, shared across jobs, body variants, facings and animations. Give each ability a consistent visual cue such as a prop, garment detail, emblem or silhouette change. Use shape as well as color. Resolve overlaps with alternate placements so every cue survives a full loadout. Reuse the same appearance in the workshop, formation preview, combat and replay.

Keep equipped abilities legible while inactive. A lowered flag should still show which three supports the Herald carries. Its raised or lowered pose communicates whether those supports are active. A spent reaction retains its identifying mark.

Hooded Figure conceals the face even after Stealth expires. Use a separate visible cue for active Stealth. Spells can modify existing implements. A Knight channels Arcane Battery through a rune-lit sword. A Feedback crystal might brighten as damage accumulates. A Mage with Shield Bash equipped should carry a little buckler even before the first Bash. Learning the skill alone leaves the sprite unchanged. Removing the skill removes its prop.

If another ability calls for a two-handed weapon, sling the buckler across the character's back. Have them draw it to bash and stow it afterward. Resolve the conflict in the pose and animation. The prop grants no armor, occupies no inventory slot and creates no additional build restriction.

Test readability at normal battle zoom with two otherwise identical Mages. Can a player pick out the one who can Shield Bash before either acts, without opening a tooltip? Keep the silhouette readable from the back as well as the front.

## Enemy discovery · proposed disclosure policy

- **First meeting.** Show formation, job, visible health, encounter hazards and one plain-language cue about the threat. Sprites visibly telegraph the full equipped loadout from the outset. Whether to list ability names immediately or label them on first use remains open.
- **In combat.** Reveal actions as they resolve. Show the target, timing, effects and all public causes of damage. Reveal a reaction or passive when it visibly triggers. Keep friendly forecasts and failed friendly conditions inspectable.
- **Later meetings.** Mark previously witnessed abilities as observed on that enemy type. Distinguish past sightings from confirmed actions in the current encounter. Offer details on demand. Never require reading a complete dossier to spot the main threat.

The player should be able to explain a death without knowing the opponent's whole plan. Which observations carry from practice into campaign play remains open.

## Guardrails

- Give every ordinary challenge several answers. For poison, try cleansing, sustaining through it or stopping the source.
- Expose weaknesses in a plan without invalidating entire careers. Avoid mandatory immunities and escalating stat checks.
- Keep practice separate from progression. Rewatching a recorded defeat never spends or restores an attempt.
- Watch for a dominant universal orders list, mandatory foresight, excessive menu work and battles too busy to understand.

See [First playable](first-playable.md) for the proposed implementation and tests.
