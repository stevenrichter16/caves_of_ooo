from note import *
assert len(records('release'))==561 and set(records('release').values())=={'Passed'}
assert len(records('final'))==563 and set(records('final').values())=={'Passed'}
assert (p/'final-save-compatibility.json').is_file()
record(['before','vent','pack','continued'],'''# Filling a marked flask beside two steam vents

## What I tried

At the Workshop I wanted one measure in the flask marked Garden water. C on either vent gave 12 choices. The carried condenser gave 24. Was I choosing which vent to spend, or seeing the same choice twice? If drawing from the second place saved the first supply for my tray, I would want to see both directions. Here the two vents actually share a single supply.

A direction on every duplicate would suggest a choice that has no consequence. Collapsing all nearby vents would hide a real choice elsewhere. The pack now shows one row per accessible supply and eligible vessel. Separate supplies get directions to visible vents. C still uses the specific vent approached. The action no longer asks for a stack split on an already eligible vessel. Whole stacks still require separation.

## Three matched branches

I reused the December 1 [condenser comparison](../CondenserVesselChoice20261201/README.md) at (15,15), tick 3630. This was a controlled high-health Workshop traveler with a supplied condenser and two marked flasks beside actual vents. No claim about acquiring this equipment on an ordinary walk.

* South at (15,16), southwest at (14,16) and the pack each opened the same 12 destinations. The total pack menu fell from 27 to 15 entries. In each trial I selected Garden water, backed out and saved. Position, time, water and stock were unchanged.
* Reopening and confirming in each separate branch took one turn to 3640. Flask 2734 went from empty to 1/12. Flask 2735 and every other tracked flask kept their quantities. Vent 2105 held 3/4 with the draw recorded at 3630. Vent 2106 did not gain a second stock.
* Fresh Continue from the pack branch kept those values. The next offer correctly showed 1/12 to 2/12. These are alternative draws from matching starts, not three successive payments.

## Checks and limits

The pack groups by physical stock holder and receiver, never by name, volume or nearby position. Every valid command is retained for the exact face, even when the pack omits its duplicate. A lost or hidden face cannot silently spend from another face. A spent shared supply gives one notice. A reader with no viewer gives no choices.

Five initial failing tests and two controls. The first private run passed all 561 focused checks. Three additional assertions failed against that pass for an invisible vent, missing viewer and redundant advice. The final overlapping run passed all 563 focused checks. Native tests include independent east and west supplies, spent and stale choices, stacked and invalid vessels, interruptions and a connected ash bed. Independent supply selection was tested natively. No live depletion, regeneration or competing tray draw claimed.

Independent design, source and recorded-play reviews informed the changes. The final player repeated the matched choices and Continue after the visibility and wording corrections. A separate copy of the traveler's save retained the compared fields at tick 24337, including 32 inventory entries and the tracked effects. All four production hashes matched. Private GameBootstrap player on Apple M5, Unity 6000.3.4f1. No public package, full regression, performance or Deck claim.

The small pack text still merits watching. Revisit grouping if the choice of face ever changes exposure, time or output for a shared supply. For the next tool, check which physical resource changes before deciding how many choices to show.''',
'**December 15 • Two vents, one catch.** South, southwest and the carried condenser each filled the marked flask in a matched trial. Continue kept the water and 3/4 shared supply. The final 563 focused checks passed. Private player only.',
'**December 15 • Shared steam.** Group equivalent pack choices by actual supply and receiver. Keep direct actions on every visible face and name distinct supplies by their usable direction.',
'**Water from steam.** Two vents sharing a catch offer one pack choice per vessel. Distinct supplies remain selectable. A hidden or lost target cancels the original choice.',
'Compare building an unlit campfire on bare ground, a steam vent and a wet site. The vent offered it. Does the actual fire work as advertised, and do the original terrain and other actions remain available? Check before adding restrictions.',
'Choose a flask beside two vents',
'At the Workshop, 12 vessels produced 24 water rows. The condenser now offers 12 there and preserves both direct vent actions. Separate supplies get visible directions.')
