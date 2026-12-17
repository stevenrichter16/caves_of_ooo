# Craft with an ingredient

At Sill a single handful of fire clay listed two flasks. A traveler who had also found a spike had to guess that the spike held the action for a condenser. An unread recipe book could make the general recipe page empty. The question was whether the clay in hand could lead to the work without changing whose clay was spent.

## Choice

Keep direct actions. Add one **Craft with** row, using the same interactive recipe sheet. A beginner gets the possibilities for this material. A returning player can still use a familiar shortcut, and the player at capacity still has the separate box action. Recipes opened from a material do not grant any knowledge. Escape returns to the pack. The input's own recipes and work where the ingredient is a secondary payment share one list. A direct row runs its existing command. A combination recipe takes the player to the existing Forge or Brew picker to choose the other components. A reference alone can never pay for a product.

Work that needs a station requires one neighboring tile including diagonals. A station on the player's tile is skipped, even when it was first in the old search order. Damage, hauling, installation and the selected source still matter. Ordinary one-at-a-time hand assembly, hand preparation, and single brews retain their existing rules. No equipment, entity, knowledge, time or save schema was added for browsing.

## What could disprove the design

If opening a clay stack spends its neighbor, suggests a toxic plant for a recipe that forbids it, or advertises work from a different box as payment with that clay, the menu has broken its promise. The source review raised all three kinds of risk. Retain the selected stack's quote, honor forbidden reagent traits, and distinguish the separate box alternative. A damaged or hauled still must not count as a working one.

## What happened at Sill

Private Mac GameBootstrap at (40,12), using isolated branches of the earlier camp tests. Inputs used the game's normal handlers. The menu captures come from the private player. The camp kit, spike, some of the clay and the comparison quantities came from controlled fixtures. No free acquisition of these supplies is implied.

- The [item menu](01-menu.png) offered **Craft with** on the supplied six timber. The ordinary book was unread on this branch. Back on the controller returned to timber with the same six units and no turn. Opening it again and making a [rough field haft](02-hand.png) spent one timber and one action, from 4300 to 4310. Five timber stayed selected and the haft went into the pack. A fresh Continue kept the exact two entries.
- The [tonic flask](03-forge.png) needed one clay and a working forge. The player had the clay. Confirming while away from a station explained the missing forge. Same stock and tick 4290. Escape returned to the selected ingredient.
- With a bench beside the player, the menu exposed a [steam condenser](04-condenser.png) from the clay even though the ordinary command belongs to an iron spike. A mouse selection and Make spent carried clay 15341 and spike 17601, once. The western box still held clay 17602. Carried weight fell from 23 to 21 lb. The clock advanced 4330 to 4340 and nearby enemies still acted. The [result](05-pack.png) and fresh Continue both showed one condenser 17603. Returning to an empty clay search after using the last piece had hidden the result in the first playtest. The revised flow reveals it.
- A first pre-change run at tick 4330 showed Examine, the two flask actions, storage, labeling and drop. There was no way to see the rest of the recipes from that clay.

## Checks and limits

Before the fix two real item menu assertions and the same-cell forge assertion failed. A wider run then caught four regressions in how players select a garment to coat. Moving the new action below a receiver’s existing choices kept its shortcuts intact. The broader final EditMode run passed **2023** tests, including **38 CraftWith** cases, in 151.30 seconds. The opt-in saved Part contract generator was skipped. The legacy station parity checks now explicitly enforce the changed same-cell and broken-still rules. Examples include every ingredient for the eight bench recipes, second stack selection, eight directions, anvil, village oven, changed fire position, late claims, protected inputs, toxic brew rejection, and each trap cartridge. These are focused checks, not the whole game suite. Village ovens and anvils were covered in native tests. Only the listed paths were played.

A separate copy of the traveler's save passed Continue and re-save at tick 24337, with 32 pack entries. Inventory identities and quantities, equipment, HP, drams, position and recorded weapon temper effects matched. All four original file hashes were unchanged. Private Apple silicon Mac only. No public build, Intel, Deck or performance claim. No change to the separate One/All work.

The menu here is for directly carried ingredients. Repair, Tinkering and fixed-site processes retain their own completion screens and conditions. A separate carried-storage menu is the next comparison. Neither the recipe index nor the camp box hint grants access to another container. Keep the distinction between seeing a use and authorizing its payment.
