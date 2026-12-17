# Vegetation and building depth at the Peat Works

The walls have mossy caps, dark vertical faces, squared ends and short cast shadows. Pale staggered flagstones continue through the walkable gaps. The field work rig, strainer, locker and iron case have distinct outlines and contact shadows. Grass tones continue across cell boundaries and reeds vary in height, lean and seed heads. The positions of the clumps still come from the original layout.

## Matched captures

| View | Before | After |
| --- | --- | --- |
| Equipment shed (54,6) | [Before](room-before.png) | [After](room.png) |
| North pool (22,10) | [Before](../Fog/cove.png) | [After](cove.png) |
| Closer look at the equipment (58,6) | [Before](closeRoom-before.png) | [After](closeRoom.png) |
| South bank (59,15) | [Before](rushes-before.png) | [After](rushes.png) |
| Dusk (50,23) | [Before](../Fog/east.png) | [After](east.png) |
| First exchange with the maw-toad (62,23) | [Before](../Fog/hit.png) | [After](hit.png) |

All captures are full 1440 × 900 frames from the Unity Mac player, world 2, Overworld.17.7.0. The comparison uses the [existing fog and rectangular pools](../Fog/README.md). The test player used isolated version 8 saves and ordinary input. The before and after runs used the same checkpoints and movement keys. Combat rolls and recent message history can differ.

## Walkthrough and checks

From the saved crossing at (40,12), walk east 14 cells to (54,12), then six north through the opening and four east to the equipment. Retrace the path to (54,12), then walk five east and three south. Both runs reached (59,15) at tick 4135 with 34 HP. On returning inside, Look identified the field work rig at (56,5) and the iron field case at (63,6). Only the case showed the container flag. The two repair states were checked by automated tests. No repair was performed during the walk.

The separate approach from the neighboring zone followed the [pool route](../GeneratedShorelines/README.md). Both runs reached (62,23) at tick 3350 with 40 HP and a 22 HP maw-toad one cell east. In the final run the traveler won the fight and walked back through the shed opening to (54,8) with 34 HP at tick 3900.

Unity 6000.3.4f1 built the isolated player with zero errors and four warnings. Of 774 focused checks, 771 passed, including the ten new depth cases. None failed. Three existing regional allocation checks were inconclusive because the allocation counter missed its positive control. No hardware performance threshold was measured.

The changes are confined to presentation in this area. The renderer uses only visible masonry for live shadows. Fog uses the last observed materials and omits furniture and live lights. There are no new save fields, collision rules or generated terrain changes.
