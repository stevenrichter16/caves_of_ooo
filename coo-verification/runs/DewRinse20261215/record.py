from note import *
from hashlib import sha256
assert len(records('green'))==416 and set(records('green').values())=={'Passed'}
assert list(records('red').values()).count('Failed')==40
assert len(records('first'))==184 and set(records('first').values())=={'Passed'}
compat=json.loads((p/'release-save-compatibility.json').read_text())
assert compat['tick']==24337 and compat['hp']=='11/43' and len(compat['inventory'])==32
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
before=p.parent/'PeatWater20261215'
assert '31/40' in (before/'stay.log').read_text() and '31/40' in (before/'revisit.log').read_text()
play=(p/'playtest.log').read_text()
for phrase in ["feet-end (3500, (59, 16), '35/40'", "glass-back (3490", "glass-end (3500, (59, 16), '35/40'", "escape-start (3500", 'Rooted for 3 turns', "escape-out (3540, (60, 16), '35/40'"]:assert phrase in play
assert play.count("volumes {'8822': 60, '10327': 66, '10346': 2}")==3
record(['before','examine','underfoot','pack'],'''# Rinsing greatdew acid in Sodden

## Is two water worth spending while caught?

The traveler saw “You are coated in acid.” The flask held four clean water. Drench was available but the rinse used for liquid acid was missing, even underfoot. The plant applies direct corrosion. Players have no reason to infer two different internal effects from the same warning.

Use the existing rinse. Spend two measures and one action to stop active corrosion. If actual liquid acid is present, the same payment washes off up to 20 measures and the preview warns about any remainder. Other coatings stay. The recipient gets wet and can conduct electricity. Rinsing leaves roots and existing injuries alone. A one-water drench is still a separate choice. A traveler with just one measure can keep it for drinking. Two last measures in separate vessels can pay together.

A plant-specific antidote would make an ordinary solution harder to discover. A free cure from getting wet would erase the choice between drenching and washing. A useful rinse should prevent the next corrosion tick without forcing a second menu or making the plant harmless.

## Matched private play

Normal GameBootstrap input on Apple M5. The traveler drank the tonic, filled the returned flask in the bog, walked back to the greatdew and was caught without forcing a roll. All branches use the same earned checkpoint at (59,16), tick 3490, 35/40 HP, rooted for four turns. Glass 10346 held four water. No supplied resources, altered save or forced plant contact.

| First action | Tick | HP | Water left | Corroding | Wet | Held |
| --- | ---: | ---: | ---: | --- | --- | --- |
| Wait, prior player | 3500 | 31/40 | 4 | Yes | No | Yes |
| Drench, prior player | 3500 | 31/40 | 3 | Yes | Yes | Yes |
| Open flask and back out | 3490 | 35/40 | 4 | Yes | No | Yes |
| Rinse underfoot with C | 3500 | 35/40 | 2 | No | Yes | Yes |
| Rinse from the flask | 3500 | 35/40 | 2 | No | Yes | Yes |

Fresh Continue from the flask branch kept the two water, wetness, injury and hold. A blocked east step left time unchanged and reported three turns remaining. Three waits freed the traveler at 3530. Stepping east at 3540 left 35/40 HP. The two nearby supplies stayed at 60 and 66. This is four points of damage avoided on the first turn, with no healing. The comparison would fail if simply getting wet produced the same relief or if the rinse freed the traveler.

## Coverage and limits

Unity 6000.3.4f1 on the isolated clone. First 144 passed and 40 failed against the old behavior. The focused rerun passed 184/184. The expanded run passed all 416, including a replacement corrosion effect applied during the liquid removal callback. The same recipient, status owner, affected layers and payment must still match. A change before commit rolls back the payment. A new effect installed after commitment cannot be silently removed by a stale choice.

The data and command tests include the waterskin, drawgourd and sunbladder shells, raingourd and greybladder cups, liquid flask, writing ink vial and tonic flask. They exercise both plants, companions, split payment, liquid-only and mixed cases, partial residue, other coatings, stale commands, failed wetness and save bodies. Direct corrosion uses the effect shared with other sources. No source-specific cure or new saved field. Only the trapped traveler with a single flask was exercised here in live play. The other sources, mixed and companion checks have no new live proof.

An isolated copy of the existing traveler returned at tick 24337, 11/43 HP, the same position, drams, 32 inventory entries and stored effects on item 2075. The four original file hashes matched before and after. Independent design, source and playback reviews found no blocker. The pack text is small. Private player only, four build warnings. No public rebuild, full suite, Intel or performance claim.

Evidence is under ~/coo-verification/runs/DewRinse20261215 (playtest.log, red.xml, first.xml, green.xml, release-save-compatibility.json). Matched earlier controls live in PeatWater20261215 (second-passed, revisit.log, stay.log). The useful lesson is to test the condition the player actually encounters. A liquid-only fixture would have missed the plant entirely.''',
'''## December 15 · Rinse while caught

On the same earned greatdew catch, waiting and drenching left 31/40 HP. Rinsing from C or the pack cost two of four water, left 35/40 HP and kept the hold. Continue kept both costs and consequences. All 416 focused checks passed. Independent reviews and a private traveler-copy check are complete. Public Mac stays at 88e44dbb4. Next compare wild forage at a Spread waysite.''',
'''## December 15 · Clean water against corrosion

Rinse acid serves an exposed traveler or visible adjacent companion. It costs two clean water and one action, stops direct corrosion and removes up to 20 liquid acid in the same wash. Preview the remaining risk. Leave other coatings, prior injuries and any plant hold intact. Wetness still conducts electricity. This is field care, with no change to machine acceptance.''',
'''## December 15 · A use for the water you carried back

A returned tonic flask filled in Sodden can prevent further greatdew damage while the plant still holds the traveler. Underfoot and inventory actions share the actual charge and treatment. A wet target can still be corroding. Practical field interaction only, no new machine or route acceptance.''',
'''In the Spread, check a bee orchard or wild forage on an ordinary walk. Compare a berry bush with a beehive. Can you tell what will be taken and what stays behind, and use the harvest from the pack or the ground if there is no room? Check the real harvest and the nearest ineligible object before deciding what needs work.''',
'''Rinse acid while a greatdew is holding you''',
'''Two water prevented the next four damage and left the traveler held, wet and injured. Drenching for one water did not stop corrosion. Both the flask and C worked. Continue kept the outcome. All 416 focused cases passed.''')
