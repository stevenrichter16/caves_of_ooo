# The Beating · environment preview

[Compare 16 views](Compare.html) · [Overview](Beating.png) · [Sprite details](Sprites.png) · [Sources and rebuild instructions](../../../../../ArtSource/Live16x24/BeatingPolish/README.md)

In the flat pixel world, choose **Pause → Graphics → The Beating → Polished**. Switch the same row to **Original** to return immediately. This is a session preview with Original as the initial setting. The Grovelands switch is independent.

## What changes

- The existing desert renderer selects the artwork for each visible cell. Sand, clay, gravel, chalk, water, roads, walls, dunes and camp cloth use the existing connections. A second pass aligned adjacent brine ripples, offset each row of crests, and blended the court into the surrounding guest paths.
- First Tent has an oath rug and Wellmeet has a circular stone apron. Saltbriar keeps its growth stages and wind timing. The well can show clean, fouled, temporarily purified, repaired and caretaker-improved states.
- The 32 × 48 art occupies the same world bounds as before. The game keeps ownership of the player, NPCs, movement, collision, harvesting, repair and lighting. Remembered terrain, special rim effects, condition marks, scales and separate frontier and retreat art retain their existing treatment.

## In-game captures

Unity Editor Play Mode, seed 65. Each pair uses the same player, coordinates and game tick. The capture harness entered each generated zone and used the pause controller to switch art. The overview uses crops. The comparison page can show full frames.

| View | Zone | Cell | Tick | Captures |
| --- | --- | --- | --- | --- |
| First Tent | Overworld.5.17.0 | 30,13 | 3010 | [Original](Unity/tent-old.png) · [Polished](Unity/tent-new.png) |
| Wellmeet | Overworld.8.16.0 | 40,13 | 3010 | [Original](Unity/plaza-old.png) · [Polished](Unity/plaza-new.png) |
| Wind Barrens | Overworld.16.13.0 | 10,5 | 3010 | [Original](Unity/wind-old.png) · [Polished](Unity/wind-new.png) |
| Brine shore | Overworld.17.13.0 | 47,14 | 3010 | [Original](Unity/shore-old.png) · [Polished](Unity/shore-new.png) |
| Guest right | Overworld.8.16.0 | 18,10 | 3010 | [Original](Unity/guest-old.png) · [Polished](Unity/guest-new.png) |
| Dune Belt | Overworld.19.14.0 | 63,9 | 3010 | [Original](Unity/dune-old.png) · [Polished](Unity/dune-new.png) |
| Ruin Field | Overworld.7.17.0 | 12,6 | 3010 | [Original](Unity/column-old.png) · [Polished](Unity/column-new.png) |
| Brine Lens | Overworld.17.13.0 | 17,7 | 3010 | [Original](Unity/lens-old.png) · [Polished](Unity/lens-new.png) |
| Oath carpet | Overworld.5.17.0 | 30,13 | 3010 | [Original](Unity/oath-old.png) · [Polished](Unity/oath-new.png) |
| The cracked well | Overworld.8.16.0 | 40,13 | 3010 | [Original](Unity/well-old.png) · [Polished](Unity/well-new.png) |
| Inside First Tent | Overworld.5.17.0 | 14,5 | 3010 | [Original](Unity/market-old.png) · [Polished](Unity/market-new.png) |
| Salt Pan | Overworld.15.13.0 | 47,12 | 3010 | [Original](Unity/salt-old.png) · [Polished](Unity/salt-new.png) |
| Caravan Road | Overworld.19.13.0 | 54,16 | 3010 | [Original](Unity/sign-old.png) · [Polished](Unity/sign-new.png) |
| Camp by the brine | Overworld.17.13.0 | 54,9 | 3010 | [Original](Unity/crossing-old.png) · [Polished](Unity/crossing-new.png) |
| Across the flats | Overworld.17.13.0 | 47,14 | 3010 | [Original](Unity/wide-old.png) · [Polished](Unity/wide-new.png) |
| Night on the flats | Overworld.17.13.0 | 47,14 | 9010 | [Original](Unity/dusk-old.png) · [Polished](Unity/dusk-new.png) |

## Checks

- The atlas rebuilt byte for byte. The packer checks frame counts, cell bounds and reserved slots.
- All 16 pairs matched the zone, cell and clock. The gallery passed 64 view and mode combinations, including mobile layout and 36 working local links.
- 325 of 331 targeted Unity Edit Mode cases passed, including the four new preview tests. These exercise the player over salt crust and the graphics switch, joined wall removal, actual salt vein harvesting, and the shoot animation and disposal paths.
- The six failures in `StumpBrineSubmittedMarksRemainAuthoritative` also occurred with all of this preview’s changes removed from the verification copy. The same cases expected `beating-materials` and received `Peat Works relief` both times. The Stump renderer and tests are unchanged.
- Verification used the Unity Editor. No standalone player build was produced.
