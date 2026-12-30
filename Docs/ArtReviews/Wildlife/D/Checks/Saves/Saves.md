# Wildlife D save transfers

[Owner records](Paint.csv) · [Slot digests](Checks.csv) · [Builds](Builds.json) · [State, input and paint traces](Evidence.zip) · [Owners](Owners.png) · [Warnings](Warnings.png)

| Player | Commit |
| --- | --- |
| D0save | `59c83db895283bae47368bbe3f83fdc8a126ab32` |
| D5 | `1c3007a6ce2f594773fbe8a0d4ed228a304a6f93` |

## Transfers and scope

Both directions passed for the 5 listed cases. Each of 10 fresh source slots passed its own local load. Each then loaded in the other build. All 10 imports could be saved again and reloaded there. Each launch used a separate private root.

The player ran at normal zoom in the 1280×800 Flat16x24 view. The harness staged only the traveler’s entry and initial tick. The residents came from world generation or the Stump arrival event. The fixture used QuickSave and QuickLoad. The standalones checked the slot identities and hash pairs, loaded distinct world objects, rebound live owners and resumed from the player’s input. An independent reader confirmed the metadata, binary prefixes and compressed data integrity. The original save files remain private.

Each comparison checks the stable fields of one source save after loading. These include world, seed, tick, player and creature identities and coordinates, HP, energy, facing, brain target, pending target and warning state. It also checks that the traveler and creatures own their visible tiles. Different art is expected on the two builds. This test does not assert identical random outcomes, entire world equality or byte-identical resaves. Rendering costs are measured separately.

| Case | Seed | Zone | Traveler | Tick | Visible owners |
| --- | ---: | --- | --- | ---: | --- |
| summit | 65 | 2.3.0 | (39, 11) | 3610 | SkySari (36, 4), BrocchiniaSentinel (19, 18), SummitSinger (17, 8) |
| maw | 65 | 17.0.0 | (28, 12) | 3610 | MawToad (28, 2) |
| glass | 64 | 2.1.0 | (65, 17) | 3610 | GlasspaneFrog (47, 9) |
| warning | 65 | 2.3.0 | (39, 11) | 3630 | SkySari (36, 4) |
| crest | 65 | 2.3.0 | (39, 11) | 3640 | SkySari (36, 4) |

## Reading the captures

The columns show entry, same-build control, cross-build load and cross-build resave reload, held for at least 420 ms after loading. Rows follow the case order above within each sheet, one per animal. The source player follows the build order above. The crops retain one source pixel per display pixel. The CSV and archive include first displayed frames as well as held frames.

The warning cases use ordinary keyboard waits until the Sky Sari has marked the player. Loading and holding the view spent no turn, replayed no attack and caused no damage. The actor, player, mark and live quarry reference survived. On resumption the traveler stepped left to (38, 11), waiting once more if needed. Each test observed exactly one miss over (39, 11) with unchanged HP. The mark cleared and input returned to the player at tick 3650. This checks the warning and dodge path. The separate encounter films cover damaging contacts.
