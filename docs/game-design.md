# Tick Tock Tactics · Game design

## The moment we're building toward

Mathilde has been with the company since its first contract. You trained her as a Knight, spent a few fights teaching her healing, then gave her a rule to protect anyone about to die. For three encounters that rule has never fired.

The bell rings. Your healer's next turn is too far away. Mathilde intercepts the blow from the adjacent cell, survives by a hair and triggers a small heal that keeps the company alive. You remember teaching her that.

**The player authors the decisions. The characters get the glory.** The replay should let you trace that rescue all the way back to a choice you made at the guild.

## Design commitments

| Area | Decision |
| --- | --- |
| Player role | Single-player by design. Manage a persistent mercenary company and teach its members how to fight. |
| Deployment | Bring two to four characters. Place them in six cells, three columns across and two ranks deep. Formations stay fixed during prototype battles. Some contracts may cap deployment at two or three. There is no planned bonus for leaving slots empty. |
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

Separate **career** (what this person knows), **loadout** (what they can use today) and **orders** (when and on whom to use it). A veteran has more valid loadouts. The number of things they can bring stays fixed.

| Choice | Initial limit | Reason |
| --- | --- | --- |
| Personal trait | One per recruit, retained across job changes. Duplicates allowed. | Shared traits can give a whole party a theme. |
| Primary job | One. Grants an exclusive job innate and basic attack. | Switching jobs changes how the character plays even after mastering both. |
| Secondary job | Zero or one other trained job. Grants access to learned active abilities only. | Borrowing a spell doesn't confer the caster's defining trait. |
| Active abilities | Three equipped across those schools, at least one from the primary. Basic action is free. | A second school costs space. A specialist can fill all three slots. |
| Reaction | One learned trigger from any job. | Let a former profession show up under pressure. |
| Support | One learned passive from any job. | Leave room for a surprising third or fourth job interaction. |
| Orders | Up to six ordered rules plus a free default basic attack. Any active can appear in multiple rules. No cost to edit. | Give a novice useful control from the start. |

Start with one usable primary active per available job. Earn job points on the individual in their current primary. Spend them on named abilities, reactions or supports. Keep learned options when changing jobs. Allow free reallocation within the earning job between encounters. Never silently delete a saved build when a refund invalidates it. Flag the broken dependency and offer a repair before deployment. Test whether job-specific points encourage tedious training before adding prerequisites.

**Example.** Mathilde equips Knight with Cleric secondary, Guard, Bash and Mend. She brings a Rogue's Riposte and a Chronomancer's Premonition. She can anticipate danger and use Mend before the next blow. She cannot also take Cleanse without dropping an active, borrow the Cleric innate, or add a second support that converts healing to armor. If simply learning every job becomes compulsory, examine the portable slots first.

**Personal identity.** Try Patient, which strengthens the next learned ability after a fallback attack. The trait is a proposal. Do not require unique traits or add conventional attributes to the prototype. Use direct quantities such as HP, Speed and effect strength until a shared attribute solves a concrete design problem.

**Teaching the system.** A lesson may temporarily limit usable actives, rules and available conditions. For example, introduce Mend with one rule, then allow a second rule for that same spell. Explain each restriction, keep the basic attack free and preserve the full saved loadout outside the lesson.

## Teaching judgment

Each rule selects eligible targets, tests a condition and tries an action on the best qualifying target. If none qualify or the action is unavailable, continue down the list. Show why each rule failed. Break ties predictably. If no rule matches, use a job-appropriate basic attack. A Cleric fires Light Bolt. A Knight swings a sword or uses Throw if screened. There is no general Hold or Wait.

**Time belongs to the unit.** Each unit starts empty unless a scenario grants opening progress. Speed fills the action gauge. On reaching a full gauge, the unit chooses one action and spends a turn. Ordinary abilities resolve instantly and have no individual cooldown, windup or recovery. A future multi-stage spell could consume several turns through explicit state.

**Shared ticks.** All ready units choose from the same snapshot. Faster units act first. At equal Speed, an earlier matching tactic wins, with fallback last. A seeded draw breaks any remaining tie in the prototype. Death cancels a unit's unresolved choice. A dead target costs the actor its turn without a second decision.

| Priority | Target and test | Action |
| --- | --- | --- |
| 1 | Ally facing lethal damage in the next second | Guard that ally |
| 2 | Reachable enemy about to act | Bash that enemy |
| 3 | Lowest-health ally below 50% | Mend that ally |
| Fallback | Nearest reachable enemy | Use the job's basic attack |

Keep ordinary conditions widely available. Special training can change what a character perceives. Premonition grants a future condition. A later Commander could identify an ally's intended target. A forecast is a conditional statement about what happens if no one acts on foresight. Acting on it can make it wrong. Preserve the original prediction in the replay.

## Making combinations trustworthy

Give effects precise terms and show them in context. A **Melee Attack** may cause a **Hit** that applies **Poison**. Subsequent poison ticks deal damage. They are neither attacks nor hits. If Riposte explicitly performs a basic attack, it inherits any applicable on-hit effect. Show the entire chain in the event history.

Aim for interactions that change who you bring or where they stand. A support that poisons on basic hits paired with Riposte might make a lane full of quick, weak attackers the safest place for that character. Make trigger limits visible so players can reason about loops.

## Reading a fight

On the formation screen, preview legal targets, protection, adjacency and the consequences of moving a unit. Show a short threat summary first. During playback, prioritize action gauges, resolution order, targets and consequential reactions. Support pause, speed changes, stepping and scrubbing. Keep a selected character and their observed action history in view while moving through time.

A player should be able to pin **Venomous Thrust**, open **Poison**, inspect the next tick's amount and timing, then follow **Cleanse** back to available answers. Show base values, modifiers, rounding and final values. Preserve the parent panels and provide keyboard navigation. Use text and icons alongside color.

After defeat, answer three questions. Who died first? What did their protector decide? Which change could plausibly have saved them? Let players investigate without prescribing a single winning build.

## Enemy discovery · proposed disclosure policy

- **First meeting.** Show formation, job, visible health, encounter hazards and one plain-language cue about the threat. Test listing equipped active names up front against revealing them at first use. Keep exact enemy priorities and thresholds private in both versions.
- **In combat.** Reveal actions as they resolve. Show the target, timing, effects and all public causes of damage. Reveal a reaction or passive when it visibly triggers. Keep friendly forecasts and failed friendly conditions inspectable.
- **Later meetings.** Mark previously witnessed abilities as observed on that enemy type. Distinguish past sightings from confirmed actions in the current encounter. Offer details on demand. Never require reading a complete dossier to spot the main threat.

The player should be able to explain a death without knowing the opponent's whole plan. Which observations carry from practice into campaign play remains open.

## Guardrails

- Give every ordinary challenge several answers. For poison, try cleansing, sustaining through it or stopping the source.
- Expose weaknesses in a plan without invalidating entire careers. Avoid mandatory immunities and escalating stat checks.
- Keep practice separate from progression. Rewatching a recorded defeat never spends or restores an attempt.
- Watch for a dominant universal orders list, mandatory foresight, excessive menu work and battles too busy to understand.

See [First playable](first-playable.md) for the proposed implementation and tests.
