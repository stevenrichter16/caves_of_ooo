# Saltwind • Salt Pan in the Beating

[Watch both approaches and the return (51 seconds)](Saltwind.mp4)

Foreground gameplay on the isolated Mac player. The paired frames show the same two first visits on seed 65, starting from a copy of the same character on 89f80b88b and Saltwind. The test driver staged the map arrivals and clock. Combat, mining, inventory, movement and restarts used normal game controls. The video cuts between attempts, crops the 1440 × 900 frames for a phone, and holds briefly on important actions. No enemies or equipment were added.

## The western shelf at (15,13)

![Before and after at the same daytime arrival](west.png)

At tick 39,660, the west pair sits above the salt pan on a single shelf. The third vein is still on the low chalk northeast of the arrival point. You can take the side steps at (30,16) or the lower flight at (25,18). Both lead to the same work surface. The direct road across the pan stays open.

![The intact crystal, the picked seam and a step into the cleared spot after Continue](Harvest.png)

The character climbed from the east and harvested two pale-salt at (26,15). A scorpion reached the shelf via the front steps while the snake pursued from the east. The character was poisoned, saved at (26,16), drank a tonic, killed the snake and lost a hand to a sky-sari. The video follows a different branch after the cut. Continue restored the two pieces of salt, poison and pursuing creatures. The character walked onto the mined tile, with only 2 HP left after the attack.

## The exposed crossing at (18,13)

![The same open crossing before and after, at tick 39,700](split.png)

Here the outer veins stand 53 columns apart. The two inner deposits stay low. Each outcrop has a front stair and a lateral cut. The player can work a nearer vein at ground level or risk crossing the pan. The raised ground has no roof and grants no free relief from glare.

The first run went east, took the side steps, harvested one piece at (65,13) and saved on the shelf at (65,12). A sky-sari killed the character during the descent twice, including the attempt after Continue. A daytime approach to the other side also ended in a scorpion kill. Access checks guarantee routes through the terrain. Creatures can pursue and occupy those routes.

![Climb, side exit, the contested return and the low path](Return.png)

After reloading, the test advanced the clock to night (45,670). A diagonal approach dodged the dives. The character climbed from (11,22), took salt at (12,19), left by (15,20) and countered two attacks at the base. After saving at (16,20) and using Continue, the first return failed. On a retry the character drank a tonic, climbed the side steps, killed the snake and fought the sky-sari until it gave ground. Back down the front flight, the character reached (9,22) with the salt and 41 HP.

![F3 after two counterattacks and again at the end of the return](Momentum.png)

Two dagger counters gave 20 Melee and 20 Short Blades. The return included a fist strike that finished the snake. Melee ended at 90, comprising 80 Short Blades and 10 Unarmed. The displayed bonus was +0.9 penetration on average and +3 percentage points to eligible Short Blades afflictions.

## Generation and verification

- The two example checks failed on the old flat layout. The first installation also failed because the foundation expected grass. The guarded installation now keeps the original sand underneath and lifts the original vein, sorting bed, broken jar and crust where present. A one-cell spur in the initial view was trimmed. The paired outcrops have a deeper iron tint, weathered edges and broader treads.
- A second pass found six failures. Three earlier checks used a ground-only flood for raised mining positions. Their four low exits are still checked separately. The new harvest check follows reversible steps to the deposit's actual floor. Two save checks rejected sand. Only a single marked sand base is admitted by the new save exception. Seed 64 at (1,14) also lost a vein to later generation. Reserving each authored deposit now preserves each site at its designed coordinates.
- All 736 targeted tests passed. At seeds 1, 17, 64, 65 and 777, 115 of 117 eligible populated pans supported a rise. Of those, 36 had two separate outcrops. The tests checked 165 upper deposits and 66 cave entrances in the raised maps. Both landings connect independently to the lower route. The upper cells connect before and after vein removal, with two flights for each connected work area. Two layouts stayed flat. The tests include occupied stairs, blocked permanent placement, glare, rollback, overflow and saving at the cleared seam.
- All five Continue comparisons matched visible rows including IDs. The old flat and fresh split arrivals each matched 1,992 rows, the western cut 1,908, the eastern outcrop 1,956 and the nighttime landing 1,931. The old visit stayed flat. These are visible-state comparisons. Pack contents, position and Momentum were also read separately.
- The final release uses the normal game without the verification driver. The comparisons used the isolated player. The personal save was never opened.

## Rendering costs

| Matched view | Prior writes | New writes | Prior ms | New ms |
| --- | ---: | ---: | ---: | ---: |
| Western shelf arrival | 5,643 | 5,731 | 45.50 | 51.25 |
| Split outcrop arrival | 5,820 | 5,936 | 11.72 | 14.45 |
| Mean per eastward step over three turns | 143 | 137 | 8.50 | 9.82 |

Both arrivals cost more, and the short walk was slower in this sample despite fewer writes. These are measured map passes, with cold-start work on the first arrival. Both walks checked 2,000 cells and uploaded fog once per step. The western harvest wrote 75 tiles and the night harvest 111, each with a full check as actors moved and no fog upload. The idle windows after the harvests and the night F3 round trip recorded no map pass or fog upload. The new artwork shares the existing zone sheet. The old ComputeBuffer warning on quit remains. Long-term memory behavior and all possible world seeds are unverified.
