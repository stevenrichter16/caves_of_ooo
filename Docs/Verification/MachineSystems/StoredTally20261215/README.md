# A drover’s tally in a sack

At the hedge, the paper could be read on the grass and in a pack. In the open sack, Info said to read it but only offered a description. Taking the page just to read it cost a turn and required spare room. The smallest useful change was to give the highlighted document a Read action. Keep Enter for Take and F1 for Info. Keep Read available on a page inside a carried container too.

The test was whether a traveler could learn the drover’s words with no spare space, leave the original for someone else and read it again on return. If reading moves the paper, loses the highlighted row or teaches the story before access is confirmed, that fails the test. The independent design review caught the early publication of story and knowledge. The source follow-up also found a free world read bypassing the transaction. C now declares its free action explicitly. At commit, the exact sheet and its place must still be accessible. Only success publishes its words, fact, diagnostic and sound.

## Private Mac play

Used a Workshop checkpoint with supplied equipment, extra health and carrying capacity. Real movement, C, pack, container and save controls in GameBootstrap. The route to the tally and the box used normal inputs. This is a controlled branch of play.

| Action | Observed outcome |
| --- | --- |
| C west on the grass at (19,18) | Tally 2071 stayed at (18,18). Its story and fact appeared at tick 4340. |
| Open sack 2064 from (18,18), highlight the same unread page and press F1 | Description only. Back kept the page unread at 4360. |
| Press 1 to Read, close the story and Continue | Same page selected, still inside the sack. The saved fact appeared once. The torch, two dried meats, three coins and purse of 50 were unchanged. Controller X read it again without advancing 4360. |
| Take from the same unread start | Enter moved the original into the pack at 4370. Reading was still available. |
| Walk with the paper, put it in camp box 2731 and pick up the box | Walked to (41,9) at 4590. Pickup reached 4600. After Continue the expanded box offered Read. Back returned to the selected child. Saving, continuing and reading again kept the same paper, fact and tick. |

![Sack with the tally highlighted](sack.png)
![The writing on the page](page.png)
![Controller action after Continue](controller.png)
![The tally in the carried box](box.png)

## Coverage and limits

The first focused run had 71 passes and 39 expected failures. A separate C dispatch check had 37 passes and one expected failure. Final Unity 6000.3.4f1 EditMode run passed 999 of 999. All 39 document types were read on the ground, including nine fixed copies. Each of the 30 portable types was read twice in a sack and four carried storage types. Covered late access loss, interruptions, a full pack, page sound, and the distinct recipe book and fire-moss controls. Inspection and rollback must never count as reading.

Independent recorded-play review checked Info, Take, Read, both input labels and selection on return. The carried action text is small. A further fresh Continue and reread in the carried box passed. The lesson is to separate seeing, learning and moving an object. A line about honey cannot establish that a hive is ready.

Apple M5 private Mac build succeeded with four warnings. The isolated traveler copy matched through Continue and resave at tick 24337, including position, 11/43 health, 705 drams, 32 carried entries and the recorded temper effects. All four original save files matched their hashes. No change to the public Mac. No full regression, performance benchmark, physical controller, Deck or Intel claim. Raw evidence and scripts are in ~/coo-verification/runs/StoredTally20261215 with baseline in ../SharedFlame20261215. Gallery sheet 78.
