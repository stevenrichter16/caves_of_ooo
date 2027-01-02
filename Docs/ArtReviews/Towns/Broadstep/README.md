# Broadstep

The yellow hood, an open diagonal and a way up on either bank. Then four taut sails. At first glance the marks in the moss should look too big to be made by a person. Beside Lethi is the wooden rake with three teeth.

The [fieldbook](../../../DesignLab/Earfold/Grovelands/Fieldbook.md#05---broadstep) shows the passage at two different times. Here the market is already drawn back onto the turf, leaving at least eight clear cells across every column. Its four cart bodies have different loads. Barrows remain physical fixtures. No folding event, extra services, dialogue or mosshulk spawn. The water in the one free spring uses the existing filling action.

Fresh 1.7.0, seed 65. Started from 14c7289e5, blockout e7a696369 and first native sheet b16b8b786. Use the default camera, Flat16x24 and HUD. From (40,12) face the guest bank at (32,9) and the market at (41,19). Try (6,9) below the spring. Tick 3010 for height, 9010 for dark and 400 for a rainy dawn. [Playable studies and art reference](Study.md) · [Six sail cuts](Sails.png)

## Who holds the line

| Person | Local cell | Level | First read |
| --- | --- | --- | --- |
| Tovvi | 33,6 | Upper | Measuring ribbon and a coiled shawl |
| Rusk | 24,8 | Upper | Hammer and leather apron |
| Lethi | 39,6 | Ground | Sighting fork beside the large rake |
| Guest keeper | 14,10 | Upper | Two blanket rolls |
| Stretcher porter | 19,9 | Upper | Two blunt poles with a folded sling |
| Spring warden | 27,10 | Ground | Green coat and a lens |
| Market warden | 44,17 | Upper | Red coat and a hollow ring |
| Pitch copyist | 58,17 | Upper | Creased pattern |
| Wafer cook | 50,19 | Upper | Tray of wafers |
| Bearing trader | 63,17 | Upper | A bearing with a turquoise inner race |

The first three names come from the fieldbook. I chose the seven supporting work poses. All ten residents keep their posts and remain silent.

## Rebuild and replay

Run `node Tools/Towns/broadstep.mjs` at the repository root. The authoring tools slice the real formation in reading order, including the 41 columns of cart or berth. Each column is a single object and can lose one or both of its high rows at the edge of sight. The bottom two three-row bands in the atlas hold those columns. Keep their order and the four occupied runs in BroadstepCanvas in sync. Ground profiles, bank geometry, stairs and weather remain world-driven. [Eight timed routes](Routes.tsv) start on ordinary ground.

Two independent reviewers saw a traveling market, a giant track and a repair wheel. They also lost the side treads under the boots and read the folded stretcher as a spear. I gave the landing an extra length of pegged board, separated the poles, broke the straight back edge with moss and made the wardens’ tools read differently. In my walks the boots seemed to balance on a repair wheel. The high approach now opens the cloth locally. A passing player on the low side retains the original bank cutaway. Moonlight separates the work surfaces from the rail. Rain catches only on visible, exposed moss.

### Footing and clock

An independent animator read the 90 frames of the five fixed 60 Hz movement samples, plus full views at the stall and in rain. The side step had a false recoil. The mast in the right half of the frame went from 0 to −16 native pixels on frame 02, the first frame after input. The return jumped from 0 to +16. The stepped foot holds on the approach from the south were worth keeping.

This branch started before the camera correction from the Grovelands light work. The isolated change from ad07e28f6 follows the remaining displacement on the map plane. It keeps elevation in the body. The revised mast displacements, from the same 1280 by 800 game capture at (41,19) and the same 1/60 second presentation steps, were 0, 0, 0, 0, −1, −2, −4, −5, −7, −8, −10, −12, −13, −14, −15, −16, −16, −16. The reverse had the opposite sign on every sample. This is a check of the camera movement, separate from rendering throughput.

The full walk at f01b8d74c used 149 actual movement commands. Start at (40,12), approach (33,9), climb to (33,7), save with F5, descend and restore with F6. The same upper cell, tick 130 and all ten residents returned. Tovvi and Rusk offered only Examine. Leave by (8,11) for the spring, which offered DrawWaterAtWell. Cross (7,15) to (41,15), climb from (41,19), go past the cook, descend at (62,20) and retrace to the low market approach. The final camera and lighting changes were also replayed on both stair orientations in a shorter 55-step run. A rift in the canopy runs along the clearance, with separate light shafts catching the near and far pulls of the rake. The four actual hanging lamps carry a warmer pool in darkness.

[Day](Sweep.png) · [Returning in rain](Shower.png)
