# Light coals from the torches in your pack

At the Workshop, there was a cold fire to the east and another burning to the south. Choosing **Ignite** on the east fire offered the southern fire, a striker and fire-moss. The traveler was also carrying two lit torches. Neither was offered. Selecting the pair in the pack gave no lighting action either.

**Separate one** immediately made both torches available at the same tick. That ruled out damp coals, poor reach and an empty torch. Dropping one also worked. Asking a traveler to separate identical torches to share an existing flame would add a step without changing the decision. It makes sense to choose one torch when the action would change its fuel or extinguish it.

## The choice

A traveler with fire-moss can keep it for the road. A light traveler can still use the other fire. A carried lit stack now offers **Light coals** once, as long as the owner can reach the target and the flame is usable. Both menus explain that the torch spends no extra fuel. A single held torch can still burn fuel in the ordinary course of a turn. Deliberately setting something ablaze remains a separate action with a one-fuel cost and a risk of spread.

## Evidence

The private Mac player used the previously supplied Workshop branch from [choosing fuel](../PackFuel20261215/README.md). These runs compare controls on an existing save. They do not establish how often a new traveler finds two torches.

| From (15,15) in Overworld.10.11.0 | What changed |
| --- | --- |
| At tick 4280, select the torch under **C → east → Ignite**, then cancel. Open the pack, highlight **Light coals east** on the pair, then cancel. | The cold fire still had 10 fuel. The pair, all three moss and all 12 striker charges remained. No time passed. |
| Accept the torch from the east fire’s menu. Repeat from the original save using the pack instead. | Both visits reached tick 4290. Fire 2738 had 9.5 fuel after its first half-unit burned. Stack 2298 still held both lit torches at 50 fuel. The moss and striker were untouched. |
| Relaunch each result and choose **Continue**. | The fire reported about 19 turns remaining. Rest was available and the redundant east lighting action was gone. Saving again preserved the same counts. |
| Choose **fire-moss → light coals** from the original save. | The fire reached the same state at the same time. Two moss remained. |

The useful difference is easy to miss when a neighboring fire is already free. The paid comparison shows the point of offering a reusable light while leaving the other options visible.

## Boundaries

The catalog check found two controlled lights. The torch stacks. A wickrush candle remains a single light. The native cases cover both menus for a field campfire, a hearth, spread cooking coals and a campfire, as well as lighting one loose torch. A split, vanished, reserved, soaked, frozen, dark, malformed or ambiguous source cannot transfer heat from an old selection. A light component replaced during the action cancels the transfer. The check for actions that spend a torch’s fuel still requires a single light.

The first test draft needed three corrections to call public actions. With those corrections, 29 new cases failed on the previous runtime and 149 passed. All 178 passed after the change. Independent source review suggested the cost hint and a test for replacing a light during transfer. With both added, all 970 cases in 19 focused fixtures passed in Unity 6000.3.4f1. No full regression, public app rebuild or performance benchmark.

Reuse ~/coo-verification/runs/SharedFlame20261215 for the native results, private play logs, save branches and checks. Earlier control logs are in the neighboring ShrineOffering20261215 folder. When a usable item disappears from a menu, compare the same inventory before and after separating a stack.

Independent review of the recordings confirmed both menus and the fire-moss comparison. The old split control established which actions appeared. It did not light the fire with a separated torch. No one slept at the fire during this check. The pack text fits, though it is small at 1280 × 800.

A private Apple silicon player built with four warnings and no errors. Shutdown logged thread and compute buffer warnings. Isolated Continue and a new save matched tick 24337, location (73,8) in Overworld.16.2.0, 11/43 HP, 705 drams, 32 inventory entries and three effects on the tempered short sword. All four original save hashes matched. See lend.log, compare-stack.log and finaltrip-save-compatibility.json in the local run, and gallery sheet 77.

![The pair supplies one torch choice in Ignite](choices.png)

![The torches offer Light coals east from the pack](from-pack.png)

![The campfire after Continue](lit-again.png)
