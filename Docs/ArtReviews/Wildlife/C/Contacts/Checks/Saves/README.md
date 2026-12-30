# C wildlife after loading

[Paid input](Actions.csv) · [Quick slot pairs](Checks.csv) · [Load intervals](Holds.csv) · [All submitted frames](Frames.csv) · [Builds](Builds.json) · [Event and state traces](Evidence.zip) · [HP losses in event order](Damage.csv)

Of 10 Quick checkpoints (v9), 10 followed an animal attack. The attack sheet was visible in 5 checkpoints.

The 30 loads covered 1,488 displayed frames. Each hold lasted at least 524.1 ms. The player, animal, tick, health and energy stayed fixed throughout. Effects matched on the first and final frames. Every sampled frame after loading used a standing sprite with an identity transform. No strike was active. The logged callbacks contain no repeated input, attack, damage, wildlife cue or combat sound during loading and observation.

10 transferred copies were read across builds. Each receiving player saved and loaded the imported checkpoint again.

| Source | Animal | Origin | Inputs | Last input tick | Attack tick | Ready tick | Impact HP | Other HP loss | HP left | Checkpoint body |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| CBaseS | Viper | resident | 1 | 3610 | 3618 | 3620 | 3 | 1 | 36 | Peat Works 1886 |
| CBaseS | SariSnake | placed | 2 | 3620 | 3620 | 3630 | 1 | 3 | 36 | Live16x24 static SariSnake |
| CBaseS | Scorpion | resident | 1 | 3610 | 3620 | 3620 | 0 | 0 | 40 | Scorpion |
| CBaseS | Magpie | resident | 2 | 3620 | 3620 | 3630 | 1 | 0 | 39 | Live16x24 wild magpie |
| CBaseS | Reedfrog | resident | 2 | 3620 | 3620 | 3630 | 0 | 0 | 40 | Peat Works 1887 |
| CR5 | Viper | resident | 1 | 3610 | 3618 | 3620 | 3 | 2 | 35 | Wild strike 14 0 |
| CR5 | SariSnake | placed | 2 | 3620 | 3620 | 3630 | 6 | 0 | 34 | Wild strike 16 0 |
| CR5 | Scorpion | resident | 1 | 3610 | 3620 | 3620 | 3 | 0 | 37 | Wild strike 18 0 |
| CR5 | Magpie | resident | 4 | 3640 | 3640 | 3650 | 0 | 0 | 40 | Wild strike 19 5 |
| CR5 | Reedfrog | resident | 2 | 3620 | 3620 | 3630 | 1 | 0 | 39 | Wild strike 21 0 |

Input numbers refer to the surviving attempt. No challenge needed a reset. An attack can share the tick of an input or the return of control. Its event comes after the final input and before the ready marker with the animal as current actor. Actions.csv gives the zero-based event positions, action ID and frame numbers.

Impact HP counts positive weapon receipts within that action. The other column is the remaining loss. Without a positive receipt the save probe cannot tell a miss from a harmless contact. Active effects and damage outside the action have separate fields. A new effect alone does not identify the cause of an HP decrement.

## Conditions

Seed 65, initial tick 3610, 1280 × 800 at normal zoom. The traveler stands one cell west of the animal. Period waits for a hostile animal. Left trigger and left shoulder with the stick east challenge a passive resident. Local cases within a session branch from a pristine checkpoint. Each import uses a new private root. The state checks include owner, position, health, energy, facing, effects, target, hostility and goal memory. Slot checks cover metadata, both SHA-256 digests, compressed integrity, version, session identifiers, zone, seed and end marker. The checks end before another input. Future rolls, boot menu behavior, untested wire formats and full-world equivalence remain unverified.

## Observation by reader

| Source | Reader | Session | Loads | Frames | Shortest hold (ms) |
| --- | --- | --- | ---: | ---: | ---: |
| CBaseS | CBaseS | local | 5 | 266 | 525.008 |
| CBaseS | CR5 | cross | 10 | 485 | 524.187 |
| CR5 | CR5 | local | 5 | 248 | 524.241 |
| CR5 | CBaseS | cross | 10 | 489 | 524.207 |

Each held sample was checked for foreground identity, visibility, a legal standing rectangle, the absence of an active strike and a neutral transform. The Scorpion’s ordinary tail loop may advance on the same standing tile. The checkpoint pictures stayed private. Frames.csv records a digest for each saved picture.

- CBaseS at `98f77bee1e109a49821146b3f955f703e1082c62`
- CR5 at `5e65468bc0ad99cc5ef0005b50eac7cc8d319a80`
