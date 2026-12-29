from note import *
from hashlib import sha256
assert len(records('green'))==152 and set(records('green').values())=={'Passed'}
assert list(records('red').values()).count('Failed')==4
assert (p/'release-save-compatibility.json').is_file()
orig=Path.home()/'Library/Application Support/com.DefaultCompany.2D-URP/Saves/d7b0103b7d1e435eb34962bece31b0bb'
hashes=json.loads((p/'production-before.json').read_text())
assert len(hashes)==4 and all(sha256((orig/k).read_bytes()).hexdigest()==v for k,v in hashes.items())
assert 'top up' in (p/'after.log').read_text() and 'mire-continued' in (p/'after.log').read_text()
assert '31/40' in (p/'stay.log').read_text() and '31/40' in (p/'revisit.log').read_text()
record(['before','mire','peat','flask'],'''# One flask between two pools

## Which one would you take?

The traveler walked 42 steps back west from the greatdew. At (16,12) in Sodden, the bog directly west supplied water. The mire one square northwest supplied bog mire. Without a vessel the two C menus already told me what to bring. Drinking a carried tonic returned an empty flask. The flask offered both sources by name and position.

The distinguishing information was there, but both Examine panels repeated the same “On the ground” line under Current state and Surface details. Keep the summary where a first look finds it. Only add new facts below it. A user carrying pith should still learn when they can wick a film, and the reader should never drop a hazard, even on a pile. The standalone surface reader still includes its own summary. No new gathering action, stock change or added confirmation was justified.

## Evidence

A real flask, 10346, with capacity four. No supplied inventory, world edits or forced rolls. Private GameBootstrap with normal input on Apple M5. All fill comparisons start at 3050 from the same empty glass. Inspecting and closing the menus spent no game time.

| Action | Tick | Bog 10327 | Mire 8822 | Glass |
| --- | ---: | ---: | ---: | --- |
| Initial | 3050 | 70 | 60 | Empty |
| Fill from the bog through C | 3060 | 66 | 60 | 4 water |
| Fill from the bog through the pack | 3060 | 66 | 60 | 4 water |
| Instead choose the mire from the pack | 3060 | 70 | 56 | 4 bog mire |
| Continue the water branch and drink | 3070 | 66 | 60 | 3 water |
| Top up through C | 3080 | 65 | 60 | 4 water |

The prior player exercised the three initial alternatives. The updated player repeated the water fill from the glass, continued it, drank and topped up. Fresh Continue of the earlier mire branch offered pouring and no Drink water choice. The mire warning still names acid damage, fire damping and reduced Agility. The bog water still explains conductivity and fire damping. Health stayed at 40. This does not test actual exposure, healing or resistance. If the labels had disagreed with the filled glass or a source refilled during Continue, this would have needed a transaction fix.

## Coverage

Four expected failures among 12 initial cases. All 152 focused native tests passed. The shared tests enumerate the 30 shipped liquid definitions separately as coatings and residues and compare each displayed summary with the original standalone details. This is reader coverage, not a claim that all 60 combinations spawn in play. Tests include the individual and pile log fallback, a thin oil film with pith, a hidden square, no time or material spent and the earlier fire and ground reader checks in the selected fixtures. Independent design, source and recorded gameplay reviews completed. Traveler copy continued and resaved at 24337 with health 11/43, position, money, 32 inventory entries and stored effects preserved. All four production file hashes matched. No full regression, public rebuild, performance benchmark or Intel run. See ~/coo-verification/runs/PeatWater20261215 for shore.log, draw.log, after.log, green.xml and release-copy.log.

## Next question from the trip

I took the filled glass back to the greatdew. The first crossing brushed through. A second attempt from the same bank caught me at 3490 with 35/40. I had four water but neither the glass nor the underfoot menu offered an acid rinse. Drenching spent one water and left me wet, rooted and corroding with 31/40 at 3500. Waiting instead left me dry, with four water and the same health and two other conditions. See revisit.log and stay.log. The existing rinse checks an acid liquid layer. This plant applies a separate corrosion effect. Reuse this comparison before choosing how two water should help. No change to either effect in this reader correction.''',
'''## December 15, 2026 · One flask between two pools

The peat bank and adjacent mire already offered correct choices. Examine now avoids repeating the ground summary. A drink followed by a one-measure top-up and the separate mire branch survived the relevant checks. All 152 focused cases passed. Private Mac and traveler copy. Current public package remains at 88e44dbb4.''',
'''## December 15, 2026 · Ground information at a collection site

The common Examine reader keeps one ground summary and adds the liquid effects and any applicable wicking advice. The same flask drew water or bog mire from neighboring squares, leaving separate source balances. This is a reader change only. All machine statuses remain unchanged.''',
'''## December 15, 2026 · Choosing a source in Sodden

At a bank between two supplies the returned flask can collect either. Ground and pack agree on the water cost. Show the ground once and keep distinct effects in view. No new production rule.''',
'''Use the earned full glass at ~/coo-verification/runs/PeatWater20261215/second-passed. The traveler is rooted and corroding in Sodden. Compare Rinse acid, Drench yourself and waiting. Direct corrosion and deposited liquid have different effects. Check the benefit for a real water cost, self and reachable companions, time, partial cases and combined conditions before extending the shared action.''',
'''Choose between water and mire''',
'''The pack already offered both supplies. Peat water went from 70 to 66 and then 65 after a sip and top-up. Mire remained separate. The shared surface reader no longer repeats the ground line and keeps the relevant warnings and wicking directions. All 152 focused cases passed.''')
