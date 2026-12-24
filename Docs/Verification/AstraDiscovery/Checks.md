# Game checks and evidence register

## First revision · 24 December 2026 UTC

The original play and the controlled checks took place in separate applications. See the [game pins](README.md#games). The operator used ordinary keys and inspected the game's implementation. The explorers chose their own actions in their own saves.

**Soil and splash.** [734970e37](https://github.com/stevenrichter16/caves_of_ooo/commit/734970e37492f849930b7fe4b3a2b6c9f1f6734d). Repeat the first 60 taps with a Bombardier in each version. Plant two grass plots in the same row at x40 and x35. Stand at x34. Look east to the first plot, then fire east along a clear line. The ground was unprepared grass and no creature intercepted the shot. Both runs had rain in the HUD and a dry destination before firing. This is a controlled input comparison across two worlds, without a claim that every other variable was identical.

| View | Original | Revised |
| --- | --- | --- |
| 38, Examine at x40 | Dry | Dry |
| 42, lob | No turn advanced | Visible burst six cells away, tick 70 to 80, cooldown started |
| 51, x40 | Dry | 9 growing rounds of water, 39 until maturity |
| 59, x35 | Dry | Dry, 40 until maturity |

One of ten supplied rounds had already passed. A separate cold launch continued from the saved game. All 14 recorded checkpoint state fields agreed. At 11 the soil still had 9 rounds left. After ten waits it was dry with 30 remaining at 32. From x37, cast Conjure Rain at 46. Both crops now reported enough moisture, with 29 and 39 rounds to harvest at 52 and 60. At 96 and 109, each pile offered two gladroots. This supports a time-limited effect and an independent longer-lasting option. It does not show that B understood the trajectory.

**Cargo.** [1dc008491](https://github.com/stevenrichter16/caves_of_ooo/commit/1dc00849158552a9afaa6a89358032512e1f9a5a). Recover the cellar's fire clay, put both units in the small box and hire the porter on the standard route. At 127 the quote was 8 from a purse of 60. At 132 the porter held the box. X opened Examine at 133 without advancing past tick 910 or cancelling. Close, reopen and choose R at 139. By 156 the log confirmed the same box's return and the purse held 59. The carrier retained the earned pickup fee.

**Fire.** [9bcd48563](https://github.com/stevenrichter16/caves_of_ooo/commit/9bcd48563b042677e6f7131478a821fce69890f8). In the cargo game, reclaim a beam, build a campfire, add timber. At 156, 10 fuel, no flame, rest unavailable, 25/40 HP. A direct Kindle hit changed the log and the menu. At 161, 9.5 fuel, about 19 turns of flame, rest available, tick 990 to 1000, cooldown 5. Rest restored 15 HP. At 164 the player was at 40/40 and the empty fire no longer allowed rest. This checks a use for the flame beyond the ignition text.

### Verification

Unity 6000.3.4f1 EditMode, isolated project, game changes matched against the base. Initial failures and fixture corrections are in [Reviews](Reviews.md). The combined run passed all 857 distinct cases from 26 fixtures with a successful process exit. The coverage included targeting, obscured contact, crop time, ordinary watering, rain, lighting and cooling, finite fuel, placement, porter orders and existing menu controls. This was a selected regression run. The full project suite is much larger.

Each game revision first passed an A–B–A–B–A isolation exercise in two disposable products with 25 verified receipts and five clean exits. These letters refer to products in a technical check. All closed keyboard sessions below passed full [offline verification](Protocol.md#rechecking-a-recording). The counts include startup and shutdown receipts. The revised water session also saved once more at 62. Each new session restarts frame numbering at 1.

| Private artifact | Count | SHA-256 of receipt stream or named artifact |
| --- | ---: | --- |
| Base isolation, recorded proof digest | 25 | `a15af582ef1a566423ba1d515feec98d43e026fdc9a51ecbb50c532f0620487c` |
| Revised isolation, recorded proof digest | 25 | `e51bf9356e39e81388f5f6549ae5fcee17693b22e7d8f173014640dbb6162bca` |
| Combined EditMode XML | 857 | `1fde043d7077460eaa0b857f6952d7794893c557301298eb2c708369d6c22959` |
| Operator smoke | 8 | `bf4c1eba6e4f5600dc6fae2f35a1ebcef36561ec030a7aefb954ad19caf6ba91` |
| Water, original | 62 | `c78cf130ec41b55048ce64c65f839c37054c8095e11bf9174676490c419d8557` |
| Water, revised | 63 | `21cbcf06d4caa895073b0a202f44ea4a5f30fa642fa57d22f3872be1c2155970` |
| Water, cold continuation | 112 | `83c06e263a2957058a022cb1c644eb113299d0d60f70377ea9838a4e6c379bf4` |
| Cargo and campfire | 167 | `b651815258d579d5f0ee00e73a7889607f2e94e423cc4dcaaf5a0bbecc3163c4` |

The hashes are locators for the operator. External readers can check the code and EditMode fixtures. The private recordings, screenshots, responses and saves are omitted.
