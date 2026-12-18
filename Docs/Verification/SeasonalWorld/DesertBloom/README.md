# A shower in the Beating

December 18, 2026 · Private Mac gameplay · The Brine Lens

![A grey saltbriar on dry ground and a pair of open flowers in the second shower](desert-wash.png)

### What to look for

On the open flats, approach wild saltbriar growing in sand. The Beating currently receives two short Flourishing showers. Most years the tips turn green during either rain and stay tender for one weather window afterward. Press **C** toward the shrub to clip one edible sprig in a year. Leave it rooted for next year or take the ordinary one to two sprigs by removing the whole bush.

About one year in six for a basin, the first rain brings buds. On the second shower the flowers open together. When the shower ends, a single ember-fruit stays ripe for two weather windows, 10% of a day. That can extend into High Sun. Clipping a bud or flower trades the fruit for a sprig.

![Buds, bloom and ripe fruit above the traveler](desert-year.png)

![The action menu distinguishes clipping from removing the shrub](desert-choice.png)

![The rain starts, flowers open, the player waits out a shower and picks the ripe fruit](desert.gif)

The clips join separate moments at the same root. Time between showers and most of the second rain are skipped. The transition turns and pick used ordinary player input. Existing weather supplies the rain. The private guide has the [short video and stills](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#desert).

### What actually happened

* I continued an older seed 65 world in Overworld.17.13.0. From 40,13, four steps east, five north and three east led to 47,8, facing the saltbriar at 47,7. On both the previous and new builds a snake closed in and a sky-sari killed the traveler. In the first new build the 22/22 pack showed exactly why clipping needed 1 lb free. With space after dropping sheaves and two enemies moved away, I took a sprig, ate it and went from 26 to 27 HP. The shrub remained.
* I advanced a private clock to year two. The first shower exposed buds. Waiting one ordinary turn from tick 40190 opened the flowers. Look and the world menu explained what would happen. I saved at 40790. Clipping on the last turn of the rain gave a sprig, with no fruit afterward. Harvesting then removed the shrub. With space for only one more sprig, a second one landed on the sand. A different run with full removal left just sand the following Flourishing.
* I continued the same 40790 save and waited a turn instead. The fruit appeared at 40800. I picked one, saved again at 40810 and came back to the clipped shrub with one fruit in my pack. There was no second picking. Year three gave a fresh tender tip. A later controlled bloom also showed clearly at night.
* On a separate branch I carried the fruit into High Sun, drank a healing tonic, pressed the fruit into its returned flask, then coated the equipped buckler. The flask remained. Continue at 48630 retained +35 heat resistance for 100 turns of wear. I verified the equipment readout, not damage reduction in a fire. This is gear protection, not relief from every cause of thirst.
* Another branch used the fruit on a staged frozen sari-snake. After the warming action the snake was still 20% iced. A dagger and an offhand strike dealt 5 and 2. Three turns after warming, the snake thawed. This was a controlled target. I did not isolate the fruit’s contribution from natural thaw in that playthrough.

![Tender tips, the clipped fork and bare ground after removing the plant](desert-clip.png)

![The buckler kept the heat protection through Continue](desert-shield.png)

### Boundaries and checks

The new Part attaches to living wild saltbriar on existing sand in eligible Beating wilderness, including old worlds, without making new plants. It excludes authored settlements, the Tenth Fire, lairs, roads, covered interiors and planted ground. A stable seed, basin and year choose the rare bloom. The first and second rain come from the active weather cycle. There is no offscreen growth pass. The soil records the last picking and prevents disposal of a picked or stripped site. A failed inventory transaction rolls the receipt back. Real sprigs and ember-fruit keep their existing uses after the weather changes.

The same root supplies the visible sprite, Examine portrait, action and committed result. Four moving growth stages and a still cut fork in two orientations share a lazily uploaded sheet. Dry plants reuse the existing art. Sprite movement uses Unity’s tile animation. Stage changes use the world clock. The renderer compares stages only at a weather window boundary on visible registered plants. Full refreshes still apply to real lighting, visibility and area changes.

### Verification

Six initial failing tests against the previous game. Two additional failures exposed the ambiguous harvest wording and an unload risk after removing a whole shrub. A wider run passed 554 cases. After tightening the root check and moving the removal eligibility check, the final focused run passed all 453 including 13 DesertBloomTests. There were 569 distinct passing cases across both runs. I did not rerun the entire suite. Tests cover both showers in 256 seeds, annual variation, the protected site, a detached or moved root, fog, a replaced sand bed, restraint through the second rain, expiry, rollback, capacity, harvest, cache reuse and sprite disposal.

The isolated final build succeeded with four warnings. The new code, tests and sprite source in the verification copy matched the working files. Two before and after Continue pairs on the first build, two on the final build, then the coated buckler on the final build each matched 2,459 sorted survey entries. The survey records visible objects. It does not compare every saved field. I checked menus, stock, inventory and the worn enhancement separately. Nothing was loaded from the personal slot.

| Private Mac sample at 1440 × 900 | Observation |
|---|---|
| Same four eastward steps at ordinary zoom before and after adding flowers | Both did four full passes, 499 writes per frame and four fog uploads. Sample means were 14.96 and 15.23 ms. Enemy actions varied. No movement speedup claimed. |
| Entering the second shower in the final build | One incremental pass, 206 cells, 90 writes. The next 180 idle frames had no terrain writes or fog uploads. |
| Picking ripe fruit | One incremental pass, 97 cells, 90 writes, no fog upload. |
| Night rain and inventory return in the first build | 150 idle frames without writes or uploads. Returning from inventory triggered a full 2,000-cell pass and 7,377 writes. |
| Removing the shrub after clipping on the last rainy turn | Both builds started at 40790 with matching surveys and yielded one more packed sprig at 40810. Before, one full pass over 2,000 cells made 6,296 writes. After, an incremental pass over 100 cells made 87 writes. No fog uploads in either case. One sample each measured 15.73 and 2.82 ms. A separate run with overflow made 93 writes and drew the dropped sprig. |

These are renderer counts and individual samples on this Mac. Frame times vary. The matched evidence supports fewer writes for this action. The existing ComputeBuffer disposal warning still appears on exit. No long-session memory profile, sale, spontaneous bloom found while exploring, six- or eight-day calendar trial or player-facing Mac rebuild in this pass. The Rainfall app remains unchanged.

Private evidence under the SoddenShale20261217 run includes desertBase, desertField, desertQuiet, desertBack, desertKeep, desertPress, desertProof, desertFruitRun, desertAgain, desertWear, desertInitialCost and desertFinalCost. The latest isolated player is desertGold. Test results are desertRed.xml, desertExtraRed.xml, desertWide.xml and desertFinal.xml.

### Three other roots

After a 17-step walk from the first bush to 54,18, the sky-sari missed its dive and a scorpion stung the traveler’s left arm for 1 damage. I advanced the private clock to a later bloom year for this wider comparison. The flowers at 52,20, 55,19 and 58,17 all set fruit. The first 15 steps were full passes. All 173 idle frames during the rainy shot had zero terrain writes or fog uploads. See desertGroup in the same run.

![Three flowering plants on open sand near a scorpion and a sky-sari](desert-group.png)

![Three orange fruits after the rain](desert-red.png)
