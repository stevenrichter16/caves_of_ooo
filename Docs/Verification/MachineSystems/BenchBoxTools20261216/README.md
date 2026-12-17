# Leave a finished tool in the camp box

December 16, 2026 · Sill field camp · Private Mac player

I want to leave a condenser at camp for the next trip. Why should I have to make room in my pack when the ingredients and the finished tool can stay here?

## Choosing where to put the result

Stand by your own camp box and a suitable workbench. Press **C** toward the box and highlight the tool. Use **Left** or **Right** to choose **Pack** or **Camp box**. Check the ingredients and destination, then confirm. The tool takes one turn to make.

The first choice is Pack when the tool fits. A traveler heading out can keep using the same action. A returning visitor can leave a tool with the supplies. If the pack is full, Camp box comes first when it can accept the result. The preview gives a new player the cost and destination without opening a second menu. A blocked choice explains how to make space. No automatic overflow sends the result somewhere else.

## Matched play at Sill

The traveler stood at (40,12), beside a lit hearth to the east, a box to the west and a bench to the south. The private setup supplied a bench kit, one spike and one extra fire clay, in addition to the earlier box, fish and second flask. The player installed the bench and stored the spike and both pieces of clay using ordinary actions. One clay had been gathered in play.

On b0751ebce the same action made a 2 lb condenser when the traveler had room. The destination was clipped in the list. At a controlled 19/19 lb, confirming produced a generic refusal and left the ingredients untouched. There was no option to return the tool to the box.

| Check | Observed outcome |
| --- | --- |
| [Full pack](01-at-limit.png) | Camp box came first. The preview listed one iron spike, one fire clay and one turn. |
| [Check Pack](02-weight.png) | Switching to Pack showed the 2 lb requirement. Cancelling with the controller left the traveler and supplies unchanged at tick 4300. |
| [Continue and open the box](03-stored.png) | After reopening the menu and confirming Camp box, the action finished at 4310. A fresh process showed the same condenser, one remaining clay, both fish and the stored flask. The pack stayed at 19/19 lb. |
| [Take it along](04-departure.png) | With room at 19/150 lb, Pack came first. Enter put the condenser in the pack and carried weight rose to 21/150 lb. |
| [Leave it for later](05-return.png) | From the same 19/150 lb save, Right and Enter left the tool in the box instead. The pack stayed at 19/150 lb. |

The two normal-weight runs are the important comparison. Choosing where to leave equipment matters even before reaching the weight limit. If players routinely miss the arrows or leave with the wrong destination selected, revisit the control. Keep both outcomes visible in the same place for future destination choices.

## Rules and limits

Eight single-tool recipes cover a hand pump, hand sieve, cargo sled, two ways to make hand bellows, hearth nozzle, discharge rod and steam condenser. The source and destination share the same accessible personal camp box. The choice checks real slots freed by spending whole stacks, live weight, permissions, the label, station and exact ingredients. A changed choice cannot silently switch containers. The tool enters storage only after the transaction checks pass. An interruption retracts that exact result before returning the inputs. A refund can restore a detached ingredient already listed once in its original box without inserting a second copy. Normal delivery still requires actual ownership.

This covers cold work from a box. Recipes with several outputs, stackable results and arbitrary destination containers need separate checks. The two pieces of fire clay at Sill did not combine for the two-clay nozzle. Confirm their origin and compatibility before counting them together. No save format changed.

## Verification

A further attempt to confirm the disabled Pack choice left the menu open on the weight explanation at 4300 with the same stock. A second fresh Continue, this time for the carried result, retained the same condenser in the 21/150 lb pack. Both fresh loads matched the saved item identities, counts, holders, position and tick. The red weight line in the stored screenshot concerns taking the highlighted fish out. The successful crafting turn let nearby snakes act. In the full-pack branch the traveler went from 28 to 23 HP and was still bleeding on return.

The first 19 new tests failed on the previous behavior. Independent review led to six more, including four failures covering late weight changes, misleading blocked choices and relisted ingredients. Two refund checks still failed in the wider suite. Returning an ingredient already listed in the box required a separate test for a detached item. The final run passed all 25 new cases within **974 focused passes** in 42.12 seconds. The opt-in saved contract generator was skipped. Tests covered all eight recipes, partial stacks, borrowed ingredients, reservations, lost access, interrupted settlement and replay. Single-tool gameplay used the steam condenser.

Independent design, source and recorded play review completed. The blocked confirmation and carried reload were supplemental checks. The driver first counted keyboard shortcuts after a controller input hid them. It resumed on the open menu in the same session and confirmed with the controller. Private evidence under `~/coo-verification/runs/BenchBoxTools20261216` includes play-summary, replay-summary, extra-summary, final.xml, verified-build.log and live-traveler-save-compatibility.json. Earlier matched saves and observations are in the CampBoxWater20261216 run.

Apple M5, Unity 6000.3.4f1. The private Mac build had zero errors and four warnings. The player logged a graphics buffer disposal warning on exit. Keyboard and gamepad input was virtual. No physical controller, mouse pass for this change, Intel run, frame timing, full regression or public rebuild. Unrelated cooking edits were excluded. The separate copy of the traveler's save retained tick 24337, 11/43 HP, position, 705 drams, 32 inventory entries, equipped gear and the tempered short sword's three effects through Continue and saving. All four production file hashes matched.
