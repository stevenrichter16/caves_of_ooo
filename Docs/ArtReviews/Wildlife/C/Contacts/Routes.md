# Every controlled encounter

[Main review](README.md) · [All starting cells, clocks and outcomes](Routes.csv) · [Original control guide](Before/README.md) · [Separate mixed results](Mix/README.md)

Each link plays five consecutive encounters in the Unity player at 1280 × 800 and 1× camera. View the 1× game before using the [comparison](Comparison.mp4) or [direction study](Directions.mp4). Each film preserves the unscaled timing of every captured frame. Zone loading pauses are removed. Times are in seconds from the beginning of the film. There is no audio.

**First 16 pairs.** Viper, Sari Snake, Scorpion, Magpie, Reedfrog. The compass point is the direction from animal to traveler. **Last three pairs.** Common Viper, night field Viper, field Sari Snake, common Reedfrog, night marsh Reedfrog. These rows cover the other five bodies.

| Direction toward traveler | Result | Control | Candidate |
| --- | --- | --- | --- |
| West | damage | [Before](Before/west/RealTime.mp4) · [Times](Before/west/Shots.csv) | [After](After/west/RealTime.mp4) · [Times](After/west/Shots.csv) |
| East | damage | [Before](Before/east/RealTime.mp4) · [Times](Before/east/Shots.csv) | [After](After/east/RealTime.mp4) · [Times](After/east/Shots.csv) |
| North | damage | [Before](Before/north/RealTime.mp4) · [Times](Before/north/Shots.csv) | [After](After/north/RealTime.mp4) · [Times](After/north/Shots.csv) |
| South | damage | [Before](Before/south/RealTime.mp4) · [Times](Before/south/Shots.csv) | [After](After/south/RealTime.mp4) · [Times](After/south/Shots.csv) |
| Northwest | damage | [Before](Before/nw/RealTime.mp4) · [Times](Before/nw/Shots.csv) | [After](After/nw/RealTime.mp4) · [Times](After/nw/Shots.csv) |
| Northeast | damage | [Before](Before/ne/RealTime.mp4) · [Times](Before/ne/Shots.csv) | [After](After/ne/RealTime.mp4) · [Times](After/ne/Shots.csv) |
| Southwest | damage | [Before](Before/sw/RealTime.mp4) · [Times](Before/sw/Shots.csv) | [After](After/sw/RealTime.mp4) · [Times](After/sw/Shots.csv) |
| Southeast | damage | [Before](Before/se/RealTime.mp4) · [Times](Before/se/Shots.csv) | [After](After/se/RealTime.mp4) · [Times](After/se/Shots.csv) |
| West | miss | [Before](Before/miss-west/RealTime.mp4) · [Times](Before/miss-west/Shots.csv) | [After](After/miss-west/RealTime.mp4) · [Times](After/miss-west/Shots.csv) |
| East | miss | [Before](Before/miss-east/RealTime.mp4) · [Times](Before/miss-east/Shots.csv) | [After](After/miss-east/RealTime.mp4) · [Times](After/miss-east/Shots.csv) |
| North | miss | [Before](Before/miss-north/RealTime.mp4) · [Times](Before/miss-north/Shots.csv) | [After](After/miss-north/RealTime.mp4) · [Times](After/miss-north/Shots.csv) |
| South | miss | [Before](Before/miss-south/RealTime.mp4) · [Times](Before/miss-south/Shots.csv) | [After](After/miss-south/RealTime.mp4) · [Times](After/miss-south/Shots.csv) |
| Northwest | miss | [Before](Before/miss-nw/RealTime.mp4) · [Times](Before/miss-nw/Shots.csv) | [After](After/miss-nw/RealTime.mp4) · [Times](After/miss-nw/Shots.csv) |
| Northeast | miss | [Before](Before/miss-ne/RealTime.mp4) · [Times](Before/miss-ne/Shots.csv) | [After](After/miss-ne/RealTime.mp4) · [Times](After/miss-ne/Shots.csv) |
| Southwest | miss | [Before](Before/miss-sw/RealTime.mp4) · [Times](Before/miss-sw/Shots.csv) | [After](After/miss-sw/RealTime.mp4) · [Times](After/miss-sw/Shots.csv) |
| Southeast | miss | [Before](Before/miss-se/RealTime.mp4) · [Times](Before/miss-se/Shots.csv) | [After](After/miss-se/RealTime.mp4) · [Times](After/miss-se/Shots.csv) |
| West, alternate bodies | damage | [Before](Before/river/RealTime.mp4) · [Times](Before/river/Shots.csv) | [After](After/river/RealTime.mp4) · [Times](After/river/Shots.csv) |
| East, alternate bodies | damage | [Before](Before/bank/RealTime.mp4) · [Times](Before/bank/Shots.csv) | [After](After/bank/RealTime.mp4) · [Times](After/bank/Shots.csv) |
| Alternate bodies | miss | [Before](Before/ripple/RealTime.mp4) · [Times](Before/ripple/Shots.csv) | [After](After/ripple/RealTime.mp4) · [Times](After/ripple/Shots.csv) |

The test sets the marks and combat random seed before resolving a real adjacent attack. The world turn stays fixed during each recording. The same traveler continues through all five scenes of a reel. The camera, lighting, weather inputs, health, route, seed and resolver result are checked in pairs. Cosmetic phase and the exact real-time interval between rendered samples can still vary.

Each folder includes a RealTime.csv of sample times and a clock check in real-ffprobe.json. The [action audit](Checks/Actions.csv) follows the attacker. The body and idle columns in the individual Shots.csv files describe the traveler's response. Each first sample has index zero. Inspect the linked clips at their recorded speed for timing. Frame capture itself can delay presentation. Use the [uncaptured tests](Checks/README.md) for performance.
