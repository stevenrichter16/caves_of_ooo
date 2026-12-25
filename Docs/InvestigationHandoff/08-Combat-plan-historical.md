> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

> This is the original proposal, before both reviews. See `07-Combat-reviews.md` for subsequent corrections. The project-wide investigation takes priority over this optional workstream.

# Combat history — implementation plan

**My recommendation is to make this a dedicated gameplay system with its own historical records, presentation and inspection interface.** Preserve the existing World log alongside it.

After investigating the implementation, I think this is very achievable. A considerable amount of the information we need already exists during combat resolution. The most substantial work will be capturing that information consistently, establishing relationships between events and preserving those relationships after combat has ended.

I would consider this a **high-priority usability and systemic discovery improvement**.

| Area | Assessment |
|---|---|
| Implementation complexity | Medium–high |
| Expected impact on ordinary gameplay | High |
| Expected impact on systemic discovery | Very high |
| Required combat balance changes | None |
| Required save-system changes | Yes |
| Primary technical risk | Incorrect attribution of consequences |
| Primary design risk | Excessive information density |

## 1. Target experience

These three mockups should serve as the primary visual references for implementation.

| Live combat | Expanded interaction | Historical investigation |
|---|---|---|
| [![Live combat](<Mockups/exec-4fe0afa3-41ac-471a-b45b-7738de9c344d.png>)](<Mockups/exec-4fe0afa3-41ac-471a-b45b-7738de9c344d.png>) | [![Expanded interaction](<Mockups/exec-ac9990bf-2549-416c-bd17-1af6cbb58692.png>)](<Mockups/exec-ac9990bf-2549-416c-bd17-1af6cbb58692.png>) | [![Historical investigation](<Mockups/exec-da1c6517-c43b-4c50-aee4-37d4f4096adc.png>)](<Mockups/exec-da1c6517-c43b-4c50-aee4-37d4f4096adc.png>) |
| Understand what just happened | Investigate why it happened | Recover previously learned relationships |

The implementation should incorporate all three refinements we discussed.

1. **Keep ordinary combat compact.** A straightforward attack should typically occupy one or two lines.
2. **Immediately name consumed statuses.** The player should see which effects were spent without opening another interface.
3. **Preserve historical context.** Reviewing an interaction should reconstruct the circumstances at the time it occurred, even after traveling, changing equipment, killing the creature or reloading the game.

The system should support learning through ordinary play while allowing experienced players to largely ignore it until something interesting happens.

---

# 2. Findings from the existing implementation

## 2.1 The existing infrastructure

There is a good foundation to build on.

| Existing component | Current capability | Required extension |
|---|---|---|
| `MessageLog.cs` | Chronological messages, simulation ticks, serial numbers and observation restrictions | Dedicated structured combat records |
| `MeleeStrikeProvenance.cs` | Relationships between melee actions, strikes, counters and bonus damage | Relationships across other combat systems |
| `MeleeStrikeResult.cs` | Distinguishes misses, parries, armor stops and hits | Historical outcome records |
| `CombatSystem.cs` | Damage resolution, mitigation, hit locations, critical hits and death | Capture committed outcomes |
| `SpellFxSequence.cs` | Spell targets, damage, resistance, consumed marks and ground reactions | Persistent, player-observable spell history |
| `ResonanceSystem.cs` | Individual consumed statuses and resonance multipliers | Historical status origins and consumption explanation |
| `StatusEffectsPart.cs` | Application, stacking, removal and action prevention | Persistent causal relationships |
| `ThrowItemCommand.cs` | Launch, impact, projectile disposition and recovery | Complete historical throw records |
| `WorldLogHistoryModel.cs` | Bounded history reading, pagination and scroll position preservation | Interaction-based navigation |
| `WorldLogHistoryUI.cs` | Keyboard, controller and mouse-accessible history | Contextual inspection panel |
| `SaveSystem.cs` | Persistent messages and session restoration | Structured combat history serialization |

The important finding is that **we can implement this without substantially redesigning how combat itself works.**

We need to observe the existing simulation at the correct points.

## 2.2 The existing message log is insufficient as a data source

The current [MessageLog.Entry](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Events/MessageLog.cs#L12>) stores three pieces of information.

- Text
- Tick
- Serial number

That works well for a general chronological log.

However, consider an encounter generating these messages.

> You hit sari-snake for 5 damage.
> Sari-snake is bleeding.
> Sari-snake misses you.
> You hit sari-snake for 4 damage.
> Sari-snake is killed by you.
> You gain 21 XP.

From those messages alone, we cannot reliably determine whether:

- The two hits affected the same snake.
- The second attack was automatic.
- Bleeding originated from the weapon or a separate skill.
- An earlier effect contributed to the damage.
- The response consumed an additional action.
- Both events occurred on the same creature's turn.

Some of these relationships are already communicated in newer messages. Their representation remains inconsistent across systems.

I would explicitly prohibit implementing combat history by parsing existing message strings.

It would be fragile, expensive to maintain and particularly vulnerable to incorrect explanations when several systems interact.

## 2.3 The existing melee implementation is an especially good foundation

[MeleeStrikeProvenance.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Combat/MeleeStrikeProvenance.cs>) already tracks:

- Action identity
- Root strike identity
- Parent strike identity
- Individual strike identity
- Attack origin
- Reaction depth
- Counter depth

It distinguishes ordinary attacks, active abilities, additional attacks, reactive counters and bonus damage.

This is very close to what we need for the branching combat presentation.

The work involves extending that concept across spellcasting, throwing, status effects, equipment and environmental reactions.

## 2.4 The existing interface has genuine constraints

The current gameplay sidebar defaults to **34 character columns**, with approximately 31 usable text columns and 38 usable rows at its reference settings.

Those rows are shared with Vitals, Focus and contextual information.

The mockups have considerably more generous proportions.

The implementation will need to account for:

- Long creature and equipment names.
- Multiple simultaneously applied effects.
- Expanded targeting information.
- Different screen resolutions.
- Controller navigation.
- The existing Thoughts display.
- The HUD pixel font's limited symbol support.

The new interface should be tested at the game's actual dimensions early in development.

---

# 3. Establish the fundamental combat history rules

This should happen before implementing the interface.

## 3.1 Define what constitutes an interaction

**One initiated combat action should generally create one primary historical entry.**

Everything directly caused by that action should be associated with it.

| Situation | Primary entries | Associated consequences |
|---|---:|---|
| Ordinary sword attack | 1 | Damage, location |
| Dual-wield attack | 1 | Individual hand strikes |
| Flurry | 1 | Individual strikes and results |
| Critical hit | 1 | Critical outcome, damage |
| Miss triggering Rejoinder | 1 | Automatic counterattack |
| Successful parry triggering Riposte | 1 | Parry and response |
| Throwing a healing tonic | 1 | Every affected recipient |
| Casting a cone spell | 1 | Individual target outcomes |
| Pulling someone onto a trap | 1 | Displacement, trap, immediate reactions |
| Subsequent bleeding damage | 1 additional | Link to originating wound |
| Losing a turn to Frozen | 1 additional | Link to originating freeze |
| Killing an enemy | Part of killing action | Death, relevant immediate consequences |

This distinction is essential.

If Flurry generates three independent entries, the entire sidebar could be consumed by one button press.

If every consequence of a spell becomes a separate entry, the player loses the connection between the spell and its effects.

## 3.2 Distinguish immediate consequences from delayed consequences

Suppose Arc Bolt deals five damage and applies Electrified and Stunned.

The target subsequently takes two shock damage on its own turn.

The history should show something like this.

> **You cast Arc Bolt at the sari-snake.**
> ├ −5 HP · 14 → 9
> └ Electrified · Stunned
>
> **The sari-snake suffers electric shock.**
> └ −2 HP · 9 → 7
>
> **The sari-snake loses its turn.**
> └ Stunned

Inspecting the shock should reveal its relationship to the earlier Arc Bolt.

Reporting seven damage immediately would misrepresent when the damage occurred. That matters when the player considers whether to wait for another effect to resolve.

## 3.3 Determine what belongs in Combat

| Include | Keep in World |
|---|---|
| Melee attacks | Autosaves |
| Combat spells | Inventory navigation |
| Physical throws | Targeting prompts |
| Offensive and defensive abilities | Canceled targeting |
| Weapon effects | Routine equipment changes |
| Relevant healing | General exploration messages |
| Harmful conditions | Merchant transactions |
| Combat-related displacement | Ordinary crafting |
| Combat-related environmental reactions | Reputation changes |
| Damage from existing conditions | Quest updates |
| Visible NPC combat | Unrelated conversation |
| Death and incapacitation | Routine resource notifications |

Experience awards could appear as a quiet secondary detail on a killing interaction.

A player should never need to switch logs to understand why they lost health, gained health, failed to act or unexpectedly killed something.

### Failed experiments

A committed attack that misses belongs in combat history.

A cast refused because no eligible target exists should provide an immediate contextual explanation without filling combat history with unsuccessful targeting attempts.

The game already distinguishes these cases in several places. For example, an empty Arc Bolt can consume a turn, while an unsuccessful Ember Spit attempt can be free. Their feedback should reflect that difference.

---

# 4. Phase one — structured combat history

**Estimated complexity — High**

This is the architectural foundation.

## Proposed new components

```text
Gameplay/Combat/History/
    CombatHistory.cs
    CombatHistoryEntry.cs
    CombatHistoryEvent.cs
    CombatHistoryRecorder.cs
    CombatHistoryScope.cs
    CombatParticipantSnapshot.cs
    CombatObservation.cs
    CombatEffectOrigin.cs
```

These names are proposals. Their responsibilities are more important than their exact filenames.

## 4.1 Historical entry structure

Each initiated interaction should have a record containing the following information.

| Field | Purpose |
|---|---|
| History ID | Permanent identity within the current character's history |
| Action ID | Groups consequences of the initiating action |
| Tick | When the action occurred |
| Sequence | Precise chronological ordering |
| Region and zone | Where the action happened |
| Actor | Historical, observable actor identity |
| Action | Attack, spell, throw, passive, hazard or other event |
| Equipment or ability | What performed the action |
| Targets | Observed affected entities |
| Committed costs | Items, charges, health or other resources spent |
| Outcomes | Ordered collection of consequences |
| Origin reference | Earlier interaction responsible for a delayed consequence |

The underlying record should contain gameplay facts. The interface can then generate short or detailed descriptions from the same information.

## 4.2 Individual outcomes

An action can contain multiple outcomes.

Each outcome should support:

- Outcome type.
- Parent outcome.
- Affected participant.
- Observed position.
- Relevant body part.
- Actual HP before and after.
- Damage or healing type.
- Status applied, changed or consumed.
- Duration when meaningful and known.
- Weapon, skill or effect responsible.
- Relevant environmental change.
- Failure or prevention reason.

For example, the Undertow encounter could be represented internally as:

```text
Undertow
├─ Eastern sari-snake
│  ├─ Damage 2
│  ├─ Wet applied
│  └─ Pulled one tile
│     └─ Frost lichen trap triggered
│        ├─ Trap spent
│        ├─ Water became ice
│        └─ Frozen applied
```

The interface would decide how much of this to display.

A normal player might see three lines. An interested player could inspect the complete sequence.

## 4.3 Capture and commitment

The recorder should accumulate outcomes while an action resolves and publish them when the action has actually committed.

This needs to accommodate existing attack callbacks and inventory transactions.

Important rules:

- Canceled actions create no completed entry.
- Failed inventory transactions discard uncommitted observations.
- A launched projectile that partially fails still records its committed consequences.
- Nested reactions retain the correct parent.
- An unrelated action occurring during the same simulation tick remains independent.
- Recording must consume no random numbers.
- Recording must never invoke the underlying gameplay action a second time.

The recorder should be owned by the active game session, with temporary recording scopes used during resolution.

Existing melee provenance should supply the relationships whenever available.

## 4.4 Preserve observation restrictions

This is mandatory for the integrity of the game.

[MessageLog.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Events/MessageLog.cs#L109>) already provides useful visibility checks through `CombatView`, `CanObserve`, `LandingName` and related methods.

Combat history should share those restrictions.

An unidentified attacker should remain unidentified.

An unseen target should never acquire a visible name, health value, weapon description or position through the inspection interface.

This applies to stored historical data as well. Later discovering a creature should never retroactively reveal information the player lacked during an earlier encounter.

### Phase acceptance criteria

- Two attacks on the same tick remain distinct.
- A counterattack retains its initiating attack.
- Historical records survive removal of their participants.
- Identical creature names can be distinguished when observable.
- Hidden information remains hidden.
- Enabling history produces identical simulation results.

---

# 5. Phase two — melee combat, weapons and defensive outcomes

**Estimated complexity — Medium–high**

This should be the first complete gameplay implementation because it covers the most frequently encountered combat situations.

### Primary integration points

- [CombatSystem.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Combat/CombatSystem.cs>)
- `MeleeStrikeResult.cs`
- `MeleeStrikeProvenance.cs`
- `BladeDefense.cs`
- `OnHitClassEffects.cs`
- `OnHitWeaponEffects.cs`
- `SkillCombatHelpers.cs`
- `SkillsPart.cs`

## 5.1 Ordinary attacks

Capture the following information during `PerformSingleAttack`.

- Primary or additional strike.
- Attacking hand.
- Equipped weapon or natural attack.
- Intended opponent.
- Hit location.
- Hit or miss.
- Critical result.
- Armor penetration result.
- Final damage.
- Resulting health.

The existing damage implementation has an especially important point in [ApplyDamageCore](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Combat/CombatSystem.cs#L1305>).

It calculates actual health lost after damage modification, resistance and the HP floor.

This should be the authoritative source for creature damage.

An enemy with two HP remaining should never appear to lose twelve HP simply because an attack rolled twelve damage.

## 5.2 Compact ordinary attacks

This implements the first refinement.

| Situation | Suggested live presentation |
|---|---|
| Ordinary hit | Your dagger hits the scrabbler. **−4 HP** |
| Incoming hit | The scrabbler claws your arm. **−3 HP** |
| Miss | Your sword misses the viper. |
| Armor | The guard's armor stops your dagger. |
| Parry | The guard parries your sword. |
| Critical | **Critical!** Your axe deals 9 damage. |
| Lethal strike | Your spear kills the viper. **−4 HP** |

Branching should appear only when it communicates additional information.

### Ordinary attack with an effect

> **Your dagger hits the scrabbler.**
> ├ −4 HP · 9 → 5
> └ Bleeding begins.

### Multiple weapon attack

> **You attack the scrabbler.**
> ├ Left dagger · −6 HP
> └ Right fist · −1 HP

### Reactive exchange

> **The sari-snake misses you.**
> └ Rejoinder · −4 HP · Killed

## 5.3 Distinguish unsuccessful attacks

This deserves particular attention.

The existing `MeleeStrikeOutcome` already distinguishes:

- Cancelled
- Natural miss
- Full parry
- Armor stopped
- Hit

Additional explanation is needed at the subsequent damage-resolution stages.

| Actual outcome | Player-facing explanation |
|---|---|
| Accuracy failure | Missed |
| Complete parry | Parried |
| Partial guard | Partially guarded |
| Failed penetration | Armor stopped the attack |
| Elemental resistance prevented damage | Resisted |
| Damage explicitly blocked | Blocked |
| No applied damage with an uncertain reason | No damage |

The last distinction matters. A generic damage callback can veto damage for several different reasons. The history should never claim that armor or elemental resistance was responsible without evidence.

## 5.4 Weapon-specific behavior

The implementation should explain the difference between:

- Cutting weapons causing bleeding.
- Bludgeoning weapons causing stun.
- Piercing weapons causing confusion.
- Elemental weapon effects.
- Applied coatings.
- Temporarily enhanced weapons.
- Skill-generated bonus damage.
- Natural attacks.

A player discovering that their newly fabricated frost weapon freezes opponents should be able to connect the effect to that particular weapon.

### Phase acceptance criteria

- Ordinary attacks remain compact.
- Additional hands share their initiating action.
- Flurry retains individual strike outcomes.
- Rejoinder and Riposte display their correct triggers.
- Armor stops and misses are visually distinct.
- Bonus damage cannot be counted twice.
- A dying attacker cannot generate fictitious subsequent strikes.

---

# 6. Phase three — status effects and persistent origins

**Estimated complexity — High**

I consider this the most important part of the implementation for your design philosophy.

The player should be able to answer:

> Why was this creature Frozen?

And subsequently:

> What happened to that Frozen effect?

### Primary integration points

- [StatusEffectsPart.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/StatusEffectsPart.cs>)
- `Effect.cs`
- `WetEffect.cs`
- `FrozenEffect.cs`
- `BleedingEffect.cs`
- `ElectrifiedEffect.cs`
- `BurningEffect.cs`
- `ShatterArmorEffect.cs`
- `ElementalStatusResistance.cs`

## 6.1 Store effect origins

When an effect is successfully applied, associate its actual instance with its originating interaction.

Potential origins include:

- An attack.
- A weapon property.
- A skill.
- A spell.
- A thrown substance.
- A physical contact.
- Weather.
- A terrain feature.
- A previous reaction.
- An unknown or unobserved source.

Store the historical reference and a short, observable origin description.

For example:

| Effect | Origin |
|---|---|
| Wet | Water from your flask |
| Frozen | Your frost-quenched short sword |
| Bleeding | Sari-snake bite |
| Electrified | Arc Bolt |
| Burning | Burning oil |
| Confused | Brittle hound's glass fangs |

Several existing effects retain a damage source, but this is insufficient to distinguish the originating item, ability and circumstances consistently.

This will require additional metadata associated with active effects.

## 6.2 Handle stacking and replacement correctly

This is more complicated than simply recording whenever `ApplyEffect` returns successfully.

I found numerous effects with their own stacking behavior. Wet can accumulate moisture. Frozen can increase its cold value. Other effects refresh, extend or ignore subsequent applications.

The recorder should distinguish actual changes.

| Situation | Historical result |
|---|---|
| New effect | Applied |
| Existing effect becomes stronger | Intensified |
| Duration increases | Extended |
| Existing effect is replaced | Replaced |
| Existing effect remains unchanged | No change, when relevant |
| Resistance rejects effect | Resisted |
| Natural expiration | Expired |
| Successful recovery | Recovered |
| Deliberate removal | Removed |
| Magical consumption | Consumed |
| Elemental interaction | Extinguished, thawed or otherwise transformed |

When several sources contributed to an effect, the detailed view should retain meaningful contributors.

A second application that changes nothing should never overwrite the original cause.

## 6.3 Delayed damage and lost actions

The existing [Effect.ApplyPeriodicDamage](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Effect.cs#L219>) is a useful integration point for periodic injuries.

The existing `HandleBeginTakeAction` in `StatusEffectsPart` is also where the simulation determines whether an effect prevents an entity from acting.

Capture these as separate chronological interactions with references to the earlier effect.

Example:

> **You lose 2 HP to bleeding.**
> └ Wound from a sari-snake bite.

The player should be able to inspect the original attack that inflicted the wound.

## 6.4 Preserve meaningful failures

A failed effect application can provide extremely useful information.

Examples include:

- A creature resisting ignition.
- An already saturated target receiving additional water.
- A frozen creature resisting another source of cold.
- An armor penalty affecting a creature that already has zero armor.

The current armor penalty implementation already calculates whether armor was actually reduced. Reuse that calculation and give zero-benefit consequences low prominence.

---

# 7. Phase four — spells, grimoires and resonance

**Estimated complexity — Medium–high**

This area has particularly good existing infrastructure.

### Primary integration points

- [SpellSkillPart.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/SpellSkillPart.cs>)
- `ProjectileSpellSkillBase.cs`
- `SpellDamageHelpers.cs`
- `SpellFxSequence.cs`
- `ConsumingRiteSkillBase.cs`
- `ResonanceSystem.cs`
- `RitePreviewBuilder.cs`

The existing spell capture system already records individual targets, reactions, damage, resistance, consumed mark names and resonance values.

That is valuable infrastructure. The history should capture the underlying gameplay facts independently of whether the corresponding visual effects are rendered.

## 7.1 Ordinary spells

Simple offensive spells should receive the same level of clarity as melee.

> **Your Arc Bolt hits the reedfrog.**
> └ −5 HP · Killed

Or:

> **Your Ice Lance hits the scrabbler.**
> ├ −6 HP
> └ Frozen

An unsuccessful committed cast might appear as:

> **Your Arc Bolt dissipates.**
> └ No target reached.

Inspection could reveal the observed travel distance, turn cost and cooldown.

## 7.2 Immediate identification of consumed statuses

This implements the second refinement.

The current [ResonanceSystem](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Magic/ResonanceSystem.cs#L229>) already produces named statuses when resolving a consuming rite.

Those names should appear immediately in Combat.

### Recommended live presentation

> **You cast Shattered Rime.**
> ├ −22 HP · 24 → 2
> └ Wet + Frozen consumed.

### Recommended inspection presentation

| Property | Observed result |
|---|---|
| Target | Sky-sari |
| Wet | Consumed · Water from flask |
| Frozen | Consumed · Frost-quenched blade |
| Resonance | ×3.5 |
| Actual damage | 22 HP |
| Remaining health | 2 HP |
| Grimoire | 1 charge spent |

The single-mark and double-mark multipliers of ×2 and ×3.5 are supported by the current Cold resonance data.

One important implementation detail is that Shattered Rime currently has a base damage of six. Its ×3.5 multiplier produces 21 damage before other modifiers. The historical record must capture the final committed damage independently, including any additional bonuses, to explain outcomes such as the 22 damage in your example.

## 7.3 Avoid misleading resonance explanations

The current resonance preview identifies effects that can contribute to a cast. Actual spending occurs separately.

History should distinguish:

- Effects present before casting.
- Effects that contributed.
- Effects actually removed.
- Effects that remained.
- Effects irrelevant to the spell.
- Effects subsequently applied by the spell.

Capture the successful removal at resolution, including its cause.

An effect consumed by a rite should never be described as having naturally expired.

For an ability that uses Frozen as a damage condition without consuming it, the interface should communicate that difference.

## 7.4 Multiple-target spells

A cone spell affecting six creatures should remain a single historical interaction.

### Sidebar

> **Your Jet Blast strikes 3 creatures.**
> ├ 3 soaked
> └ 2 pushed back

### Detailed inspection

| Target | Damage | Additional results |
|---|---:|---|
| Eastern snake | 2 | Soaked, pushed |
| Northern snake | 2 | Soaked, movement blocked |
| Scrabbler | 1 | Soaked, pushed into water |

These are illustrative results. The actual implementation should populate them entirely from the simulation.

The expanded panel needs internal scrolling for large encounters so that no affected target becomes inaccessible.

---

# 8. Phase five — throwing, consumables and physical outcomes

**Estimated complexity — Medium–high**

Throwing has substantial systemic depth that should become apparent through the history.

### Primary integration points

- [ThrowItemCommand.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Inventory/Commands/Disposition/ThrowItemCommand.cs>)
- `ThrowTrajectory.cs`
- `ThrownImpact.cs`
- `ThrowPayloadResolver.cs`
- `TonicPart.cs`
- `ThrowingRules.cs`
- `InventoryTransaction.cs`
- `EmergencyDousingActions.cs`
- `LiquidVesselService.cs`

## 8.1 Capture the complete lifecycle of a throw

Every committed throw should retain the relevant stages.

| Stage | Information |
|---|---|
| Launch | Item, quantity, throwing method |
| Trajectory | Observable interception or obstruction |
| Impact | Actual recipient or contacted surface |
| Damage | Actual health lost |
| Secondary effects | Bleeding, confusion, ignition, etc. |
| Payload | Healing, splash, substance or gas |
| Disposition | Intact, shattered, consumed or lost |
| Landing | Observed location |
| Remaining contents | Liquid or other retained contents |

The existing throw command has a particularly useful boundary at `transaction.SealAction()`. That is where the launch becomes committed.

A history entry should survive subsequent partial failures when the throw has genuinely occurred.

## 8.2 Differentiate intended and actual outcomes

Suppose a player throws a dagger toward a snake and a nearby creature intercepts it.

> **You throw your dagger.**
> ├ Intercepted by a scrabbler
> ├ −3 HP
> └ Dagger lands underneath it.

This provides a transferable lesson about physical trajectories and interception.

## 8.3 Record healing individually

The existing `ThrowPayloadResolver` already identifies individual affected owners.

`TonicPart` calculates actual restored health through `HealthRestoration.Apply`.

Capture each actual result, including zero healing caused by an already-full recipient.

This supports the earlier example:

| Recipient | Outcome |
|---|---:|
| You | +15 HP |
| Southern sari-snake | +10 HP |
| Southeastern sari-snake | Already full |

The history should explain what happened to each recipient without requiring the player to inspect everybody afterward.

## 8.4 Include consumable costs

For appropriate interactions, show:

- One healing tonic consumed.
- One water spent.
- Remaining doses.
- Grimoire charges spent.
- Whether the container survived.
- Whether a projectile can be recovered at its observed landing location.

These facts must reflect committed inventory state.

Several relevant inventory actions already defer their feedback until transaction commitment. Combat recording must respect the same boundary to prevent phantom effects and incorrect resource consumption.

---

# 9. Phase six — environmental reactions and movement

**Estimated complexity — High**

This is where the implementation most needs careful causal tracking.

### Primary integration points

- `ZoneTileStateSystem.cs`
- `TileReactionSystem.cs`
- `TilePropagationSystem.cs`
- `MovementSystem.cs`
- `LiquidSlipSystem.cs`
- `SpringTrapParts.cs`
- `DestructionSystem.cs`
- `SkillCombatHelpers.cs`

## 9.1 Record environmental consequences

Support meaningful interactions such as:

- Water becoming ice.
- Water becoming electrified.
- Oil igniting.
- Fire being extinguished.
- Gas forming.
- A creature being pushed onto dangerous terrain.
- A trap being activated.
- A creature slipping.
- A structure being destroyed.
- A destroyed container releasing its contents.

The event should retain the observed material, location, transformation and relevant consequence.

## 9.2 Preserve the actual causal sequence

The existing ground simulation may propagate energy across the zone and resolve additional reactions in a second pass.

Consequently, simply assigning every reaction during a spell's execution to that spell would produce incorrect history.

A single cast could coincide with an unrelated pre-existing environmental reaction.

I recommend tracking the originating action through relevant tile changes and propagation steps.

Where the exact cause is uncertain, report the observed transformation independently.

### Example

> **Your Undertow pulls the eastern snake.**
> ├ −2 HP
> └ Frost trap freezes it.

The extended record should reconstruct:

```text
Undertow
└─ Snake pulled into adjacent tile
   └─ Frost lichen trap triggered
      ├─ Trap spent
      ├─ Water turned to ice
      └─ Snake frozen
```

The creature losing its subsequent turn remains independently recorded.

## 9.3 Prevent environmental spam

The history must avoid becoming a tile simulation debugger.

A fire spreading across eight adjacent oil-covered cells could become:

> **Fire spreads across the oil.**
> └ 8 tiles burning · 2 creatures caught.

The detailed view can expose individual affected creatures and significant locations.

Routine environmental processing involving no relevant observed combat consequence should remain outside Combat.

## 9.4 Include structural damage

The game handles many nonliving objects through a separate structural damage path.

[DestructionSystem.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/World/DestructionSystem.cs>) therefore needs its own integration.

This is important for the game's underlying philosophy. A player should be able to learn about burning doors, breaking barricades and destroying containers through the same interface they use to understand attacks against creatures.

---

# 10. Phase seven — implement the live combat sidebar

**Estimated complexity — Medium–high**

## 10.1 Extend the existing sidebar

I would retain the existing Vitals and Focus architecture.

```text
VITALS ─────────────────────
HP 29/43              LV 4
AV 2                 DV 11

FOCUS ──────────────────────
Sari-snake · East · Frozen

COMBAT      WORLD    ↑ Older
────────────────────────────
Your Undertow pulls the
eastern snake.
 ├ −2 HP
 └ Frost trap freezes it.

────────────────────────────
The northern snake misses.
 └ Rejoinder deals 4 damage.

────────────────────────────
The eastern snake loses
its turn.
 └ Frozen
────────────────────────────
Scroll             F2 History
```

### Existing files to extend

- `SidebarSnapshot.cs`
- `SidebarStateBuilder.cs`
- `SidebarTextFormatter.cs`
- `SidebarRenderer.cs`
- `ZoneRenderer.cs`

### Proposed additions

```text
Presentation/Rendering/
    CombatHistoryModel.cs
    CombatHistoryFormatter.cs
    CombatHistoryLayout.cs
    CombatHistoryIconResolver.cs
    CombatHistoryPalette.cs
```

## 10.2 Use adaptive interaction sizing

The target is three visible interactions.

The interface should accommodate variation.

| Circumstances | Display behavior |
|---|---|
| Three simple attacks | Show all three |
| Two simple, one complex | Show all three with compact consequences |
| Three complex interactions | Summarize less important consequences |
| Large targeting preview | Allow two complete interactions |
| Large-text accessibility mode | Prefer two comfortably readable interactions |
| Many simultaneous targets | Show aggregate results and an inspection indicator |

Never display half an interaction merely to satisfy the three-entry target.

## 10.3 Establish information priorities

When the available space is insufficient, retain information in this order.

1. Who acted and who was affected.
2. Actual damage, healing or failure.
3. Death, incapacitation or lost actions.
4. Consumed marks.
5. Important applied or removed conditions.
6. Triggered abilities.
7. Environmental transformations.
8. Secondary numerical details.

Additional information remains available through inspection.

## 10.4 Visual language

Use a small, consistent vocabulary of visual indicators.

| Information | Treatment |
|---|---|
| Damage | Coral, signed negative HP |
| Healing | Mint, signed positive HP |
| Status application | Named status and corresponding icon |
| Status consumption | Explicit consumed label |
| Miss | Neutral ivory |
| Armor or resistance | Pale blue defensive indicator |
| Critical hit | Gold emphasis |
| Selected interaction | Teal background and gold edge |
| Related consequences | Amber branch connectors |
| Death | Explicit text and recognizable icon |

Color should always be supplementary.

The current `HudPixelFont` supports a limited character set and selected box-drawing primitives. Several symbols used by the mockups would currently fall back to question marks.

The implementation needs a dedicated small set of HUD icons and tested glyphs for arrows, multiplication, effect connections and navigation.

Existing game sprites should be reused where legible at the required size.

## 10.5 Combat and World switching

My proposed behavior:

- Begin a new game with World active.
- Automatically reveal Combat when the player or their party becomes directly involved in combat.
- Preserve the player's explicitly selected tab.
- Return automatically to World after danger has passed if Combat was activated automatically.
- Allow incidental witnessed NPC combat to enter history without constantly switching the player's selected view.
- Indicate unread activity on the inactive tab.
- Preserve the existing Thoughts functionality.

I would playtest the automatic return timing rather than hard-code a permanent design assumption.

Critical targeting instructions, consent warnings and action rejections must remain immediately accessible regardless of the selected tab.

---

# 11. Phase eight — expanded history and inspection

**Estimated complexity — Medium**

![Expanded history reference](<Mockups/exec-b1e862a4-f2fe-406c-b598-9a6fe91b1a6a.png>)

## 11.1 Reuse the current history input architecture

The existing [InputHandler.LogHistory.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Input/InputHandler.LogHistory.cs>) already supports opening history from ordinary gameplay and Look mode without consuming an action.

The existing popup camera also preserves the split gameplay and sidebar layout.

That provides a useful foundation for the lower inspection panel.

### Proposed components

```text
Presentation/UI/
    CombatHistoryUI.cs
    CombatHistoryDetailBuilder.cs
    CombatHistoryDetailLayout.cs

Presentation/Input/
    InputHandler.CombatHistory.cs
```

The current World history should remain available.

## 11.2 Recommended controls

| Action | Keyboard | Mouse | Controller |
|---|---|---|---|
| Open history | F2 | Click interaction | Character menu |
| Select previous interaction | Up | Scroll up | D-pad up |
| Select newer interaction | Down | Scroll down | D-pad down |
| Page through history | Page Up/Down | Scrollbar | Shoulders |
| Switch Combat/World | Tab | Click tab | Tab command |
| Expand additional detail | Enter | Click selected result | A |
| Jump to latest | End | Latest button | Dedicated menu action |
| Close | Escape | Close control | B |

Keep the existing `=` and `-` gameplay log scrolling bindings available when history is closed.

Page Up and Page Down currently control gameplay zoom, so their history behavior must be restricted to the open reader.

## 11.3 Preserve reading position

When a player scrolls backward:

- New interactions should never move the selected entry.
- The number of newer interactions should remain visible.
- Resizing should preserve the selected interaction.
- Closing should restore the previous gameplay or Look context.
- Reopening should make returning to the latest entry effortless.

The existing [WorldLogHistoryModel](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Rendering/WorldLogHistoryModel.cs>) already handles several related problems.

Reuse its approach to bounded reading, revisions and position preservation.

## 11.4 Allow investigation after death

I would include an accessible combat history option on the death screen.

Currently, death handling takes control before ordinary gameplay history input.

Understanding a death is arguably one of the most valuable learning opportunities in a game where player knowledge persists between characters.

A player should be able to investigate the events leading to their death before restarting.

---

# 12. Phase nine — historical accuracy and save persistence

**Estimated complexity — High**

This implements the third refinement.

## 12.1 Capture historical snapshots

Every relevant participant should have a lightweight historical snapshot containing information the player could reasonably observe.

| Information | Historical behavior |
|---|---|
| Creature name | Name at the time of the interaction |
| Position | Observed position at contact |
| Direction | Direction relative to the player at that time |
| Region | Location where the interaction occurred |
| Health | Before and after the relevant outcome |
| Equipment | Relevant observed equipment at that time |
| Status effects | Relevant conditions and changes |
| Ability | Ability actually responsible |
| Item contents | Contents at commitment or landing |
| Environmental state | Observed conditions and transformations |

The history must remain intelligible after the creature moves, changes equipment, loses its conditions or dies.

There should be no dependency on an entity remaining present when the history is inspected.

## 12.2 Preserve active effect relationships across saves

Consider this sequence.

1. The player inflicts bleeding.
2. The player saves.
3. The player reloads.
4. Bleeding kills the creature.

The historical record should still attribute the killing wound to the original attack.

This requires saving a reference between the active effect instance and its originating historical record.

I would store those references in an explicit history serialization section, binding them to the corresponding serialized owner and effect instance during save and load. The binding must accommodate replaced effects, repeated effect types and effects removed during restoration.

Avoid adding unversioned public fields directly to every effect. The existing reflection-based save format has compatibility limitations around unknown fields.

## 12.3 Extend the save format deliberately

The current save implementation supports format versions 8 and 9, with the latter supporting upper-floor records.

I recommend:

- Introduce a new, explicitly versioned combat history section.
- Place it inside the game session after entity bodies and before the existing tile-state footer.
- Continue reading existing version 8 and 9 saves.
- Explicitly represent upper-floor capability in the new format.
- Initialize old saves with empty structured combat history.
- Preserve their existing World log.
- Begin recording structured interactions from that point onward.

Do not attempt to reconstruct old combat relationships from historical message strings.

The loader should validate the complete candidate history before activating it, following the existing save-decoding isolation approach.

A corrupted history section must never partially replace the active character's history.

## 12.4 Retain all previous interactions

I agree with retaining all prior combat interactions for the current character.

I would avoid a fixed limit of 100 or 500 interactions.

Instead:

- Store compact, append-only historical records.
- Intern frequently repeated terms where beneficial.
- Read bounded windows of older interactions.
- Format only visible content.
- Cache recently displayed entries.
- Discard presentation caches when appropriate.
- Retain the underlying historical facts.

The existing World history already distinguishes the total recorded history from the number of entries loaded for display.

The combat implementation should follow that principle.

---

# 13. Performance and implementation safeguards

There are three areas I would monitor particularly closely.

### A. Combat resolution overhead

Recording should avoid:

- Searching the whole zone after each action.
- Re-examining every equipped item.
- Enumerating every historical entry.
- Building formatted strings for invisible interactions.
- Introducing additional simulation callbacks.
- Retaining references to dead entities or unloaded zones.

Capture information while the relevant values are already available.

### B. Sidebar rendering

The current sidebar uses caching and avoids rebuilding unchanged content.

Combat history should follow the same approach.

Rebuild its presentation only when:

- A new interaction is added.
- Selection changes.
- The available layout changes.
- The player changes tabs.
- Text size or input-device presentation changes.

The normal idle HUD should incur no recurring history formatting work.

### C. Save growth

The existing save implementation serializes a snapshot before background compression and writing.

An unbounded structured history will increase save size and capture time. This should be benchmarked during development.

I would test synthetic histories containing:

| History size | Purpose |
|---|---|
| 100 interactions | Early gameplay |
| 1,000 interactions | Ordinary established character |
| 10,000 interactions | Long-running character |
| 50,000 interactions | Stress and scaling |
| 100,000 interactions | Extreme persistence test |

These are proposed test sizes, not measured typical playthrough lengths.

Measure memory consumption, save size, capture duration, loading duration, history opening and scrolling responsiveness.

---

# 14. Verification plan

There is already a substantial collection of relevant combat, spell, throwing, interface and save tests.

I would extend them with dedicated history tests and replay the archived gameplay situations that informed the mockups.

## Required gameplay scenarios

| Scenario | Expected historical outcome |
|---|---|
| Ordinary melee hit | One compact entry with accurate damage |
| Ordinary miss | Clear miss explanation |
| Failed penetration | Armor identified as the reason |
| Partial guard | Guard and remaining damage distinguished |
| Complete parry | No false damage |
| Dual wield | Separate strikes grouped together |
| Flurry | One action with individual strikes |
| Rejoinder | Connected to the triggering miss |
| Riposte | Connected to the triggering parry |
| Multiple automatic retorts | Correct order and actual individual damage |
| Critical attack against 1 HP | Only 1 HP recorded as lost |
| Arc Bolt without elemental combination | Accurate direct spell outcome |
| Arc Bolt followed by shock | Separate delayed damage linked to cast |
| Shattered Rime with Wet | Wet explicitly consumed |
| Shattered Rime with Wet and Frozen | Both statuses named and multiplier recorded |
| Armor penalty against zero armor | No misleading armor reduction |
| Physical dagger throw | Damage and actual landing position |
| Intact water flask throw | Contents and landing retained |
| Healing tonic splash | Actual healing for each recipient |
| Throw intercepted by another creature | Actual contact identified |
| Undertow onto frost trap | Movement, trap, ice and freezing connected |
| Walking onto the same trap | Trap attributed correctly without a spell |
| Burning oil spreading | Grouped meaningful environmental consequences |
| Hidden attacker | Identity remains concealed |
| Two identical snakes | Correct participant and historical direction |
| Creature moves after attack | Original position retained |
| Creature dies and is removed | Historical details remain available |
| Save between injury and death | Original injury remains attributable |
| Character changes equipment | Previous weapon remains correctly identified |
| Returning to another region | Earlier combat remains inspectable |
| Starting a new character | Previous character's history is absent |

## Interface tests

- Three simple interactions fit comfortably.
- Complex interactions remain readable.
- Two-entry fallback works correctly.
- Long names do not obscure outcomes.
- Status names remain legible.
- No unsupported glyphs appear.
- Scrolling reaches the oldest recorded interaction.
- Identical consecutive actions remain distinguishable.
- Mouse, keyboard and controller produce equivalent results.
- Opening history never advances time.
- Closing restores the exact previous input state.
- Reading history never consumes pending announcements.
- World history remains accessible.
- Targeting previews remain usable.
- The existing hotbar remains legible.

## Existing regression suites worth extending

| Existing test area | Purpose |
|---|---|
| `WorldLogHistoryTests` | History windows, ordering, scrolling and replacement |
| `WorldLogHistoryInputTests` | Read-only input behavior and controller interaction |
| `SidebarRendererTests` | Rendering and layout |
| `CombatHitLogResistanceTests` | Damage and mitigation accuracy |
| `ApplyDamageHpFloorClampTests` | Overkill prevention |
| `ComposableRiposteTests` | Counterattack relationships |
| `OnHitWeaponEffectsTests` | Weapon effects |
| `ConsumingRiteTests` | Consumption and grimoire mechanics |
| `ResonanceSystemTests` | Status interactions and multipliers |
| `SpellFxSequenceTests` | Spell resolution consistency |
| `ThrowingPayloadComparisonTests` | Individual payload consequences |
| `EmergencyDousingFinalCommitTests` | Transaction correctness |
| `TileReactionTests` | Environmental transformations |
| `TilePropagationTests` | Chained environmental reactions |
| `GameAuditDecodeIsolationTests` | Safe save restoration |
| `GameAuditTileSessionSaveTests` | Session serialization compatibility |

I would additionally require deterministic comparisons with history enabled and disabled. Combat outcomes, random-number consumption, inventory, health, skill progression and simulation time must remain identical.

---

# 15. Recommended implementation sequence

I would divide the work into independently verifiable milestones.

| Milestone | Deliverable | Estimated complexity |
|---|---|---|
| 1 | Combat history data model, recording scopes and observation restrictions | High |
| 2 | Ordinary melee, misses, armor and critical hits | Medium |
| 3 | Working compact sidebar and basic inspection | Medium |
| 4 | Multiple weapons, passive abilities and reactive combat | Medium–high |
| 5 | Status origins, stacking, removal and delayed consequences | High |
| 6 | Spellcasting, grimoire consumption and resonance | Medium–high |
| 7 | Throwing, healing, consumables and committed costs | Medium–high |
| 8 | Environmental reactions, displacement and structural damage | High |
| 9 | Historical snapshots, save compatibility and restoration | High |
| 10 | Accessibility, controller support, performance and complete regression | Medium–high |

I would design the persistence contract during milestone one and establish basic round-trip tests immediately. The full save integration can then be completed as the supported event types stabilize.

### First playable milestone

I would stop for a focused evaluation after milestone three.

At that point, the game should support:

- Ordinary melee attacks.
- Misses and armor.
- Critical hits.
- Actual HP changes.
- Three recent interactions.
- Scrollable combat-only history.
- Selection and inspection.
- Combat and World switching.

This gives us a genuine opportunity to evaluate readability before connecting every existing mechanic.

If ordinary combat feels cumbersome, connecting additional mechanics will magnify that problem.

### Second playable milestone

Complete weapon effects, passive abilities, statuses and spells.

This is where I would reproduce the diving bird and Shattered Rime experiment.

### Third playable milestone

Complete throwing, environmental reactions, historical persistence and accessibility.

Then perform ordinary exploration sessions where the player is allowed to pursue their own goals.

---

# 16. Evaluate the result against the design philosophy

Technical correctness alone will not establish whether this system succeeded.

The final evaluation should investigate whether players actually learn from it.

| Dimension | Success criterion |
|---|---|
| Discovery | Players notice previously overlooked combat relationships |
| Reasoning | Players can develop theories from observed consequences |
| Opportunity | Ordinary encounters repeatedly demonstrate useful relationships |
| Motivation | Understanding a result influences subsequent decisions |
| Accessibility | Players can investigate any interaction without difficulty |
| Consistency | Similar outcomes receive similar explanations across systems |
| Feedback | Health, effects and resource changes are understandable |
| Failure | Unsuccessful attempts communicate useful information |
| Transferability | Players reuse discoveries in substantially different situations |
| Memory | Players can recover forgotten discoveries through history |
| Agency | The system records improvised actions and unintended solutions |
| Surprise | Unexpected combinations remain understandable afterward |

During playtesting, I would specifically watch for thoughts such as:

- “I didn't realize my dagger was responsible for that.”
- “That explains why the other snake died.”
- “I thought the spell did all that damage immediately.”
- “I didn't realize the flask was still usable.”
- “That creature resisted fire, but the oil underneath it still burned.”
- “I should keep some water with me.”
- “Let me look back at what happened the last time I tried this.”

Those are stronger indicators of success than simply confirming that every result was recorded.

---

# 17. My final assessment

The most important design decision is to keep **ordinary communication simple and investigation exceptionally informative**.

I would actively resist adding elaborate numerical breakdowns to every attack, displaying every hidden probability, exposing internal diagnostics, or turning the combat log into a constant stream of mechanical explanations.

There is also no need to introduce a conventional knowledge unlock system, achievement system or bestiary progression mechanic as part of this work.

The history itself can support knowledge progression.

A player encounters something unexpected. They investigate it. They understand it. They remember it or recover the information later. They apply it somewhere else.

That is precisely the experience described in your core philosophy.

I would implement this before substantially expanding the game's existing combat mechanics. There is already enough complexity in the simulation for improved communication alone to produce a meaningful increase in experienced depth.

---

**Investigation scope:** I inspected the source, existing verification material, archived screenshots, save implementation, rendering architecture and relevant test suites on `codex/npc-mystery-thread` at `3251a6612`. All proposed components and milestones remain unimplemented. No files were modified, no tests were executed, and neither Unity nor Unity MCP was used. The implementation plan is provided here to preserve your read-only requirement.
