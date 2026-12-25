> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

I think these are two of the highest-value investigations you could undertake right now. They address two different reasons a mechanically sophisticated game can feel surprisingly shallow.

| Investigation | The question it should answer |
|---|---|
| Improve causal feedback | **When something interesting happens, does the player understand enough to deliberately reproduce it?** |
| Reevaluate ordinary opportunities and incentives | **How often does the player encounter a situation where understanding that mechanic is actually valuable?** |

Having investigated the implementation and existing gameplay records, I think both would uncover substantial opportunities. The second investigation could have considerably broader implications for the game's design.

# 1. Improve causal feedback for combat, status consumption and environmental reactions

## What I would expect this investigation to uncover

The game frequently possesses more information about an interaction than it communicates to the player.

This is particularly unfortunate because the information being lost is often exactly what would allow the player to develop a more sophisticated understanding of the simulation.

### A. Players can achieve an excellent combination without understanding why it worked

Take your Shattered Rime example.

The underlying implementation supports the following calculation.

| Target condition | Resonance | Base damage after resonance |
|---|---:|---:|
| Neither condition | ×1 | 6 |
| Wet | ×2 | 12 |
| Frozen | ×2 | 12 |
| Wet and Frozen | ×3.5 | 21 |

These values precede other spell bonuses and damage modifications.

The game knows precisely which effects were consumed. It also records which effects were rejected and why.

However, the actual Shattered Rime cast message primarily communicates the number of targets and marks spent.

There is another particularly problematic detail. Consuming Wet and Frozen uses their ordinary removal mechanisms, which can produce messages such as:

> The creature has dried off.
> The creature thaws.

These are individually understandable descriptions of the resulting state. They obscure the causal relationship between losing those conditions and the power of the spell.

A player could reasonably conclude that their carefully established conditions expired immediately before the spell landed.

[Resonance resolution](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Magic/ResonanceSystem.cs#L176) · [Shattered Rime](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_ShatteredRime.cs#L20) · [Wet removal](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/WetEffect.cs#L39)

### What I would want instead

Using your actual bird encounter as the example, the immediate feedback might read:

> **Shattered Rime strikes the diving bird for 22 damage!**
> Consumed Wet + Frozen · ×3.5 resonance
> 2/24 HP remaining

An expanded combat history entry could reveal the actual damage calculation, ink expenditure and secondary effects.

The player should walk away thinking:

*Oh, it consumed both of those. That's why it hit so hard. I wonder what else counts.*

There is an additional tactical depth here that deserves emphasis. Frozen prevents an enemy from acting. Consuming it sacrifices that protection.

A player who understands this can decide whether dealing immediate damage is worth releasing a dangerous enemy from its frozen state.

**That is a much more interesting decision than simply learning that two marks produce bigger numbers.**

---

### B. Some feedback actively teaches the wrong lesson

I found several concrete examples worth investigating.

| Mechanic | Current concern | Desired outcome |
|---|---|---|
| Shattered Rime | An armor penalty can draw attention even when the target has zero effective armor. | Emphasize the damage and consumed conditions. Keep the ineffective armor penalty secondary. |
| Hanging Bolt | Its message can describe the spell as fizzling despite still dealing its base damage. | Distinguish successful damage from failure to paralyze. |
| Scalding Veil | An earlier eligible Heat status can occupy its single resonance slot before Wet, potentially producing a rejection claiming the caster is dry while Wet is present. | Ensure the required status is selected consistently, or explain the actual obstruction. |
| Grimoire ink | Casting a rite can drain a different charged grimoire in inventory order. | Identify the physical book that paid for the cast and its remaining ink. |
| Resonance rejection | An incompatible status and an eligible status exceeding the slot limit both appear under “Keep.” | Make those different reasons available in expanded details. |

The Scalding Veil issue is particularly concerning. It follows from the current selection and validation logic, although I haven't reproduced it in a running game.

[Scalding Veil validation](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_ScaldingVeil.cs#L29) · [Hanging Bolt](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_HangingBolt.cs#L36) · [Grimoire selection](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Magic/GrimoireInk.cs#L21)

These are the kinds of inconsistencies that undermine a player's willingness to trust their own reasoning.

---

### C. The existing ability preview contains valuable information that is too expensive to retrieve

Here is an actual archived screenshot of the rite preview.

![Existing rite preview](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/SkillsEngagement/NativeReaders/1e6e8a3575564a818d590d20481539cd/03-visible-rite-preview.png)

The information is genuinely useful.

My criticism is that understanding the interaction requires opening the ability manager, selecting the rite, invoking its optional preview, choosing a direction and reading through a substantial amount of information.

That is a lot of effort during an ordinary fight.

I would expect this investigation to produce a much smaller contextual reading during normal targeting.

> **Shattered Rime**
> Diving bird · 24 HP
> Consumes Wet, Frozen
> **×3.5 resonance**
> 1 ink · 9 remaining

The full explanation remains available on demand.

I would also resolve the terminology issue. The current game can describe moisture as **Damp**, **Soaked**, **Wet** and **Drenched** across different surfaces. Some of those distinctions have genuine mechanical significance. Players need a consistent way to understand which conditions belong to the same underlying property and which represent separate liquid coatings.

---

### D. Environmental reactions need to communicate their causal sequence

One of the best examples I found comes from an existing controlled gameplay comparison involving a burning traveler.

| Response | Immediate HP | HP after another turn | Water remaining |
|---|---:|---:|---:|
| Wait on dry ground | 39 | 38 | 3 |
| Step into a puddle | 39 | 39 | 3 |
| Drench yourself with carried water | 40 | 40 | 2 |

Something more interesting happened in the puddle branch.

The resulting steam injured a nearby scribe for two damage. The carried-water intervention avoided that consequence.

A stronger fire also survived the puddle interaction.

[Actual gameplay comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuench20261216/README.md#L17)

This is **excellent systemic gameplay**.

The player can conserve supplies, protect a companion, risk taking damage, or discover that a particular fire is too intense for their attempted solution.

Here is the existing feedback.

![Current water and fire interaction](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuench20261216/1-after.png)

I would want the relationship to be even clearer through selectively grouped feedback.

> The puddle quenches your flames.
> **Hot steam rises around you.**

Then, when the steam actually affects the scribe:

> Kesset is scalded by the steam for 2 damage.

If the fire survives:

> Water weakens the flames, but you are still burning.

That failed interaction teaches the player that water has a finite extinguishing effect.

They can now reason about stronger fires differently.

### Other reactions I would investigate

| Interaction | What the player should be able to learn |
|---|---|
| Electricity through water | Which connected surfaces carried the discharge and who was affected. |
| Electricity through metal | Whether the metal provided the path to a distant victim. |
| Oil ignition | What ignited the oil, where it spread and whether fuel remains. |
| Water freezing | Whether the creature, the ground or both became frozen. |
| Acid and washing | Whether the harmful coating was removed, diluted or retained. |
| Weapon coatings | Which part of an attack came from the coating and how much remains. |
| Environmental displacement | Whether the push, collision or destination hazard caused the injury. |
| Damage over time | Which condition inflicted damage and whether it remains active. |
| Resistance and immunity | Whether an experiment failed because of protection, insufficient intensity or incompatibility. |
| Friendly fire | Which consequence of the player's action injured an unintended recipient. |

The tile reaction system already records substantial information about consumed materials, generated clouds, reaction types and affected occupants. There is a strong foundation for this work.

[Tile reaction implementation](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/World/Map/TileReactionSystem.cs#L376)

## What I would preserve

Some recent combat work is already moving in exactly the right direction.

In a recorded Arc Bolt encounter, a snake started with 14 HP, suffered five immediate damage and ended with seven HP. The missing two HP came from an electrical effect during its own turn. Stun separately prevented its action.

The game now distinguishes these events.

![Existing Arc Bolt combat history](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatAftershock20261216/1-arc.png)

[Arc Bolt investigation](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatAftershock20261216/README.md)

I would use that work as a starting point and extend the principle across the rest of the simulation.

I would also resist the temptation to explain every calculation in the ordinary message log. That would create another discoverability problem through information overload.

### Expected deliverable from investigation 1

I would expect a consistent approach with three levels of information.

| Level | Purpose |
|---|---|
| Immediate world feedback | Show that something happened through movement, appearance, effects and short contextual text. |
| Ordinary combat log | Explain the important cause, result and expenditure. |
| Expanded history or examination | Reveal calculations, consumed conditions, secondary reactions and reasons for failure. |

The ultimate success criterion is whether a player can deliberately reproduce an interaction later, including in a different situation.

---

# 2. Reevaluate ordinary opportunities and incentives for existing mechanics

**This is the investigation I would prioritize more heavily.**

I think there is a real danger that Caves of Ooo has accumulated mechanics whose implementation quality substantially exceeds their contribution to ordinary gameplay.

There is an enormous difference between demonstrating that an interaction works and establishing that a player has a good reason to use it.

Several existing verification records illustrate this distinction unusually well.

## A. Environmental manipulation may have insufficient practical value

Consider the existing interactions with brine.

The game already allows the player to:

- Electrify it with spark-root.
- Freeze it with frost lichen.
- Remove it with prismreed pith.
- Spread additional brine.

The verification successfully demonstrated all of these actions against the same patch of ground.

However, the scenario supplied materials, increased carrying capacity and high health. No actual victim was shocked or frozen during that comparison.

[Ground film verification](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/GroundFilmChoices20261215/README.md#L11)

That establishes that the interactions function.

The outstanding design questions are much more important.

- Where does a player naturally encounter a useful conductive surface?
- How frequently do enemies occupy it?
- Can the player acquire spark-root before encountering that situation?
- Does spending the root accomplish something preferable to attacking normally?
- Can the player manipulate enemy positioning to create the opportunity?
- Does electrical propagation remain understandable when several materials are involved?

### Expected outcome

I would expect adjustments to encounter composition, environmental layouts, resource distribution and enemy positioning.

For example, a flooded workshop with connected metal flooring, a dangerous enemy and a dry elevated approach creates several interesting opportunities using systems that already exist.

An empty puddle surrounded by open terrain offers substantially less.

The desired outcome is more naturally occurring situations in which the player recognizes a useful property of the environment.

---

## B. Some mechanics compete against alternatives that are simply too convenient

### Example — Grit and slippery surfaces

Silver sand and coarse grit can prevent slipping for 12 turns.

Frost lichen can create slippery ice. Ordinary oil films can also produce slipping.

This sounds useful until you examine the practical decision.

A recorded traveler encountered three turns of slippery ice with a cave bear nearby. Scattering sand cost one action. The untreated traveler successfully crossed without slipping. Four attempts to scatter sand through the inventory ended in lethal bear attacks before another save could be made.

[Recorded grit comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/GritFooting20261215/README.md#L17)

Consider the player's alternatives.

| Option | Cost |
|---|---|
| Walk across | One movement action and a chance of slipping |
| Walk around | Potentially a few additional steps |
| Wait | Potentially three turns |
| Apply grit | One consumable and one action before crossing |
| Remove the film | One consumable and one action, when eligible |

In plenty of circumstances, carrying and using grit is going to be a poor decision.

That is fine. Situational tools should remain situational.

The concern is whether circumstances that favor grit occur often enough to justify learning about it, carrying it and remembering it.

An existing porter interaction demonstrates a much stronger incentive. Scattering grit on a slippery route allowed a blocked porter to proceed with a delivery.

That is a reason to value grit even if the player personally could risk crossing.

However, the verification supplied a 40-turn oil film directly in the porter's path. The ordinary carried oil-spreading action creates an eight-turn film.

[Porter comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/PorterGritFooting20261128/README.md#L15)

### Expected outcome

Investigate whether ordinary environments produce situations involving:

- Repeated travel across slippery ground.
- Narrow approaches with hazardous landings.
- Companions crossing dangerous terrain.
- Freight routes suffering genuine temporary obstructions.
- Slippery surfaces near enemies, traps or environmental hazards.

I would investigate those circumstances before changing grit strength, duration or price.

The mechanic might already be perfectly balanced for an opportunity the world rarely provides.

---

## C. Some combinations may be much harder to realize than their design suggests

### Example — Rite of Rendered Steam

This is one of the most interesting findings.

Rendered Steam specifically rewards a creature having both Wet and Burning. Consuming both generates additional damage and confusion.

Now consider the ordinary simulation.

- Wetness suppresses ignition above 35% moisture.
- Deliberately drenching a burning creature removes Burning.
- The interaction between water and fire reduces fire intensity and generates steam.
- Weak fires can consequently disappear before the player acts again.

The dedicated test for the combined payoff directly applies Wet and Burning to a creature before casting.

[Rendered Steam implementation](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_RenderedSteam.cs#L31) · [Combination test](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Tests/EditMode/Gameplay/Magic/RiteTests.cs#L221) · [Ignition rules](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/PyroIgnition.cs#L50)

The combination is possible. Strong enough fires can survive water exposure, and other sources can apply moisture differently.

But how often does an ordinary player encounter that opportunity while:

- Knowing the appropriate rite.
- Carrying sufficient ink.
- Being within its two-cell radius.
- Having time to recognize the combination.
- Having a target that survives the preparation.

This deserves investigation.

The interesting design opportunity might be a burning creature seeking water, an overheated creature in the rain, or a dangerous workshop where moisture and heat continually interact.

The simulation could produce those states independently of the player's deliberate preparation.

That would create an opportunity for an experienced player to recognize something valuable that an inexperienced player would simply witness.

---

## D. Creature behavior may be too difficult to influence during ordinary encounters

### Example — Diverting predators with meat

This is almost a perfect example of your design philosophy.

A player notices a predator hunting another creature, recognizes its interest in meat, throws a ration toward a suitable location and uses the distraction to accomplish something.

The underlying implementation exists.

However, the ordinary gameplay investigation recorded several difficulties:

- The predator began approaching offered meat but detected the player as a threat.
- A nearby dog interfered with another attempt.
- A later attempt could not find a suitable landing outside the dog's notice radius within the bounded route.
- The full feeding sequence remained unverified in that particular ordinary encounter.

[Predator diversion investigation and attempt history](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/PREDATOR-DIVERSION-DESIGN.md#L119)

The implementation also limits the predator to one admitted diversion attempt during that hunt. An interrupted attempt can therefore exhaust the opportunity.

[Predator behavior](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/AI/SpreadPredatorPart.cs#L339)

My concern is that an ordinary player could have exactly the right idea, attempt it, encounter one of these interruptions and permanently conclude:

*I guess animals don't care about dropped meat.*

That is a particularly damaging failure because the player has learned an incorrect generalization.

### Expected outcome

I would investigate:

- How frequently eligible predators are encountered before combat begins.
- Whether ordinary terrain provides sufficient observation distance and cover.
- Whether other animals consistently remove the opportunity.
- Whether predator behavior communicates that it noticed the meat.
- Whether interrupted attempts should remain exhausted.
- Whether other appropriate carnivores could share the existing behavior.

I would preserve unexpected complications such as another animal stealing the bait. Those can be wonderful stories.

The player needs to understand that the complication occurred.

---

## E. Simulation timing can eliminate opportunities before the player can use them

### Example — Providing medical supplies to visitors

There is already a surprisingly sophisticated system allowing a traveler to offer a field dressing to Ressa during a clay pickup.

An existing investigation found that ordinary five-turn poison applied at the work rig expired before Ressa reached the player's workshop.

The same poison applied near the doorway lasted long enough for the offered dressing to help.

The injury was supplied by the test in both cases.

[Visitor treatment investigation](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/HousingDressing20261217/README.md#L15)

This is a potentially serious opportunity problem.

The feature requires a particular sequence of circumstances involving a working property, a visitor, an offered supply, a suitable injury and sufficient remaining duration.

How frequently does that sequence arise naturally?

The possibility of leaving medicine for someone is emotionally valuable. I would absolutely preserve it, even if it happens infrequently.

However, I would investigate whether the existing simulation offers believable reasons to care for visitors over a longer period.

Perhaps the better opportunities involve lasting injuries, dangerous working conditions, recurring journeys or other visitors who arrive needing assistance.

I would avoid automatically poisoning visitors to justify the existence of medical supplies. That would undermine the authenticity of the simulation.

---

## F. Acquiring a capability does not guarantee an opportunity to exercise it

The existing throwing investigations provide another useful warning.

Across five recorded source-guided campaigns, three characters earned and purchased Sure Grip. Two subsequently demonstrated actual throws. None of the five campaigns completed every intended investigation requirement.

One character spent 80 approach actions searching a particular location without the observer finding an eligible throw. A later visit to that same location produced one.

There were also limitations in the automated observer, so these results cannot establish ordinary human encounter frequency.

[Throwing acquisition and opportunity records](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/Throwing/natural-evidence.md)

Nevertheless, I would want to investigate this question across the entire skill system.

**How long after purchasing or discovering a capability does the player get an interesting reason to use it?**

A player might acquire:

- A movement ability without encountering meaningful terrain obstacles.
- An electrical ability without encountering connected conductive surfaces.
- A specialized weapon without encountering relevant vulnerabilities.
- A repair skill without finding damaged objects worth restoring.
- A crafting recipe without obtaining its ingredients for several hours.
- A crowd-control ability while most encounters involve isolated enemies.

These would need to be measured individually.

One of the most exciting moments in a systemic RPG should be acquiring a capability and immediately reconsidering previously encountered situations.

---

# An example of what the second investigation should produce

The existing Peat Works shortcut is an excellent model for this type of work.

An earlier design involving a single mire pool provided no practical advantage because the neighboring gap was equally convenient.

The revised layout produced a meaningful choice.

| Approach | Actual actions in recorded comparison | Additional consequence |
|---|---:|---|
| Take the dry detour | 23 | Encountered snakes and suffered injuries |
| Collect mire in a flask | 17 | Obtained 12 units of mire |
| Relocate mire with a hand pump | 17 | Preserved an empty flask and moved the pool elsewhere |

The wildlife outcome can vary, and the pump was supplied for the initial comparison. A subsequent investigation demonstrated ordinary acquisition and use of the pump.

[Peat Works shortcut comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/PeatWorksMireShortcuts20261125/README.md) · [Earned pump journey](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/PeatWorksEarnedPump20261126/README.md)

This is exactly the kind of refinement I would want to see throughout the game.

The improvement came from understanding what made an existing interaction worth performing and adjusting the circumstances surrounding it.

The player retains the freedom to ignore the entire opportunity.

---

# How I would structure the investigations

## Investigation 1 — Causal understanding

I would trace representative interactions from the player's initial decision through their complete resolution.

| Stage | Required investigation |
|---|---|
| Before action | Can I understand the relevant properties, costs and risks? |
| During action | Can I identify which entities and surfaces were affected? |
| Immediate result | Can I identify the actual damage and conditions applied or consumed? |
| Secondary result | Can I distinguish subsequent reactions from the original action? |
| Failure | Can I determine whether my theory was wrong or circumstances prevented it? |
| Later examination | Can I recover what happened after several more turns? |
| Transfer | Can I use what I learned in a different situation? |

I would specifically require testing cases involving resistance, immunity, partial success, overlapping statuses, multiple targets, unintended victims, interrupted reactions and lethal damage.

## Investigation 2 — Opportunity and motivation

I would build an assessment for individual mechanics using ordinary gameplay evidence.

| Dimension | What to measure |
|---|---|
| Acquisition | When and how does a character naturally obtain the capability? |
| First opportunity | How long until a plausible situation presents itself? |
| Recurrence | How often does another useful opportunity arise? |
| Recognition | Can a player notice it before the opportunity disappears? |
| Preparation | How many resources, actions and prerequisites are involved? |
| Competition | What would the player normally do instead? |
| Payoff | What advantage, expression or interesting consequence does it provide? |
| Persistence | Does using it influence subsequent decisions or the world? |
| Transferability | How many genuinely different circumstances support it? |

I would require a distinction between three forms of evidence.

1. **Controlled demonstrations** establish that a mechanic functions correctly.
2. **Ordinary, source-guided journeys** establish that a mechanic can realistically be acquired and used.
3. **Unaided playtesting** establishes whether people discover, understand and value it.

The existing project contains considerable evidence of the first two, with much less evidence of the third in the records I reviewed.

# My recommended priorities

| Priority | Investigation target | Why |
|---|---|---|
| 1 | Status consumption, resonance and spell outcomes | Central to the kind of discovery you described. Existing information can be communicated much better. |
| 2 | Environmental opportunities during ordinary combat | Potentially unlocks considerable existing depth across several character builds. |
| 3 | Competition between improvisation and basic attacks | Determines whether preparing combinations is practically worthwhile. |
| 4 | Creature manipulation and noncombat solutions | Supports experimentation, personal expression and memorable stories. |
| 5 | Consumables and specialized equipment | Determines which discoveries actually change what players choose to carry. |
| 6 | Settlement production, repair, hospitality and logistics | Determines whether elaborate simulations become personally meaningful to the player. |
| 7 | Skill acquisition and subsequent opportunities | Determines whether character development opens recognizable new possibilities. |

# My honest assessment

I suspect Caves of Ooo's greatest remaining design risk is that **the game rewards the player who already understands its systems considerably more effectively than it develops that understanding in the first place.**

The implementation contains some genuinely exceptional interactions. The breadth of the simulation is impressive. There are also mechanics that appear to require unusually specific circumstances before an ordinary player can appreciate them.

I would be willing to discover through these investigations that some mechanics need simplification, consolidation, wider applicability or even removal. I would equally welcome finding that an obscure mechanic is already valuable to a small group of players pursuing unusual personal goals.

Frequency alone isn't a measure of quality. Holt's half is an excellent example of why.

Ultimately, the outcome I would want from both investigations is a game where a player gradually changes their behavior because of what they have experienced.

> “I'm going to carry water from now on.”
>
> “I should leave some meat in my pack in case I encounter another hunter.”
>
> “I can probably get through that workshop if I bring something conductive.”
>
> “I'm going to try a completely different character next time because I finally understand how this works.”

Those changes in player behavior are the strongest evidence that systemic depth has become experienced depth.

---

*This was a read-only investigation of the non-main `codex/npc-mystery-thread` worktree at `3251a6612`, including source code, content definitions, archived screenshots and existing gameplay verification records. I made no edits and did not use Unity or Unity MCP. Findings about encounter frequency, player motivation and discoverability remain hypotheses where ordinary gameplay evidence is insufficient.*
