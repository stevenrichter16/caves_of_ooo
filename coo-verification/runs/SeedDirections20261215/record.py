from note import *
base=records('prior-head');final=records('final');again=records('popup')
bad=lambda x:{t for t,r in x.items() if r=='Failed'}
assert len(final)==676 and len(bad(base))==8 and len(bad(final))==9 and bad(base)<bad(final) and bad(final)-bad(base)<=set(again) and not bad(again) and len(again)==46
assert 'matched (7560' in (p/'final-play.log').read_text() and 'Verified original save' in (p/'final-copy.log').read_text()
record(['before','underfoot','east','world','continued'],'''# Finding a prepared bed from the pack

Can someone holding a sumpsieve seed use the bed they can see without decoding map coordinates or wasting a turn? The earlier pack offered an active Plant here on untilled ground. Choosing it was the only way to learn what was missing. The bed itself already had a clear three-seed chooser.

A carried seed now names each usable bed by direction. A highlighted Plant here explains the actual obstacle and suggests a hoe for unprepared soil. Hiding the row would have hidden the remedy. A new target picker would have added a step. Planting underfoot stays free. Working an adjacent prepared bed takes one action. The acceptance check is whether a traveler can pick the right bed from the pack as easily as from the ground. Two beds in the same direction would need a more precise cue if reach ever increases.

## In the private Mac player

At the earned first-cut checkpoint in Overworld.15.7.0, the traveler stood at (34,12) with a prepared bed one cell east. The old prompt named (35,12). The new prompt explained the soil requirement before Enter. Refusal and Back kept the position, tick 7550 and all three seed stacks. Choosing east from the seed or choosing sumpsieve from the same bed with C each spent seed 23329 and created sumpsieve 23330 at (35,12) by tick 7560. Both fresh Continues kept that result, four gladroot seeds and two emberwheat seeds. The occupied bed disappeared from both planting menus. The carried emberwheat still offered Plant here. This comparison did not execute that last action, re-till, or grow the second crop.

The dry seedling reader also said rain had already watered the bed. That refers to the bed’s earlier use of the shower and needs separate clarification. A directional action label cannot fix that ambiguity.

## Boundaries and checks

* Tests exercised all 40 shipped seed types with actual adjacent planting. Gladroot and emberwheat allow ordinary plantable ground. The other 38 require cultivation. Native checks include eight directions, visibility, flooding with water and oil, barren and occupied ground, movement and loss or replacement of the bed.
* Initial native run had 17 failures and three controls. Six late changes then reproduced stale settlement or reversed damage. Two more reproduced repayment of an independent debit or acceptance of a changed stack. Planting now verifies the same bed, seedling, actor and seed after callbacks. It pays one seed at commit. Rollback removes the new crop and leaves independent changes alone.
* The first broader run passed 630 of 645. Seven planting fixtures needed real terrain, a physical actor or assertions against the new refusal. The expanded final run passed 667 of 676. One remaining assertion looked for a second status message instead of the selected row’s visible explanation. After correcting that test, all 46 overlapping focused cases passed.
* Eight failures also reproduced on the previous source f61e9d94a in the same clone, with the same test names. Five concern prepared-ground texture identity, two concern carry penalties on merge, and one concerns seed-keeper stock. These remain open. No full regression claim.
* Independent design, source and recorded play reviews completed. Apple M5, Unity 6000.3.4f1 EditMode and an isolated GameBootstrap player. A separate copy of the traveler continued and saved with tick 24337, cell, zone, 11/43 HP, 705 drams, 32 inventory entries and the checked item effects intact. Four production file hashes matched. No schema change, public rebuild, hardware timing or Deck test. Local run evidence is in ~/coo-verification/runs/SeedDirections20261215.
''','**December 15 — Plant from the pack.** At camp the held seed now explains unusable ground and names the bed east. Both controls spent one seed and one action and kept the same crop after Continue. Eight older test failures reproduced independently. The dry crop’s rain history still needs clarification.',
'**Planting ground.** Ground, pack and payment share the terrain check. The action names the visible neighboring bed by direction and verifies its identity again at settlement. Two seeds retain ordinary ground planting. All forty accept a suitable prepared bed.',
'**Second pass — Find the bed.** Start at the seed or at a prepared patch. Show the missing ground condition before spending, keep usable neighbors distinct and avoid refunding independent actions.',
'At camp a dropped torch removes all seven trail note choices from silver sand. One step south restores them. Check whether a single refusal can explain the missing option without disclosing unseen obstacles. Then clarify dry soil after replanting in the same shower.',
'Choose a prepared bed from a seed','The carried seed explains blocked ground before activation. Either control grew the exact same seedling one cell east. Native checks cover all 40 seeds and interruptions.')
