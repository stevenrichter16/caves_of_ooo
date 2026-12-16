# Where did the dagger land?

The traveler sees a scrabbler in the next square at Gleaners. Is there a dagger worth spending another turn to pick up, or is the scrabbler still holding it?

The previous action announced a drop even when the target moved out of reach or the dagger had already gone elsewhere. Following the new position could put the item beyond reach. Forcing the original drop could also undo a valid transfer. The game now checks the same contact and item before it commits. A lost contact gives the player another choice immediately. A genuine transfer stands. Only a successful Disarm announces a drop, spends the turn and starts the cooldown.

## What the player saw

![Before the fix, a displaced scrabbler appeared to put down the dagger. The log reported a successful Disarm.](1-before.png)

![The same test now reports an interruption. The scrabbler kept its dagger.](2-interrupted.png)

![After Continue, the traveler picks up the dagger that the test moved underfoot.](3-underfoot.png)

![Without an interruption, a single dagger falls at the scrabbler’s feet.](4-ordinary.png)

![After Continue, the adjacent pickup offers the fallen dagger.](5-adjacent.png)

## Matched play

The private Mac player loaded the same learned checkpoint in Gleaners’ yard. As in the previous check, we supplied a cudgel and two skill points and bought the skills through Skills. The traveler at (62,16) had 40 HP and a dagger in the pack. The scrabbler at (63,16) had 9 HP and a different dagger in hand. We used 7, then east, and opened the log. Escape provided the cancellation comparison.

A temporary test listener moved the scrabbler or the dagger during the equipment event. We found no ordinary resident with this exact reaction. These are controlled interruptions using the real action. The listener was removed before saving. In the ordinary comparison the scrabbler stayed put and hit back with a claw for 5 damage.

| During the attempt | Before | After |
| --- | --- | --- |
| The scrabbler moves east | The dagger lands at (64,16) and the skill reports success. | The scrabbler stays at (64,16) with its dagger still equipped. The traveler can aim again after Continue. |
| The dagger moves to the traveler’s feet | The skill takes it back to (63,16). | It stays at (62,16). Continue, then G, picks it up underfoot. |
| Ordinary Disarm | See the earlier ordinary drop comparison in [the Disarm check](../CombatDisarm20261216/README.md). | The dagger lands at (63,16). After Continue, C, east, Take item and Enter collect it. |

Both old interruptions went from tick 497 to 507 with cooldown 49. Both corrected interruptions stayed at 497 with no cooldown and no success event. Escape also kept the initial state. The ordinary drop advanced to 507, started recovery and announced one success. Both pickups spent one turn and merged the item into the existing dagger stack. In the underfoot test, the independent listener put the dagger there. The scrabbler struck for 4 and bleeding cost another 2 HP during pickup. The adjacent pickup exposed the traveler to a 6 HP claw hit. Those rolls can vary. Five fresh Continue checks covered the displaced target, both ground locations and both pickups. Each pickup left two daggers in the pack and none on the ground.

## Verification and limits

- Twelve tests first failed with nine passing controls. A later failing case showed that an item absorbed into another stack could be put back into a hand with zero quantity. That case now leaves two units in the receiving stack and no empty item on the body.
- Native checks cover all 37 hand-equippable melee definitions in the test selection with the player body as the target, both on interruption and on success. Other cases cover a changed owner, either participant moving, a replaced item, changed hands, ground refusal, ordinary drops and correct restoration of the equipment bonus. The private play comparison used one scrabbler holding a dagger, a second dagger in the pack and keyboard input.
- A wider selection had 3,258 passes, six failures and one opt-in skip. All six failures reproduced at the same assertions on unchanged 9288fa630 and on the new runtime. Two partial salt tests paired a capacity of 3 with 99. They now use matching limits after setup, alongside the existing test that refuses mismatched limits. Four other cases assume an item is still reserved when a split is announced. The announcement runs after commit. Separate unpublished work in that test file was left alone. Those four failures remain open on main.
- The final focused selection, including both salt capacities and excluding the separate split tests, had 1,266 passes and one opt-in skip. This is a targeted run. Full regression, other controllers and Intel execution remain separate.
- A separate copy of the traveler’s save retained tick 24337, HP, zone, position, currency, 32 carried entries, worn equipment and tracked temper effects through Continue and re-save. Four original file hashes matched. No save format changed.
- Independent design, source and recorded gameplay reviews found no blocking issue with these cases. The key comparison is whether the next pickup agrees with the log after returning. Check both the real destination and the remaining quantity before restoring an item. The original ID alone can outlive its last unit.
