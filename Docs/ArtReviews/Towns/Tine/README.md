# Tine · the boatwrights' shore

From feature/gantry-polish at ff8120dbb. First playable pass 41841e564, timber and contact 5feeab08a. Candidate for the player to review.

## What should read

At (40,11) look for the hood, the well, the two usable lake approaches and the fish moving just beyond the break in the reeds. The initial fishing weir is gapped. Keep the stakes visibly split until the workshop state changes. See [the direction study](Study.md) and the existing concern in Assets/Resources/Content/Data/Concerns/Tine.json.

The art director and pixel artist gave independent first reads of unlabeled images. The animator read consecutive native frames. All three then reviewed the revisions informed by the first pass. No audio or live play by those viewers. Their notes singled out the warm open store against the reeds, the repeated piers and the apparent barrier at the shore. Keep the opening. Pale planks, a low frame, tarred timbers, and a tall crooked net post distinguish the two slips. Each solid boat frame occupies the central cell. The narrowed ends hang above the side lanes, leaving a scrap of tread visible in each access point. On the east cove stand the frames on end. A dark reflection belongs to the visible boards beside the water.

The first walk showed a real missing plank under the actor. The settlement renderer now recovers an intact, disclosed board in the decoration layer when a traveler or item is on it. The mint cue remains at the first step, with continuous sections quiet underfoot. Water entry uses the local foot contact. At (39,9) walking north and (30,5) walking west the Wet label had appeared before the boots touched water. Two 18-frame, fixed 60 Hz bursts for each take showed the improvement. Later a one-pixel hood overhang moved the whole word a row. The placed Tine water label can keep its row through that owner's overhang. Other actors, landmarks and fog retain their veto.

## Replay

Flat16x24, normal full HUD and camera in a private standalone. Seed 65, Overworld.13.7.0, (40,11) Height and Dark. Walk up to (39,9), enter the water, return to shore, take (32,12) onto the first slip, walk west off (30,5), then return on (31,8). Check the stairs at (27,16) and take the carved token at (31,20) with G. Inspect the weir from (37,16). Save at (39,13), cross the second slip from the other side and reach the store. F6 replaces the world and restores the tick, position and roster. Day, night, rain and the separate revealed survey are visual checks. For other shorelines use seed 234 in the east and seed 1729 in the south. No player save, economic rule or NPC conversation was changed.

The standalone travel replay made 116 actual steps. The carved token offered Take before G and disappeared from the ground afterward. F6 at tick 3670 restored the private save. All 2,618 recorded non-grass object rows match intake. All 17 camera, tick, position and sight traces match the pre-Tine replay.

TineTownTests passed 12/12 including stock, the three weir stages, rotated landings and the reflection after the caster is hidden or removed. Of 508 related cases, 505 passed. Both PlayerTurnZoneContextTests.OrdinaryTransitionTicksPoisonInExactDestinationWithoutLeakingHiddenReadouts cases expect a stale zone reference and fail before reaching the text check. FlatPixelActorMotionTests.WarmMovingBodyReadoutQueriesAllocateNothingWhenTheRuntimeCounterWorks skipped. The same three outcomes reproduced in the identical filter at 1a0f43e67 (476 of 479 passed). These walks, stills and frame samples give no independent frame-time measurement.
