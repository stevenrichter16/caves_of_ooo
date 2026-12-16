# Back from a quick throw

At Morrowfast, the traveler has 18 of 44 HP and is bleeding. South is a snake with 4 of 14 HP. Southeast is a soaked snake at full health. The pack contains two healing tonics and a flask holding 11 of 12 water. This was an existing encounter in an isolated save.

## The decision

Can a traveler tell what will land, change their mind and retry without paying? In the earlier private player, LT + RB offered a bare flask name. Choosing it and pressing B during aim opened inventory. A direct inventory throw correctly returned to the item menu. A first-time traveler might want to compare the tonic, a returning one might look for a personal label, and a traveler with just one flask might want to back out entirely. Reopening inventory made the first two harder. Jumping directly to play would also lose the choice.

We expected one Back to highlight the exact item in the quick list. If the next selection chose a neighbor after a reorder, lost the contents, cost time or kept the previous hostile targeted by surprise, the behavior would be wrong. The list is rebuilt, and the selection follows the physical object. Confirm checks for a current, eligible pack source. The command can also throw from the ground in its own right, so it must not silently switch to that source.

## Private Mac play

- LT + RB, Down, A, Down then Right aimed at the southeast snake. B selected the second row again. A began a fresh aim underfoot. B twice returned to play at tick 3610. Health, both snakes, two doses on stack 2706 and flask 9873 with 11 water were unchanged. Escape after choosing the flask from inventory returned to its pack actions.
- The ordinary label editor accepted “water for the trail home”. Its 24 characters, water count, target, result and controls were readable. The label survived a fresh Continue.
- Committing the flask at the southeast snake took one action to 3620. The impact took 1 HP. The flask rested at (60,10) with 11 water. The southern snake missed, then died from the traveler’s separate Rejoinder for 4. The traveler gained 21 XP, lost 6 HP to the other snake and 1 to bleeding. Continue kept the flask on the ground with the southeast snake at 13/14, still soaked.
- After Continue, C and southeast offered the pile. Taking the flask from beneath the snake cost one action to 3630. Another Continue put the same 11/12 flask in the quick list. Both tonics remained. Before taking it the adjacent pile omitted its fill and F1 left the list unchanged. This is the next check.
- From the original 3610 save, aiming the tonic at the same snake warned about the traveler and the other snake. One dose shattered at 3620. The full-health target stayed at 14. Its neighbor went from 4 to 14 and the traveler from 18 to 33. The log separately reported natural recovery from bleeding. A fresh Continue and save retained one dose, the flask in the pack and both snakes at 14.

![The southeast snake, 11/12 water, a 24-character label and the cancel control all fit.](1-marked-aim.png)
![Back restores the same marked flask on the second row.](2-marked-back.png)
![After Continue, Look finds the liquid flask on the same cell as the soaked snake.](3-look.png)
![From the same starting position, the healing tonic warns about both bystanders.](4-aim.png)
![The dose reaches three targets. The traveler receives 15 HP and a snake receives 10.](5-after.png)

## Verification and limits

The corrected baseline produced 7 expected failures and 37 passes against the earlier runtime. An earlier fixture mistakenly put 11 water into a four-unit tonic flask. Its unavailable-contents fallback was correct. The final fixture uses the same twelve-unit liquid flask as play. All 342 selected EditMode cases passed. The blueprint check found 101 eligible types at Strength 18 and the same count at 200. It checks list coverage. Only the flask and tonic received these paired live throws. Other checks cover stale selection, reorder, label, reservation, changed volume, ground transfer, targeting, special throws and the controller menu.

The private Apple Silicon player build reported zero errors and four warnings. The controls used the game’s keyboard and virtual gamepad input in GameBootstrap. No physical controller, Deck, Intel, full regression, new public package or performance benchmark is claimed. An isolated copy of the traveler’s save loaded and saved at 24337, 11/43 HP, 705 drams, 32 pack entries and the same three effects on the tempered item. All four original save files matched their recorded hashes.

Independent design and source review challenged row identity, contents and the difference between origin and cursor placement. Independent review of the recorded branches separated impact from Rejoinder and checked pickup, collateral healing and the F1 gap. A useful rule for future menus is to preserve the object selected, then ask again where to aim.

Local evidence is in ~/coo-verification/runs/CombatQuickThrow20261216. See redreal.xml, corrected.xml, corrected-build.log, prior.log, cancel.log, pack.log, marked.log, flask.log, tonic.log, take.log, next-try.log and direction-save-compatibility.json. The earlier quick-list comparison is in CombatAim20261216/next-recheck.log.
