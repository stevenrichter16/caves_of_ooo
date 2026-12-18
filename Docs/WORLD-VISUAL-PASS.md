# World visuals • December 18 pass

The player returned priority to artwork across the world. Preserve world generation, saves and all working seasonal states. Record actual play and art gaps here. The seasonal gameplay queue is on hold.

## Scope

The surface grid comes from `WorldMapAuthoring.BiomeRows`. Counts include named sites. The 17 authored places and six mouths are listed separately so a shared wilderness change cannot close a site by accident. Check seed-specific lairs, road and river builders, named interiors and deeper floors separately. Earlier approved art remains the baseline.

| Biome | Chunks | Places | Mouths |
|---|---:|---|---|
| Spread | 142 | Sumphold (15,6), Tine (13,7), Gantry (7,8), Posy (5,9), Quillhold (14,9), Sill (10,10), Slip (16,11), Marrowstye (12,12), Tally (10,14) | Lampwell (12,3) |
| Grovelands | 43 | Morrowfast (3,6), Cinderhold (6,6) | the Deepest Cathedral (5,4), Olderdeep (4,6), Ginmere (2,7) |
| Sodden | 63 | the Quiet's Door (16,1), the Drowned Ledger (17,5) | Spivenor (16,4) |
| Beating | 107 | the Salt-Vault (15,15), Wellmeet (8,16), the First Tent (5,17), the Last Counter (18,18) | — |
| Overwrit | 23 | — | — |
| Stump | 22 | — | Stillleaf (2,4) |

### Surface playtest map

Coordinates start at (0,0) in the northwest. An uppercase letter is awaiting a visit in this pass. Lowercase means sampled on foot or by a controlled arrival. A sample covers only the details recorded in the log. The letters S, G, D, B, O and T follow the table order. Count the 80 by 25 cells in each chunk separately from these world addresses.

```
   00000000001111111111
   01234567890123456789
00 GGGGGGGGSSSSSDDDDDDD
01 GgTTTggSSSSSSDDDDDDD
02 GTTTTTGSSSSSDDDDDDDD
03 GTTTTTGGSSSSSDDDDDDD
04 GTTTTGGGSSSSSDDDDDDD
05 GGTTTTGGSSSSSSDDDDDD
06 GGGGGGGSSSSSSSSSDDDD
07 GGGTGGSSSSSSsSSDDDDD
08 GGGGGSSSSSSSSSSDDDDD
09 OOOGSSSSSSSSSSSSDDDD
10 OOOOSSSsSSSSSSSSSDDD
11 OOOOOSSSSSSSSSSSSSSS
12 OOOOOSSSSSSSSSSSSSSB
13 OOOOSSSsSSSSSSSBBBBB
14 BBOOSSSSSSSSSBBBBBBB
15 BBBBBSSSSSSSBBBBBBBB
16 BBBBBBBSBBBBBBBBBBBB
17 BBBBBBBBBBBBBBBBBBBB
18 BBBBBBBBBBBBBBBBBBBB
19 BBBBBBBBBBBBBBBBBBBB
```

## Review queue

- **Spread**. Furrows, meadows, wet margins and the scale of farms against towns.
- **Grovelands**. Follow the visible boundary from an orchard into the understory. Check the repeated grass tufts, thin vine barriers and floor around fruiting bodies. Preserve orchard shade and crown shapes.
- **Sodden**. Recheck vine runs, boardwalk joins, peat edges, shallow pools and rainy settlement silhouettes.
- **Beating**. Recheck sand steps, salt pans, protected sites and sun-bleached paths around camps.
- **Overwrit**. Use faint traces and restrained contrast while keeping threats legible. Read the lore first.
- **Stump**. Separate the slopes, wood and mineral surfaces. Check root joins, shadows and vertical transitions.
- **Underworld and interiors**. Follow the actual exits at each mouth. Track the rooms, caves, lairs, wall damage and fog separately from their surface entrances.

Keep matched gameplay images, the seed, controlled setup, action and result, and idle, local and full paint measurements. Use the same camera in the comparisons. Check both living and cleared states, nearby silhouettes, visibility boundaries and return travel.

## Field notes

The ordinary Spread catalog has 127 candidate addresses before runtime checks. Its exclusions include named sites, five opening areas and saved lairs. This is the scope of the shared renderer, not a count of playtests.

### December 18 • The Spread, worked fields

[Comparison images and verification](Verification/WorldVisualPass/Fields/README.md)

- Seed 65 at (12,7), (7,10) and (7,13). A grazer used to appear as a small letter g. Crops and cut rows looked much alike, with the same three stalks and an abrupt rectangle of dirt. The new art uses a low, reed-backed animal, three swaying amber heads, varied cut stalks, connected soil and worn grass at the outside edge. The traveler and snakes use their existing detailed bodies here.
- Flat water in the fields used to look like blue strokes drawn over undisturbed grass. Keep the shallow edge on every side, with the surface under the actor. Borrow the existing water-level artwork and keep mixed coatings and other states legible.
- After a grazer fed, preparing its spent row exposed two yellow marks over the new crop. The bed now shows the tilled soil, then the seeds, which stay visible after watering. Replayed on the same tile after Continue.
- The broad view still shows the generator's repetitive rectangular planting layout. Crop placement and all yields are unchanged. Check dry lanes and tree silhouettes at a field boundary, especially the sparse stand at (7,10). The new Gathering seed draft is separate and paused.

### December 18 • Grovelands in rain

[Orchard comparisons and verification](Verification/WorldVisualPass/Grovelands/README.md)

- Seed 65 in (1,1), (5,1) and (6,1). Eight tree shapes, small crowns in crowded spaces and boughs that taper around actors and neighboring trunks. Keep the actual apple stage and dapple when a full canopy would break at fog. Here and in the Spread, join compatible shallow bog and brine surfaces. Keep the drinking seep separate.
- The ordinary woodland selector starts with 37 candidate addresses. It excludes two named places, three mouths and the protected Woven Doll scene at (1,6), then checks current map and lair eligibility. No named or underground site is counted by this pass.
- The most conspicuous remaining issue at (6,1) is the line of identical tiny grass tufts and isolated pieces of vine running through the trees. Look at the repeated purple caps, edges of the wet ground and the route across the grove at (5,1) as well. Keep the sparse central openings walkable. The orchard study does not cover settlements, deeper floors or all seasons.
- In the same (1,1) fight, Continue and two separate pickups now reveal a venom gland, coiled snake, then bare grass. The before/after strip is in the study above. The final direct pickup still redraws the full view, unlike the incremental refresh after using the pile picker. No additional chunk credited.
