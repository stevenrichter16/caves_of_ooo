# Overnight workshop and fishing playtest

The Mac playtest used a copy of the earlier Livelihood Night save in a separate save folder. Keys were queued into the running game's Input System. The screenshots are frames from the player. Test results and captures for this shift are under `~/coo-verification/runs/WorkshopShift20261213/`.

## A returning weaponsmith recognizes spark-root

The earlier save held the two-reagent catalogue. After Continue, Ostrel Mosswick and the workshop porter were in Cinderhold. Speaking to the same smith offered pickup of fire-moss, frost lichen or spark-root. The booking was unavailable with the player's empty load. This frame establishes the updated offer on an existing character. [Returning smith](01-returning-smith.png)

Two native regression cases failed on the original code. Both earlier catalogue formats now support booking spark-root, and the restored porter brings it to the smith. A separate test saves while the porter carries two frost lichen, restores the town and walks the restored porter to delivery. It checks both inventories, outstanding cargo, seller payment and a second attempt to collect. All 17 targeted workshop and loading-verge cases passed.

## A saved porter finds the smith at home

Started from the retained November 30 playtest schedule, which had one harvested fire-moss in the box at (66,12). That earlier setup placed the traveler near Brinna shortly before dawn. This run advanced time with ordinary wait and movement inputs. Brinna booked the porter. At tick 8550 the porter was carrying one fire-moss, with two drams held for the seller. I saved, quit the player, launched a fresh process and chose Continue.

Brinna left the workshop. At tick 8930 the box still reported the porter carrying the same lot, and the porter was visible on the road. I followed west to find Brinna at home at (19,19), with the porter beside her. Her payment action raised the player's purse from five to seven drams. Opening trade showed a new flame-quenched long sword on the special shelf, and space for three new pickup units. The player still held the other two fire-moss. [The box reports the delivery](02-porter-after-continue.png) · [Brinna's shelf after payment](03-paid-and-on-the-shelf.png)

## A catch survives moving a trap

In a copy of an earned Stump fishing save, the trap at (45,12) in Overworld.2.5.0 held a lake perch. I took it up with the fitting menu, lost 17 HP to a sky-sari, saved, and traveled overland. I set the same trap beside a different basin at (40,15) in Overworld.1.2.0. Examine showed one lake perch still inside. Both basins in this playtest produced lake perch. The screenshot also caught a bad tip about northern waters being safe. [The relocated catch](04-relocated-catch.png)

Three native cases cover moving to water with a different species. After a half day there, the trap held two fish from the first basin and one from the second. The save round-trip retained all three. Collection into the pack, a partly full pack, and a camp box retained the correct quantities of each species. A box with only one free slot refused the mixed catch. The new cases failed before the fix. All 55 fishing cases passed afterward.

## Speaking to a buyer at home

At (20,19) in the delivered Cinderhold save, I pressed C and west toward Brinna on her straw bed. Her pickup, chat and other services opened immediately. Choosing Everything here still let me select her bed. The two screenshots from this check are in the local run under `buyer-home/speak-at-home.png` and `buyer-home/access-the-bed.png`. Four input cases cover a chair, bed, loose goods sharing the cell, and a hidden speaker. The first two reproduced the original detour through the pile picker.

## Reading water before committing the trap

In Overworld.1.2.0 the traveler saw a shadow, moved south, and the sky-sari struck empty ground. The old save had the world-wide UrquActive story flag. Its northern basin still had sari. The trap now explains how to evade that dive. In a new Mac process I reopened this shore, pointed C toward the water and read “fish rings (lake perch).” This lets the traveler decide whether the water holds the catch they want. Thin water also names the fish. Empty, frozen, hidden and undersized pools give no species away. Reading creates no fish or stock ledger. [Identify a catch from the water](05-fish-rings.png)

The three new shore checks first failed. All 160 selected fishing, wildlife, merchant and interaction cases passed after the changes, including the ordinary quiet northern basin and a world-wide manifestation reaching it.
