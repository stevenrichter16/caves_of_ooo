# Who set off the trap east of North Works?

The traveler stands at (40,12). A frost lichen trap is armed over one unit of water to the east. There are two sari-snakes. Can you tell which one hit the trap and whether it was the ice or a bite that cost you health?

## What was wrong

Walking south let a snake reach the trap. The log said a sari-snake froze before it reported the trap. The line used the same name for both snakes and gave no direction. In a controlled Undertow replay, the snake even slid to another square. Naming it from its final location would point at the wrong tile. Separate tests showed an unseen creature could give away its name by slipping or springing a trap.

## What changed

The report uses the load visible on the device and the point of contact. A nearby namesake adds a compass direction. The trap is spent before the message goes out, and the message precedes the ground reaction. Slips use the same rule at the foot that slipped. A visible trap can fire without naming an unseen entrant. An unseen device under the player gives only a generic warning.

The log reports what fired. An empty patch might have nothing to ignite or freeze. Damage, resistance, movement, ice duration and the chance of slipping keep their existing rules. The trap remains a real one-use device. No extra question or turn was added.

## Comparison

The earned seed 65 save starts at 3820 with 29/43 HP. It carries forward the [earlier field trip](../FrostSpringTrap20261127/README.md). The ordinary branches used this save unchanged. Only the isolated Undertow controls moved the second snake one square south from (42,11) to (42,12) and granted the spell in slot 3. All decisions after setup used the private player’s controls. The rolls can differ across runs.


| Action | What happened |
| --- | --- |
| Walk south from the original save | Both snakes pursued. The northeast one stepped into the water and froze. At 3830 it still had 14/14 HP. The traveler had 29/43 HP. |
| Cancel Undertow, then cast east | Cancellation left 3820 and a ready skill. The cast pulled the eastern snake onto (41,12). It froze there with 12/14 HP. The northern snake missed and Rejoinder hit it separately. |
| Cast north from the same controlled start | The northern snake was already adjacent. It lost two HP and stayed put. The eastern snake later walked into the trap on its own, froze and slipped to (42,11). The message points east, where it triggered the trap. |
| Walk onto the trap | The traveler set it off and lost the next action to freezing. The clock reached 3840. In one branch a slide carried the traveler one square farther east. |

The four reloads kept positions, health, the frozen subject, three turns of ice, the spent trap state, and the spell cooldown where applicable. Each resave kept the original puddle (19787) with one water and flask (9873) with eleven. The spent trap (19788) stayed gone. Two further waits after the south step and the successful pull reduced the ice to two turns, then one, without a second trigger. Enemy attacks continued during those turns.

The north control made the distinction useful. A trap can still go off when a spell moves nobody. A player can also step away and let a pursuer walk into it without casting at all.

![Before the fix, freezing came first and the log named neither direction.](1-cast.png)
![After the player walks south, the northeast snake steps into the trap.](2-outcome.png)
![A controlled eastward cast brings the eastern snake into the trap.](3-outcome.png)
![An adjacent target cannot move closer. The second snake triggers the trap and slips away.](4-outcome.png)
![After Continue, F2 shows the trap, freezing, the slip and the missed action in order.](5-slip.png)

## Checks and limits

All 19 initially failing tests passed. Two overlapping runs passed 555/555 and 259/259. The latter added two checks, one for a hidden device under the traveler and one that reads every shipped slippery liquid definition. Ice, gel, oil and pebble-sundew dew all moved a large creature on a low roll even when the contacting foot was in the dark. Only visible contact produced a slip message.

Checks cover fire moss, frost lichen and spark root, movement and forced contact, a blocked pull that left the trap armed, a second pass over a spent trap, reentry from a log observer, hidden devices and entrants, and a large body touching a trap away from its center. The other loads and the controlled low rolls were exercised in tests. Only frost lichen over water was played here. Other trap families have independent messages.

Playing the self step also caught “You slips on the ice!” The shared player wording now handles “slips” as “slip.” The extra test failed before that change. The final 224/224 run included all 20 former failures. Across the three passing selections there are 605 distinct test names. The totals overlap and the earlier selections predate the one-word grammar correction.

Private Apple silicon player, Unity 6000.3.4f1, four existing build warnings. No public package, physical controller, Intel or Deck test or whole-runtime regression. Local evidence is in ~/coo-verification/runs/CombatLanding20261216.

The final private Mac replay produced “You slip on the ice!” on the first self step. The traveler finished at (42,12) with 21/43 HP after two separate bites for one and seven damage. A fresh Continue retained that position, damage and ice. F2 showed the earlier lines after they had scrolled off the sidebar. The final build also replayed Undertow with keyboard controls and simulated stick and button input after selecting slot 3 on the keyboard. Independent source and recorded play reviews found no blocker. A separate copy of the original traveler’s save continued at tick 24337 with 11/43 HP, 32 carried records and the three existing effects on the short sword. The four protected save hashes still match.

While aiming Undertow, Focus showed only the traveler and grass. The hotbar supplied the range but gave no way to compare the snake already beside you with the one far enough away to pull. This is the next question.
