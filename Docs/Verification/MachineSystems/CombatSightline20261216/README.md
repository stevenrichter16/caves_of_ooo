# Who else is in the splash?

From Morrowfast the traveler can aim a healing tonic southeast at the soaked sari-snake. Its neighbor to the south has only 4/14 HP. Will this help the injured snake too? Can the traveler see that risk and choose to drink, move the landing point or cancel?

## The misleading detail

“Direct targets only” was meant to describe a lack of persistent ground residue. In the old player, the same preview preceded a throw that healed the other snake for 10 and the traveler for 22. The log counted three targets. The colored squares were already right. Near a shrine, the old preview named Parrit Westcloth if he intercepted a throw but left him out when the traveler aimed at the adjacent shrine.

Keep the existing aiming controls. A second confirmation would charge attention on every throw. Coloring more squares would still make it hard to identify two identical creatures. Keep the first contact separate, show the thrower and visible neighboring creatures in the predicted area, and explicitly distinguish possible exposure from a guaranteed effect. If the cursor picks the actual contact, avoid repeating a long name from the header. Keep the full ground rules in Examine.

A first-time visitor can see why a neutral merchant is relevant. An experienced traveler can still choose a ground landing or use the Focused Splash skill. Someone with one bottle can back out without using it. The design would fail if the list gave away hidden occupants, named the same large creature twice, promised an HP change or pushed the cancel control off the screen.

## What changed during play

The first edit fixed the list but crowded the 11-row sidebar when aiming directly at Parrit. The revised text puts the friendly or neutral warning beside the relevant name and keeps the ground summary short. Three layout tests pin a name of this length with healing, water and frost. Other unusually long names, dense groups and combinations of many effects can still exceed the space. At most three additional creatures are named, with the traveler first if exposed. The remainder counts only other visible creatures.

## Six committed throws

Each row used an independent copy of an earned encounter and the private Mac player with ordinary GameBootstrap keyboard input. Morrowfast began at tick 3610, (59,9), bleeding at 18/44 HP with two healing tonics. The shrine began at 3250, (18,7), full HP, one tonic and a separate filled flask. No bodies, materials or effects were injected.

| Aim | Preview | Result |
| --- | --- | --- |
| Soaked snake southeast | Contact on the selected body. Traveler and snake at (59,10) also exposed. | Three reached. Snake healed 10, traveler healed 15. One point of bleeding left 32/44. Fresh Continue matched. |
| Ground under that same snake | First contact switched to the southern snake at (59,10). | Three reached. Snake healed 10 and traveler healed 18. |
| Two squares west, past the catch well | Contact at the well. Burst back at the traveler’s feet. | Three reached. Traveler healed 19 and snake healed 10. |
| Two squares north, open path | Open ground with neither traveler nor snakes listed. | No direct effect. Combat still advanced. |
| Ground beyond Parrit | Parrit was the first contact. Traveler in splash. | Two reached. Fresh Continue matched. |
| Shrine northeast | Shrine selected. Parrit and the traveler both in splash. | Two reached. Both were already at full HP. |

Every confirmed throw cost one tonic and one action (10 ticks). No extra flask appeared. The two town throws kept the separate flask. A count of two does not establish a heal, a specific reaction or a change of reputation. First contact is the prediction in the player's preview. The health, log and resulting stock corroborate the area without independently identifying which of two overlapping splash centers resolved.

Both keyboard Escape and simulated gamepad B returned to the item menu with 18/44 HP, both tonics and tick 3610. The D-pad moved between bodies and Y changed to ground. Selecting unseen ground beyond cover named the visible obstruction without identifying any hidden occupant.

![Before the fix, a broad throw claimed it would reach direct targets only.](1-east.png)
![Aiming southeast now shows the traveler and the other snake at [59,10].](2-body.png)
![A snake heals 10 HP and the traveler heals 15. The tonic reaches three targets.](3-result.png)
![The shrine is selected and Parrit is a possible bystander.](4-beside.png)
![Moving one square past Parrit makes him first contact in the preview.](5-behind.png)

## Scope

Five expected failures and 68 controls on the old behavior. Three more layout tests initially reproduced the missing cancel hint. The first diagonal bystander test struck the merchant before reaching the selected square. That case now checks interception, then moves underfoot to check the same merchant as a bystander.

The final run passed 408 focused EditMode cases. One enumerated all 27 stock blueprints with a throwable treatment payload plus a mixed brew, at broad and focused settings. Checks included fresh and stale visibility, concealed cover, sealed corners, an unrendered bystander, repeated names, an actor spanning multiple squares, overflow, ground policy and an ordinary item. Existing item payment, targeting, cursor, effect, controller, rendering and grenade checks ran in the same batch. Gas drift, secondary terrain reactions, immunity and successful healing are not implied by a splash preview.

The private Mac build completed with four warnings. On a separate isolated traveler copy, Continue and resave retained tick 24337, 11/43 HP, 705 drams, 32 pack entries and the checked equipment effects. All four protected file hashes matched. The public package was unchanged. No physical gamepad, mouse play, performance benchmark or full regression here. Independent source and recorded gameplay checks covered the disclosure rules and the revised layout.

A useful rule for later combat readers is to name who can be affected before listing what stays on the floor.
