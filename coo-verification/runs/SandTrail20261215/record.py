from note import *
assert len(records('release'))==325 and set(records('release').values())=={'Passed'}
assert 'matched (7570' in (p/'first.log').read_text() and 'Verified original save' in (p/'copy.log').read_text()
record(['pack','underfoot','north','continued'],'''# Where can I leave a sand mark?

At (34,12) in Overworld.15.7.0 the traveler held silver sand. A torch lay on the grass. All seven notes were missing, though scattering grit worked as an option. Stepping one square south restored them. How could a traveler tell whether to move, pick up the loose item or save the sand for traction?

One unavailable row now explains the ground condition from the pack and the underfoot C menu. A visible loose item suggests picking it up or moving. A visible old mark suggests brushing it away. Other obstructions get a general suggestion to find clear, dry ground. Hidden objects are never named. Keeping one row avoids repeating seven identical refusals. Changing floor access might obscure the actual note. Coarse grit remains a separate footing material.

## Walking the comparison

The original camp checkpoint, with its dropped torch and silver sand 10241, was resumed twice in a private Mac GameBootstrap player. The pack refusal and Back kept tick 7550, position, the single sand and the torch. C displayed the same remedy. An ordinary step south to (34,13) brought back the choices at 7560. Choosing north from either menu spent one sand and one action, creating mark 23330 at 7570. The torch was still on its original square.

Both fresh Continues kept that exact mark. After another step south the traveler could read the personal note to the north. Brushing it away took one action and refunded nothing. Both branches ended at 7590. The gritty footing and pickup alternatives were offered, not executed. The underground scout near sheet ice had no note option, but this does not establish why. Clear and blocked cave floors are covered natively.

## Evidence and limits

Seven new cases failed as expected before the fix and six controls passed. The final focused Unity run passed all 325 cases. Coverage includes all seven offered notes, stale quotes, loose objects, marks, wet or flooded ground, hidden and unexplored cells, material and factory eligibility, retained grit choices, cave floors and saved markers. Independent design, source and recorded gameplay reviews completed. The key lesson is to explain the one shared requirement where a whole family of actions would otherwise disappear.

On a separate traveler copy the location, tick 24337, 11/43 HP, 705 drams, 32 pack entries and checked item effects matched after Continue and saving. All four production file hashes matched. No save-schema change. Unity 6000.3.4f1 on Apple M5, isolated Mac player, no new public package, full regression, hardware benchmark or Deck run. Local evidence is in ~/coo-verification/runs/SandTrail20261215.
''','**December 15 — Sand marks.** A loose torch explained the missing trail notes in the pack and underfoot. One step south, either control spent a single sand for the same north mark. Continue kept it and brushing gave no refund. All 325 focused tests passed.',
'**Marking a route.** A valid carried silver sand offers one explanation when seven trail notes share a blocked surface. Only disclosed items and marks get specific advice. Grit and marking retain their own costs.',
'**Second pass — Mark the way back.** The traveler can see when to clear the ground, move, or keep silver sand for slippery footing. The placed note reflects the author’s choice and makes no claim about the route ahead.',
'The newly planted sumpsieve is dry, but its bed has already used this shower. Clarify the current rain allowance, then compare manual watering with waiting from the same earned checkpoint.',
'Mark a trail on clear ground','A loose torch used to hide all seven options. The pack and ground now share an explanation. Both routes to the same clear patch kept the mark through Continue.')
