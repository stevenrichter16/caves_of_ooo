# Firebreak · Wind Barrens, December 19

[Watch the fire, crossing and harvest](Firebreak.mp4)

Follow the grain of the red stone to the steps on its exposed end. The second stair faces south. The long hook holds a pocket of dry brush inside the bend. Two narrower, staggered spurs leave a dry lane between them. Either way there are bones to harvest above and kindling to gather below. The shelf has no overhead cover. Sky-sari can still strike.

![Old ground above, new crescent below](curve.png)

## Matched arrivals

These are crops at ordinary desktop zoom, previous player above, new player below. All six use the same private seed 65 save, visit order, entry point and staged clock. Weather was left alone. The game generated each new zone on arrival. The first trial repeated almost the same short spur twice. The revision lengthens one ridge, moves its cut and breaks up the rock faces. Quiet sites and existing visits can stay flat.

| Coordinates | Tick | View |
|---|---:|---|
| (16,13) | 39,660 | [Two offset ledges](hook.png) |
| (17,14) | 39,700 | [Partial view behind fog](teeth.png) |
| (0,15) | 39,740 | [Brush inside the hook](knuckle.png) |
| (1,15) | 39,800 | [Unraised site](scar.png) |
| (18,15) | 39,840 | [Two sides of the crossing](tongue.png) |
| (19,15) | 39,880 | [Western hook in daylight](wind.png) |

## Walking out of a fire

A separate copy of the private save received Flaming Hands using the ordinary skill grant, with the study code confined to the test clone. The player drank a tonic. No health, fire, damage or movement overrides were used. Clocks and map arrivals were staged. Several earlier rolls destroyed a bush immediately or killed the traveler. At (19,15) at a staged night tick of 45,670, the fire spread but a sky-sari and snake reached the stair. The player died.

At (18,15) the player walked from (40,12) to (43,7), saved, and on a retry cast northwest. The bush at (42,6) ignited and the neighboring bush at (41,6) caught fire too. A counterstrike made the sari-snake bleed. The sky-sari hit for 18 damage. The player stepped east with 22 HP. Both bushes burned away that turn, the snake died from bleeding and the player reached level 2. The survivor climbed from (46,7) to (46,5) and descended to (54,6), reaching (55,6) with 41 HP. The next plant at (40,6) survived. No enemy relocation was used.

The initial cast footage showed an effect marker where the burning brush belonged. Four fire sprites now track remaining brush health on the existing material sheet. The video cuts from the original cast to the final build loading that same moment. All 2,118 visible rows matched. This time the fire spread west to (40,6) before going out. The player still reached (55,6) at 41 HP. The final replay spent 247 observed idle frames without a map paint or fog upload. The ten steps across and down averaged 244 writes and 10.13 ms per paint. Earlier walks and matched daylight arrivals preceded the fire art correction.

![The new flames, the clear stair and the return to sand](flight.png)

![First walk after the fire, on top of the spur and down the far side](escape.png)

In a different attempt, the first bush burned up immediately. The player climbed the same stair at 40 HP, stood at (46,5), harvested one bone at (47,5), saved above, and traversed the eastern steps twice with a reload between the crossings. F3 after the reload showed 10/100 each in Melee, Short blades, Magic and Pyromancy. Pyromancy had no eligible chance roll here.

![Before harvesting and after reloading](bone.png)

![Four independent tracks in the upper save](score.png)

## Checks

The isolated broad run passed 1,078 tests. After the burning brush art pass, 259 focused checks passed including visible, damaged, hidden, destroyed and cached brush states. The suites overlap. Both reported the same Wind Barrens counts.

| Seed | Raised / ordinary sites | Paired | Ground cave stairs on raised sites |
|---|---:|---:|---:|
| 1 | 23 / 24 | 8 | 15 |
| 17 | 23 / 25 | 5 | 16 |
| 64 | 24 / 25 | 11 | 8 |
| 65 | 21 / 24 | 7 | 12 |
| 777 | 24 / 24 | 7 | 12 |
| Total | 115 / 122 | 38 | 63 |

Each of the 153 shelves has a harvest and two stairs. Checks cover populated ground routes, all four gates and cave mouths, every top tile, both directions of each stair, return after stock removal, a blocked stair, construction, foundation removal, burning fuel, a revisit and save recovery. Separate tests exercise same-floor radiant heat. Atmospheric lighting, fog and some fields remain shared. The main route has no new painted trail.

| Isolated save comparison | Visible rows matched |
|---|---:|
| Original flat (0,15) after Continue | 1,967 |
| Standing beside the brush before the spell | 2,118 |
| Upper harvest and empty rock | 2,099 |
| After the fire and crossing | 2,129 |

All listed reloads had zero differences in visible survey rows. Hidden cells were excluded. The three steps east after loading the old flat save had different wandering actor positions. No personal saves were opened.

### Repeatability on Caravan Road

The two focused runs agreed on 59 ground populations and 44 courts. Compared with the wider run, 35 ground populations differed and 43 courts were placed. Seed 1 at (10,18) and seed 64 at (9,18) lost a fit. Seed 17 at (6,19) gained one. The recorded differences include ground brush, rubble, loot and creatures. This identifies different inputs to the fit check. The cause of the upstream variation remains unconfirmed.

### Desktop cost

| Matched sample | Earlier writes | New writes | Earlier ms | New ms |
|---|---:|---:|---:|---:|
| (16,13) arrival | 6,357 | 6,748 | 44.81 | 47.29 |
| (17,14) arrival | 6,505 | 6,304 | 11.85 | 12.21 |
| (0,15) arrival | 6,117 | 6,069 | 11.69 | 12.15 |
| Three steps east per paint | 304 | 274 | 8.61 | 8.05 |
| (1,15) arrival | 6,570 | 6,274 | 11.33 | 13.69 |
| (18,15) arrival | 6,532 | 6,671 | 11.09 | 13.19 |
| (19,15) arrival | 6,626 | 6,487 | 12.45 | 12.63 |

The matched steps still checked 2,000 cells and together uploaded 188 fog cells in three passes in both versions. The old flat visit in the new build wrote 304 tiles per step. The successful fire cast in the initial footage averaged 38 checks and 38 writes over two paints, without a fog upload. The bone harvest checked 2,000 and wrote 213 with no fog upload. Idle intervals had no map paints or fog uploads. These short samples include moving creatures and do not establish a speedup. The ComputeBuffer warning on exit remains. No long memory soak was run.
