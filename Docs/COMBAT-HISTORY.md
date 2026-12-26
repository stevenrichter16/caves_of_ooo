# Combat history

A player should be able to look back at an unusual result, work out which earlier actions mattered and try that idea somewhere else. The sidebar keeps the three most recent interactions together. World retains ordinary messages, including inventory, reputation and quest feedback.

## Reading a fight

| Input | Result |
| --- | --- |
| `=` and `-` | Scroll the sidebar in play. Movement keys still move the character. |
| `F2` or the history menu | Inspect the selected interaction. The battlefield stays visible above the reader. |
| `Tab` or controller Y | Switch between Combat and World. A manual choice persists for the session. |
| Up and Down | Select an earlier or later interaction in Combat. |
| Left and Right, Page Up and Page Down, or LB and RB | Page through a long interaction. |
| Home, End or controller X | Home selects the oldest entry. End and X return to the latest. |
| Escape or controller B | Return to the prior view. |

The tabs, sidebar entries and buttons also accept pointer input. Reading costs no turns. The newer count changes while the selection stays put. The death prompt has its own review action that works without a living character's input turn. Load and restart are unavailable inside the reader.

## What gets recorded

* One action owns its immediate results, including extra strikes, replies and witnessed tile reactions. A later wound tick is a new interaction. Numbered references point back to the recorded causes and changes the player saw.
* Damage comes from the HP change at the moment of impact. A 20-point blow against 3 remaining HP records 3 HP lost. Inspection preserves the excess. Loss of a vital body part is a separate cause of death.
* The rite resolver reports actual removals. A condition spent and reapplied in the same cast appears twice in order. The panel pairs consumed marks with their earlier sources. Healing uses the actual HP restored, even when that amount was zero.
* The reader uses snapshots. Looking at an old entry cannot reveal a subsequently identified attacker, inspect a live creature, reroll a result or replay an action. Hidden participants can leave visible consequences. A missing origin means that no earlier witnessed record was available.
* Combat is an account of observed actions. It does not simulate counterfactuals or give recipes for combinations. A chain through unseen cells can have gaps.

## Persistence and maintenance

The session serializer still reads formats 8 and 9 and writes those formats when no combat has been recorded. A history uses format 10 on ordinary maps and 11 when the save also contains an upper floor. Older executables cannot read 10 or 11. Keep older saves when switching branches. Pre-history saves start with an empty Combat tab. World prose is never parsed into invented events.

The history and effect origin numbers are session data. Keep the order of saved `CombatChange` values stable. An actor, cell or effect reference may be used during the action but may not be held in a completed record. Instrument new mechanics at the point that actually commits their result. Keep compact ranking and layout in the presentation layer.

## Focused checks

Start with `CombatHistoryTests`, `RiteReportTests`, `VisibleCombatContactTests`, `TilePropagationTests`, `SlingshotTests`, `ThrowableTonicTests`, `WorldLogHistoryInputTests` and `UpperLevelLayoutTests`. Check both history renderers and inspect a real screen as well. A useful visual check is to compare a selected older entry with the live Focus panel after the same creature has taken further damage. The two HP readings should describe different moments.
