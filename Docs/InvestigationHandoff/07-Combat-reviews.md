> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

> The second review supersedes conflicting details in the first. Both refine the original plan. Use this only if pursuing combat work.

I reviewed the combat history plan against the actual game code on `codex/npc-mystery-thread`. **There is no separate combat history implementation in that worktree yet.** The previous work was an implementation plan.

I found several issues worth correcting before implementation. Two could produce actively misleading combat feedback, which would undermine your core design philosophy.

I've revised the recommendations below while preserving your read-only restriction.

## 1. Correct the underlying combat history architecture

| Priority | Finding | Correction |
|---|---|---|
| Critical | Counterattacks can resolve before the original attack finishes. | Establish the original attack's history entry before resolving reactions. Attach counters beneath it. |
| Critical | Resonance previews identify consumed statuses before confirming their removal. | Record successful status removals independently from predicted consumption. |
| Critical | Environmental reactions can resolve across an entire zone following an ability. | Attribute reactions through actual environmental changes and propagation. Avoid assigning unrelated reactions to the caster. |
| High | Damage can pass through multiple reporting systems. | Record committed HP loss once. Treat damage calculations and visual effects as supplementary information. |
| High | Thrown items can commit to launch before impact and landing resolve. | Track launch, impact, payload and final item disposition separately within the same interaction. |
| High | Historical information could reveal concealed enemies or previously unknown properties. | Capture only information observable when the interaction occurred. |
| High | Save versions currently distinguish ordinary and raised worlds. | Introduce explicit save-format capabilities and retain compatibility with both existing formats. |

Relevant implementation locations include [CombatSystem.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Combat/CombatSystem.cs#L351>), [ResonanceSystem.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Magic/ResonanceSystem.cs#L229>), [ZoneTileStateSystem.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/World/Map/ZoneTileStateSystem.cs#L134>) and [ThrowItemCommand.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Inventory/Commands/Disposition/ThrowItemCommand.cs#L115>).

## 2. Correct what the player actually sees

I'd retain the visual direction of the mockups, with the following changes.

### Ordinary combat stays ordinary

A straightforward attack should remain extremely easy to read.

```text
You hit the cave rat.
  Iron sword         -6 HP
```

A reaction warrants additional information.

```text
The swordsman parries you.
  Riposte            -4 HP
```

A failed spell deserves an explanation even when nothing takes damage.

```text
Your Arc Bolt hits a wall.
  Cooldown          7 turns
```

The existing [projectile spell implementation](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/ProjectileSpellSkillBase.cs#L145>) distinguishes intercepted projectiles from harmlessly dissipating ones. Preserve that distinction.

### Status consumption must explain its benefit

The previous design was too oriented toward Shattered Rime.

Hanging Bolt, for example, spends marks on paralysis while retaining flat base damage. A universal resonance damage multiplier would communicate the wrong lesson.

Each spell should report its specific payoff.

```text
Shattered Rime
  Wet + Frozen consumed
  Resonance          x3.5
```

```text
Hanging Bolt
  Wet + Frozen consumed
  Paralysis applied
```

The second example is illustrative. The displayed marks and duration must come from the actual resolution.

See [Rites_HangingBolt.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_HangingBolt.cs#L25>).

### Demote consequences that made no practical difference

The existing [ShatterArmorEffect](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/ShatterArmorEffect.cs#L42>) already accounts for targets with zero armor.

The compact history should omit ineffective armor reduction. The expanded interaction should retain it.

```text
Armor penalty applied for 4 turns.
Target already had 0 armor.
```

That distinction matters. A status can successfully apply without producing an immediate benefit.

## 3. Correct the history interface

I would make five additional changes to the mockup specification.

- **Preserve the three-interaction limit.** Count complete actions, including their immediate consequences. A multi-hit attack should never consume the entire sidebar.
- **Keep selection stable.** New combat must preserve the interaction currently being inspected. Display the number of newer interactions and provide a return-to-latest control.
- **Respect manually selected tabs.** Combat should never forcibly replace World history while the player is reading it.
- **Preserve existing controls.** Keep `=` and `-` for sidebar scrolling and F2 for expanded history. Reserve directional navigation for the focused history interface.
- **Support postmortem inspection.** Give the death screen its own read-only history access. The existing history opener requires a living player's input turn.

The existing [WorldLogHistoryModel](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Rendering/WorldLogHistoryModel.cs#L44>) and [InputHandler.LogHistory](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Input/InputHandler.LogHistory.cs#L14>) are useful foundations, although both need adaptation.

I also confirmed that the current HUD font cannot reliably display several symbols used in the mockups. Add explicit glyph support or use tested ASCII equivalents.

## 4. Revised implementation order

I would change the previous implementation sequence.

| Phase | Deliverable |
|---|---|
| 1 | Structured interaction records, causal relationships, visibility rules and save/load round-trip |
| 2 | Ordinary melee, misses, armor stops, counters, multiple weapons and death |
| 3 | Compact three-interaction sidebar, scrolling and expanded inspection |
| 4 | Conventional spells, projectile failures, throwing and item disposition |
| 5 | Status application, consumption, resistance, expiration and delayed damage |
| 6 | Environmental propagation and chained reactions |
| 7 | Accessibility, controller support, postmortem review and performance validation |

I would move save compatibility into the first phase. Discovering late that historical records depend on entities or effects that no longer exist would necessitate substantial rework.

## 5. Required acceptance tests

Before considering this feature complete, I would require these scenarios to pass.

| Scenario | Expected history |
|---|---|
| Miss followed by Rejoinder | One interaction containing the miss and counterattack |
| Dual-wield attack | One interaction with individually inspectable strikes |
| Attack dealing 20 damage to a creature with 3 HP | 3 HP actually lost, with calculated damage available in detail |
| Spell intercepted by a wall | Obstruction and committed cost explained |
| Thrown weapon stopped by armor | Target, armor outcome and recoverable landing location |
| Wet and Frozen consumed by Rime | Both statuses named and actual damage recorded |
| Armor penalty against zero armor | No misleading armor reduction |
| Bleeding kills an enemy later | Separate death interaction linked to the original wound |
| Lightning propagates through water | Understandable causal chain without duplicate damage |
| Hidden enemy attacks | No concealed identity or equipment revealed |
| Save, travel, reload and inspect | Original combat information remains accurate |
| Player dies | Killing interaction remains accessible |
| Two identical consecutive attacks | Two independently inspectable interactions |

## My overall assessment

The biggest remaining design risk is **allowing the combat history to become a human-readable debugging console**.

The compact history should answer three questions immediately.

- What happened?
- Who did it to whom?
- What materially changed?

The expanded history should answer why.

That separation is essential to preserving the discovery experience you described. Players should be able to understand a surprising outcome without being expected to study the simulation after every sword swing.

**Verification status:** Static source review completed on the non-`main` worktree. No files were changed, no Unity or Unity MCP was used, and no runtime tests were executed. These corrections supersede the corresponding recommendations in my previous implementation plan.

---

# Combat history — second review

This pass uncovered several more significant issues. I concentrated on situations where the history could be technically accurate about individual events while communicating the wrong lesson about how the game works.

**I would keep the visual design. I would revise the underlying architecture and the rules determining what deserves immediate attention.**

## 1. Combat and World history could contradict each other

**Severity — Critical**

Consider your original Shattered Rime discovery.

The proposed Combat history might correctly show:

```text
Shattered Rime
  Wet + Frozen consumed
  Resonance          x3.5
  Damage            22 HP
```

Meanwhile, the existing World log could report:

```text
The diving bird has dried off.
The diving bird thaws.
```

This is an actual consequence of the current removal hooks in [WetEffect.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/WetEffect.cs#L39>) and [FrozenEffect.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/FrozenEffect.cs#L171>).

The previous plan underestimated how much existing feedback needs integration.

**Correction:** Both histories should derive their explanations from the same confirmed outcomes. The existing effect removal system already supports replacing generic removal messages with action-specific explanations.

Preserve natural drying and thawing messages when those processes genuinely occur.

## 2. Comparing conditions before and after an attack is insufficient

**Severity — Critical**

Storm Anvil provides an excellent counterexample.

A susceptible creature carrying Wet and Electrified can experience the following sequence:

1. Wet is consumed.
2. Electrified is consumed.
3. Damage is inflicted.
4. Wet's resonance payoff applies Electrified again.
5. The other resonance payoff applies Stunned.

A comparison of starting and ending conditions would suggest Electrified was never consumed.

The player deserves to understand this distinction.

```text
STORM ANVIL

  Consumed
    Wet
    Electrified

  Consequences
    Wet → Electrified
    Electrified → Stunned
```

The inspected interaction should also retain the damage and confirmed durations.

This interaction already exists in [Rites_StormAnvil.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_StormAnvil.cs#L25>).

**Correction:** Preserve the ordered sequence of confirmed changes, including consumption and subsequent reapplication of the same condition.

This is exactly the kind of systemic depth your combat history should help players discover.

## 3. Zero damage can still represent a successful attack

**Severity — High**

I found several existing mechanics that challenge conventional combat-log assumptions.

| Interaction | What actually matters |
|---|---|
| Coated sling ball stopped by armor | The coating can still transfer. |
| Healing tonic splashes a healthy creature | Contact occurred, but no health was restored. |
| Hanging Bolt against an unmarked creature | Base damage can still occur without paralysis. |
| Bloodletter's Ledger against a dying enemy | The caster can still receive healing. |
| Axe strike inflicting one damage | Decapitation can independently kill the target. |

The sling ball is particularly interesting. [ThrowItemCommand.cs](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Inventory/Commands/Disposition/ThrowItemCommand.cs#L205>) spends its coating after accuracy succeeds and before penetration is resolved.

A potential history entry, assuming successful oil application, would be:

```text
You hit the iron guard.
  Armor stopped the impact.
  Oil coating applied.
```

That teaches the player something genuinely useful. They might subsequently carry coated ammunition specifically for heavily armored opponents.

**Correction:** Track contact, penetration, damage, status application, resource expenditure and death independently.

## 4. Some existing feedback is already misleading

These deserve correction alongside the combat history work.

| Existing mechanic | Problem | Required behavior |
|---|---|---|
| Bloodletter's Ledger | Reports calculated healing even when health is nearly full. | Report actual HP restored. |
| Hanging Bolt | Can announce paralysis after lethal damage prevents its application. | Confirm paralysis before reporting it. |
| Arc Bolt | Its seven-turn base cooldown can be reduced through magical practice. | Record committed cooldown. |
| Shattered Rime | Its current summary counts actual targets, potentially including unseen creatures. | Restrict disclosed information to observable outcomes. |
| Thrown tonics | Counts successful payload dispatches, including creatures receiving no healing. | Distinguish recipients from beneficiaries. |

The clearest example is [Bloodletter's Ledger](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Rites_BloodletterLedger.cs#L33>).

With two marks consumed and one HP missing, the current calculation produces eight potential healing and one actual healing. Its existing message reports eight.

The new history must resolve these discrepancies consistently across both tabs.

## 5. Delayed consequences need multiple sources

The previous plan proposed retaining the origin of each status. That remains useful, but a single origin is insufficient.

Consider bleeding.

- A swordsman causes bleeding.
- An axeman worsens the existing wound.
- A third attacker applies a weaker bleeding effect that changes nothing.
- The victim subsequently dies from bleeding.

The existing [BleedingEffect](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/BleedingEffect.cs#L73>) can independently increase damage and recovery difficulty while retaining its original damage source.

The expanded history should distinguish:

```text
BLEEDING                 -5 HP

  Inflicted by swordsman
  Worsened by axeman
  Fatal blood loss
```

Only include information the player witnessed.

**Correction:** Preserve the original application, meaningful subsequent modifications and authoritative kill attribution separately. Ignore ineffective reapplications unless they explain an attempted player action.

## 6. The three-interaction design needs stricter presentation rules

I still support three recent interactions. However, I would explicitly budget the available space.

| Interaction | Compact presentation |
|---|---|
| Ordinary hit | 1–2 lines |
| Miss or dodge | 1 line |
| Armor stops attack | 1–2 lines |
| Attack with consequential status | 2–3 lines |
| Counterattack | 2–3 lines |
| Complex spell | 3 lines, expandable |
| Large environmental chain | Summary with expandable consequences |

A complex spell should never push every previous interaction offscreen simply because it affected several creatures.

### Proposed information priority

1. Death, incapacitation and immediate danger.
2. Actual health changes.
3. Consequential status changes and consumption.
4. Significant environmental changes.
5. Resource expenditure.
6. Calculation details and secondary modifiers.

The expanded history retains everything relevant.

I would also allow the most recent interaction to temporarily occupy additional space when something particularly consequential happens.

## 7. The existing sidebar cannot directly support the proposed scrolling

The current [SidebarStateBuilder](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Rendering/SidebarStateBuilder.cs#L466>) retrieves recent World messages and consolidates repeated messages.

That creates problems for a combat history where two identical attacks must remain independently inspectable.

The implementation should provide:

- A complete chronological combat history.
- A movable window displaying three recent interactions.
- Scrolling by interaction.
- Independent World and Combat scroll positions.
- Stable selection when new events arrive.
- A clear return-to-latest control accessible with mouse, keyboard and controller.

Both existing history rendering paths need support, including the Ledger interface used during normal gameplay.

## 8. Death could accidentally hide essential controls

**Severity — High**

This is a more serious accessibility concern than I initially realized.

The current [DeathScreenController](<https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/UI/DeathScreenController.cs#L48>) communicates loading and restarting instructions through ordinary log messages.

A player viewing Combat history or scrolling through earlier interactions could miss those instructions entirely.

I recommend an independent death prompt.

```text
           YOU HAVE DIED

      [F2] Review combat
      [L]  Load last save
      [R]  Restart
```

While reviewing combat, suppress load and restart inputs until the reader closes.

Being able to understand precisely how you died is particularly valuable in a game where knowledge carries across characters.

---

## 9. Additional mandatory acceptance scenarios

I would add these to the previous test plan.

| Scenario | Expected result |
|---|---|
| Storm Anvil consumes and reapplies Electrified | Both events preserved in order. |
| Armored target struck by coated ammunition | Successful coating remains visible despite zero damage. |
| Healing splash hits wounded and healthy creatures | Actual healing recorded individually. |
| Multiple attackers worsen bleeding | Origin and subsequent changes remain distinguishable. |
| One-damage decapitation | One damage and the actual fatal cause recorded. |
| Measured Throw interrupted after preparation | Preparation cost retained, no fictitious launch or landing. |
| Hidden creature intercepts a spell | Neither history reveals its identity. |
| Bloodletter restores one of eight possible HP | Both histories report one HP restored. |
| Magical practice reduces cooldown | Historical cooldown reflects the original committed value. |
| Death while inspecting older history | Recovery controls remain accessible. |
| Hundreds of intervening World messages | Earlier combat remains retrievable. |

## My revised recommendation

The previous implementation plan should introduce a shared representation of resolved combat outcomes before constructing either history presentation.

The most important principle I would add is:

> **Every combat interaction should preserve the distinction between what was attempted, what succeeded, what changed and what subsequently resulted from that change.**

That distinction enables the player to discover that armor stopped their projectile while its coating still worked, that a spell consumed a condition and immediately restored it, or that an earlier injury ultimately decided a fight.

Those are precisely the discoveries that make familiarity with the simulation valuable.

**Review status:** Completed against `codex/npc-mystery-thread` at `3251a6612`. These are further corrections to the implementation plan. No project files were modified, no work was performed on `main`, and neither Unity nor Unity MCP was used. Runtime behavior remains unverified.
