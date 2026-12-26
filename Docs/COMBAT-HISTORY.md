# Combat history

A player should be able to look back at an unusual result, work out which earlier actions mattered and try that idea somewhere else. The sidebar keeps the three most recent interactions together. World retains ordinary messages, including inventory, reputation and quest feedback.

## Reading a fight

Read a melee heading left to right. In `You -> brittle hound`, you swung at the hound. The arrow shows the attempt, including a miss, block or parry. The first column shows an ordinary weapon in cream or the melee skill in lavender. The reader also uses bold type for skills. A counterattack can reverse the direction within an entry. An attack against several visible opponents keeps their individual results together under one heading.

Spells use the same heading when you can see the target. Look for a blue spell name beneath it. For an area spell hitting several visible creatures, the rows identify them by their positions at impact, even if the spell pushes them away. A self-cast, an obstacle or a bolt that disappears from view gets a cast heading without a target arrow. The expanded reader keeps the full spell name and costs on every page. For a rite, look below them to see which conditions it spent and where they came from.

| Input | Result |
| --- | --- |
| `=` and `-` | Scroll the sidebar in play. Movement keys still move the character. |
| `F2` or the history menu | Inspect the selected interaction. The battlefield stays visible above the reader. |
| `Tab` or controller Y | Switch between Combat and World. A manual choice persists for the session. |
| Up and Down | Select an earlier or later interaction in Combat. |
| Left and Right, Page Up and Page Down, or LB and RB | Page through a long interaction. |
| Home, End or controller X | Home selects the oldest entry. End and X return to the latest. |
| Escape or controller B | Return to the prior view. |

After an encounter, the sidebar automatically returns to World after three new World lines or 40 game ticks, whichever comes first. Browsing an older entry or explicitly choosing a tab keeps that view in place. Time spent reading does not count.

The tabs, sidebar entries and buttons also accept pointer input. Reading costs no turns. The newer count changes while the selection stays put. The death prompt has its own review action that works without a living character's input turn. Load and restart are unavailable inside the reader.

## What gets recorded

* One action owns its immediate results, including extra strikes, replies and witnessed tile reactions. Later damage from a wound is a new interaction. The reader names the witnessed cause and later changes. Record numbers stay internal, including when reading a save that used numbered captions.
* Damage comes from the HP change at the moment of impact. A 20-point blow against 3 remaining HP records 3 HP lost. Inspection shows the size of the blow alongside HP lost. Only a struck body part appears with the hit. An attacker’s weapon is named without its equipment slot. The record includes witnessed limb loss, including a fatal injury.
* The rite resolver reports actual removals. A condition spent and reapplied in the same cast appears twice in order. The panel pairs consumed marks with their earlier sources. Healing uses the actual HP restored, even when that amount was zero. Eating food or drinking a healing tonic from the pack records the healing after payment succeeds. A bleeding wound that closes naturally is recorded separately. A thrown tonic belongs to the throw. A longer poison duration is distinct from increased damage.
* The reader uses snapshots. Looking at an old entry cannot reveal a subsequently identified attacker, inspect a live creature, reroll a result or replay an action. Hidden participants can leave visible consequences. A missing origin means that no earlier witnessed record was available.
* Combat is an account of observed actions. It does not simulate counterfactuals or give recipes for combinations. A chain through unseen cells can have gaps.

## Persistence and maintenance

The session serializer still reads formats 8 and 9 and writes those formats when no combat has been recorded. A history uses format 10 on ordinary maps and 11 when the save also contains an upper floor. Older executables cannot read 10 or 11. Keep older saves when switching branches. Pre-history saves start with an empty Combat tab. World prose is never parsed into invented events.

The history and effect origin numbers are session data. Keep the order of saved `CombatChange` values stable. An actor, cell or effect reference may be used during the action but may not be held in a completed record. Instrument new mechanics at the point that actually commits their result. Keep compact ranking and layout in the presentation layer.

For a witnessed melee ability, a Contact records the skill and the visible pair. The reader combines that contact with its following strike, miss, block or parry. A direct move such as Disarm carries its own result. Preserve the action title so an older wound can still identify its original skill. For earlier saves, use only recorded participant names and attack results. Damage alone could be a reply or a side effect.

A committed combat spell stores its caption as a leading Contact and preserves the action title for later effects. Record the visible recipients in the resolver before damage, displacement or consumption. A heal on the caster and a separate reaction on the ground don't establish who was targeted. Older projectiles with a recorded Hit can use that contact. Keep the old caption when there isn't enough evidence.

## Focused checks

Start with `MeleeHistoryTests`, `CombatHistoryTests`, `RiteReportTests`, `VisibleCombatContactTests`, `CombatSystemSpecTests`, `RiteTests`, `TilePropagationTests`, `SlingshotTests`, `ThrowableTonicTests`, `WorldLogHistoryInputTests` and `UpperLevelLayoutTests`. Check both history renderers and inspect a real screen as well. A useful visual check is to compare a selected older entry with the live Focus panel after the same creature has taken further damage. The two HP readings should describe different moments.

### Standalone play check, 26 December 2026

I played one Duelist from the village through a brittle hound encounter using queued keyboard input in an isolated Mac player at 1280 by 800. I continued the same save across builds as the reader changed. Across 11 zones, 469 inputs advanced time and the game recorded 135 distinct history entries. The entries include witnessed events and later effects. These counts describe one keyboard run.

* The saved viper strike had a left hand in both the equipment slot and the injury. After loading, the weapon reads “fangs” and the hit reads “Viper hits your left hand”. A fresh hound hit and miss showed “glass fangs”.
* A scorpion bled out after Flurry. The reader retained the witnessed cause through a reload and showed 2 damage against 1 remaining HP.
* At 1 HP, eating and a wound closing naturally happened together. The old reader omitted the food. The next serving after the fix appeared once, restoring 7 HP from 9 to 16. A separate automated check covers both events in one turn.

Older records keep their original data. The reader can clarify a recorded label, but cannot reconstruct a meal or injury that the old build never recorded.

### Spell checks, 26 December 2026

Two fresh Stormcallers used Jet Blast followed by Arc Bolt against a marlback scrabbler in an isolated Mac player. In the first fight the bolt took 4 HP and charged water took 5 more. A subsequent electric shock killed the scrabbler. In the second fight the bolt took the victim from 7 HP to 1. The water reaction dealt 5 damage against that last hit point. Check that the short sidebar preserves the deciding hit alongside the death. Only the reaction's own recorded damage can carry its label.

In a separate staged Unity scene, Ground Surge struck two sari-snakes for 6 HP each. The sidebar previously combined their damage because the names matched. Another check followed Wet from Undertow and Frozen from Rime Nova into Shattered Rime. The reader showed both sources and the increase from 6 to 21 damage.
