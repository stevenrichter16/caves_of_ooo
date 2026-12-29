# Wildlife in motion

[Compare the ten behaviors for each species](Wildlife-Grid.mp4) · [Watch the five-minute field reel](Wildlife-In-Game.mp4) · [Sample ten encounters](Wildlife-Sampler.mp4)

The grid gives each species six seconds so every action plays twice. The longer recording plays all 100 in order beside the traveler. Both are silent Unity Play Mode recordings of the live 16×24 world. Each individual action lasts three seconds.

![Ten wildlife highlights](Wildlife.gif)

## Field notes

| Grid | Full reel | Creature | Location | Camera mark |
| --- | --- | --- | --- | --- |
| 0:00 | 0:00 | Reedback Grazer | The Spread | `11.3.0` at 23,14 |
| 0:06 | 0:30 | Furrowstalker | The Spread | `11.3.0` at 14,12 |
| 0:12 | 1:00 | Gin Frog | The Sodden | `16.8.0` at 33,6 |
| 0:18 | 1:30 | Riverwarden | The Sodden | `16.8.0` at 29,6 |
| 0:24 | 2:00 | Pricklebrow Gecko | The Stump | `2.3.0` at 39,11 |
| 0:30 | 2:30 | Brittle Hound | The Beating | `16.13.0` at 40,12 |
| 0:36 | 3:00 | Sima Steward | The Stump | `2.3.0` at 29,10 |
| 0:42 | 3:30 | Grove Lantern Moth | The Grovelands | `6.5.0` at 37,9 |
| 0:48 | 4:00 | Cave Bat | The Stump | `2.3.0` at 19,8 |
| 0:54 | 4:30 | Giant Spider | The Grovelands | `6.5.0` at 26,17 |

The traveler and wildlife were staged in a separate save with seed 65 at tick 3610. Each animal stands three cells east of the camera mark. These are filming locations, not changes to the spawn tables. The clips play consecutively for review. During ordinary exploration each animal rests between performances and follows its own sequence.

The gestures are cosmetic. A chick, fish, visiting bird or scorpion in a drawing leaves no extra entity or loot in the world. Actual feeding, danger signals, walking, damage and wounds have priority. Riverwardens keep dives, fish strikes, water rolls and bubble trails for the shallows. No turn, gameplay random number or save change is required to play an idle.

## Integration

The live ground renderer uses the 12 Hz body clock. It keeps a watch per visible animal through repaints, keyed weakly so that a departed creature is free to be collected. Ordinary animals wait roughly two to six seconds before their first performance. A cycle covers all ten gestures before repeating when watched uninterrupted, or six for a Riverwarden on dry land. A move, attack or loss of visibility interrupts the performance. To stage a review, set the creature’s optional integer property `WildlifeStudy` to 1–10 for a single loop or 11 for all ten in order. Leave it unset in ordinary play.

The [animation generators](../../../../Tools/Live16x24/Wildlife) use Python 3 and Pillow. From the repository root run `python3 -B Tools/Live16x24/Wildlife/build.py`. Pass a directory as an extra argument for a separate export. [The sheets](../../../../Assets/Resources/Sprites/Live16x24/Wildlife) include regional day and night art for the grazer and frog, and a separate grove moth. Each sheet has eighteen 32×32 frames per row and two rows per behavior. The centered drawing has an eight-pixel margin on either side of the 16-pixel body for limbs and small visitors. Frame indices start at zero from the top left. The renderer keeps the original tile pivot, terrain, visibility, tint and collision rules.

### Reedback Grazer

1. 0:00 · Clover tug
2. 0:03 · Scratch the cheek
3. 0:06 · Swat a fly
4. 0:09 · The passenger
5. 0:12 · Spring heel
6. 0:15 · Fold for a nap
7. 0:18 · Seed shower
8. 0:21 · A vole underfoot
9. 0:24 · Nose to nose
10. 0:27 · Foreleg stretch

### Furrowstalker

1. 0:30 · Mouse in the row
2. 0:33 · The last gnat
3. 0:36 · Cricket pounce
4. 0:39 · Long stretch
5. 0:42 · Wind the scent
6. 0:45 · Dig for grubs
7. 0:48 · Dust bath
8. 0:51 · Tail for a pillow
9. 0:54 · Wash behind the ears
10. 0:57 · Chase the tip

### Gin Frog

1. 1:00 · Gnat catch
2. 1:03 · Brood scramble
3. 1:06 · Throat drums
4. 1:09 · Eye wash
5. 1:12 · Spring and land
6. 1:15 · Sleepy pile
7. 1:18 · Flick a leech
8. 1:21 · Midge cloud
9. 1:24 · Dew drop
10. 1:27 · Side shuffle

### Riverwarden

1. 1:30 · Basking gape
2. 1:33 · Eyes above water
3. 1:36 · Silver catch
4. 1:39 · Little passenger
5. 1:42 · Tail sweep
6. 1:45 · Shake the weed
7. 1:48 · Belly roll
8. 1:51 · Carry the young
9. 1:54 · Bubble trail
10. 1:57 · Lily blind

### Pricklebrow Gecko

1. 2:00 · Polish an eye
2. 2:03 · Nest salute
3. 2:06 · Shed skin
4. 2:09 · Tail lure
5. 2:12 · Beetle stalk
6. 2:15 · Sand rub
7. 2:18 · Push-up display
8. 2:21 · Tuck and sleep
9. 2:24 · Scratch an itch
10. 2:27 · Nest litter

### Brittle Hound

1. 2:30 · Salt pan howl
2. 2:33 · Shed the crust
3. 2:36 · Hind foot itch
4. 2:39 · Play bow
5. 2:42 · Double back
6. 2:45 · Catch the sun
7. 2:48 · Heat pant
8. 2:51 · Pick out a splinter
9. 2:54 · Scorpion sidestep
10. 2:57 · Hollow in the salt

### Sima Steward

1. 3:00 · Map the dark
2. 3:03 · Scatter seeds
3. 3:06 · Hover check
4. 3:09 · Head under wing
5. 3:12 · Loose feather
6. 3:15 · Oil the flight feathers
7. 3:18 · Crack a fruit
8. 3:21 · Follow the lantern
9. 3:24 · Tuck a twig
10. 3:27 · Courtship steps

### Grove Lantern Moth

1. 3:30 · Three light bars
2. 3:33 · Shed lantern dust
3. 3:36 · Spore chase
4. 3:39 · Sip of dew
5. 3:42 · Comb the feelers
6. 3:45 · Falling leaf
7. 3:48 · Lantern fold
8. 3:51 · Courtship spiral
9. 3:54 · Crosswind
10. 3:57 · False eyes

### Cave Bat

1. 4:00 · Echo sweep
2. 4:03 · Ear scratch
3. 4:06 · Roost inversion
4. 4:09 · Midge catch
5. 4:12 · Wing blanket
6. 4:15 · Yawn
7. 4:18 · Barrel roll
8. 4:21 · Cave drip
9. 4:24 · Air brake
10. 4:27 · Check for mites

### Giant Spider

1. 4:30 · Spinning wheel
2. 4:33 · Silk drop
3. 4:36 · Snagged foot
4. 4:39 · Tremor test
5. 4:42 · Bundle a fly
6. 4:45 · Carry the brood
7. 4:48 · Brush the eyes
8. 4:51 · Warning arch
9. 4:54 · Balloon silk
10. 4:57 · Nursery net
