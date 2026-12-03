# Reading the dispatch yard

The southern store in seed 64 holds a healing tonic and timber behind two entrances. A new brass indicator on the outside wall lets the traveler inspect the original front wicket while it is still around the corner. The other entrance opens by moving a fallen beam. The player decides how much time or health to spend reaching the same goods. [Registered comparison](../../DL-015.md) · [Controlled routes and tests](controlled.md)

## Final native comparison

The replay checked both earned save hashes, used F6, opened the actual Examine screen, and picked its first route in each condition from the words the traveler had just read. It then restored a matched F5 and took the alternate entrance. The driver knew the site layout and used ordinary keyboard input to move, defend, haul and collect. It moved toward open ground before fighting and used carried medicine when hurt. All four runs recovered the original cache. The starting wallet held 50 drams in every arm and held 60 after pickup.

| Reading | Entrance | Paid inputs through pickup | Elapsed ticks | Original spike damage | HP at pickup | Tonics at pickup |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| Raised | [Service beam](replay-taut-service.png) | 17 | 177 | 0 | 37 | 3 |
| Raised | [Front wicket](replay-taut-front.png) | 10 | 100 | 12 | 25 | 2 |
| Dropped | [Front wicket](replay-dropped-front.png) | 9 | 90 | 0 | 40 | 3 |
| Dropped | [Service beam](replay-dropped-service.png) | 18 | 187 | 0 | 29 | 3 |

Starting health was 40 and the traveler carried two tonics. At the armed front one tonic was spent before pickup. After pickup a further tonic raised HP from 25 to 36, leaving one. Both service routes moved the original beam twice and left it out of the doorway. All four receipts match source IDs to carried items, merged stacks or redeemed currency. The final run passed **8/8** with 55 paid inputs, zero failed checks and zero unexpected errors. Elapsed ticks include wildlife, combat and inventory actions. The controlled comparison below isolates the entrance cost. [Complete native report](native-earned-replay.json.gz) · [Controlled routes](controlled.md)

To reproduce the comparison in an isolated, marked Unity verification checkout, open the project on tested source `38541c46e3787635ab7af6cc1fe6f8d62055ad84` or the published evidence commit. Invoke `CavesOfOoo.Editor.SpreadDiscoveryNativeBatch.LaunchDispatchReadingEarnedForks()` from the Editor with both tracked southern save files present. The scene and save selection return after Play. Fresh wildlife rolls can change health, timing and even whether the front plate survives until crossing. To play the yard yourself, use the foot approach in the [campaign guide](../../DL-015.md#playing-the-yard).

## What changed during verification

The pre-change native scout approached the south yard on foot, crossing the north boundary at column 66. At (67,13), the wall was visible but both entrances were still unexplored. The actual spike remained at (69,16). The same scout reached a second yard with a different cache and another still-armed mechanism. Simply visiting two yards did not yield two states. [Before screenshot](before-southern-fork.png) · [Native report](native-before.json.gz)

A controlled radius-16 sight search found a covered route in a detached generated zone. In the actual game the default renderer has a much greater sight radius. Descending directly from the atlas at (40,12) marked the real wicket explored *on arrival*. That trial cannot demonstrate learning the condition for the first time at the wall. The foot crossing through the northern boundary is the tested approach. [Geometry survey](baseline-geometry.json) · [Controlled sight search](baseline-fog-paths.json) · [Atlas trial](atlas-disclosure.json.gz)

## Two earned starts at the southern wall

In two fresh seed-64 games the same north-boundary approach reached (67,13) at tick 410 with 40 HP. The traveler had walked 13 local turns since entering the zone at (66,0). The board at (67,14) was visible. Both the front at (69,16) and the rear at (63,16) were unexplored. The same southern cache contained one dried meat, two gold coins, one healing tonic and two salvaged timber. Each saved start was earned with ordinary game inputs and saved with F5.

| Southern condition | What happened before the read | Original save and reader |
| --- | --- | --- |
| Raised | The soursprayer and scrabbler each received 13 turns. The original plate was still present when the traveler reached the board. | [Armed save](southern-armed.sav.gz) · [Raised arm](natural-armed-reader.png) |
| Dropped | At tick 320, the original plate dealt 12 piercing damage to the soursprayer at the wicket. It died. The traveler first read the dropped arm at tick 410. | [Spent save](southern-spent.sav.gz) · [Dropped arm](natural-spent-reader.png) · [Outside view](natural-spent-approach.png) |

The combat log also names an offscreen spike firing. The board ties its reading to this particular wicket and explains how the arm works. The run cannot establish which clue an unfamiliar player would use. Wildlife draws fresh randomness, so matching the seed and the traveler’s walk does not guarantee the same condition.

The first two-yard run reached the relevant cache on all four routes but its custody check expected the original gold coins to remain in the pack. Ordinary pickup converts each coin to five drams. The corrected witness checks the wallet, physical items, merged stacks and empty container separately. A second run reached the armed southern fork and stopped when a generic combat guide tried to pursue a guard behind cover. Both failures occurred after the saved forks. [First accounting trial](natural-two-yards-first.json.gz) · [Failed pursuit](service-guard-route.json.gz)

The two travelers took the same twelve steps due south from the boundary and one southeast to the wall. In the spent start the traveler was at (66,4), twelve cells from the wicket when it fired. Both readers show the brass arm’s orientation, the current line tension and the east/west directions together. The saves came from separate sessions. Loose drops, wildlife and its future actions can differ between them. Within each condition, restoring the exact F5 fixes the traveler, gear, stock and state at the decision.

| F5 file | SHA-256 |
| --- | --- |
| southern-armed.sav.gz | `896ab896a2d836552b89ce3f26f700560e00cf9f6cd1184066c21caa4dc814a5` |
| southern-spent.sav.gz | `b570a9c6e1a2b2c497962621520983b3ed48a7e96b68529ffeca72884f9a20d4` |

## Unity regression scope

Unity 6000.3.4f1 ran 284 selected EditMode cases on the marked verification clone at final tested source `38541c46e3787635ab7af6cc1fe6f8d62055ad84`. All 22 changed Unity files matched the checkout byte-for-byte. The Editor returned to its clean original SampleScene and its prior save selection, with the temporary save root released. **283 passed, zero failed and one was explicitly skipped.** The skipped case generates the repository’s save-contract golden file. Ordinary save-contract checks ran. Coverage includes fresh and retained yards, real triggers, jamming, generation receipts, fog and Examine, default Flat Pixel and the Previous graphics mode. A focused earlier run independently passed all 13 selected gameplay and modern-renderer cases. Counts overlap. [Full native test XML](unity-editmode.xml.gz)

The first regression pass exposed a reused wildlife ID in the test fixture and an overstrict assertion about an explored wall. Ordinary map memory can retain the wall owner and its static shape. It must withhold live arm art and the current portrait. The corrected case checks that behavior before and after a real distant discharge, and that the wall’s dirty-cell notification reaches a stationary observer. Source review also found that the alternate 3D scenery model could cover the brass arm. The Previous-mode fix preserves the dynamic glyph and current portrait on this wall. Unmarked walls retain their ordinary models.

## Wildlife can outweigh the difference between entrances

An early complete replay passed all eight checks. From the spent save the front and service routes took 110 and 167 ticks, respectively, both ending at 40 HP. From the armed save the service route avoided the spike but exposed the traveler to acid. They reached the cache at 17 HP after 197 ticks. On the direct route, they took 12 damage from the plate and reached the cache with 22 HP in 90 ticks. Both carried the exact cache proceeds. The sign correctly predicted the plate in this run, while the service entrance cost more total health. [First full replay](native-earned-first-pass.json.gz)

In the next replay, the service traveler arrived with 37 HP. The direct traveler lost 12 HP to the original plate, took additional wildlife damage, used a tonic, and died at (68,16) on tick 500 from the soursprayer’s cudgel before collecting the cache. The early verification guide kept fighting adjacent creatures even when another route square was available, then tried to route a dead actor. That attempt is a casualty. Its incomplete receipt earns no four-route pass. [Damage and death record](native-armed-casualty.json.gz)

Another repetition recovered the cache all four ways. In its armed-front branch, wildlife spent the original plate during the fifty ticks between the reading at 410 and the final approach at 460. The traveler took zero damage from it. The receipt correctly failed the registered *still-armed at crossing* comparison. In the spent branches the shorter front route also finished with less health (29 versus 40) because of other actors. Both examples show why the guide records the condition at reading and again at crossing. [Changed-before-crossing record](native-changing-wicket.json.gz)
