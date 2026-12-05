# What was verified

The source changed local presentation, inspection, help and displayed world coordinates. Generated water, road tiles, crop placement, town and gate locations, save layout and region edition stayed on the reviewed implementation. New characters used edition 2.

- Four targeted ford tests exercise the connected crossing and ordinary roads, the actual surface entity, physical movement and visibility constraints. [First played build, native results](unity-588d0fe3c-clean.xml.gz)
- A 30-case managed comparison covered legacy geography. Sixteen sampled seed/chunk rows retained identical counts and chart factors. Eighty version-1 plan/material signatures across eight seeds matched the previous pilot. A protected edition-0 character and the owner’s edition-1 copy loaded read-only. The outing-50 metadata and save also passed their existing on-disk SHA-256 manifest after the final build was installed. [Comparison](compatibility.txt) · [Managed results](managed-588d0fe3c.xml.gz)
- The reviewed regional checks cover continuity, visit order, existing towns and legacy unseen chunks. These generation and movement paths remain the same. [Earlier geography report and raw results](../../spread-map-expansion/README.md)
- Native width checks in the running Editor include a 1366 × 768 detailed chart, omitted category in Look, contextual F1, compact settlements, traveler descent and local ground Look. [Detailed](../controls/84-wxga-settlement-travel.png) · [Compact](../controls/84-wxga-compact.png) · [Look and additional terrain](../controls/84-wxga-extra-terrain.png) · [Look help](../controls/84-wxga-look-help.png) · [Ground](../controls/84-wxga-ground-look.png)
- Unity 6000.3.4f1 built the standalone app used for the 137 sessions and a universal arm64/x86_64 Mac player from the final source. The installed app passed deep and strict codesign verification. The disposable Editor and standalone study profiles were separate from the desktop player and the protected blind-play save. [Final starter identities and file hashes](release-starters.tsv)

| Clean Unity run | Result | Observed failures |
| --- | --- | --- |
| Reviewed source `7bbde1b69` | 308 / 310 | The two existing Cinderhold weaponsmith stock/refill parameter cases. [NUnit](unity-7bbde1b69-clean.xml.gz) |
| First combined candidate `588d0fe3c` | 346 / 349 | Same two and one new help test asserting lowercase “travel” against the displayed “Travel.” The assertion was corrected on the final candidate. [NUnit](unity-588d0fe3c-clean.xml.gz) |
| Final `ee83af8c0` | 365 / 367 | Only the same two weaponsmith failures. All 18 signpost cases, 12 navigation-discovery cases, four stone-ford cases and 14 stair cases passed. This run includes the prior geography, road, town, rendering and inspection fixtures. [NUnit](unity-ee83af8c0-clean.xml.gz) |

These are focused native suites. The broader historical managed run also had an arrival-receipt assertion specific to that harness; its original before/after results are in the earlier report.

The same managed geography selection ran again on the final source. All 30 cases passed. [Final managed results](managed-ee83af8c0.xml.gz)

The independent field exercise ended with a local Look inspection at tick 280. F5 while Look owned input left its last stored position at tick 270. The journal and frames retain the observation. The separate extended traveler saved in normal play at ticks 900 and 1850, with matching character identity and position verified after Continue. [Field exercise ledger](fields-exercise.json) · [Continuous journey ledger](release-84-journey.json)
