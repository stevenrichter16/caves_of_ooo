# Windward • Dune Belt, December 19

[Watch both crossings, the harvest and the loss of cover](Windward.mp4) • 34 seconds, 1080 square, silent. The film uses crops of foreground play at 24 frames per second with pauses for reading. The final break sequence branches from the save under the cloth.

The two sides of the pass offer different choices. The east ridge has nine sheltered tiles where travelers can avoid glare and diving attacks. The spur to the west has a harvest and a second way out. The sand below stays open for anyone going straight through.

## Three matched arrivals

The upper image of each pair is the previous build. The lower image is Windward. These are full map viewports at normal zoom. The three fresh sites used the same isolated seed 65 save, camera, staged order and daylight clocks in both builds. No weather override. The entry address and time were controlled. Steps, pursuit, combat, harvest and damage used ordinary game actions.

**(0,14) at tick 39,660.** Two ends face the low pass. Follow the cuts in the sand left for ribs or right for shelter.

![Paired crests before and after](notch.png)

**(19,14) at tick 39,700.** A single stair tucked into the end of the taller slope opens toward the hollow. The other stair comes down beyond the cloth.

![Short stepped slopes around a hollow](sweep.png)

**(3,15) at tick 39,740.** The long crest turns past broken stone. On the low side a sky-sari marked the player. The dive missed, then the bird killed the player in close combat. The two single ridges were sampled at arrival. Only the paired pass got the full walk.

![Long lee slope with the low wall behind it](lee.png)

The reference studies suggested framing a rock or making short terraces. Here the existing sand determines the silhouette. No rock was moved into a path. A complete connected crest can take a walkable cap if its original support, two clear cuts and activity all fit. A second opposing spur can stand across the gap. If any required route fails, the plan is discarded. The first art pass buried some side steps and left a broad empty sheet of sand. The finished lip has brighter treads, sparse stones and shallow lines that drift a pixel over several tiles. The slightly stronger contact shadow sits under the raised face. The lower actor layer stays clear of the steps.

## One walk, both ridges

1. At (0,14) the player took a healing tonic, slipped around the low crest, evaded a dive and reached (43,19). A snake killed the merchant in the background. The lateral step east led to the awning at (49,19). The sky-sari lost sight of the player. Look confirmed that dives were blocked. Three turns under the cloth left the existing Parched effect in place. Walked down at (54,21) onto sand at (54,22).
2. Crossed west to (42,22), climbed left, reached (37,20) and harvested two bones from (36,20). Continue restored both in the pack and the empty harvest spot. Followed the top to (23,20), walked down to (23,23), staged night at tick 45,670 and took the same stairs back up.
3. In a separate Continue from (49,19), stepped east and used Break six times. The cloth first split at 9/12 HP and tore further at 4/12. At zero the poles, cloth, shadow and Look cover line cleared. Walked out to the same (54,22) low tile. Neither cut depends on the canopy.

![East side stair, shade and south exit](climb.png)

![Look confirms cover with existing thirst](shelter.png)

![Before and after harvest and the far stair after Continue](bones.png)

![Far end by day and at staged night before and after climbing](return.png)

![Cloth intact, split, torn and destroyed](cloth.png)

## Reachability and saves

All 820 targeted EditMode checks passed in the final isolated run, including the Dune Belt, upper level movement, the Beating, sky-sari behavior, shade and Combat Momentum. The site survey used five fixed seeds on populated ordinary Dune Belt sites. Named and protected locations are outside this sample. Each raised site has one standing cloth. A paired site also has a harvestable bone pile. All 79 independent tops have two connections apiece. Each cave entrance counted here is reachable on the original low route.

| Seed | Raised / ordinary | Paired | Cave entrances on raised sites |
|---|---:|---:|---:|
| 1 | 12 / 14 | 0 | 6 |
| 17 | 14 / 14 | 7 | 10 |
| 64 | 12 / 12 | 2 | 7 |
| 65 | 14 / 14 | 2 | 6 |
| 777 | 14 / 14 | 2 | 7 |
| Total | 66 / 68 | 13 | 36 |

The movement checks cover entrances, ground exits, the focal point, stairs, every usable upper cell, clear approaches and return after removing the cloth. A snake can occupy a foot temporarily. The alternate way out still works. Foundation removal and permanent obstacles at the steps are guarded. Further checks cover a damaged awning after save, destruction, exposure, overflow onto the correct floor, a marked dive meeting fresh cover and a threatened merchant stepping into shade on an AI turn. The merchant and dive checks used controlled game entities in EditMode. No spontaneous merchant rescue is claimed for the foreground walk.

The first dive test needed its bird repositioned on a valid crest tile after the stairs moved. The merchant test needed its active zone assigned for the AI to take a turn. The tests also uncovered floor selection errors in dive resolution and evasive movement. A mark, landing and search for nearby cover now use the appropriate walk level.

| Isolated save comparison | Visible rows matched | Differences |
|---|---:|---:|
| Old flat arrival at (3,15) | 2,469 | 0 |
| New arrival at (3,15) after death and reload | 2,470 | 0 |
| Under cloth at (49,19) | 2,525 | 0 |
| After harvest at (37,20) | 2,538 | 0 |

These compare multisets of visible survey rows. Look, inventory, physical position and subsequent actions were checked separately. Already visited ground keeps its old shape. No personal save or primary editor was used.

## Desktop cost

| Matched operation | Earlier writes | Windward writes | Earlier ms | Windward ms |
|---|---:|---:|---:|---:|
| First arrival | 8,094 | 8,426 | 61.06 | 58.13 |
| Second arrival | 8,451 | 8,655 | 16.13 | 18.05 |
| Third arrival | 7,978 | 8,218 | 15.49 | 18.12 |
| Three steps east, per paint | 612 | 612 | 12.14 | 12.84 |

Fresh arrivals add writes. The matched walk still checks 2,000 cells each step and updates 60 fog cells over three uploads in either run. Each arrival uploads the changed fog sheet once. Individual times are short samples, with no demonstrated speedup. The six cloth strikes took 74–85 checks, 81–101 writes and 1.63–1.96 ms per paint including other actors, with no fog uploads. The last strike cleared the footprint in one paint. Three waits in shade averaged 77 checks. Harvest still triggered 2,000 checks and 594 writes. Staging night triggered a full lighting refresh. No map passes or fog uploads in the sampled idle or Look return intervals.

Cloth states are cached in the zone art sheet. A state change invalidates the nine affected tiles. Lighting, fog and weather still share some information between heights. Structural sand remains protected. Unity still reports the existing ComputeBuffer disposal warning on shutdown. No long memory soak or exhaustive seed survey was performed.
