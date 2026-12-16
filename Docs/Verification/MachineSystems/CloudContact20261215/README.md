# Reading the air at Brine Camp

## The choice

With the mire burning beside the path, is it worth waiting or using a tool? The C menu already warned about poison and suggested a filter. Without selecting a tool, the traveler could see only a rough change in the cloud. Picking the gas from Everything here still gave no Examine action. F1 on the first action described skimming the mire. It gave no measure of the air above it.

Leaving the menu alone would keep small changes invisible. A countdown would be unreliable. In the previous private player, two walks from the same saved turn at 7120 ended at different densities after one wait. The same cloud went from 60 to 59 on one branch and 60 to 117 on another. The prediction was that a player who sees a buildup has a reason to reconsider waiting. A lower reading alone cannot establish that a crossing is safe. Poison can still affect someone who enters a thin cloud.

## What changed

The selected cloud shows current density and a free Examine action. Examine names the risks supported by its actual behavior and separates poison in the air from the ground under it. A mixed list does not attribute one cloud's density to the whole cell. Existing clouds gain the missing reader on load. No exposure, damage, movement or dispersal rules changed.

## Private Mac comparison

The traveler on seed 65 was at (43,12) in Overworld.15.8.0, looking east at marsh gas over mire at (44,12). The original traveler lit mire in play. This reused checkpoint includes the previously supplied hand bellows. No new equipment, terrain or cloud was supplied here. The gas has the same identity across these checks.

In the final private build, C offered one Examine action and showed density 60. Inspecting left the clock at 7120 and health at 33/42. One ordinary wait advanced to 7130. The reader now showed 59. A fresh Continue at 7130 retained that reading. Selecting marsh gas from Everything here also identified the correct cloud, with the filter warning on its own air line and bog mire below. The bellows row remained visible and marked Unavailable at these densities. No push was attempted.

Fresh launches on the two older saves showed 59 and 117, respectively. Both readings agreed with the saved cloud, cost no turn and kept the poison warning. The numbers describe concentration. They do not predict a dose. The earlier [fan trials](../LampveinFanPreview20261127/README.md) cover the cost of actively thinning a cloud.

![C shows density 60 above the bog mire.](1-first-menu.png)
![One wait later the same cloud reads 59.](2-second-inspect.png)
![The old save with density 117 offers Examine once.](3-first-menu.png)

## Checks and limits

Ten new tests failed before the change and 22 controls passed. The first focused run passed 460. In play the first version called the cloud “a marsh gas” and put the poison warning on the ground. Three wording tests reproduced both problems. The final focused EditMode run passed 567 of 567. The three pre-existing generated-store failures from the preceding stair tests are outside this selection.

Coverage includes all nine shipped definitions. Marsh gas and poison vapor share the same warning. Sleep vapor, confusion vapor, cryo mist, stun vapor, plasma gas, fungal spores and bloom spores use their own behaviors. Tests cover fog, a hidden owner, a cloud without a harmful payload, a spent cloud, repeated load and density changes. Only marsh gas was played here. The captured Examine portrait displays a question mark. This pass changes the text and leaves art untouched. F1 remains the selected action's details. The older short textual ground description retains its combined wording.

Independent design, source and recorded play review covered the change. The isolated copy of the production traveler retained tick 24337, location, 11/43 HP, 705 drams, 32 inventory entries and the three tracked effects after Continue and saving. All four production file hashes matched. Private Mac GameBootstrap on Apple silicon using keyboard input. The build completed with four warnings. No public Mac refresh, hardware controller, Intel, performance or full regression claim.

The observations, test reports and private saves are in `~/coo-verification/runs/CloudContact20261215` and the before comparison is in `~/coo-verification/runs/StairDetour20261215/gaswalk.log` and `gasinspect.log`.

## What to reuse

Read the actual state before and after waiting. If another process can refill the same square, show the current amount and the immediate risk. A forecast needs stronger evidence. If a traveler mistakes density for a damage value, improve the explanation before expanding the display.
