# Overnight workshop and fishing playtest

The Mac playtest used a copy of the earlier Livelihood Night save in a separate save folder. Keys were queued into the running game's Input System. The screenshots are frames from the player. Test results and captures for this shift are under `~/coo-verification/runs/WorkshopShift20261213/`.

## A returning weaponsmith recognizes spark-root

The earlier save held the two-reagent catalogue. After Continue, Ostrel Mosswick and the workshop porter were in Cinderhold. Speaking to the same smith offered pickup of fire-moss, frost lichen or spark-root. The booking was unavailable with the player's empty load. This frame establishes the updated offer on an existing character. [Returning smith](01-returning-smith.png)

Two native regression cases failed on the original code. Both earlier catalogue formats now support booking spark-root, and the restored porter brings it to the smith. A separate test saves while the porter carries two frost lichen, restores the town and walks the restored porter to delivery. It checks both inventories, outstanding cargo, seller payment and a second attempt to collect. All 17 targeted workshop and loading-verge cases passed.
