# Abandoned counters and the Brine Lens

Two former posts, Overworld.19.18.0 and Overworld.19.19.0, retain the red band on the surviving stamped masonry. The eroded stone, fallen screen and bones reflect the [Concord's withdrawals](../../../../Lore/Factions/04_SaccharineConcord.md). New walls and repairs do not inherit a history from their address. The red seal comes off a box unlocked by a key or a paid service.

## In the Mac player, December 17

These are crops from foreground play at 1440 × 900 in private copies of the same world. Travel and starting positions were controlled. Roaming creatures can move between runs.

![The northern post before and after the masonry pass](SaltPost.png)

At the northern ruin, the walls now read as one structure. The chest, key and rubble retain their positions. The before view predates the first pass on the posts. Continue restored all 1,190 surveyed entries at tick 2,760. Removing one wall in the test opened the view beyond it and refreshed the fog.

![Brine stays connected beneath a traveler at the southern post](SaltWater.png)

The intermediate version on the left repeated a blue wave over every pool and showed dry sand beneath the traveler. The right view keeps the brine continuous. An additional check covers a sari-snake and a dropped dagger. An altered or charged surface still updates.

![The northern rim of the Brine Lens before and after](SaltArrival.png)

The individual patches of salt now join across the basin. The white flake is a separate opportunity on its northern edge. Fog joins previously seen minerals from memory alone.

## Brine at the rim

![Blue film, exposed salt and scrape marks at the same rim](BrineLens.png)

This is a magnified native tile comparison from the renderer. From left to right, the rim is wet, bears a dry flake, then shows the marks left by scraping. The panels omit lighting, characters and fog. They do not establish a player-earned harvest.

**Open gameplay issue.** In world 65, the test traveler had a supplied scraper, a dry rim at (40,14), and ample space in the pack. Selecting “Scrape dry brine crust” from the north at tick 2,740 closed the menu without advancing time or producing a crust. The same thing happened from the east after Continue at tick 2,760, after the dive shadow cleared. This differs from the [earlier harvest](../../MachineSystems/BrineRimDryCrust20261128/README.md). The isolated command tests passed. The menu path still needs investigation. Local evidence is in the SoddenShale20261217 run under rimStudy2, testRimFail and rimEast2.

## Rendering checks

The first combined run passed 540 of 541 checks. A covered pool without a confirmed sandy bed lost its warning. The renderer now requires exactly one visible, ordinary sand base before replacing that warning with the water itself. The rerun passed all 486 affected checks, including the original failure. The remaining 55 checks covered weather, seasonal work and growth cues and passed in the first run. The foreground captures precede the last missing-ground guard. The southern water comparison has a confirmed sand base at (59,18).

The unchanged 70-cell pool went from 210 tile writes in three refreshes to zero. In the private player a matched wait at the Lens went from 469 cells examined and 326 writes to 42 cells and 61 writes. The sampled render pass took 11.35 ms before and 1.74 ms after. Neither wait uploaded fog. This comparison includes live creatures and covers one turn.

The richer northern scene cost more than the old text view. Three movement passes averaged 18.55 ms versus 10.55 ms even as writes fell from 11,269 to 6,632 per pass. Returning from the menu still ran one full pass without a fog upload. There was no terrain work in the following 139 idle frames. The southern walk still ran five full passes over five steps. These are renderer samples on one Mac, not total frame times. Both players reported a buffer disposal warning at exit. The cause remains open.

## Earlier verification

The separate Unity run recorded 516 passing checks in outer-final.xml. The first pass caught four incorrect remembered materials, an atlas change that shifted dune art, stale lock art and a repeated nine-cell repaint on a quiet rim. Reusing three unused water slots preserves the existing dune indices. Remembered ground now uses material identities. Incorrect past observations can correct when seen again without revealing hidden changes.

The isolated performance check recorded zero cell resolutions and fog uploads across 20 idle frames. Removing the screen resolved nine cells and wrote five changes with no full pass or fog upload. This is a local rendering check, not a device frame-rate guarantee.

In the earlier frontier build, a cloned traveler was struck for six damage by a sari-snake along the river. Continue restored the same 1,693 visible map entries. The staged archive door closed and reopened through the normal actions. The cabinet placement was controlled.
