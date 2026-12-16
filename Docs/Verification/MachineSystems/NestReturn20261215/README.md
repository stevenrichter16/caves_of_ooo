# Can I cross this hollow again?

A traveler in Ginmere can inspect a visible communal pricklebrow nest before deciding where to step. Previously the warning still described watching eyes and predicted a response after all sixteen animals had emerged. The returning traveler could reasonably expect a second group.

C and Examine now say when a step may rouse the pricklebrows. Once disturbed, the hollow says it will not rouse another group. The old group still acts. The existing saved disturbance flag answers the question without reporting who is alive or nearby. Only the exact old stock description gets replacement wording when read. Custom text and stored data stay intact.

## What happened in play

I used the private Mac GameBootstrap player with keyboard input from the earlier Ginmere rope checkpoint. No nest, animals or supplies were added. Starting in Overworld.2.7.2 at (24,17) on tick 2380, 29 steps brought the traveler to (53,19) on tick 2670 with 40/40 HP. Nest 20675 was one step east. Before the change, even standing on the newly disturbed nest at tick 2680 gave the original prediction.

| Action from the same approach | What the traveler could see | Check on the saved state |
| --- | --- | --- |
| Read C and Examine, then back out | The litter was undisturbed. | Tick 2670, no activation. |
| Step northeast | Reading south still warned about the nest. | Tick 2680, no defenders. A second diagonal reached (55,19) at 2690 with 40/40 HP. |
| Step east instead | Sixteen pricklebrows emerged. The description underfoot changed. | Tick 2680, disturbed, IDs 20683 through 20698. |
| Continue, then step west and back | The original group attacked. | Same sixteen IDs. HP went from 40 to 37 to 30 by tick 2700. |
| Continue from a disturbed save made before the change | The new message was already present. | Same nest, tick 2680, same sixteen IDs. |

The diagonal route avoided the encounter on this walk. The branches have different endpoints. No general travel time advantage or guaranteed amount of damage follows from that comparison. A repeat warning after a failed activation is deliberate, since the nest can still respond later. A map marker or confirmation on every step would add information or interruptions a visible inspection already covers.

![Earlier Examine still predicted an encounter after all 16 emerged.](1-after.png)
![Before stepping east, C warns what might wake the nest.](2-intact-actions.png)
![After a diagonal step beside the hollow, it is still undisturbed.](3-unchanged.png)
![Continue remembers the disturbance. The first group can still attack.](4-remembered.png)

## Coverage and limits

* One stock communal nest blueprint serves both Sima and Ginmere. Other triggers have different rules, including repeatable hazards. The status requires the actual visible, explored nest and a present observer. It does not list occupants. Tests cover invalid readers, the exempt faction, failed placement, round trips, the old text and custom descriptions.
* Three new assertions failed against the original behavior with 18 controls passing. After the change, the focused EditMode run passed 572 of 572. The wider run on f1f10d1fe passed 846 of 852, then 857 of 863 with the change. All 852 original results and failure messages matched. All 11 additions passed. The six existing failures concern first-step mire identity in Ginmere (two), the Stump shoulder at seed 64 (one) and generated store owners (three). The two mire checks passed in isolation on the old code, so registry dependence needs a separate check.
* On an isolated traveler copy, Continue and save retained tick 24337, Overworld.16.2.0 at (73,8), 11/43 HP, 705 drams, 32 inventory entries and the three tracked effects. Four production file hashes matched throughout the checks.
* Independent design, source and recorded gameplay reviews found no blocker. The private player build had four warnings. Player logs include a ComputeBuffer cleanup warning. No public app refresh, full regression, physical controller run, Intel run or performance measurement. Evidence is under `~/coo-verification/runs/NestReturn20261215` and gallery sheet 93.

For similar encounters, describe the lasting change a traveler can see. A spent trigger says nothing about the danger still moving around it.
