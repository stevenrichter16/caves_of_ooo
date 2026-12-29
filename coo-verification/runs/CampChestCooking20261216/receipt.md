# Cooking from camp storage

**Confirmed gap on c573dbb29, December 16.** The game only offered carried food. The first change still needs implementation. Keep the ordinary pack action and make the source and destination of each stored choice clear before spending a turn.

## Reproduce

A private Mac GameBootstrap run in clone4 used an earned SillHearthField20261127/archives/LitOwnedHearth save copy. The player owned the lit hearth and carried one sheaf. The test driver supplied a camp box and two lake perch. The traveler installed the box, stored food, retrieved it and cooked using game controls. The full-pack branch alone set the weight limit to the current load. The settlement attempt at Sumphold respected its placement restriction. No real player slot was used. The four production save files matched their earlier SHA-256 values afterward.

Stand at (40,12) in Overworld.12.9.0. C then A opens the box west at (39,12), ID 17597. C then D opens the hearth tile east at (41,12), ID 9886. Both are directly beside the traveler. The tile also has a sari-snake, so check the combined menu and the hearth itself. On this run the same lit hearth had 8 water shown for putting it out across all three cases at tick 4290.

| Private save folder | What the traveler saw |
| --- | --- |
| placed | Two fish and one sheaf carried. Cook offered lake perch x2 and emberwheat sheaf x1. See carried/choices.labels.txt. |
| stocked | Fish stored. The only Cook action was for the sheaf. See hearth/two-in-chest.png and hearth/fire-after-storing.png. |
| all-stored | Both foods stored. Cook disappeared from the pile and the hearth. Check only/all-food-in-chest.png and only/hearth-actions.png. Opening the box or Manage box offered no cooking either. |
| split-fish | Take one at the box. Cook now offered only the carried fish alongside the sheaf. One raw fish stayed in the box. See hearth/fish-after-taking-one.png. |
| cooked-control | After cooking that one, fresh Continue at tick 4310 kept one roasted perch in the pack and one raw in the box. The last entries of hearth/pantry.txt and retained/pantry.txt matched. |
| stocked with pantry full | 20/20 lb. Cook offered only the carried sheaf. Enter on stored fish said Weight limit exceeded. Both fish stayed stored and the tick remained 4290. See packed/packed-box.png and packed/denied.labels.txt. |

Reuse the archived folders and steps.py with fresh run names. A clean private player must include the kit/pantry driver from PlayHarnessKeyDriver.cs. Preserve the other workspace's unpublished One/All work. Use the review and question.txt as starting points. Check current source before editing.

## First target

Offer a choice such as “Cook 1 of 2 lake perch from the west camp box. Put the roasted perch back in that box.” Keep the pack option separate. A full pack should work when there is room for the result in the box. Test a full chest exchanging a last unit, a partial stack that needs a separate output slot, duplicate names, moved or inaccessible stock, reservations, lost heat, cancellation, borrowed goods and Continue. No temporary pickup. Verify quantities, named locations, time, sound, lesson credit and failure recovery. Check all eligible foods and fire sources. Keep the stored-vessel, return-to-storage and ingredient discovery checks queued.

Independent design review suggested checking MaterialProcessStock.Resolve for installed owned stock, StationsBeside for visible heat, MaterialProcessPayment.Spend and InventoryUnitOutputReceipt for exact rollback. Verify those contracts in current source before relying on them. The pack-only path currently assumes pack custody. Coverage of the new behavior and other camp actions remains open.
