# Replay the Gantry journeys

Each directory contains a new Classic character on edition 2, at Gantry at tick 110 with 40 HP. Both were created by the running release through New Game. The starting items, knowledge and clock were saved before the guest’s first input. [Source, character identities and SHA-256](../technical/release-starters.tsv)

Use gameplay commit `ee83af8c00fb7630e65119134ed23b51e3e20810`. With the game closed, copy the UUID directory from either seed into an **empty test profile’s** Saves directory, then use Continue at the title screen. The files are ordinary game saves. Keep the two starts in separate test profiles so Continue selects the intended character. The protected blind-play save is separate.

For a fresh observation, give the player the following situation and let them choose the controls, route and stopping point.

> You are in Gantry. Visit Cinderhold and learn where you could find food growing for another journey. Decide how to get there, where to explore, and what you would like to do in town.

At their stopping point ask “What, if anything, would you come back to do?” Save with F5 and close the game. Before showing the resumed screen ask what they remember, then use Continue and record their first action. Mark this as a prompted return. A player who returns independently on a later day supplies different evidence.

## Developer reproduction

From the Gantry surface open the map with Shift+comma. Press L and move the inspection cursor. The HUD now uses the same world addresses as the local signposts. Escape returns to travel. Move the traveler onto the chosen cell and use Shift+period to enter. V switches between the detailed and compact chart while traveling. On the ground, Look inspects what the traveler can see.

| Question | Clean start and destination |
| --- | --- |
| Does a promised crossing have recognizable paving and traversable banks? | On 84 inspect [6,7], northwest of Gantry. Descend in that cell, follow the pale stepping stones to packed road and inspect both surfaces. The adjacent cell [6,8] to the south has a road and river with no ford claim. |
| What does an omitted sign mean? | On 84 compare [6,8] west of Gantry with [7,7] north of it. The first cell’s artwork uses all three signs, and Look also lists fields. The second has two isolated crop rows and no fields category in Look. |
| Does a road beside water read as a road? | On 137 inspect [7,7] north of Gantry and enter. Both road and river qualify. No crossing is advertised. |
| Can a local direction be mapped? | On 137 visit [6,7] immediately south of Cinderhold. The field sign supplies local growing instructions and directions to Cinderhold at (6,6). Compare with Cinderhold in chart Look. |

The older report’s [36,10], [36,11] and [37,10] referred to tiles in the chart’s backing zone. Their displayed world addresses in this release are [6,7], [6,8] and [7,7] respectively. Ground Look still uses positions within the 80 × 25 chunk.
