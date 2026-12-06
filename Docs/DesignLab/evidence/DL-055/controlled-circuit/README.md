# Synthetic Ground Surge circuit

These disposable replay forks compare one off-axis creature across three ground layouts in Caves of Ooo. A native Unity 6000.3.4f1 batch ran the actual skill and inventory commands from source `54b31bf226df746aa5ba85dc07127c44a9f36e2c`. The source was the earned DL-054 T4660 checkpoint, seed 84, `Overworld.5.6.0`. Source quicksave SHA-256 is `97bc9e345f86fa758eb8efd6cd876bf8c5421b4a3bf0f44a2602242038ad4e65`.

## Layout

The fixture removes existing entities and tile state from a 19 × 19 patch and places the original player at (40,12). It places an actual `WaterPuddle` and a hostile `MarlbackScrabbler` at (41,10). Water projects from the pool entity using normal placement. The same serialized scrabbler, with 15 HP, appears in each trial. The visible gap at (41,11) lies between the eastward surge and the scrabbler. The four direct wave cells run from (41,12) to (44,12). No body lies in the direct line.

For dry ground, the gap starts empty. For brine, the fixture spends one glimmer-brine with the offered `spread brine northeast (1 item)` inventory action. For natural water, the fixture places a second water puddle at the same gap. It charges the caster no brine. The fixture gives one real brine if the source pack contains none. Dry and natural-water saves retain it. Clearing the patch, relocating the player, adding the creature and pools, and providing the stock are synthetic setup. The three states share the same pre-cast T4660 clock. The fixture omits a separate end-of-turn phase for placing the brine to keep timing matched.

## Native results

| Prepared gap | Brine spent | Target HP | Contact | Immediate condition |
| --- | ---: | --- | --- | --- |
| Dry | 0 | 15 → 15 | None | No Electrified |
| One brine film | 1 | 15 → 5 | Indirect | Electrified, stun message |
| Natural water | 0 | 15 → 5 | Indirect | Electrified, stun message |

The target stayed at (41,10) in all three casts. All three printed “Your ground surge crackles across bare ground.” Dry ground printed only that line. Both conductive cases also printed “marlback scrabbler is electrified!” and “marlback scrabbler is stunned!” The native measurement is immediately after the actual spell command and before the normal end-of-turn AI, other movement or tile aging. Continued desktop play may change HP, positions, or effect durations. Each discharge can visit the conductive network in both passes of `ZoneTileStateSystem.ResolveWorld`. The reported 10 is the observed HP loss in this fixture.

## Replay in the signed player

Use one fresh private replay profile per condition. Its saves directory is `Library/Application Support/CavesOfOooPlaytests/Caves of Ooo Wilderness Pilot/Saves` relative to that profile. Copy one of the following game-ID directories into that private directory with both files intact. Each contains `Quick.sav.gz` and `Quick.json`. Use Continue, select ability 4 (Ground Surge), then east (Right arrow). The aim proceeds from (40,12). Look at the scrabbler one square east and two north, and at the gap one east and one north. Use a new private copy of the same pre-cast fork for another trial. Only the native deserializer and command path have been tested here. Signed-player UI evidence is a separate observation.

| Result directory | Private game ID | SHA-256 of Quick.sav.gz |
| --- | --- | --- |
| dry-gap | `de550000000000000000000000000001` | `9ee706bdb8372c406aed4236dbf5f21cda2925d0d1043129b3d101b9bf57804d` |
| brine-gap | `de550000000000000000000000000002` | `c6b00903fa13654d988f3191fbf3dcb5f855887e52390eecc0f90107fc7b8f33` |
| water-gap | `de550000000000000000000000000003` | `4df1c0964b836e7edecdb6c68110874fcfead92c2a68e9d03fe90a101e1e26e0` |

The baseline [measurement log](native-results.txt) records values before normal turn-end movement or damage. Each private game-ID directory includes its quicksave and metadata.

## The hit that actually killed the scrabbler

A second native probe on `6ecee3875` cold-loaded the two conductive saves independently. An observer at the committed-damage callback recorded the source, HP and call stack without modifying damage. The ordinary Ground Surge command was followed by the input handler's actual turn-payment routine. The two hits during the cast each dealt 5. A third 5-damage hit, delivered by the tile reaction on the target's water square as the player's turn ended, killed the scrabbler. Its attacker was null. The creature's lingering electrical status had dealt no damage before death. Both runs ended on T4670 with a corpse in the puddle. The brine fork retained seven turns of film on the adjacent connecting square. The signed build supplies the separate player-visible and loot evidence. [Damage callback transcript for both saves](lethal-order.txt)
