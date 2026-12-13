# Overnight workshop and fishing playtest

The Mac playtest used a copy of the earlier Livelihood Night save in a separate save folder. Keys were queued into the running game's Input System. The screenshots are frames from the player. Test results and captures for this shift are under `~/coo-verification/runs/WorkshopShift20261213/`.

## A returning weaponsmith recognizes spark-root

The earlier save held the two-reagent catalogue. After Continue, Ostrel Mosswick and the workshop porter were in Cinderhold. Speaking to the same smith offered pickup of fire-moss, frost lichen or spark-root. The booking was unavailable with the player's empty load. This frame establishes the updated offer on an existing character. [Returning smith](01-returning-smith.png)

Two native regression cases failed on the original code. Both earlier catalogue formats now support booking spark-root, and the restored porter brings it to the smith. A separate test saves while the porter carries two frost lichen, restores the town and walks the restored porter to delivery. It checks both inventories, outstanding cargo, seller payment and a second attempt to collect. All 17 targeted workshop and loading-verge cases passed.

## A saved porter finds the smith at home

Started from the retained November 30 playtest schedule, which had one harvested fire-moss in the box at (66,12). That earlier setup placed the traveler near Brinna shortly before dawn. This run advanced time with ordinary wait and movement inputs. Brinna booked the porter. At tick 8550 the porter was carrying one fire-moss, with two drams held for the seller. I saved, quit the player, launched a fresh process and chose Continue.

Brinna left the workshop. At tick 8930 the box still reported the porter carrying the same lot, and the porter was visible on the road. I followed west to find Brinna at home at (19,19), with the porter beside her. Her payment action raised the player's purse from five to seven drams. Opening trade showed a new flame-quenched long sword on the special shelf, and space for three new pickup units. The player still held the other two fire-moss. [The box reports the delivery](02-porter-after-continue.png) · [Brinna's shelf after payment](03-paid-and-on-the-shelf.png)
