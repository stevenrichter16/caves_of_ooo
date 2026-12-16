# Casting between two ponds

A traveler standing between two ponds can see fish rings on both sides. Could they cast into the southern shoal now and leave the northern one for later? At Tine the pack used to offer “cast net for lake perch” twice. Pointing at the water with C worked because the traveler had already chosen a bank.

The knotflax cast net now names a direction in the pack when two or more ponds are in reach. A single pond gets one familiar row, even if it touches the traveler on several sides. The fishing lesson and C keep the short wording. No extra targeting step. The choice uses a visible, fishable patch of water, preferring a straight cast over a diagonal one. The stock holder can be far from the bank and out of sight.

![Before, both ponds offered the same lake perch action.](1-mixed.png)
![The same net now offers a cast north or south.](2-southern.png)
![Pointing north still gives one direct cast on the lake.](3-shore.png)
![After Continue, only the southern shoal is deep.](4-deep.png)
![The water shows when the shoal should rise again.](5-resting.png)

## Matched casts in the private Mac game

Loaded the earlier Tine save at tick 9460 with a net and one perch. Its northern lake and fish came from the earlier run. To create a narrow test bank, the setup player added twelve ordinary spray pool cells south of the lake. One step west brought the traveler to (38,9) in Overworld.13.7.0. Both sides showed lake perch. This demonstrates a controlled arrangement and makes no claim about how often the generator places two such ponds together. The verification player used the unmodified input harness.

| From the same bank | Tick | Perch carried | North last cast | South last cast |
| --- | --- | --- | --- | --- |
| Open the net and back out | 9470 | 1 | 8260 | None |
| Cast south from the pack | 9480 | 2 | 8260 | 9470 |
| C toward the southern water | 9480 | 2 | 8260 | 9470 |
| C toward the northern water | 9480 | 2 | 9470 | None |
| Continue the southern pack cast | 9480 | 2 | 8260 | 9470 |

The two southern casts matched on both stock records, the catch, the position and the turn. A fresh launch retained the second fish. The net still offered the north cast. The south row and the water itself explained the delay and the option to use a set trap. Reading either cost nothing. A direction pays for its space here because the same catch leaves different water available for the next cast.

## Verification boundaries

* Eight new cases reproduced the missing directions with 78 passing controls. All 553 focused tests then passed in 44.77 seconds. The one shipped cast net was checked against ordinary and cutlass perch, matching and mixed pairs, quiet and deep water, multiple contacts, unseen or hidden water, ice, a dry edge, a diagonal-only approach, stale selection and a full pack. The real casts used lake perch. Independent source and recorded play reviews accompanied this change.
* A separate copy of the current traveler continued and saved again at tick 24337 with 11/43 HP, 705 drams, position (73,8), 32 carried entries and all three tracked equipment effects intact. The four original file hashes matched. No save format change.
* Apple M5, Unity 6000.3.4f1. The private build had four warnings. The player still logged a ComputeBuffer cleanup warning on exit. No new public Mac package, full regression, Intel execution or performance benchmark. Local evidence in `~/coo-verification/runs/NetBank20261215` includes `red.xml`, `verified.xml`, `before.log`, the four `fork-` play logs and the isolated traveler comparison.
