# The abandoned Peat Works

This is the first Unity area using the raised banks and dusk lighting from the [peat bank studies](../../../ArtSource/PeatBankStudies/README.md). The Peat Works already has rectangular cuts, two stone sheds, boards, reeds and dead timber. I kept the existing layout and chose hanging moss and shelf fungi for the dead trees. The roots still identify the one cell that blocks movement. The taller profile is visual. It adds no climb, collision or attack rule.

## Playing it

Use the flat pixel renderer in the Sodden Peat Works, Overworld.17.7.0. Daylight brings out the ochre peat layers. Dusk and Dark share a cooler palette, with points of light in the reeds and warm light on the ground. The switch uses the existing world clock. The lights on the reeds are decorative and never reveal terrain. The whole area still uses the game's usual sight, targeting and fog.

The captures here come directly from a 1440 × 900 macOS Unity player, with its HUD. The test player has its own save and preferences. I continued a copy of a version 8 playtest save in world 65 at tick 5180. The traveler starts at (41,3) with 22 HP. The test driver queued key presses through the Input System. No terrain, actors, inventory, fog or time were set up by the driver for these shots.

| View | What happened |
| --- | --- |
| [Day](day.png) and [dusk](dusk.png) | I walked southwest past the western pool and back to (37,6). Then I followed the boards south to the peat bank and returned. The two images show the same cell and zoom on either side of the change in daylight. |
| [Night fight](fight.png) and [dawn](dawn.png) | I walked through the gap between the cuts at x=40 and headed east. The resident maw-toad came to (63,22). The dagger did 10 and the bite did 12 at tick 5990. On the next turn I used Shank east for 5. A further bite did 6, Rejoinder finished the toad for 7, and bleeding cost another 2. Dawn came at tick 6000 with the traveler at 2 of 41 HP. |
| [Before](before.png) and [after](after.png) | A separate approach from the north. I walked from the same original save to (67,17) at tick 5480 in both builds. The fight took different rolls. The visible shore, trees, traveler and toad occupy the same cells. The black wedge is blocked sight. |
| [After the fight](reeds.png) and [after Continue](continue.png) | The traveler killed the toad for 42 XP and saved at (69,19), tick 5540. I quit and started a fresh player with that test save. Position, time, 20 HP and 157 XP persisted. The dead toad did not respawn. |
| [Behind the branches](branches.png) | From (69,17) I used C east and Examine. It identified a dead tree with 12/12 structure and the hatchet requirement. I walked northeast to stand directly behind the crown. |

## Implementation

The regular Sodden catalog selects the visible owner, ground, contents and connection masks first. Only this location in a current, admitted world receives the new art. A single point-filtered sheet holds both palettes in 16 × 24 cells. Pool interiors can ripple. Spent mire stays distinct, and unknown coatings, hazards, fallen items and remembered cells retain their existing presentation rules.

Each tree uses up to six pieces on the ground decoration and foreground layers. Overhanging pieces yield to existing details and recede behind an occupant. The renderer checks the eight neighbors it already invalidates for changed shores. A short-lived cache stores the type and strength of a visible source for one rendering pass. No entity references, simulation components, saved fields or game random draws are added.

## Verification and limits

- Unity 6000.3.4f1 on macOS 26.0, Apple M5. The isolated Mac player built with zero errors and four warnings. The player's normal app and save were left alone.
- The initial rendering test run had ten failures and the out-of-area control passed. The next checks caught missing lamp spill, then the incorrect full-strength glow on a traveler whose light has intensity 0.4. The final 14 area tests passed. The board and branch visibility checks were also run against the working implementation.
- The wider rendering run included the Sodden, fallback art, moving actors, shadows and tree contact. Of 550 cases, 546 passed, zero failed, one was skipped and three were inconclusive. All four exceptions were allocation checks where the runtime failed to detect a known allocation. No zero-allocation claim.
- In a 66.8-second run through both banks and combat, the environment renderer recorded 82 passes, 81 full, averaging 34.90 ms with a maximum of 43.64 ms. With Unity tests running concurrently a separate 64.9-second run had a 305.74 ms spike. These are timings for the whole environment pass on redraw, not frame times or the isolated cost of the new art. The player build supplied no usable profiler samples for that marker, so these figures use the renderer's own timer.
- The pools follow the original straight excavation cuts. Both palette changes are discrete. The existing HUD, actor art and darkness outside sight remain. Evaluate redraw cost and more irregular, natural shorelines before extending this treatment to other zones.
