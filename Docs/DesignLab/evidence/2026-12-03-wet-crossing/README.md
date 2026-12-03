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

## Direct and wide routes from one arrival

A second fresh Hurler saved on arrival at tick 70. On the direct route, 25 dry steps and one pickup recovered the original cache at tick 330. The traveler finished with 31/40 HP, both starting tonics and 65 drams. Both scrabblers still had 15 HP. A disk reload retained the empty crate and its contents in the player's possession, with the coins converted to drams. [Keyboard record](direct-and-wide.json.gz)

Loading the same arrival restored the player's holdings, health, position, clock, cache stock and both guards. This time the traveler accepted any dry detour that kept two cells clear of a live threat, falling back to narrower clearance when needed. Replanning around moving wildlife led away from the crate. After 120 paid actions the traveler still had 35 HP but was at (38,24), short of the original stock. The run passed six of eight checks. The two missing checks concern pickup and restoration on this route. F6 restores the recorded game state. Future enemy decisions can differ. [Matched F5](matched-arrival.sav.gz)

An earlier attempt reached 10 HP at (60,24). A safety stop in the verification driver prevented the traveler from using the carried tonic. That traveler was alive when recording stopped. The later driver allows ordinary low-health actions and records deaths. The direct and wide comparison ran at tested source `40b56a807`. [Earlier recorder stop](low-health-recorder-stop.json.gz)

## Finding the first earned point

The first journey to earn the Hurler’s point stopped at (38,12) on the return to the cellar. The traveler still had 40 HP, but the driver refused to take an open step beside a scrabbler. Allowing the traveler to pass within contact range carried a new run through the meal pickup. At tick 3240 a friendly dog occupied the surface stair. The fourth award still depended on harvesting the original mature sootroot below. Neither stopped run earned the comparison point. [First route refusal](first-point-route-stop.json.gz) · [Occupied stair](first-point-occupied-stair.json.gz)

A third first-point traveler spent both starter tonics in the cellar. At tick 2840 the traveler had 8 HP after passing the same guard again. The driver stopped at its 10-HP threshold. The ordinary route still needed to bring the kitchen meal and mature crop home. [Depleted-tonic attempt](first-point-depleted-tonics.json.gz)
