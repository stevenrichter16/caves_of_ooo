# A hinged door at the field workshop

December 17, 2026 · Private GameBootstrap player on Apple M5

## Try it

1. Choose **Craft with** on salvaged timber or knotflax cord. Under **Field supplies**, [one hinged timber door](01-recipe.png) takes two sound timber from one stack and one cord from your pack. It costs one turn and weighs 2 lb.
2. Stand beside a clear gap in eligible countryside. Press **C** toward it and choose **Set down**. Leave a clear approach on opposite sides. The door [starts open](02-open.png).
3. Press **C** toward the door to [close it](03-closed.png). Step into a shut, unbraced door to open it. Step again to cross. You can also open it from the menu.
4. [Clear the threshold](04-occupied.png) before closing. If you braced it, recover the brace first. **Manage fitting → Take up** returns the same door if you have room.

## What changed

An opening is free. A panel costs one timber but blocks walking and sight until someone moves it. A door lets me walk home with no space to carry the wall. From the far side at the same 39 lb hard limit I could open it, walk through and shut it again. I would leave a busy yard open unless I wanted to block the view or stop passage. A shut door is neither a lock nor a roof.

The test started with the prior private workshop save at tick 4320. The earlier panel run supplied timber and moved two snakes away. This run added two stone walls at (39,11) and (41,11), two cord and one field haft. The hard carry limit was set to 39 lb after retrieving the brace. The HUD also shows a separate soft limit of 240. Controls, item identities and the private save sequence are in [the receipt](receipt.txt).

| Tick | Observation |
| --- | --- |
| 4320–4340 | Craft with on the cord showed both costs. Five timber and two cord became three and one. The new door 17609 went in the gap north of the traveler. The panel was unavailable at this gap. |
| 4350–4370 | Closing hid the ground beyond. A rough field haft braced the closed door. Continue kept the brace. Bumping spent no turn. Removing it returned haft 17608. |
| 4380–4420 | At 39/39 the traveler opened, walked north twice and closed behind them. After Continue, bumping opened the door for one turn without moving. |
| 4430–4440 | Closing while standing on the threshold failed. Dropping the loose panel there, stepping south and trying to close again failed too. Both attempts said the doorway was occupied. |
| 4440–4460 | Continue retained the open door and cargo. Picking up the panel restored the clear path. Take up was unavailable at 39/39. Storing the panel and haft in the adjacent camp box freed two pounds and the original door fit. |
| 4460–4520 | Another Continue retained the carried door. The empty gap took two steps either way with no opening turn. Controller input selected north from inventory, reinstalled the same door and closed it. |

At the same position facing north, a straight targeting trace reached (40,9) through the empty open doorway and hit the door at (40,11) when closed. The closed leaf was a target, so the trace's separate solid-ground flag stayed false. A loose panel in the opening was also a target. This was a trace and sight comparison. No actual shot was fired here.

## Checks and limits

The two controls passed before the door existed. Three cases initially failed for the missing door. Later tests isolated missing crafting, an open door intercepting a shot on both ordinary and player doors, and three ways to obstruct the fitted passage. Independent review prompted the approach checks, closed-state preservation on moving, inclusion of cord in resale accounting, exact final units and rollback after a late veto. Native tests also cover both wall orders, both brace types, stale payment and ordinary door protection.

1,589 focused EditMode passes including 21 door and 23 panel cases. The opt-in contract generator was skipped. Private build succeeded with four warnings. An isolated copy of the existing traveler loaded and re-saved at tick 24337 with matching location, HP, drams, gear, carried identities and counts, and the tempered sword's effects. All four original save files matched their recorded hashes. No public build, Intel run, full regression or performance claim.

Review found a follow-up. A braced door initially shows Examine and Everything here. Select the haft under Everything here to remove it. The bump hint should point to the brace. A complete perimeter, roof, light, damage, security, visitor permissions, larger kits and cross-zone returns remain open. No automatic shelter benefit or porter service was awarded.
