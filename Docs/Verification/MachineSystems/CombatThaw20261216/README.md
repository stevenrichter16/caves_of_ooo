# Who just thawed?

December 16, 2026 · Private Mac GameBootstrap · Controlled encounters

A ground pour beside Kesset had produced “You thaws.” A second problem was more important. Some conditions could give away a person out of sight. Conversely, seeing a large creature’s flank was sometimes insufficient to hear about a visible change.

## What should I try next?

A traveler seeing “You thaw” might move. With a second condition still active, that step could fail. The right report names just the condition that ended. The status panel shows what remains. A general message promising that movement is possible would sometimes be wrong.

The actual ground pour from `CombatDouse20261216/pack-ground` reached 2280 and left the earlier player message in its history. On the pre-change replay from the same earned checkpoint, the corrected water reaction in eff584398 put Kesset’s weak fire out at 2270. That version did not reproduce the original freeze. The verification below therefore supplied the conditions explicitly. It did not rely on an old screenshot or a chance freeze.

## In the game

The checkpoint is at (37,9) in Overworld.10.10.0 at 2260. I used movement, Wait and Continue through the private player. Kesset’s tests use a short wait order and a separate branch with the same scribe moved outside sight.

- A short freeze blocked the attempted east step. The log showed “You thaw.” at 2270. At the next input the traveler was at (37,9) at 2280. The following east step reached (38,9) at 2290. Waiting from the same start also let the ice clear. A separate supplied heat event thawed the traveler immediately. The next ordinary step worked. This checks the heat callback only.
- With paralysis added, Focus still showed two turns of paralysis after thawing. At 2300 that condition had ended, and the traveler moved to (38,9) at 2310. A separate trial read “You enter hibernation.” and “You stir from hibernation.”
- Kesset at (37,8) froze, lost an action and thawed. At (62,9) the same cold and recovery were recorded privately and none of those events appeared in the log. Both branches reached 2270 at 13 HP.
- The D-pad cycled the hotbar, so that run did not test movement. Using the controller stick with 0.19 cold left the traveler in place through thawing at 2290. The third stick input moved east at 2300.

![The blocked step leaves the traveler in place. The log says “You thaw.”](1-turn.png)
![The same recovery while Focus still shows two turns of paralysis.](2-turn.png)
![Kesset Lowbank loses an action and thaws in view.](3-turn.png)
![Kesset thaws outside sight without a new notice. Earlier history remains.](4-turn.png)
![The traveler stirs from hibernation.](5-next.png)

## Scope and evidence

The six shipping implementations of `AllowAction` cover freezing, stun, paralysis, hibernation, sleep and liquid coating. Sleep and coating already used local reports. The four others now use the same observed effect helpers. The existing one-line player verb table gained three entries. A visible footprint edge can qualify even when the anchor is hidden. Carried and worn object feedback checks the item and its corresponding inventory entry. Nested contents remain outside direct custody. The clock, effect magnitudes, cleanup, saving throws and resistance logic did not change.

The first test fixture tried to read an internal zone property. It now uses the zone it placed the subject in. On the corrected baseline 118 of 130 passed and all twelve new cases exposed a mismatch. The final 612 passed in Unity 6000.3.4f1. The cases cover the six families, shipped held-breath lacquer, changes of sight, invisible bodies, visible edges, stale ownership, timing and heat, and overlapping locks. The two older stun message tests now place a visible fighter or tag the player explicitly. Independent design and source review challenged edge visibility and carried objects. Independent gameplay review distinguished the heat control from a normal input and identified a replay assertion that included a wandering bystander.

The original private measurement code expected every traveler to already have a status component. I stopped the stalled scribe trial and fixed that assumption only in the private observer. The player was rebuilt from the same game source. Both Apple M5 private builds succeeded with four warnings each in 20.452 and 20.232 seconds. No public Mac rebuild or full regression.

All six fresh Continue checks matched position, time, gear, pack, actors and measured statuses on loading. The original replay also compared the unrestrained scribe’s position on a later turn. In three branches that later position differed by one or more tiles. The original differences and failed comparisons are retained. I repeated those three branches with a separate comparison of every subsequent player input. The traveler’s movement, clock, HP, heat and statuses matched through the first successful step. There is no claim that an independently wandering bystander always chooses the same path.

The original save was checked on a separate copy. Continue and re-save preserved tick 24337, 11/43 HP, location, drams, 32 pack entries and the three effects on item 2075. Four original file hashes matched. Evidence including the full log and status traces resides in `~/coo-verification/runs/CombatThaw20261216`. Natural application and scheduling remain a separate question. A blocked input sometimes covered two ten-tick intervals in this staged setup. Do not infer an extra paid turn without reproducing this from a naturally applied condition.
