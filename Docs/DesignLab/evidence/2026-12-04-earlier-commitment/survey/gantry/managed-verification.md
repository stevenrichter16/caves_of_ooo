# Gantry sand handling · managed verification

The unchanged game failed `OriginalGroundSackSplitsWithoutFullPickupAndSettlesWithoutWages` at the first player-visible assertion. The traveler backed six, accepted the original merchant’s job and stood beside the disclosed parcel with two pounds free. `GantrySplitSand` was absent from the world menu. NUnit recorded 1 failure in 1 case. The fixed game exposed the row, removed the six-pound original, added exactly two silver sand to the pack and closed the contract. The merchant’s stock, player’s drams and fire clay stayed at their previous counts. A second attempt failed. [Field-split fixture](../../../../../../Assets/Tests/EditMode/Gameplay/Storylets/GantryFieldSplitTests.cs)

The bond fixture caught a separate failure after a genuine pledge was saved and restored. The ordinary merchant accepted a competing player-held sack carrying the very same ID. With the physical contents of the original scales checked on delivery, the copy earns nothing. A separate clean round trip let the traveler withdraw and deliver the real sack. The balance changed from a 1.00 price multiplier to 0.97 while pledged and returned to 1.00 on withdrawal. [Bond fixture](../../../../../../Assets/Tests/EditMode/Gameplay/World/GantrySandBondTests.cs)

| Managed coverage | Passed |
| --- | ---: |
| Field split, capacity, substituted owners, competing counts, moved sack, stale choices, full save round trip | 23 |
| Bond custody, market service, stale choices, withdrawal, competing copy after restore | 8 |
| Original regional jobs, opt-in and usability, cargo movement and rollback, container custody | 50 |
| First Tent replacement carriage from the original tick-1220 fixture | 10 |

The combined run on 2026-12-04 at 03:25 UTC reported **91 passed in 91 tests**, with zero failures, warnings or skips.

The standalone runner compiled the shared gameplay sources and EditMode fixtures with the repository’s deterministic hash patch. It ran single-threaded through NUnitLite. The published carrier save uses the game assembly name `CavesOfOoo`. The scratch runner mapped that name to its gameplay assembly before loading, as the survey driver does. The 23 field cases also compiled against a separate gameplay assembly. These checks cover managed commands and the saved graph. Input timing and rendered screens belong to the native play record. [Runner](../../../../../../Tools/EditModeRunner/README.md) · [Original carrier checkpoint](../../../2026-12-03-salt-carrier/campaign-salt-working.sav.gz)
