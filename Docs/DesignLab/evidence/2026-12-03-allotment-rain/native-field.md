# One shower, one flask and the original seamleaf

The same seed-65 traveler could both collect three measures from the public cloth and harvest the seamleaf. Spending one carried water before the shower made the difference to the harvest. On the untreated branch the same crop received rain, grew ten rounds and stayed immature.

The run continued the earned Cinderhold save at tick 7300. Four atlas steps took the traveler back to the visited allotment. The growing seamleaf was at (64,14), and the selected public cloth at (60,8). The traveler reached the bed, examined it, waited through fair weather and saved at 7970. The original flask held one clean measure and had capacity twelve. The bed was dry, the original crop had no growth, and the catchment was unspent. [Starting save](../2026-12-03-waterworks/source/Quick.sav.gz) · [Shared F5](campaign-allotment-before-shower.sav.gz) · [Dry crop reader](allotment-before-shower.png)

| From the same F5 | What happened |
| --- | --- |
| Leave the bed alone | After the shower began at 8400, the crop reached ten of its required 48 growth rounds. At 8510 it was dry again. The flask still held one and both frames still had their shared allowance. |
| Water, then visit the cloth | After F6, one normal watering action at 7970–7980 emptied the flask. At the west cloth the normal fill action at 8400–8410 put three clean measures back into it. At 8510 the crop offered its ripe harvest. The harvest action at 8520 left sprigs 28408 and 28409 and seed 28410 on the original bed. |
| Reload the harvest | F6 restored the three loose items, the spent shared catchment, the original flask with three measures and the empty bed. The traveler still had five drams and 42 HP. |

[Catch action](allotment-catch-menu.png) · [Harvest action](allotment-harvest.png) · [Returned field](allotment-restored.png) · [Harvest F5](campaign-allotment-after-harvest.sav.gz)

The scripted Unity outing passed 9/9 checks with 168 paid local inputs across the two branches and four atlas steps. Navigation knew the site and weather schedule. The first attempt recorded the untreated outcome and then stopped when the interaction shortcut failed to open the crop’s menu. The completed replay used the normal Look picker to select the exact owner on a shared square. Both saves were restored in the same Editor process. No sprig was picked up or brewed in this outing. [Completed report](native-completed.json.gz) · [Interrupted attempt](native-interrupted-menu.json.gz) · [Managed control and nearby well](baseline-control.md)

The marked Unity Editor then ran 112 EditMode cases across eight fixtures covering rain, public collection, crop use, the allotment, camp boxes and the Morrowfast bridge. All 112 passed. [Full NUnit results](unity-regression.xml.gz)
