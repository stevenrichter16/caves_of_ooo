from note import *
from hashlib import sha256
assert len(records('green'))==307 and set(records('green').values())=={'Passed'}
assert list(records('red').values()).count('Failed')==5
assert (p/'release-save-compatibility.json').is_file()
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'Rooted for 1 turn.' in (p/'moments.log').read_text()
assert '33/40' in (p/'exit-and-around.log').read_text() and '40/40' in (p/'exit-and-around.log').read_text()
record(['before','approach','examine'],'''# Crossing the greatdew in Sodden

## What a wanderer could tell

On a walk from the hollow log to the overgrown house, I could stand beside a greatdew and see beads on it. Was it dangerous to pass nearby, or only to step on it? The old Examine text gave a good description but no way to judge this. When it did catch me, “Stillness passes” and a silent refusal to move left it unclear whether movement attempts counted, waiting was required, or I could still drink a tonic.

Keep the real risk and the short route. Show a single warning on the visible plant in the C menu and quick reader. Put the difference between the hold and the acid above the existing description in Examine. On a catch or a refused step, give the live number of turns and offer two examples of what still works. A repeat press with the same message on top adds no line. No automatic wait, added task, damage forecast or promise that water will cure this effect. Existing pile summaries stay compact. On this occupied square I used Examine from underfoot.

I expected a lightly equipped traveler to walk around the plant if the detour was short. If the detour were always worse, or the hold advanced on a rejected step, the advice would have to change. In this spot two diagonal steps were as quick as a straight crossing without a catch. Terrain elsewhere can make that choice different. A warning on entry alone would have come too late.

## Ordinary play on an isolated Mac player

The earned save from the hollow log provided the actual trip, inventory and plants. No injected items, status, terrain, damage or forced roll. The private driver sent keys through GameBootstrap. Both the earlier and updated runs got caught on the east step. The matched countdown used Continue from the earlier natural catch.

| Choice | Clock, position and outcome |
| --- | --- |
| Look east, examine, close | 2620 at (58,16), 40/40. The warning fits on one line. |
| Step east onto greatdew 10331 | 2630 at (59,16), 35/40. Rooted for four turns, acid present. |
| Continue and try east twice | Still 2630, 35/40. One reminder. No movement or turn spent. |
| Wait three times, try to move after each | 2640, 2650, 2660. Three, two and one turn left. Health went to 31, 27 and 23. |
| Drink the carried healing tonic | 2670. Healed 17, returned the flask, took 4 acid damage, 36/40. The fourth turn ended the hold. |
| Fresh Continue, step east | Continued at 36/40 with acid alone. At (60,16) at 2680, 33/40 and still corroding. |
| Instead go northeast then southeast from the bank | (60,16) at 2640, 40/40, neither effect. Both plants remained. |

The first verification script assumed the earlier tonic's 15 HP roll and stopped after saving the actual 17 HP roll. The corrected check continued the exact result and verified the next damage against it. The tonic spent a turn. It did not remove a root or cure the acid. Full-screen capture was unavailable in the batch player. The pictures show the actual menu and reader, with the changing movement messages verified through the play log.

## Scope and limits

The shared snare supplies both shipped plants, greatdew (four turns) and wine-leaf sundew (three). Native checks cover the adjacent move and the triggered move, C, quick and full readers, a hidden or misplaced owner, faction exemption, no grab, singular wording, a zero-corrosion preview, the unrelated threshold and crop, repeated input, stacking and nonplayer silence on refusal. No changes to rolls, effect application, save fields or sprites. The synthetic zero-corrosion case checks wording only. The other species, resistance and longer-term recovery were not played here.

Five expected failures among 24 initial cases. All 307 focused Unity cases passed on the final source. Independent design, source and gameplay reviews completed. On Apple M5, Unity 6000.3.4f1, one private player, no full regression, timing benchmark, Intel execution or public rebuild. The separate traveler copy continued and resaved at 24337 with 11/43 health, matching position, money, 32 inventory records and the same three stored effect markers. All four original save hashes matched. Local evidence is in ~/coo-verification/runs/DewStep20261215, including verified.log, exit-and-around.log, moments.log, release-copy.log and green.xml.

A lesson for other terrain is to show the consequence before committing the step, then explain the action that still works after the state changes. Keep a direct acid coat and the separate corrosion effect distinct when testing rinsing.''',
'''## December 15, 2026 · Greatdew on the way to the house

At Sodden the two-step detour stayed at 40/40. The direct step caught the traveler. Refused steps spent no time, three waits and a drink used the four turns and acid persisted on leaving. All 307 focused cases passed. Private player and traveler-copy Continue verified. The public Mac still stops at 88e44dbb4.''',
'''## December 15, 2026 · Entering a hazardous plant

The visible snare gives its own duration and acid warning. Movement refusal reports the current hold and usable alternatives without spending a turn. The effect and the plant can outlast one another. No machine status changed.''',
'''## December 15, 2026 · A choice on the approach

The same entry warning applies at greatdew and wine-leaf sundew. Keep adjacent travel available, show the actual risk before entry and preserve the use of carried supplies while held. The learned detour in Sodden cost two ordinary steps.''',
'''Compare the real peat bog west of the house in Sodden with nearby mire. Is it clear what a traveler can take and use with an empty vessel, from either the ground or the pack? Check actual liquid identity and costs. Keep separate the question of whether a rinse can help corrosion from the plant.''',
'''Read the greatdew before crossing''',
'''The visible plant now warns about stepping on it. A rejected step states the remaining hold and says that items and waiting still work. A healing tonic spent the last turn, returned its flask and left the acid. The path around cost no health. The four-turn greatdew and three-turn wine-leaf sundew share one rule. All 307 focused cases passed.''')
