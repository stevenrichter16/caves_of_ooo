# Under the guest cloth

Private foreground Mac players from clone4, 1440 × 900. Seed 65. Independent Continue copies and controlled world-map arrivals into native generation. The personal slot and the primary Editor were left alone. Full captures and logs are in the local verification run `SoddenShale20261217`. Its self-contained `Tents.html` holds twenty original images, including the later one-pixel refinement. The Mac players here are test instruments.

### Arrivals

![The two stages of the Wellmeet market crossing](TheCommons.png)

Wellmeet's main well at 40,12 is fouled. The ordinary well to the west remains distinct. The old black cross spanned the well and its four ground markers. The daytime count of near-black cells dropped from five to zero. In the interim evening build the well had 69 near-black pixels inside the sprite. Preserving the existing repair color removed the second tint. There were no near-black cells in either settlement at either zoom on the final day and evening visits. This is a screen check of these views only.

![Market approach with the guest cloth and locker](Reception.png)

![The low pan on the west side of the market](LowBalance.png)

The first town build had the standard beam on low scales. The final balance uses the condition published by the site. In `tentScale` the left pan visibly hangs low. The propped and level positions are test cases, without an in-game repair playthrough.

The same eighteen westward inputs went past the market under a sky-sari dive. The actual actors can move differently. The combat log also recorded a dirt gnome fighting the elder and a snake biting the traveler at the second stop. The traveler's remaining health was 22 on the final run. No staged claim of a repair or an oath.

![The four poles of the First Tent](FourPoles.png)

The first two direct arrivals (`tentOld` against `tentLight`, tick 2720) have the same 1,396 and 1,471 visible survey records after ignoring runtime IDs. `tentDusk` repeated both visits at tick 4310. The final daytime views also matched tentScale/well and tentFinal/oath down to the map pixels. The First Tent uses the seeded position of the court. Other formation seeds were not toured. The stepped Dune Belt pictured [here](../LevelSand.png) still matched pixel for pixel after approaching through these sites in the straight-edge build. See the [final adjustment](../SmallRise.png).

![Keeping the well condition visible at dusk](DuskRing.png)

### Checks

- `guestWalk` saved at 31,11 on tick 2980. `guestBack` continued with the same 1,501 visible records including IDs and the same sampled 1040 × 600 map pixels. A further west step reached 30,11 on tick 2990.
- `tentTear` removed a visible solid panel at 30,6 through a test control. The two ends got posts and the ground showed through. A full redraw after Inventory matched the result. Removing the panel triggered a full 2,000-cell pass with nine fog cells checked and one upload. The next inventory return uploaded nothing.
- In `tentScale` a controlled oil coating under the crate at 31,4 resolved nine cells and wrote four tiles, with no fog upload. Reopening and closing Inventory produced the same map pixels.
- All 564 selected Unity EditMode cases passed in guest-tint. Coverage included authorized cloth and ground, the four well states and their live tint, three scale positions, site generation, lazy page creation and release, dune joins and the Beating material suite. The save archive contained both settlement memory keys.

### Cost

Single comparisons on this Mac. The table compares tentOld and guestOld with tentFinal and guestWalk before the last scale correction. The subsequent tentScale arrival took 34.92 ms, followed by 7.86 ms per paint over eight west steps. In the last tint build (tentLight) the two arrival paints measured 35.62 and 11.81 ms. The numbers are instrumented world paint time, not frame rate. Walking still uses full 2,000-cell passes on visibility changes. The earlier renderer for these two sites had no regional fog sheet.

| Action | Original ms per paint | Final ms per paint | Final tile writes per paint | Final fog uploads |
|---|---:|---:|---:|---:|
| First Wellmeet arrival | 18.44 | 34.60 | 4,296 | 1 |
| Transition to First Tent | 19.07 | 11.52 | 4,503 | 1 |
| Return from inventory | 19.03 | 8.26 | 4,296 | 0 |
| First eight west steps | 21.25 | 8.46 | 4,157 | 8 |
| Next ten west steps | 21.14 | 9.17 | 4,487 | 10 |
| Eight steps at the First Tent | 20.23 | 8.91 | 4,386 | 8 |

Idle in the market and after Continue each measured 121 Unity frames with no world redraw or fog upload. The interim version generated the wilderness page on the first town visit and measured 45.21 ms. Deferring it reduced the observed cost but first entry still has a hitch. The first subsequent Dune Belt draw took 26.46 ms. Both old and new players log a ComputeBuffer cleanup warning at shutdown. The new tile pages use Texture2D. The warning remains unattributed. No long-session memory claim.
