# A public entrance for Sill’s armorer

A traveler shopping in Sill used to have to break through the neighboring inn to reach Yevven Reedfall. From the same saved town square, a traveler can now walk through a north doorway and buy armor. The inn wall is intact.

## What happened in play

The private Mac player continued the existing traveler at (39,11), tick 27277, with 705 drams. Before this fix, the Bulwark’s east opening met a wall of the inn on all three approaches. The earlier traveler needed eight Break actions on its 14-HP wall. This visit took 25 ordinary movement steps from the square, through (19,5), to (19,6) beside the original armorer. Arrival was at tick 27527. Save-assisted navigation supplied the directions.

| Choice at the counter | Result |
| --- | --- |
| Try the 25 lb chain mail for 122 drams | The pack would have weighed 152 lb. The game refused the sale. The purse held 705 drams and the merchant retained mail 52805. |
| Buy the 6 lb iron helmet for 51 drams | Helmet 52804 passed from Yevven 52799 to traveler 2703. The traveler carried 133 lb and held 654 drams. |
| Quit, Continue, and talk to Yevven again | The helmet was still in the traveler’s pack, the mail was still on Yevven’s shelf, and the north doorway was still open. The three neighboring vine walls each retained 14 HP. |

[Original shelf](armor-shelf.png) · [Helmet quote](helmet-price.png) · [Shelf on return](after-continue.png)

## How the doorway stays usable

An ordinary public shop now checks for a dry outdoor route from its proposed doorstep to the map edge. Generation reserves that approach and protects the recorded doorways of neighboring houses. If random sites fail, it checks the remaining anchors. Sill’s authored pair of facing shops already has its own protected court. Final generated towns at seeds 64, 65 and 777 had cardinal routes from the well to all five keepers. The fresh-town check used native generation. The standalone walk used the older saved town.

Old saves lack a stamp-owner field. The repair recognizes the intact original armorer, counter, shop walls and neighboring inn walls by blueprint, shape, and relative creation order. It moves the original north stone to the unused east doorway. Damaged, reworked, locked, occupied or ambiguous layouts fail the check. A moved keeper also prevents recognition. The eight-hit workaround already in a separate save stays open.

On a separate copy of the player’s actual save at tick 24337, Continue and a fresh save retained 11/43 HP, 705 drams, all 32 carried entries and the sword’s Electrified, Poison and Wet effects. Sill was inactive during this check. Its original stone 52795 moved from (19,5) to (21,7) and the keeper, counter and three inn-wall identities stayed at their coordinates. Production save files were read only.

Four native red cases reproduced the missing old-save correction and the cramped, blocked or enclosed fresh placement. The final targeted suite passed 146/146, including open doors, house apertures, foreign walls, player storage, changed place identity, full village generation and save round trips. Native Mac play used Unity 6000.3.4f1 on Apple silicon. The private run is under `~/coo-verification/runs/SillShopAccess20261214`. The demolition baseline is in the adjacent `LastCounterExpedition20261214` run.
