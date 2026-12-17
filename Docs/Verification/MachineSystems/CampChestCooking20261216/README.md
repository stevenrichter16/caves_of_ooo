# Supper from a nearby camp box

December 16, 2026 · Private Mac player · Sill field camp

**Can I cook one fish with a full pack and leave dinner where the fish was stored?** The traveler at (40,12) can reach the installed box to the west and the lit hearth to the east at the same time. The two fixtures are two cells apart. This makes the traveler's reach the useful rule.

## What changed

Previously, putting two perch in the box left only the carried emberwheat sheaf under Cook. Storing the sheaf too made Cook disappear, even on the hearth itself. Taking one fish out brought it back. At 20/20 lb the box refused pickup. Making room just to cook dinner meant unloading other supplies.

The player can now select food from either the box or the heat source. One action cooks one stored portion and returns it to the same box. The pack keeps its existing stack action. When both have suitable food, Cook lists each source separately. A loaded traveler should choose the box. Someone leaving camp with supplies already in hand can still cook the carried stack in one action. A third option, pooling nearby food automatically, would risk using someone's provisions for tomorrow.

Repeated play exposed two problems. The box action could hide under a heading for carried items. It now appears next to Open. Two fires offered two apparently identical choices from a box. Each choice now names the station and direction. The second portion initially used a separate slot. Cooking now combines compatible portions, even in a full box. One remaining raw portion can give up its slot. Splitting a larger raw stack needs a free slot or a matching stack with room.

## What the game checked

The box must be the traveler's visible, installed camp box. The stored food must be directly inside it, reachable and free to use. Locked, damaged, handed-over, borrowed, reserved, claimed and conflicting stock stays out of the choices. The existing cooking rules decide which fires, coals, hearths, working ovens and burning scenery provide usable heat. The selected box, food, quantity, recipe, labels and exact station are checked again. A moved box or extinguished fire cannot silently redirect payment. No intermediate pickup, new inventory or save format.

The stored output uses the existing single-unit return and undo rules. Only the chosen, compatible cooked stack may receive a merge. A listener moving an uncommitted serving used to be able to merge it into a second box before a veto. Two counterexamples showed 3 servings there instead of 2. Protecting the original recipient through commit keeps that unit identifiable during rollback.

## Actual play

A private GameBootstrap run used a copy of the previously earned lit camp hearth and carried sheaf in Overworld.12.9.0. The test harness supplied one camp box and two raw perch. The traveler placed the box and stored the food normally. The full-pack branch set maximum weight equal to the current load. The box belonged to the traveler. No town permissions were bypassed. The first attempt in protected Sumphold did not permit placement.

| Observation | Evidence |
| --- | --- |
| The hearth shares a tile with a sari-snake. Its Cook menu named the west box, east hearth, one of two fish and the cooked destination. Escape and Back kept the exact tick, quantities and cargo. | [First choice](01-cook.png) |
| With 20/20 lb carried, a virtual controller confirmation changed tick 4290 to 4300. The west box retained the same raw stack at one and gained one roasted perch. The pack was identical. A snake landed a hit that turn. The red weight line describes taking the fish out. | [Box after cooking](02-contents.png) |
| Fresh Continue retained both fish, the full pack and the injury. From the box, a pointer click on Cook spent one more turn and used the remaining raw perch. | [From the box](03-repeat.png) |
| Another fresh Continue kept a single stack of two roasted perch with the first cooked identity at tick 4310. | [Stack after Continue](04-reloaded.png) |
| In the comparison at 21/150 lb, one carried and one stored raw fish had separate rows. Selecting the carried one cooked into the pack, leaving the boxed fish alone. | [Same food in two places](05-compare.png) |

With **all** the food stored, the traveler moved south to (40,13), opened the hearth diagonally, inspected details and backed out to the same choice. Enter toasted the sheaf into the northwest box and left both raw fish in place. The former two-action path of taking one and then cooking it still works for the traveler who wants to carry dinner.

## Verification and limits

The first 30 new tests failed on the missing actions. Further counterexamples covered the hidden chest action, matching food in a full box, reservations and rollback. The final focused run passed 886 tests in 95.85 seconds with one opt-in contract generator skipped. All 51 new cases passed. They cover seven authored foods, ordinary and finite campfires, hearth, coals, village oven, burning cart, mixed stock, multiple fires, stale selections, capacity, loss of heat, admission and interruption. Independent source and gameplay review informed the menu and rollback fixes.

Private Apple M5 player built with Unity 6000.3.4f1, zero errors and four warnings. Virtual keyboard, mouse and controller events drove the actual game. No physical controller, Intel, public Mac rebuild, full regression or frame-time measurement. The private player logged a graphics buffer disposal warning on shutdown. A separate copy of the live traveler continued at tick 24337 with 11/43 HP, 32 inventory entries, equipment and temper effects intact. All four original save files matched their prior hashes. The open workspace's unrelated cooking quantity edits were excluded from the build, tests and commit.

This work covers direct contents of an installed personal camp box and returns one portion there. The player cannot choose a different output box in this action. It does not grant pantry access to other people's containers. The next check used an earned water flask and one supplied empty flask. The same 12 water could transfer while carried, but placing the donor in this box removed the transfer option. That is a separate open issue.

The private checkpoints, command logs and reports are in `~/coo-verification/runs/CampChestCooking20261216`. See `receipt.md` for the earlier control, `camp-report.txt` and the five `camp-final*` runs for play, `kitchen.xml` for tests, and `next-water.md` for the next comparison.
