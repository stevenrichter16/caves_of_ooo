# The wet crossing without a skill purchase

The question for the first DL-016 playtest was whether a Hurler needs either proposed investment to recover this worksite’s finite stock. In a fresh seed-29 game the traveler selected the ordinary Hurler, arrived by atlas at (40,12) and reached the crate by walking on dry ground. They took no skill, attacked neither guard and spent no tonic. The guards still imposed a cost.

| From local arrival through pickup | First ordinary trial |
| --- | ---: |
| Steps and paid pickup | 28 steps, 1 pickup |
| Elapsed local ticks | 290 (70 to 360) |
| Traveler HP | 40 → 21 |
| Healing tonics | 2 → 2 |
| Drams | 50 → 65 |
| Skill points | 0 → 0 |
| Original scrabblers at pickup | Both alive, 15 HP each |

The crate at (66,22) yielded one stoneburr seed, two emberwheat, one claspbean pulp and a Shattered Rime grimoire. Its three gold coins converted to 15 drams. The actual cache still had all six source stacks when the traveler opened it. F5/F6 restored the emptied crate, holdings, position and stats. The five native checks passed. Of 31 local inputs in the full session, 29 were spent after arrival through collection. Two atlas steps were recorded separately. The receipt includes a scrabbler killing a magpie on tick 160. The player had no assigned duty to that bird. [Ordinary run](generalist-first.json.gz) · [Arrival](generalist-arrival.png) · [Original crate](generalist-cache.png) · [After restoring](generalist-restored.png)

Both the unrestricted shortest path and the path that excluded wet squares took 25 steps on the static generated graph. Live pathing could see the full map and preferred clearance from nearby enemies when that added at most two steps. Because wildlife acts between inputs, the static search does not predict the traveler's actual loss of health. The demonstration used normal paid keys, a known seed, guided pathfinding and an isolated save folder. [Geometry check](route-geometry.json)

The first ordinary run used tested source `d442026622a530cc64c4dae951247920fb4652d0` and the marked Unity 6000.3.4f1 verification clone. Invoke `CavesOfOoo.Editor.SpreadDiscoveryNativeBatch.LaunchWetCrossingHurlerBaseline()` there to start a new run. The archived arrival F5 has SHA-256 `0d55b1642064a9efa024efc2f3d45b8b58115e7397395536ca69dea6808ecfaa`. [Arrival save](generalist-arrival.sav.gz)
