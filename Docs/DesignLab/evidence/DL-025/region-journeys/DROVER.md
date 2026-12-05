# The drover’s offer of honey

## Aspen returns to the ford

Seed 84, Classic geography edition 2, standalone `cfd876a90`. The same simulated player resumed after 59 minutes. They had previously said they wanted to look for the token and hives. This time they received no recap, destination or memory question. [Previous outing](names-84/PLAYER.txt) · [Starting save](towns-replay/fire-84/53f1d864d8294b72a798441f8c02758c/Quick.json) · [Full return journal](aspen-back/PLAYER.txt) · [All 52 views](aspen-back/FRAMES.md)

1. **The wet traveler brought the crossing back to mind.** Aspen saw “91 percent drenched” at the Cinderhold fire and consulted their own notes. “My notes say hives past the stile. I remember shapes in the trees on the west bank of the ford.” They opened the chart, moved one cell south and descended where they expected. Seeing two gold rings southwest, they walked along the bank and around the hedge for a closer look. [Continue](aspen-back/view-001.png) · [Landing at the ford](aspen-back/view-004.png) · [Approaching the rings](aspen-back/view-014.png)

2. **Two plausible hive shapes exhausted the lead.** The nearer ring was a steam vent. Aspen checked Field Notes for directions, identified a copper pipe, then traced the hedge with Look to a yellow box. “A wooden crate. I think I need a better lead from Sill before I wander any further.” They abandoned the honey hunt and tried to make camp. [Vent](aspen-back/view-016.png) · [Field Notes](aspen-back/view-019.png) · [Crate](aspen-back/view-033.png)

3. **The remembered camp became a way home.** Aspen built an unlit fire but lacked the timber to fuel it and the hatchet to chop any. “I remember the tally and the lit camp being one cell south of this ford.” They checked the field rows on the chart, descended and recognized the white paper. At the drover’s fire they rested until dawn. The log recorded 53% to 33% drenched. The same character finished at turn 1200 with 40/40 HP in `Overworld.6.8.0`, standing on the tally at [35,14]. Bringing fuel or a hatchet back to the empty fire was their next stated interest. [Chart choice](aspen-back/view-046.png) · [Recognizing the camp](aspen-back/view-048.png) · [Dawn and rest result](aspen-back/view-052.png)

### Comparison registered before inspecting the next worlds

The baseline for an invitation that worked is the earlier honey-and-emberwheat outing. The baseline for an ungrounded one is Aspen’s return to the ford. Copying the old line to Field Notes would let the traveler read it again, but it would still send them past a stile the generator never placed. Removing every invitation would also discard a reason to give something back.

Test two forms of the next paper on ordinary ground. When the actual same-chunk camp offers a reachable wild hive, a reader can choose to follow its bearing, investigate something else, or leave. Otherwise the drover can offer wild honey conditionally and still offer the real fire. Both tell the same story about the lost animal. Do not give the traveler a coordinate, a target object, or a promise of a reward. Any placement search used to stage the reading is a developer-selected setup.

The developer’s positive-site search begins with seeds 84 and 137, followed by seeds 1–128 in ascending order. In each, check the Gantry–Cinderhold approaches and then nearby eligible Spread chunks. Require an actual tally and a route of at most 24 ordinary steps from the camp to an adjacent harvest square. Record negative searches, including results on the registered travel seeds. If no such camp occurs, report the frequency and keep fixture evidence distinct from naturally generated play.

For an accepted change, the two final new-world travel seeds are again **84 and 137**. The matched outing request is the earlier one: travel from Gantry to Cinderhold, walk at least one country boundary, make your own decisions about the route, stops, activities and ending. The directed reading and the journeys answer different questions. A delayed return on the same character will record what they remember before the chart and what they actually do afterward.

The managed search checked four eligible cells on seed 84 and six on seed 137. Each had one tally camp. The four hives on 84 lay in other cells, and 137 had none in the area checked. The managed seed-1 camp one cell south of Sill looked promising, with two wild hives within 21 steps. But a new Classic traveler who went there from the starting glade found the paper at [27,16] and no hive anywhere in the chunk. A detached generator using the native factory reproduced both observations.

At 03:09 CST the native placement search selected seed **24**, after checking 107 eligible cells across 26 seeds. It found 14 tallies and 45 hives. The first qualifying pair was at camp [10,11], due south of Sill and southwest of the starting glade. The modeled route from paper [47,18] to the hive at [30,17] took 16 steps to reach a harvesting position. The reader entered play at 03:12 CST. [Native search, including negative seeds](technical/tally-site-native.tsv)

There was also a reason to look for the paper inside the quest journal. On the earlier native build, opening the physical tally displayed the heading **Field notes**, the same title used for the Q/Tab journal. A separate copy of the genuine seed-84 Gantry start reproduced both the physical paper and that heading at [35,14]. The corrected heading is **Reading**, with the type **DOCUMENT** below it. The ordinary notice route and document route both passed in the same Unity test. [Earlier physical paper](legacy-paper-before/view-013.png) · [Test result](technical/reading-heading-cba9d01b6.xml.gz)


## A fresh reader follows the western bearing

Directed simulated reading on seed 24, Classic edition 3, Unity build `f9a55a030`. The coordinator selected the camp and brought a new character to its ordinary arrival point. The reader started there at [40,12], turn 50, 40/40 HP, and was asked to look at a wayside paper and decide what to do. They received no directions to the paper or hive. [First view](paper-west/view-001.png) · [Starting save](harvest-replay/paper-24/dd23a89ebb224d9d9c0ba71a7dec3933/Quick.json) · [Full journal](paper-west/PLAYER.txt) · [All 20 views](paper-west/FRAMES.md)

1. The reader passed a group of objects to the west to investigate a pale rectangle beside a fire. A tree forced a detour. They picked up the tally and opened it in inventory, expecting a count of livestock. The drover’s words changed what the reader saw in the earlier scene. “I want some of that honey. The round yellow thing I passed west of here looks a lot like a hive now.” They elected to leave the carved token as a memorial and turned west. [The paper and its bearing](paper-west/view-009.png)

2. A marlback scrabbler the reader had taken for brush struck for nine HP. “I would rather try Calm than trade dagger blows with it.” They cast Calm west, waited for the peaceful status, then skirted southwest and approached the hive from below. [Nine HP lost](paper-west/view-012.png) · [Calm takes effect](paper-west/view-014.png)

3. Beside the hive, the reader used the interaction prompt, chose north and harvested once. They expected honey and a possible sting. The hive disappeared, they received two honeycombs, and they stopped at 31/40 HP. The saved character was at turn 380 in `Overworld.10.11.0`. Asked what they would return for, they named the ford, the memorial stone and the animal missing at the hedge. “I would not hike back just for another honeycomb.” That was their stated interest at the stop. [Harvest prompt](paper-west/view-017.png) · [Two honeycombs](paper-west/view-019.png) · [Final save](harvest-replay/honey-24/dd23a89ebb224d9d9c0ba71a7dec3933/Quick.json)

**Preserve** the invitation when there is honey to find. The seed-24 reader chose to risk a second approach after losing HP. An earlier reader harvested honey and planted emberwheat in thanks. Both chose what the gift was worth. [Earlier outing and screenshots](../../../BlindPlay/runs/01-newcomer/attempt-01/REPORT-06.md)

**Problem.** Aspen’s edition-2 invitation sent them back to the right ford to investigate a vent and a crate. They recovered the drover’s camp but gave up looking for honey. The seed-24 reader started in a deliberately selected camp. Their success answers the question about using a bearing once the paper is read. [Aspen’s crate](aspen-back/view-033.png) · [Seed-24 reading](paper-west/view-009.png)

On the seed-84 destination outing, an unfamiliar traveler chose to read the conditional offer. “I will leave the tally here, look for the stone near the river and watch for the wild hive.” They crossed the northern edge and recognized the ford. They also inspected two vents and a pipe, then continued to town without honey. [Offer](ashroad-84/view-012.png) · [Ford](ashroad-84/view-020.png) · [Outing](ASH-AND-FEN.md)

**Next check.** The reader said they would return to look for the token. Observe whether they actually do so after a break and what the memorial gives them to recognize when they get there.
