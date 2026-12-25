> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

> These visual references include early alternatives. Steven selected the combined direction in the last section. The later corrections appear in `07-Combat-reviews.md`.

I created six ImageGen mockups using archived Caves of Ooo screenshots. I wanted to preserve the game's existing visual identity while making the relationships between actions and consequences much easier to understand.

My overarching recommendation is **show the immediate consequence in the world, explain its cause in the sidebar, and make deeper information available through inspection.**

## 1. Understanding what a spell will consume

[Open full-resolution mockup](Mockups/exec-6cd4b2dc-a338-423d-b2be-d81779903b25.png)

While aiming Shattered Rime, the player can see:

- The target's existing conditions.
- Which conditions the spell will consume.
- The resulting resonance multiplier.
- The consequence of ending Frozen.
- The ink expenditure.

I would deliberately avoid suggesting how to acquire those conditions. Discovering that water and a frost-tempered weapon can establish this combination belongs to the player.

## 2. Understanding what actually happened

[Open full-resolution mockup](Mockups/exec-30e2a0c7-21ca-4a04-8b2e-91ea982aa290.png)

This recreates the important outcome from your diving bird example.

The player immediately understands that their experiment worked, both conditions were consumed, the resonance reached ×3.5, and the bird survived with two HP.

**“Free to act” is particularly important.** The player sacrificed the protection afforded by Frozen in exchange for damage.

An ineffective armor penalty would remain available in expanded details.

## 3. Separating direct damage from subsequent effects

[Open full-resolution mockup](Mockups/exec-a8534d3d-7fa1-4f1a-a5cb-c252c6bbd19a.png)

This is how I would redesign the expanded World Log.

Selecting an event reveals its related consequences, even when other creatures acted between them.

The actual Arc Bolt encounter becomes understandable at a glance.

| Event | Consequence |
|---|---|
| Arc Bolt | 5 damage and Calm breaks |
| Electrical shock | 2 additional damage |
| Stun | Enemy loses its action |

This allows the player to understand why a creature lost seven HP and why waiting might be a reasonable tactical decision.

## 4. Understanding unintended environmental consequences

[Open full-resolution mockup](Mockups/exec-8a452100-a04e-4b34-9ded-20f0bb3e0f95.png)

This is probably my favorite example.

The traveler extinguishes themselves in a puddle. Hot steam rises and injures Kesset.

The visual effect communicates the physical relationship. The connected log entries explain the sequence.

The player might subsequently think:

*Next time I'm burning near someone, perhaps I should use my flask instead.*

That is knowledge becoming progression.

## 5. Making failed experiments educational

[Open full-resolution mockup](Mockups/exec-68b76be4-6ced-4823-b29c-c940ffb437ea.png)

The traveler attempts to wash away bog mire with insufficient water.

The comparison makes the failure understandable. The player can reasonably hypothesize that a larger quantity of water might succeed.

I would reserve the quantitative comparison for inspection or expanded feedback. Ordinary gameplay could simply display:

> Too little water to wash off the mire.

That preserves the player's ability to experiment with quantities independently.

## 6. Tracing an environmental reaction

[Open full-resolution mockup](Mockups/exec-a62cee4e-4afa-43f9-86b9-2a09cfbed259.png)

This represents an optional inspection of the most recent electrical reaction.

The player can trace the discharge from spark-root, through water, into a metal grate and finally into the creature standing on it.

The distinction between **what happened** and **what remains dangerous** is essential. The water no longer carries a charge, while the snake remains electrified.

I would love to see this concept extended to spreading fire, gas, explosions, freezing, collapsing structures and cascading traps.

---

## What I would actually implement

I would establish three consistent levels of feedback throughout the game.

| Level | Information | Visibility |
|---|---|---|
| **World** | Damage numbers, shattering ice, steam, electrical propagation, visible condition changes | Immediate and temporary |
| **Sidebar** | Significant causes, consumed conditions, costs and unexpected consequences | Contextual |
| **Inspection** | Reaction history, calculations, resisted effects, material paths and reasons for failure | On demand |

My strongest recommendation is the connection between these three levels. The same icons, terminology and colors should follow a condition from its initial application through its eventual consumption or removal.

I would start with mockups **1, 2 and 4**. They directly address some of the most valuable discoveries the existing simulation already supports.

All six are conceptual ImageGen edits. The Shattered Rime scene uses your reported combat outcome, and the electrical route illustrates a hypothetical encounter using existing mechanics. I made no project changes, stayed on the non-main worktree, and did not use Unity or Unity MCP.

---

I think a dedicated combat history could make a substantial difference to how much of the game's depth players actually experience.

After investigating melee, weapon effects, spell resolution, throwing, damage mitigation and the existing history system, my strongest recommendation is **show the last three combat interactions, with each interaction containing its immediate consequences.**

A single sword swing might generate six messages internally. The player should experience that as one understandable event.

## The five mockups

### 1. Integrated combat sidebar — my preferred default

[Open full-resolution mockup](<Mockups/exec-264b3700-e90f-4587-b660-a220554fae69.png>)

![Integrated combat sidebar](<Mockups/exec-264b3700-e90f-4587-b660-a220554fae69.png>)

This is the least disruptive evolution of the existing interface.

- Three recent interactions.
- Natural-language descriptions.
- Recognizable weapon icons.
- Clearly emphasized health changes.
- Separate Combat and World tabs.
- Scrollable history and optional inspection.

I particularly like how ordinary melee becomes readable here. The scrabbler's dagger connects, its claw misses, and the player understands exactly what happened during that attack.

**Weakness:** Complex interactions could quickly exhaust the available vertical space.

### 2. Horizontal combat ledger

[Open full-resolution mockup](<Mockups/exec-0ee4f397-aad2-46ef-8240-a10c24bddbff.png>)

![Horizontal combat ledger](<Mockups/exec-0ee4f397-aad2-46ef-8240-a10c24bddbff.png>)

Every interaction follows a predictable structure.

**Actor → Action → Target → Outcome**

This accommodates ordinary melee, throwing, offensive spells, misses, armor and healing equally well.

It's exceptionally easy to scan. An experienced player could quickly evaluate whether their equipment and tactics are working.

**Weakness:** It sacrifices considerable map space, competes with the ability hotbar and feels somewhat clinical. I would be reluctant to make this the default.

### 3. Connected combat interactions — my favorite for systemic discovery

[Open full-resolution mockup](<Mockups/exec-baa0f1d2-ad9c-40a1-b7be-5769af18de08.png>)

![Connected combat interactions](<Mockups/exec-baa0f1d2-ad9c-40a1-b7be-5769af18de08.png>)

This is based on an actual recorded encounter where the player attacked one snake and an automatic Rejoinder killed another.

The visual hierarchy communicates relationships.

- The dagger hit caused damage and bleeding.
- The other snake missed.
- That miss triggered Rejoinder.
- Rejoinder killed it.

The player can discover what their passive abilities actually accomplish simply by watching combat.

This structure would also accommodate weapon coatings, critical hits, additional hands, consumed statuses, elemental reactions and triggered equipment effects.

**Weakness:** Displaying this much information for every ordinary attack would become exhausting. I would reserve the branching structure for interactions that genuinely need it.

### 4. Inspectable combat history — my preferred expanded view

[Open full-resolution mockup](<Mockups/exec-d3a7a952-c1dd-4702-9123-37737ae178a4.png>)

![Inspectable combat history](<Mockups/exec-d3a7a952-c1dd-4702-9123-37737ae178a4.png>)

This might be the most valuable addition of the five.

The example comes from a genuine recorded experiment involving a thrown healing tonic.

The player had 18 HP. Two hostile snakes were nearby. The tonic shattered and reached all three creatures.

| Recipient | Actual result |
|---|---:|
| Player | +15 HP |
| Southern snake | +10 HP |
| Southeastern snake | Already at full health |

One tonic remained.

That is a fascinating tactical discovery. The player has just learned that healing splashes can benefit enemies, that positioning matters, and that a full-health target can still serve as the impact point.

The interface communicates the consequences while leaving the player to invent future applications.

**This is extremely aligned with your design philosophy.**

### 5. Large-text combat reader

[Open full-resolution mockup](<Mockups/exec-dfa71a68-acad-4dc3-9841-80f638f1defc.png>)

![Large-text combat reader](<Mockups/exec-dfa71a68-acad-4dc3-9841-80f638f1defc.png>)

This also uses a genuine recorded encounter.

Arc Bolt dealt five damage. The snake subsequently lost another two HP to electric shock and lost its opportunity to act because it was stunned.

The distinction between when those consequences occurred is important.

A player who understands this might decide to wait, retreat, attack another enemy or conserve an ability.

I'd offer this as an accessibility option, with adjustable typography and an optional focus on an individual combatant.

---

## What I found in the existing game

I located several archived screenshots showing the current logging experience.

| Existing screenshot | What it demonstrates |
|---|---|
| [Ordinary melee](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatProtection20261216/3-left-hit.png>) | Multiple weapons, body locations, equipment changes and misses competing for space. |
| [Dagger and Rejoinder](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatReply20261216/2-history.png>) | Two identical enemies, passive activation, bleeding, death and reputation changes. |
| [Thrown healing tonic](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuickThrow20261216/5-after.png>) | Multiple recipients and healing outcomes interspersed with targeting prompts. |
| [Ordinary Arc Bolt](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatRange20261216/4-fired.png>) | A straightforward spell kill surrounded by cancellations, saves and reputation messages. |
| [Expanded world history](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatAftershock20261216/1-arc.png>) | Direct spell damage, delayed damage, stun and unrelated NPC activity sharing a chronological log. |

The central problem is that **the game frequently possesses the information necessary to explain combat, but the player has to reconstruct the relationships themselves.**

The current sidebar pulls from 30 recent messages. The expanded world history already supports older entries, scrolling and saved history through `F2`.

There is also substantial underlying support for a better presentation.

- Melee distinguishes misses, full parries, armor stopping penetration and successful hits.
- Weapon classes and individual weapons can independently produce additional effects.
- Melee already tracks relationships between initiating attacks, additional strikes and reactive counters.
- Spell results contain individual targets, damage, resistance, death and consumed marks.
- Throwing distinguishes impact, payload effects, penetration and item landing.

The existing saved message history primarily stores text, tick and serial number. A reliable combat history would benefit from retaining structured combat outcomes alongside that text.

## What every interaction should communicate

I would establish the following information hierarchy.

| Interaction | Immediately visible | Available through inspection |
|---|---|---|
| Melee | Weapon, target, damage | Hand, body location, penetration, additional strikes |
| Miss | Who missed whom | Relevant accuracy and avoidance factors |
| Armor | Armor prevented damage | Location and applicable protection |
| Parry | Attack parried | Defending weapon and triggered responses |
| Critical hit | Critical damage | Contribution of the critical hit |
| Spell | Spell, target, actual result | Resistance, effects, cooldown and cost |
| Throw | Item, impact, result | Landing location, recoverability, splash recipients |
| Passive ability | Trigger and consequence | Originating skill or equipment |
| Status effect | Applied, consumed or expired | Source, duration and actual contribution |
| Delayed damage | Damage and responsible effect | Original source and timing |
| Healing | Actual HP restored | Recipients, excess healing and resources consumed |

The distinction between different failures deserves particular attention.

A player seeing **0 damage** learns very little. A player seeing **Armor stopped your dagger** has acquired information that could change their next action.

## What I would actually build

I would combine **#1, #3 and #4** into a single cohesive system.

### During ordinary gameplay

- Show the previous three complete combat interactions.
- Keep the newest interaction at the bottom.
- Use concise sentences and recognizable icons.
- Group immediate consequences beneath their initiating action.
- Keep saves, reputation, inventory changes and targeting prompts in the World log.

### When something interesting happens

Allow the interaction to expand naturally.

> **Your frost-tempered blade hits the diving bird.**
> −6 HP
> ↳ Frozen applied.
>
> **You cast Shattered Rime.**
> −22 HP · 2 HP remaining
> ↳ Wet and Frozen consumed.
> ↳ Resonance ×2 → ×3.5

The important relationships become visible without explaining how the player ought to exploit them.

### When the player wants to investigate

- Scroll upward through all previous combat interactions.
- Preserve the reading position when new events occur.
- Show how many newer interactions are available.
- Select any interaction to inspect its details.
- Return to the latest interaction with one input.
- Support mouse, keyboard and controller navigation without spending a turn.
- Preserve historical information through saving and loading.
- Respect visibility boundaries, including unidentified attackers.

I would also make icons supplementary to text, allow adjustable font sizes and ensure that color is never the sole indicator of an outcome.

## My honest assessment

I would prioritize this fairly highly.

Caves of Ooo has enough interacting combat systems that improving their communication could make the game feel substantially deeper without introducing another weapon, spell or status effect.

The long-term value is particularly compelling. Every battle becomes an opportunity for players to accumulate knowledge about equipment, creatures, abilities and the rules of the world.

**The combat history should become a place where players can investigate their own discoveries.**

---

All five designs are ImageGen concepts based on archived game screenshots. Some illustrative interactions and proposed controls were introduced to demonstrate the layouts. I investigated the source and archived gameplay evidence without running the game. Everything remained read-only on `codex/npc-mystery-thread`, outside `main`. No project files were changed, and neither Unity nor Unity MCP was used.

---

I generated six mockups using archived game screenshots, all following the same combined design.

- **Three recent combat interactions** in the sidebar.
- **Indented consequences** connecting attacks, effects and reactions.
- **Expandable combat history** that preserves the selected interaction and keeps the battlefield visible.

## During ordinary gameplay

### 1. Melee, misses and afflictions

![Melee combat](<Mockups/exec-eedd6643-526c-4da0-a5cf-5647d0003157.png>)

The hound's bite communicates where it landed, how much health was lost and why the player is now confused. Ordinary misses remain compact.

### 2. Throwing, melee abilities and NPC combat

![Mixed combat](<Mockups/exec-4eb654ae-de0e-4ac5-b0e1-2726fecdb13f.png>)

This is a particularly interesting actual encounter. The player throws dried meat, uses Lunge, and witnesses a cindercaller setting a magpie on fire.

The player can learn from interactions between other creatures, too.

### 3. Spellcasting, environmental reactions and passive abilities

![Undertow combat](<Mockups/exec-4fe0afa3-41ac-471a-b45b-7738de9c344d.png>)

This is where the combined design starts earning its keep.

- Undertow pulls the eastern snake onto a frost trap.
- The northern snake misses, triggering Rejoinder.
- The eastern snake loses its turn because it is frozen.

Three interactions communicate an entire sequence of systemic events.

## When the player wants to investigate

### 4. Expanding the previous Undertow interaction

![Undertow expanded history](<Mockups/exec-ac9990bf-2549-416c-bd17-1af6cbb58692.png>)

**This is my preferred implementation direction.**

The player selects the earlier interaction. The sidebar retains its position, the selected entry becomes highlighted, and a contextual history panel opens beneath the battlefield.

The additional information explains the displacement, what triggered the trap, whether the trap was consumed and what happened to the water.

The player can reconstruct the experiment without losing sight of the encounter.

### 5. Scrolling back to investigate a thrown item

![Thrown flask history](<Mockups/exec-b1e862a4-f2fe-406c-b598-9a6fe91b1a6a.png>)

This example is also based on an actual recorded encounter.

The flask dealt one damage, landed beneath the snake, remained intact and retained its water.

That information creates a new decision. Is recovering the flask worth the danger of approaching the snake?

The **3 newer** indicator lets the player know they are reviewing an earlier interaction.

### 6. Shattered Rime and consumed statuses

![Shattered Rime history](<Mockups/exec-da1c6517-c43b-4c50-aee4-37d4f4096adc.png>)

I recreated the interaction from your design philosophy using an archived sky-sari screenshot. The combat results come from your account of the encounter.

This is arguably the most important example.

The player can investigate:

- Which effects were consumed.
- Where each effect came from.
- How those effects influenced resonance.
- How much damage the resulting spell inflicted.

The history becomes a record of the player's own discovery.

## My assessment

I would pursue this direction. The distinction between ordinary gameplay and deliberate investigation works particularly well.

There are three refinements I would make.

**1. Keep ordinary interactions extremely compact.** Reserve branching for additional consequences. An uneventful sword strike could occupy two lines.

**2. Name consumed statuses immediately.** In mockup six, I would replace “2 marks consumed” with “Wet + Frozen consumed.” The expanded history can explain their origins and contribution.

**3. Preserve historical context.** Selecting an earlier interaction should display the conditions, equipment, positions and health values at the moment it occurred. The player should be able to revisit an experiment after leaving the region.

The biggest opportunity here is that the combat history could quietly double as a learning system. Every unusual interaction leaves behind evidence that the player can investigate at their own discretion.

All six are ImageGen concepts. No project files were modified. I stayed on `codex/npc-mystery-thread`, off `main`, and used neither Unity nor Unity MCP.
