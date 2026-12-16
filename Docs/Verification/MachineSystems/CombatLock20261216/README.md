# One wait in the ice

**North Works, December 16.** At speed 100, the next Wait after a freeze gave both sari-snakes two turns. A step did the same thing. The old trap hit and the next key were separate questions. The move onto the trap did cost a turn, and the first freeze legitimately cost another.

## Matched evidence

We started with the earned ArmedWater checkpoint. Walking east at 3820 sprang the frost lichen trap. The first action ended, then a frozen opportunity began and ended at 3830. Both snakes acted in both rounds. At 3840 the player was frozen with full action energy. The old live Wait logged an extra player End without a Begin at 3840. The snakes each acted. A blocked turn followed at 3850, then each snake acted again. South after Continue reproduced the sequence. Ordinary unblocked movement and waiting each took ten ticks.

| From the same old frozen save at 3840 | Next input time | Cold remaining | Turns per snake |
| --- | ---: | ---: | ---: |
| Before, step south | 3860 | 0.585 | 2 |
| After, Period | 3850 | 0.690 | 1 |
| After, step south | 3850 | 0.690 | 1 |
| After, controller step | 3850 | 0.690 | 1 |
| After, stationary trigger | 3850 | 0.690 | 1 |

These inputs all began at (42,13), 21 HP and 0.795 cold. Count the actors' Begin and End events. Damage varies with the attacks. In a separate uninterrupted new run the slip put the traveler back at (40,12). The next wait ticked bleeding once, taking 26 HP to 23. Both snakes missed. The trap remained spent and its ice aged normally.

![The spring trap freezes the traveler. A snake also starts a bleed. Focus shows about eight turns of cold.](1-0-step.png)
![One wait later, the bleed costs three HP, both snakes miss, and the cold display drops to about seven turns.](2-2-wait.png)
![Continuing the earlier frozen save at a different landing. One wait leaves 69 percent cold.](3-0-wait.png)
![Controlled thaw with the snakes paused. The first press finishes the thaw at (42,13).](4-8-south.png)
![Only the fresh south press moves to (42,14).](5-9-south.png)

## Decision

A first-time traveler should be able to use the thaw estimate. Someone with a remedy still owes a turn for using it. Someone with nothing useful in their pack can wait or try a direction. We expected those last two inputs to agree when both lost the same opportunity. An unmatched turn end, an extra round of snake actions or a stored step on waking would disprove it. Simply ignoring the key leaves the player stuck. Skipping payment whenever the player has a blocking effect gives away the action that first acquired it.

The scheduler now remembers when it stopped before the next blocked turn. A Wait or attempted step resumes that opportunity through the normal turn-start events. A recovered player gets a normal start and waits for fresh input. Ordinary committed actions retain their payment. An unrelated part veto still has its spin guard. For existing saves, the game checks for an established action block after actor bodies and load hooks are restored. A fresh effect on an already open player action does not qualify. The save format is unchanged.

Independent review identified a second problem. Poison could wake a sleeper before the action was blocked. No turn ended but oil still aged from seven to six. That case now keeps seven until the next paid move. Following real actor boundaries instead of the input count protects the ground as well as the traveler.

## Scope and verification

The first focused run had 13 failures and one passing cancellation. All 14 then passed. Adding the wake control and two full-save cases produced one failure in 17, the oil case. The final focused EditMode run passed 930 of 930. It covers frost, stun, paralysis, hibernation, gas sleep and held-breath lacquer. The speed checks use 50, 100 and 200. Keyboard Period, keypad 5, movement, controller trigger, controller wait command, cancellation and treatment payment have separate checks.

Four separate runs loaded the old frozen checkpoint. Six new saves were then reopened in fresh processes and compared before the next command. The clock, energy, frozen state, health, position, trap, tile, visible actor positions and HP, pack ledger and equipped identities matched on entry. We checked the next action in each case. One normal control saw a snake trip the same trap. It lost its own opportunity. Random outcomes after resuming can differ.

For the last thaw only, a separate unsaved control removed both snakes from the turn queue so they could not kill the traveler first. Seven waits took cold from 0.795 to 0.060. South at 3910 used the last blocked opportunity. At 3920 the traveler thawed at (42,13) with a fresh Begin. Only the next press moved to (42,14) at 3930.

A separate copy of the personal slot continued and saved at 24337 with 11/43 HP, the same zone, position, drams and 32 inventory entries. The same tempered item retained its three recorded effect markers. All four original save file hashes matched after play.

The independent source review checked the wake fix and both saved phases. Independent playback review checked the old extra End, one turn per snake, the paid initial step and the differing slides. Private Mac GameBootstrap, Unity 6000.3.4f1, simulated controller inputs. No Deck, full regression, performance claim or new public app. The local run folder is `~/coo-verification/runs/CombatLock20261216`. See the raw clock and state pairs under first, loaded, new-*, re-* and quiet-end, along with pass.xml and verifyClock.py.
