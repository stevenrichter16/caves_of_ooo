# Completing a quench in a long forge menu

A traveler had already picked a short sword and an electrified, poison and wet tonic. Both checked rows were visible, but the old Craft button fell below the first twelve rows. The old keyboard shortcut still worked. The question was whether a player who did not know that shortcut could see what would finish the job while browsing ingredients.

The forge now reserves the last visible row for its single completion button. With this pair selected it reads **Quench short sword**. Left focuses it without spending anything. Enter confirms. The action can also be clicked, reached with ordinary navigation, or triggered with C. The focus returns to the exact ingredient after changing a pick. Other world menus continue to use all twelve rows. Keeping a fixed button preserves the ingredient order and leaves the current scroll position visible.

## On a copy of the traveler’s save

The private Mac loaded the backed-up level 4 traveler at turn 12,797 with 43 HP and 496 drams. Four ordinary steps brought the traveler beside the original forge. The 18-row C menu initially showed eleven choices and the finish button. Picking the original tonic and sword changed the button label. Scrolling to choices 4–14 kept it visible. Left focused it at the same scroll position. Enter used the tonic once on the original sword. After a save and a fresh Continue, the same sword had one temper and the Electrified, Poison and Wet effects. HP and drams matched the arrival. No items or travel were supplied. The player's on-disk backup and game remained separate from the playtest.

[Picked materials](picked.png) · [Finish button after scrolling](focus.png)

The private player received keyboard events through Unity's Input System. Physical controller input, mouse clicks and combat effects were outside this run. Review checked both renderers and their pointer mapping against the same visible row indices. Three native cases failed before the fix. All 229 final native checks passed, including tests for ordinary menus, forge operations and field rigs. The save format and quench costs are unchanged. Local test XML, the exact input sequence and the private save comparison are held in the matching verification run.
