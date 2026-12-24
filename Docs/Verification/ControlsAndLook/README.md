# Controls and Look · native walkthrough

[Change notes and controls coverage](../../Controls-and-Look.md#controls-coverage) · [Test counts, native states and pixel comparisons](results.json)

These PNGs come from a single new Classic game in an isolated macOS standalone player. Open any image at its original size. The main sequence is 1280 × 800. The final series is 1024 × 640. A private test component queued keyboard and gamepad state on Unity's Input System and read the resulting state. It captured the rendered frames directly. No desktop input, external agent or manual screenshot annotations were used.

## First contact

[First playable screen](01-opening.png) · [F1](guide-01.png) · [Directions and Look](guide-02.png) · [Actions and pickup](guide-03.png) · [Return to Controls in Pause](02-pause-return.png)

The fresh opening precedes all test placements. For the following comparisons the test component placed ordinary blueprint objects beside the same character. It supplied the chest with one dagger and left the terrain underneath. Notice the small guide above the hotbar. In the menus, the footer distinguishes returning to Look from returning to play.

## The same chest east of the player

| Start | Choose a tile | Action menu | Select Open with Enter |
|---|---|---|---|
| [Chest in Focus](03-chest.png) | [C then Z then C again](04-chest-C.png) | [Then D](05-chest-C-D.png) | [One dagger](06-open-C-D.png) |
| [Same chest](03-chest.png) | [C](04-chest-C.png) | [Then Right](07-chest-C-Right.png) | [One dagger](08-open-C-Right.png) |
| [Same chest](03-chest.png) | [L then Right](09-chest-L-Right.png) | [Then Enter](10-chest-L-Enter.png) | [One dagger](11-open-L-Enter.png) |

The player remained at (40, 12) on tick 10 with 1,000 energy. All three menus selected Open and offered the same keys. HP stayed at 14 and the item remained in the chest after inspecting the contents. The extra “everything here” row leads to the other occupants of the cell. No loot was taken in these three sequences.

[The same chest moves while C is pending](11a-moved.png). The old name and east suggestion disappear without selecting the new location.

## Other subjects and returning

| Target | Quick interaction | Look |
|---|---|---|
| Villager | [C](12-NPC-C.png) then [D](13-NPC-C-D.png) | [L then Right](14-NPC-L.png) then [Enter](15-NPC-L-Enter.png) then [Esc](16-back-to-Look.png) |
| [Mendleaf plant](17-plant.png) | [C](18-plant-C.png) then [Right](19-plant-C-Right.png) | [L then Right](20-plant-L.png) then [Enter](21-plant-L-Enter.png) |
| Own tile | [C](22-underfoot.png) then [Period](23-underfoot-C.png) | [L then Enter](24-underfoot-L.png) then [open a group](24a-group.png) then [Esc to its parent](24b-parent.png) |

The villager has no special suggested bearing. The generic direction prompt remains available. Chat and Harvest appear on the corresponding action rows. Neither option was executed.

[Southwest suggestion](25-southwest.png) · [B selects southwest](26-southwest-menu.png) · [Distant visible chest](27-distance.png)

## Other context changes

[Thoughts](28-thoughts.png) · [Factions](29-factions.png) · [Learn](30-learn.png) · [Pickup](31a-pickup.png) · [F1 in pickup](31b-loot-details.png) · [Slash in Inventory](31-search.png) · [F1 in Inventory](32-details.png)

[Keyboard with idle controller](33-idle-pad.png) · [LT + Menu](34-controller.png) · [RB to turn the page](35-controller-page.png) · [Right stick Look](35a-pad-Look.png) · [A for actions](35b-pad-menu.png)

## Smaller viewport in rain

[Help at 1024 × 640](36-small-guide.png) · [Long target in Focus](37-small-long.png) · [Direction prompt](38-small-C.png) · [Look](39-small-look.png) · [Action menu](40-small-menu.png) · [After cancel](41-cancelled.png)

For this final stress case the test assigned a long display name and advanced the disposable clock to a rain window. It left the weather renderer and the controls unchanged.

## All 17 reference pages

The guide keeps its order until closed. These images follow keyboard order. Controller access starts with the last three topics and continues through the keyboard pages.

1. [Keyboard and two ways to interact](guide-01.png)
2. [Directions and Look](guide-02.png)
3. [Actions and pickup](guide-03.png)
4. [Combat and targeting](guide-04.png)
5. [Skills and abilities](guide-05.png)
6. [Inventory and equipment](guide-06.png)
7. [Tools and crafting](guide-07.png)
8. [Slots, outfits and labels](guide-08.png)
9. [Dialogue and trade](guide-09.png)
10. [Deals and plans](guide-10.png)
11. [Quests, travel and records](guide-11.png)
12. [Messages, menus and saves](guide-12.png)
13. [Starting and display](guide-13.png)
14. [Mouse controls](guide-14.png)
15. [Controller essentials](guide-15.png)
16. [Controller movement and combat](guide-16.png)
17. [Controller menus and abilities](guide-17.png)
