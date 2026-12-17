# Sumphold’s east bank · December 17, 2026

## What I could see in play

A job marker on a moving peat cutter covered the wooden crate at the slip. When two cutters stood in line the second marker landed on the first person’s coat. At the northern map edge one offer disappeared off the top of the screen. I could also walk a few steps east out of town and lose the traveler’s hood, the bank lighting and my ability to pick out a viper against the grass.

## Changes in the desktop pixel view

* Check the space over the speaker each frame. If another body, an object, a readout, an unseen cell or the edge of the map gets in the way, use a free shoulder. If crowded or walking, fit a smaller badge on the speaker’s own upper corner. Offers keep a gold exclamation point. An active job has a blue speech bubble. Offer evaluation still runs every 15 frames, while disappearance, movement and occlusion update between checks.
* Carry the traveler, lighting, meadow, reeds, fog and shoreline into the Sodden area immediately east of Sumphold. The site uses the lamp-oil route’s source address and existing wilderness eligibility. Its art is independent of whether the player took a job. No changes to map generation, the rectangular Peat Works pools, movement or damage.
* Give the viper a raised head and warm bands, the reedfrog a broad pale throat and eyes, and the greatdew a fan tipped with red drops. The greatdew previously left a black rectangle beneath it because the ground painter treated every step trigger as competing terrain. Now a recognized greatdew can sit on real, dry grass here. Other triggers, liquids and conflicting ground still block that treatment.
* Draw a cut end and bark on the hollow log. Use the same tied sack for ordinary storage and a portable consignment here. The first pass still showed a letter on the real parcel because sealing it removes its storage capacity. The artwork now follows the visible sack. No artwork reads its contents or identifies a buyer.

## Mac playtest

I used a separate macOS player and a private copy of a world 2 version 8 save. I used normal input in GameBootstrap for the walk, combat, Look, pickup, conversation, save and Continue. Images are original 1440 × 900 captures. The earlier build used the local tree at ddb8b7f33, including the existing unrelated edits. Both sides share the same world, view and time for each pair. Actions can roll differently.

| Where | Earlier | Updated | What happened |
| --- | --- | --- | --- |
| Eastern slip | [Before](two-before.png) | [After](two-after.png) | From (66,18), two offers moved clear of the crate and boat. I moved the crate away, put a second cutter in line, moved them apart and restored the crate. The badges returned overhead when space cleared. |
| Northeast corner | [Before](fight-before.png) | [After](fight-after.png) | I started at (78,1), attacked northwest and then west. The two cutters ran into the fight. Their markers fit on the top row. Incoming damage of 8 and 2 retained the previous gold corners. |
| The next stretch of marsh | [Before](coils-before.png) | [After](coils-after.png) | After a six-step walk north and twelve steps east I crossed into 16.6.0. I repeated the encounter from a shared save at (5,12). The viper bit and poisoned the traveler. After a miss I killed it with a dagger. |
| North of the greatdew | [Before](dew-before.png) | [After](dew-after.png) | From (5,11) I walked nine north and eleven east. The red-tipped plant at (16,4) was visible two cells below me. |
| Lamp-oil delivery | [Before](oil-before.png) | [After](oil-after.png) | Six further steps east put the traveler above the sack. I used Take and saved. [Continue](cargo-continue.png) kept the parcel in my pack and its original spot empty. |

The dock positions were controlled on the test copy. I moved two existing peat cutters and one case there. I also positioned the cutters and three sari-snakes for the edge fight. The viper, frog, plants and cargo occurred naturally. The two cutters gave two visible offers at the slip, one while walking away and none after the zone change.

I spoke to Kesset, asked what was wrong, and accepted The East Cut. The [gold offer](offer.png) changed to a [blue bubble](accepted.png). On [Continue](job-continue.png), the bubble was still beside Kesset under the crate. After the next step, Kesset moved west and the bubble returned overhead.

I also walked directly into the greatdew on purpose. Both builds stopped the traveler at (16,4) with 35 HP. [Continue](acid-continue.png) preserved the acid and all four turns of rooting. Trying to walk left the clock at tick 8130. After four waits I stepped east and the plant showed again.

## Unity checks

The 30 new checks passed. The wider run (`finish-all.xml`) had 1,830 passes, three failures, three inconclusive cases and one skip. Four allocation checks could not trust the runtime counter.

All three failures came from the same mire test at seeds 1, 64 and 1729. Its old assertion expected a generic water coating. It passed when rerun in a smaller group (`wet-red.xml`). That fixture built a blueprint factory and left liquid definitions up to earlier tests. With the real liquid registry, the water reaction family includes bog-mire and the layer keeps its specific identity. The test now loads and restores the shipped definitions, checks the water family, requires bog-mire on every generated pool and rejects plain water there. No gameplay liquid code changed.

All 240 cases in the follow-up passed (`wet-verified.xml`), including the three affected seeds, both district generation suites, regional situations and the new graphics checks. I did not rerun the full selection after this test-only correction.

## Limits and follow-up

On an Apple M5 with 32 GB, the final player's environment renderer measured 13.56 ms average and 20.44 ms peak for 20 redraws leaving the dock, and 6.94 ms average and 7.63 ms peak for 26 redraws on the detour. The two redraws sampled in the viper encounter included a 64.66 ms spike. These measure only the environment renderer while a separate test editor was running. Redraw counts varied. Only the private Mac player was built for this comparison.

Look confirmed that the dark strip at (14,3) is brine. The small elbow at (14,5) and (27,3) is a copper pipe. The blue marks at (27,2) are peat bog. All three are still too similar to stray details on this bank. Address those next, preserving the differences between brine, mire and water. Check the art as a pool drains or a pipe is removed. The live tests covered the northeast crowd and two speakers on an open dock. The compact badge can touch a hat brim. Other HUD edges and bigger battles remain open.

Local evidence lives under `~/coo-verification/runs/SumpholdSignals20261217/`. Open `Signals.html` for the comparison viewer. The `before*` and `after*` session folders hold inputs, visible rosters, screenshots, player logs and cue positions.
