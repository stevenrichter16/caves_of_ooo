# Where can someone still get in?

**Overworld.12.9.0 · December 17 · private GameBootstrap player on an Apple M5 Mac**

Closing the door darkened the ground to the north. In the [previous workshop test](../HousingRoom20261217/README.md) the traveler still walked out diagonally. The first useful question was where the opening was.

Stand beside a fitting you installed and use **C** or **Examine**. The reader starts where you stand. It checks all eight step directions. It recognizes standing panels, closed home doors and solid stone walls. A creature, a box and a loose panel cannot finish a wall. The result describes walls only. The roof, weather, permission to enter, ability to place another panel and protection from attack are separate.

The reader looks at live visible, explored cells. It uses the first path out to find possible openings and checks whether closing one visible square would bound the rest of the floor. A real doorway takes priority over an ambiguous passage. It needs visible floor beyond the opening. Reaching an unknown cell, a map edge or the 64-square search limit does not make a wall. An unproven boundary can give no line at all. This avoids identifying things outside the traveler's sight. It adds no saved state or turn cost.

## Walking the comparison

Private GameBootstrap sessions started with the actual saved outcomes of the previous test. Those workshops used supplied parts and, in one branch, a supplied rock face. Two nearby snakes had been relocated. Keyboard input went through the normal menus and movement. The screenshots show interface captures and a separate world frame.

| At the bench | Stone | Timber | Result in C and Examine |
| --- | ---: | ---: | --- |
| First Continue | 4630 | 4720 | Walls enclose this space. |
| Open the north door and return to center | 4660 | 4750 | Open doorway to the north. |
| Go through, turn around outside | 4690 | 4780 | No room claim at the same door. |
| Come back in, close the door and look at the bench | 4730 | 4820 | The first line returns in C. |

![The stone workshop after Continue, seen in the bench menu](closed.png)

![The timber workshop after reopening the door, seen in Examine](door.png)

At tick 4890 a separate Continue placed the traveler beside the missing northwest corner. Both the wall and, a step away at center, the bench identified the gap. From 45,13 the traveler followed the direction through 43,11 to 42,10 at tick 4930 with the north door still shut. The wall itself made no claim while the traveler stood in the opening. Returning to the inner corner cost two steps. Looking and backing out cost no turns.

![Examine at the bench points northwest](gap.png)

![The traveler outside the northwest corner with the north door still closed](out.png)

## Verification and limits

Five initial tests failed. The first implementation still counted closed doors as walkable because their furniture solid flag remains off. The final version reads DoorPart directly. Independent review also caught that a hallway could be mistaken for a gap. An ambiguous corridor now stays quiet. The focused EditMode selection passed 984 of 984, including 12 dedicated boundary cases and both full workshop layouts. A crate, a loose panel, two gaps, blindness, unexplored cells and a hallway with and without a door are among the checks.

This is a small visible-room check. Large or oddly shaped rooms, multiple openings, pile menus and occlusion can leave the line absent. The readout does not promise placement, safe passage or total security. No public package changed. No full regression, Intel or performance benchmark.

Fresh Continue checks at 4730 and 4950 matched the previous observations of the full room and single gap in both the menu and Examine, including the same panel placements, door state and pack. An isolated Continue and resave of the existing traveler matched tick 24337, 11/43 HP, location, drams, equipment, 32 carried entries and the tempered short sword's three effects. All four original save hashes still matched.

Independent review checked the source and the two workshop recordings, including the diagonal crossing. The proof is limited to visible boundaries around the traveler.
