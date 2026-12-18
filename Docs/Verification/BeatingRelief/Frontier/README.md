# The Last Counter and the Salt-Vault

December 17, 2026 · desktop · GameBootstrap, 1440 × 900

## What the traveler sees

At the Last Counter a pale freight lane from the west runs out below the posted limit. The red wax on the notice echoes the strapping on the supply post. The eastern reach stays open. A player can walk straight past the sign. The tracks are wear in the floor and grant no speed, path or delivery benefit. See [the Saccharine Concord](../../../../Lore/Factions/04_SaccharineConcord.md).

![The Last Counter on arrival, with dark rubble squares replaced by fallen masonry on sand](StationWalk.png)

The Salt-Vault has pale stone courses, cool lintels, a dry stone approach and a waterline at ground level. The archive still owns its staff, doors, lock and file. The floor records no knowledge of the contents. See [the Pale Curation](../../../../Lore/Factions/03_PaleCuration.md).

![The same Salt-Vault approach before and after, looking south to the river](Vault.png)

## Where the glyphs came from

The settlement generator could put the hearth and its scorch marks on walkable river cells. The water renderer correctly rejected a second terrain claim, leaving a glyph. A fresh Salt-Vault now keeps a dry roll or uses the closest unreserved bare sand from its open cells, without a second random draw. Ash marks skip pools. If there is no suitable bank it omits that fire. Other objects can still be placed near or travel in water.

An existing fire stays where it was. A plain hearth or scorch mark can share the substrate with a single validated permanent water pool. Selection and interaction keep the original top owner. The separate film treatment applies to exposed water with oil. A foreign render override, third coating or competing terrain must never be represented as ordinary clean river.

![Earlier Salt-Vault save reloaded with the same objects at the same bend](Vintage.png)

## Play evidence

These are matched crops from the first playable pass. The later adjustment around the well, doorway sprites and oil film have native coverage. Final foreground comparison of those refinements, the archive interior, the envoy and lower light remains open while the player's standalone app is in use.

- Seed 65, controlled world-map arrivals from the same isolated daytime departure at tick 2720. Local travel used ordinary movement. The Last Counter showed the same 1,070 visible entries at arrival. Sixteen eastward steps ended by the notice at (55,11).
- In the new Salt-Vault the hearth moved from (56,21) to (56,24). Loading the pre-change fixture preserved all 1,700 visible entries, including the original hearth. Seven steps south and ten east brought the traveler to (49,18). A sari-snake missed, Rejoinder dealt five damage and a sky-sari struck empty ground. The earlier run lost three HP. These are matched routes, with different combat outcomes. A separate approach toward the archive ended in a lethal dive.
- Save and Continue at tick 2890 matched 1,696 visible entries and every sampled map pixel (1040 × 600). A controlled rubble removal cleared one pile. Removing a wall then exiting inventory matched the pre-menu view. The two dark cells under the original rubble disappeared. No near-black cell corners were flagged in the sampled arrival, river and removal frames.
- The later pass gives the two sites one lazy texture page with a separate CPU buffer. The open flats and cloth towns need neither that allocation nor its upload. Memory saves material identities only. The validation rejects the other site's materials and never restores unexplored cells.

## Performance and limits

Single-run renderer samples in milliseconds, first pass on this Mac. Full visibility passes still examine 2,000 cells. These figures cover the measured renderer work, not overall frame rate.

| Check | Old | First pass |
| --- | ---: | ---: |
| First Counter arrival | 15.44 | 33.97 |
| Eight steps east, average | 17.70 | 7.86 |
| Inventory return | 15.16 | 6.34 |
| First Salt-Vault arrival | 23.66 | 35.00 |
| Ten steps along the bank, average | 27.09 | 7.20 |

First entry is more expensive. Idle in the post cost zero world paints and zero fog uploads across 121 sampled frames. One rubble change visited nine cells, issued four writes and uploaded no fog. Taking out the wall triggered a full visibility pass with zero fog uploads. A temporary oil control visited nine cells and exposed the glyph addressed in the later pass. There is still a pre-existing ComputeBuffer shutdown warning. Long-session memory behavior remains unverified.

Unity passed 577 selected cases, then 16 focused cases including four additional checks of save filtering and both door orientations. Local evidence is in `~/coo-verification/runs/SoddenShale20261217`, including `FrontierWalk.html`, `front-wide.xml`, `front-memory.xml`, `postBase`, `postTry`, `paleBase`, `paleTry`, `paleReturn`, `riverAgain` and `postLift`. The separate December 17 Desktop release was packaged first at edd5ee19c. It includes the revised sand lips and guest towns. This pass follows that release.
