# The Quiet’s Door at dusk

17 December 2026. Foreground 1440 × 900 Mac players, private world 2. Both walks loaded the same turn 10240 at (39,11), Overworld.16.1.0. These are matched game captures. The next pass revisits the repeated fence panels.

![Well and walls](WellBank.png)

The real well sits one step southeast. Grass, shoreline, lighting, traveler, oven, barrel, campfire and walls use the regional art. The current authored location, biome, faction and profile must agree. Old terrain stays intact.

![By the hearth](Warmth.png)

Walked six steps north and checked inventory return. The visible barrel at (49,5) broke and left frost lichen and a coin on the ground. The exact number of blows differed between runs. Both ended at (70,18) on turn 10790. No claims of deterministic combat.

![One tile with two uses](FloodedSteps.png)

The old blue glyph at (76,20) covered stairs in the river. A visible plain entrance can now share real water. Its drawing sits below passing actors, with the existing water action still available. The signal comes from the live stair, never a coordinate or hidden cell.

At (76,19) on 10860 I filled a tonic flask from that cell. The flask gained four and the pool fell from 120 to 116. Stepped in, got drenched, descended one floor, returned and stepped north. After saving at 10910 and using Continue the sorted cell surveys agreed, including the stair and remaining 116 water. No save migration.

The isolated selection passed 146 checks after initial failures for the grass, props, water and stairs. Covered custom art, visibility loss, removal and changed profile. Six steps toward the fire averaged 32.39 to 9.20 ms in the environment pass and 4,924 to 4,894 counted writes. The new fog uploaded on all six visibility changes. Opening and closing inventory took one full restoration with 5,229 writes versus 5,175 before. Four barrel strikes repainted 32, 32, 32 and 62 cells before a full pass when crossing. Idle samples of 120 frames before the walk, 120 after drawing water and 121 after Continue showed zero passes and uploads. Timings exclude the earlier shared lookup and other frame work. ComputeBuffer shutdown warning still present.

Local evidence is in ~/coo-verification/runs/SoddenShale20261217 under QuietDoor.html, quiet-entry.xml, oldSpring, newSpring and springContinue.
