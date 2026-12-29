# The Open Garland

[Watch all ten](Open-Garland.mp4) · [See the pair beside the traveler](Open-Garland-With-Traveller.mp4) · [Compare the loops](Open-Garland-Grid.mp4) · [Watch at half speed](Open-Garland-Half-Speed.mp4) · [Full game view](Open-Garland-Gameplay.mp4)

> Loop it once for the dance. Leave both ends loose.

The Open Garland is a proposed humanoid faction. At flowering time, two adults play the parts of the dancer in the poppy crown and the tender in the split husk. Either can take the lead. They wear their ribbons through smooth bronze rings, with no knots. When someone lets go, the ribbon slides out.

The first dance borrows the [courtship charm that leaves petals underfoot](../../../../Lore/History/09_Magic.md). In the Garland’s version both dancers can leave flowers. In the sixth dance the tender shows how to breed a new fruit from two different flowers. The last dances tell the village what it owes a child. Every adult who takes the bundle in the pageant has promised a turn at the cradle.

| Start | Rite | Movement |
| --- | --- | --- |
| 0:00.0 | 1 · Petal Step | One dancer sets the heel pattern. The second answers a beat later, with flowers at each landing. |
| 0:03.2 | 2 · Half the Fruit | They lean in, pull a ripe fruit apart and draw back with a half apiece. Seeds spill between them. |
| 0:06.4 | 3 · Loose End | Two wrists meet. The red cord pulls taut, slips loose and trails from the raised hands. |
| 0:09.6 | 4 · The Answer | The dancer waits with one hand extended. The tender meets it, and the two lean in for a kiss. |
| 0:12.8 | 5 · Turning Pair | They exchange places twice, each passing behind the other as their skirts flare. |
| 0:16.0 | 6 · Borrowed Pollen | Two flowering stems touch, the pollen travels and one blossom sets fruit. |
| 0:19.2 | 7 · Two Beats | The tender kneels to listen at the belly. Two kicks startle the listener. |
| 0:22.4 | 8 · First Breath | The pair open a red seed case and lift a swaddled newborn from the petals. |
| 0:25.6 | 9 · Many Arms | The adults pass the child between them without breaking the rocking rhythm. |
| 0:28.8 | 10 · Free Leap | The tender braces. The dancer springs up, trailing a sash, then bends at the knees on landing. |

## Review in Unity

Open **Tools → Caves of Ooo → Art → Open Garland**. The window plays the actual atlas, with a frame slider, half speed and an option to cycle all ten. It needs no save or staged scene.

In the live 16×24 renderer, place `GarlandDancer` immediately west of `GarlandTender` on the same level. Both must be visible, idle and free to move. The pair cycles through the ten rites in 32 seconds, independent of world ticks. Set the dancer’s optional `GarlandRite` integer to 1–10 to loop one rite. Clear it to resume cycling.

The neutral faction is registered with its standings entry hidden. Neither actor has been added to the encounter tables. The choreography changes no world positions, inventories, genealogies, fertility or reputation. The recordings were staged in an isolated Play Mode save at `Overworld.11.3.0`. The world stayed at tick 3610. The reels are silent.

## Art source

The [drawing tools](../../../../Tools/Live16x24/OpenGarland) generate the [transparent atlas](../../../../Assets/Resources/Sprites/Live16x24/open-garland.png). Run `node Tools/Live16x24/OpenGarland/build.mjs` from the project root with Node 22.2 or later. Supply an output directory to export the atlas and individual sheets separately.

Each 576×160 sheet holds 48 frames in four rows of twelve, read left to right from the top at 15 fps. The joint drawing measures 48×40 pixels. The two foot pivots are at (16, 4) and (32, 4) from its bottom left. The last 24 rows of the combined atlas hold five ordinary 16×24 frames per character for standing, walking, attack and hurt. Keep those frames available for the combat and injury systems.
