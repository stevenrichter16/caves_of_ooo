# Where a portable light shines

At the outdoor garden, both hands were busy. Would picking up the lit torch underfoot keep the camp lit? The old reader said the packed torch retained its state. That left a real ambiguity. The torch can still start a fire from the pack, yet it gives no light there.

Equipment now shows fuel, estimated time, the effect of packing the light and the ignition hint together. Examine explains when the light shines, how to refill it and where to relight it. The same rule covers a wickrush candle. A separate fire burning through the item gets no promise of paused fuel. The player can still leave a light on the ground without holding it.

![Equipment shows 72 turns, no light in the pack, and how to ignite.](1-gear.png)
![After a wait and Continue, the packed torch still has 21.4 fuel.](2-packed-again.png)
![Held for one turn, the same torch drops to 21.1 fuel.](3-in-hand.png)
![Set down for one turn, the torch also drops to 21.1 fuel.](4-back-on-ground.png)
![Extinguishing leaves all 21.4 fuel for later.](5-after-extinguish.png)

## Matched turns at the garden

This uses a private copy of the earlier full-pack garden test in Overworld.15.7.0. The 63 dried meat were already present in that controlled capacity test. At 7550 Take refused at 150/150 lb. The traveler stepped west, dropped a 3 lb mallet head and returned to (34,12). The loose torch was still lit with 21.4 fuel at 7570. Examine, then Take, put torch 5af19e50c1904d1bae18f0978a67e61a in the pack at 7580. The final build replay began from that earned return square at 7570.

| From the same pickup | At 7580 | After one wait at 7590 |
| --- | --- | --- |
| Keep it packed | 21.4 | 21.4, lit |
| Equip it and confirm the hand change | 21.4 | 21.1, lit |
| Drop it at the traveler’s feet | 21.4 | 21.1, lit |

The gear panel opened and closed at 7580. Fresh Continue at 7590 kept the packed light and its fuel. Extinguishing changed it to Out at 7600 with 21.4 remaining. The nearby duckboard still offered ignition for one fuel. This comparison did not ignite it.

The useful choice is whether to free a hand, preserve fuel, or leave a light where the traveler will return. An extra confirmation on pickup would have made that common action slower. The first wording change also pushed the ignition hint outside the gear panel. A compact duration taken from the same calculation restored it. Check the visible last line of short panels whenever a shared description changes.

## Checks and limits

* Three of the initial 60 cases reproduced the missing wording. The next run exposed the panel overflow and a graphics-dependent capture that could not run with graphics disabled. A follow-up also found that the UI fixture assumed every carried item had a stack counter. The candle has none. The corrected test uses an unmodified candle.
* All 575 focused Unity tests passed with graphics enabled, including all 572 cases from the earlier run. The dark-cell tests directly measured light from both shipped tool flames while stowed, held, stowed again and set down. Peatlantern cup, choirwick branch, cloudwick tuft and lampvein fan remained passive controls. The outdoor replay checked a torch. It did not measure light radius, wait for exhaustion, refill a light or play the candle path.
* Independent design, source and recorded-play reviews found no remaining blocker. A separate copy of the current traveler continued and saved at 24337 with 11/43 HP, 705 drams, the same position, 32 carried entries and all three tracked equipment effects. All four original hashes matched. No save format change.
* Apple M5, Unity 6000.3.4f1. Focused native tests took 45.54 seconds in the runner. The private Mac build succeeded with four warnings. No public package, full regression, Intel run or performance benchmark. Private receipts in `~/coo-verification/runs/PackedLight20261215` include `verified.xml`, `camp.log`, `camp-gear.log` and `camp-save-compatibility.json`.
