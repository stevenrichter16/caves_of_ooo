# Where does the porter need the bridge?

December 13, 2026. Route scouting at gameplay revision `24924e3d1`.

## Sella's west bridge handoff

Would a traveler bringing one lake perch to Sella gain anything by carrying grit or recording a dry detour? The first thing to establish is which leg crosses water. A bridge beside a loading sign can matter to the worker before the fish ever leaves the sign.

I opened an archived Morrowfast booking in an isolated Unity process. The save held Sella's actual order for one lake perch, item 71588, and Mira at her home square. I asked the running game's standard planner to recalculate each leg from that state. The table counts steps onto the intact bridge deck.

| Starting state | Steps to loading | On deck | Steps carrying to Sella | On deck |
| --- | ---: | ---: | ---: | ---: |
| Booked perch, Mira at (16,14), turn 8750 | 9 | 3 | 28 | 0 |
| Later town visit, Mira at (35,14), turn 9660 | 8 | 0 | 30 | 0 |
| Later town visit, Mira at (48,17), turn 12200 | 24 | 0 | 26 | 0 |

The last two rows are route previews from delivered orders. They show why the worker's current side of the river matters. No new order was placed. All five inspected checkpoints had six intact deck cells, 67 cells with pools, and zero exposed slippery liquid coatings across the zone. Grit wouldn't open another way to sell this fish. The old one-dram price belongs to the archived contract. Current quotes take the kitchen's needs and purse into account.

An independent source review traced the connected river to both edges of the map and checked how the porter treats water below a bridge deck. Moving the box to the opposite bank would change the pickup under comparison. The existing dry and flask-assisted walks to Ressa's rig remain a separate, previously played example where preparing access really did save time. [Matched Peat Works deliveries](../PeatWorksSupply20261129/README.md)

## A genuinely firm approach to the same Peat Works box

I reopened the private save at turn 3825 with Ressa at (55,5), the camp box at (57,15), clay measure 17855 inside it and the agreed loading square at (56,15). Six soft peat squares formed a strip. A four-direction search using the current porter’s ordinary step checks found both approaches with the traveler and all obstacles left where they were.

| Approach to the same loading square | Steps | Soft squares entered | Extra movement energy from footing |
| --- | ---: | ---: | ---: |
| Shortest available | 13 | 1 | 500 |
| Shortest that stays on firm footing | 15 | 0 | 0 |

The firm approach goes through (53,13) **and then (53,14)** before turning east. In the earlier played route, marking only (53,13) let Ressa turn east one square sooner and tread on the soft strip again. The new candidate buys firm ground at the cost of two extra steps. A live recorded trip with the extra bend and a check of the actual pickup time are still open. This is a route through an existing scene under its normal movement rules. The camp box, still and clay in the archived setup had been supplied for that playtest. [Earlier Ressa playtest and costs](../RessaSoftRoute20261201/README.md)

## Regression

All 230 selected Unity tests passed. All 128 cases from the previous fishing and bridge regression were present and gave the same results. This run also covered porter quotes, the west-bank field run and the optional Peat Works supply stop. The scouting used copies of earlier play sessions. It did not move the player's traveler or change the map.

The save probes, their raw route coordinates and the XML test results are in `~/coo-verification/runs/ScheduledRouteScout-20261213`.

The subsequent Mac playtest followed all 15 firm squares, including both bends. Ressa took one turn longer to make the same clay payment available. [Recorded walk and payment after Continue](../RessaFirmBend20261213/README.md)
