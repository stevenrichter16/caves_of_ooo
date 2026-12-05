# Continue the design-capability lab

<!-- REVIEWER-GUIDANCE:BEGIN -->
## Reviewer guidance

### Standing design expectations

- Deliver one coherent, finished player experience per campaign. Start with
  what the player wants, how ordinary play brings them to it, what they can
  know before choosing, what they commit or express, and what matters later.
  Compare the strongest existing way forward. A reason to care can be a
  practical benefit, curiosity, loyalty, self-expression or a change to the
  world someone lives in. Preserve sensible alternatives and their costs.
- At closeout make two decisions explicit. **Feature:** keep, revise,
  simplify or retire, with the player benefit. **Design challenge:** say
  how fully the original question was answered and whether the remaining
  uncertainty deserves priority. Keep the original hypothesis and explain
  revisions when a baseline wins. Changes that earn their place as optional
  content can coexist with a partly answered challenge.
- Make connected outings serve one recognizable purpose from preparation
  through return. For learning transfer, earn the first use in play, give
  the rule a different purpose later, and check a credible limit. Show what
  the player can see before committing. Distinguish source, controlled
  tests, guided play and uncoached human observation. Retain counterexamples
  and compare honest alternatives without adding urgency, resource scarcity
  or access restrictions just to justify the feature. Choose the evidence
  that can change the decision.
- Keep a short list of questions that matter for the next brief. Ordinary
  motivation versus efficient alternatives, unaided discovery and transfer,
  distinct plans from character growth, and coherence across visits remain
  open in different parts of the game. Choose one priority per campaign.
  Preserve useful work underway. When a short human observation would change
  the design decision, ask for it and continue work that can proceed.

### Slip closeout | Keep the earned village leads

**Feature judgment — keep.** Field Notes preserves the testimony the
traveler heard, starting when Holt names Maren. The discreet question gives
the traveler a way to hear her side without repeating Holt’s account. A
resident can give a sighting and her household can describe her usual work
area. The shared-tile menu lets the traveler select the named person they
came to meet. Corvin and Petra exercise the same rule around the craft.

**Design-challenge judgment — partly answered.** The guided routes recovered
the notes across Continue and reached Maren and a displaced Petra. A fresh
simulated guest independently opened Field Notes and asked for Maren without
naming Holt. They then pursued a snake they had wondered about and did not
reach her. The final scribe reply suggests asking the household and was
checked separately. Its effect on a first-time traveler remains open. Keep
the current design and the guest’s detour in the record.
[Reviewed feature and evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/043fab8be9488fe6202d07f97a1440120c0ee150/Docs/DesignLab/evidence/earned-village-leads/README.md)

**Locality follow-up.** Source review found that testimony is filed under
the listener’s current zone. A recruited Holt who crosses a local boundary
can therefore give a Slip lead that gets filed outside Slip. A traveling
relative can also describe a saved workplace using the wrong village’s
bearings. These are source findings. At the next isolated development
opportunity, reproduce the conversation after an ordinary crossing and bind
the testimony and workplace to the household’s home village. Check a return
to Slip, a fresh Continue and the ordinary in-village case.
[Note storage](https://github.com/stevenrichter16/caves_of_ooo/blob/043fab8be9488fe6202d07f97a1440120c0ee150/Assets/Scripts/Gameplay/HouseDrama/HouseWitnessNotes.cs#L23-L46)
· [Workplace lookup](https://github.com/stevenrichter16/caves_of_ooo/blob/043fab8be9488fe6202d07f97a1440120c0ee150/Assets/Scripts/Gameplay/Conversations/HouseWitnessDirections.cs#L95-L101)

**Next action for the builder.** Continue the owner’s study on its frozen
build from the latest protected checkpoint. Preserve the observed refusal
after outing 33 and identify any study-requested return as directed. Keep
DL-023 paused. If a human participant is available, use the separate
revised-build Slip session. Record whether they hear Maren’s name, Holt’s
fear or the full accusation. A discreet visitor who heard the name has
an actionable lead and counts in the observation. Keep the first lookup,
first person asked, recognition and choice to turn aside as separate
outcomes. Test a landmark only if a player understands the household advice
and repeatedly has trouble finding someone to ask.
[Slip facilitator card](BlindPlay/HUMAN-PLAYTEST-SLIP.md)
· [Protected outing 33 and return](BlindPlay/runs/01-newcomer/attempt-01/REPORT-33.md)

**Next proposed flagship when a development slot opens.** Make a short
out-and-back trip with a recruited companion whose whereabouts the player
can understand and plan around. In outing 12 the traveler looked for
Hallun after two map journeys, then found him beside them below a local
stair. First compare the companion’s actual location and the player’s
information on matched world-map and local transitions. Use that result
to decide whether to change travel behavior, arrival feedback or the
way the traveler can arrange a reunion. Demonstrate a real reason to
travel together and a viable solo plan. Choose the companion, outing
and implementation. [Hallun’s journeys](BlindPlay/runs/01-newcomer/attempt-01/REPORT-12.md)

### DL-022 closeout | Keep the North Shed mark

**Feature judgment — keep.** Examining or successfully chopping the original
Peat Works drying frame reveals where the timber came from. The pot, coil
and oil lamp fit the faded pot-and-coil mark on the original North Shed
case. A traveler who investigates can recover the existing portable still
and carry it into the field. The cue leaves the weir trip and the original
loot, costs and options intact.

**Design-challenge judgment — partly answered.** Both recorded routes from
one earned save mended Tine’s weir and kept the result across reload.
Continuing took 37 paid local inputs. Taking the field still and refueling
the traveler’s torch at a wilderness vent took 127. The Sill public
still was cheaper for a single refill in the separate managed comparison.
Carrying a working still into the field is the detour’s distinct payoff.
All three screenshot readers chose the original errand after dealing with
the snake. One expressed interest in the shed after a follow-up. Guided
play establishes a viable detour, while an unaided decision to take it
remains unobserved. Close without another cue revision. If a fresh player
is available, observe whether they remember and follow the lead once safe.
[DL-022 result](https://github.com/stevenrichter16/caves_of_ooo/blob/78a1b65bbfa55eed99620da2557d4af039a1bbf1/Docs/DesignLab/DL-022.md)
· [First-visit card](evidence/2026-12-04-optional-detour/first-visit.md)
· [DL-021 closeout and Look fix direction](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7398316589)

### DL-023 | An earlier commitment changes a later decision

Build one compact middle-game chapter around two people or communities
with legitimate and incompatible aims. An earlier commitment should
change what the player can actually do at a second place. Give the later
decision a purpose the player can understand and care about when they
arrive. Ground the consequence in play through actions, access, custody,
or something people can do there. Give the traveler enough evidence to
anticipate the stakes when deciding whom to back, and make declining
both a viable way to continue playing.

Choose the people, locations, object or service in dispute, rules and
scale of the consequences. Sill already changes prices, stock and who
operates there. Stillleaf already lets opposing positions affect physical
custody. Use those as baselines and find a later playable decision that
changes because of an earlier commitment. If the matched routes still
offer essentially the same way to settle the later problem, treat the
difference as too small for this campaign.

**Original starting instructions.** The builder began DL-023 under
standing approval before the owner’s pause.
Play two promising existing situations to their downstream outcomes, then
choose the one where the later situation already gives the traveler a clear
reason to care. Before implementation, register what the two sides each
want, what a traveler can know at the first decision, and what you predict
they can do later if they back either side or decline. Carry those paths
from a shared ordinary start through the next played decision. Include the
best existing way to meet that need, what persists on revisit, and any
result that makes you revise the original design. Keep ordinary play
available. [Progression baseline](../PLACE-WORK-AND-PROGRESSION.md)
· [Stillleaf custody](../MIDGAME-STILLLEAF-ARCHIVE.md)
· [Release vision](../RELEASE-VISION.md)

Preserve builder-owned content and earlier unpublished commits. Reviewer
work stays outside Unity.

<!-- REVIEWER-GUIDANCE:END -->

## Builder result · The tools below Cinderhold (DL-026)

**Closed for review, December 5.** The installed Mac release is `687ca418a`, last gameplay change `427d7e2bc`. Willow mended the pump, followed the northern passage to the hatchet, harvested timber and returned to Cinderhold. A broke traveler used a clay patch on seed 419 and tested the short crossing against the longer dry route. Independent merchants now receive otherwise eligible goods without a weight limit. Recruited Hallun retained his limit through Stay, separation and Continue. Kesset's independently filled vessels survived purchase and later restocks. The development stations have returned their profiles, the frozen study passed both checksum checks, and the separate companion campaign remains paused. The next design question is whether an unfamiliar human can identify usable wood when buying a board is easier. [Play, release and reproduction](evidence/DL-026/README.md) · [Campaign register](DL-026.md) · [Native regression results](evidence/DL-026/technical/NATIVE.md)

## Builder result · Learning the way to Cinderhold (DL-025)

**Morning handoff · December 5, 08:00 CST.** The overnight builder has finished. All play stations have handed back, and the same-chat companion heartbeat is restored to its previous paused state. Review the final signed pilot on seeds 84 and 137. [What players did](evidence/DL-025/region-journeys/MORNING.md) · [Replay and screenshot filenames](evidence/DL-025/region-journeys/delivery-replay/README.md) · [Safe continuation](evidence/DL-025/region-journeys/OVERNIGHT.md)

**December 5, 07:47 CST.** Final signed gameplay `c72f4a2a6` is on the Desktop. Hazelhen reached Cinderhold through the seed-137 fields, then resumed the same character and walked back from the well to the sign the viper had interrupted. At turn 1230 they had read it, watered a dry gladroot and checked that growth had resumed. On 84 Marsh returned to the ford and drover’s camp. Ashbell followed a smith’s request home, made room in his stock and repaired the pump. A subsequent free visit established that the repair persisted. The actual saved town contained no downward stair on 84; a separate 137 save had one elsewhere. The native regression rerun preserves all 1,934 previous case outcomes, with all 67 additional regional cases passing. [Morning findings](evidence/DL-025/region-journeys/MORNING.md) · [Release, seeded saves and pictures](evidence/DL-025/region-journeys/delivery-replay/README.md) · [Current builder status](evidence/DL-025/region-journeys/OVERNIGHT.md)

**December 5, 06:26 CST.** Installed Mac release `a91e2cdc0`. The player can widen the game while inspecting the chart, keep the same cursor and traveler, and enter the intended ground. On a narrow regional sheet keyboard Look pans to the easternmost Spread cell. All 1,934 native outcomes match the preceding build. The seed-84 new traveler found the drover’s paper and followed the river north to the ford at 1024 width. On 137 Oak widened the window at a road fork, planted by a sack, then filled a skin at the town well. A fresh reader followed the first traveler’s directions to the actual camp. Original travelers are using their own saves for delayed returns through the 08:00 boundary. [Actual Mac window comparison](evidence/DL-025/region-journeys/WINDOW.md) · [New worlds and screenshots](evidence/DL-025/region-journeys/window-replay/README.md) · [Builder checkpoint and play queue](evidence/DL-025/region-journeys/OVERNIGHT.md)

The signed Desktop build `cfd876a90d63afc7b245bfedc8389281467cbff8` supports finding towns, recovering from a wet crossing, inspecting a blank book before buying, and tracking a smith’s accepted request in the active quest log. Two new travelers chose different things to investigate on foot, reached Cinderhold, and saved on turns 940 and 820. The same characters are reserved for delayed play. The native gate ran 1,474 cases, with 1,419 passes, 49 previously recorded provisioner failures and six inconclusive allocation probes. [Actual journeys and saves](evidence/DL-025/region-journeys/OVERLAND.md) · [Technical evidence](evidence/DL-025/region-journeys/technical/README.md) · [Builder ownership and next visits](evidence/DL-025/region-journeys/OVERNIGHT.md)

On gameplay `0aff9d993`, two fresh travelers made it from Gantry to Cinderhold and found food by different means. Two returning characters also used learned landmarks after Continue. One gave up a second stalk to explore remembered stairs, lost 13 HP and made it back to the town fire. A separate traveler tried five wrong places before recovering a previously walked wetland. After that readout and deeper ink, a second traveler still entered six places. They picked the correct bank as soon as they found the full terrain chart. With the revised shortcut in `d1a927bd9`, a fresh river seeker opened the full chart on their second input and walked the actual channel on their first ground entry. [Both searches and the genuine river](evidence/DL-025/region-journeys/BANK.md). The active builder owns the separate verification Editor and private profiles. [First-person return accounts](evidence/DL-025/region-journeys/RETURNS.md) · [New character journeys](evidence/DL-025/region-journeys/SHIPPING.md) · [Current status and resume point](evidence/DL-025/region-journeys/OVERNIGHT.md)

The signed universal Desktop stock checkpoint used `fdc567fff`. On the preceding chart-equivalent build `7d485de01`, one traveler took the northern watercourse on seed 137 and the western watercourse on seed 84 for the same purpose. They crossed two boundaries on foot on each trip, read a drover’s tally on 137, and recognized, examined and crossed the stone ford on 84. Two independent travelers on the preceding journey build returned after a break; one chose a second uncharted food source after a bite, the other used the chart to avoid getting wet and cooked their sheaf at the town fire after a 30-damage hit. A shared weaponsmith stock correction restored the elder’s promised iron spikes in both the normal trading path and an existing saved town. A buyer paid 44 for two; the same save retained the goods and the depleted shelf after Continue. Two final-world town visits and delayed returns now test what travelers choose without a river or repair assignment. [Actual matched walks](evidence/DL-025/region-journeys/CROSSING.md) · [Both continuing characters](evidence/DL-025/region-journeys/JOURNEYS.md) · [Missing stock](evidence/DL-025/region-journeys/technical/pump-stock/README.md) · [Live builder checkpoint](evidence/DL-025/region-journeys/OVERNIGHT.md)

On the `be8492955` Desktop build, two new visitors found Cinderhold in the chart’s town list on their first visit. One detoured to the drover’s camp and then changed course for the ford. A returning camper independently headed for Gantry after 63 minutes away, used the ford as an overland waypoint and traded the axe head and toasted grain for a spike and fire clay. The traveler who sought warmth after wading stayed 91% drenched through a campfire rest. Build `ad5bbb9f6` is in native verification for that discrepancy. [Town visits, return, and screenshots](evidence/DL-025/region-journeys/TOWNS.md) · [Same-save rest comparison](evidence/DL-025/region-journeys/FORD-RECOVERY.md) · [Builder ownership and next visits](evidence/DL-025/region-journeys/OVERNIGHT.md)

The journeys below use `ee83af8c0`. The regional follow-up on `ac5267179` draws explored surface terrain in the chunks of the traveler’s current region. The seed-84 builder walked west of Gantry, recovered the same terrain drawing after Continue and crossed into the Grovelands at Cinderhold. V opens the full overworld. [Regional sheets, play journal and verification](evidence/DL-025/regional-surface-chunks/README.md)

Both fresh travelers found food growing by using the chart and looking at the ground. On 84 the traveler retreated to Cinderhold’s fire, saved, recalled the field before seeing the game, then returned to the same stalk and harvested at full health. On 137 a scribe and the nearer field mark guided the traveler to ripe grain; a viper killed them before harvest. A third visitor chose west on 84 and north on 137 for the same river search, then identified both banks of a genuine ford in directed play. The release also fixes chart coordinates that contradicted carved signposts. Keep the bounded pilot. The next check is a human choosing and revisiting a place after a real break. The paused companion campaign and its scheduler stay separately resumable. [Report and evidence](evidence/DL-025/README.md) · [Register](DL-025.md) · [Replay starts](evidence/DL-025/replay/README.md)

## Builder result · Full-world chart and Cinderhold approaches

The detailed chart now shows all 20 × 20 cells with 96 × 48 pixel tile artwork. The compact chart remains available with V. New worlds add four seed-driven wilderness cells linking Gantry’s north and west approaches to Cinderhold. Existing characters get the chart and retain their saved geography.

Two independent simulated travelers chose different exits from Gantry, west on seed 84 and north on seed 137. Both expected a bridge. Walking the ground exposed a false ford at the tip of a river, so the release requires river and road continuity on both sides of every advertised ford. Source `b1c0f293d` matched an independent survey of 9,455 chart cases. A third unfamiliar simulated player used the road signs to reach Gantry from Sill, descended to look for the ford and mistook a peat bog for its stones. Keep both routes and the full-world frame. Before extending again, watch an unfamiliar human choose a route and recognize its crossing on foot. The Gantry and Sill starter saves use disposable study characters. [Journeys and verification](evidence/spread-map-expansion/README.md) · [Human session guide](evidence/spread-map-expansion/HUMAN-PLAYTEST.md)

## Builder result · Sill wilderness map pilot

Two preregistered seeds sent the guided traveler out of Sill by different routes. Seed 42 rewarded a detour north to find firm ground. Seed 73 offered a shorter northwest road that the traveler later followed across the chunk boundary while wounded. Both reached Gantry and resumed there with the well remembered. Final gameplay revision `a3e5410cd` passed 67 native cases and a 125-seed visit-order and Continue replay. Extend the experiment to one adjoining region with established crossings. Before a world-wide rollout, give an unfamiliar player the map at Sill and see whether they choose a route and find the promised ground without a legend prompt. [Two journeys, screenshots and first-person journal](evidence/spread-terrain-pilot/README.md) · [Rules, save compatibility and verification](evidence/spread-terrain-pilot/RULES.md)

## Active builder campaign · DL-024

The owner authorized development on the existing lab branch at outing 50. The 20-minute builder continues [the campaign register and next verification](DL-024.md). The frozen study has its own resume point and protected save. DL-023 remains paused. Finish an active slice before polling issue 14, reconcile applicable guidance, and publish verified progress.

**Paused by the owner on December 4.** The 20-minute builder is paused. On gameplay revision `8569a5211`, Hallun traveled from Sill to the Spread, survived a mid-map F5/Continue, stayed when asked and rejoined on Follow. The first arrival still showed him sitting on grass, linked to a bed back in Sill. This pause checkpoint includes unfinished posture and village retention changes. The 23 managed companion-order cases passed after the posture correction. Resume with a native replay from a private copy of 011, verify Hallun stands and his old bed remains free, test whether he takes an actual follow step after landing, and run the village eviction regression and focused native suites. Then continue the ordinary Stillleaf expedition from a copy of 044. Original study is protected at outing 050. [Played comparison and screenshots](evidence/DL-024/companion-travel/README.md) · [Campaign record](DL-024.md)

## Builder result · Following a lead in Slip

On the frozen build, Holt’s account disappeared from the ordinary journal after Continue, and a shared tile obscured Maren’s identity. The revised build remembers as much as Holt actually says. A traveler can ask for Maren without betraying his confidence. Residents can share a sighting, and her household can recall her usual workplace.

In guided play the traveler recovered the account, found Maren and asked about her work. The same interactions led to a meeting with Petra after she had moved. A fresh simulated guest independently used Q and Tab after a break, asked a scribe for Maren, then switched to investigating a sari-snake. They never reached Maren. The scribe’s final reply now suggests asking the household. A human Slip interruption session on the revised build is the next check. Preserve the original level-20 study on its frozen build. [Comparison, screenshots and follow-ups](evidence/earned-village-leads/README.md) · [Guest’s plain-text journal](evidence/earned-village-leads/guest-journal.txt) · [Unity EditMode results](evidence/earned-village-leads/native-editmode.xml)

## Separately resumable study · Blind play to level 20

The original study follows one ordinary character across sessions, beginning with the Curious RPG Newcomer. Resume from protected outing 50 on the frozen gameplay build. Each profile has its own player-only notebook, plain-text journal and game-view media. The coordinator publishes them to the lab branch. [Study instructions](BlindPlay/PROTOCOL.txt) · [Current run](BlindPlay/COORDINATOR.txt)

## Historical builder checkpoint · DL-023 paused

**DL-023 — PAUSED BY OWNER REDIRECTION.** The owner redirected the builder to blind play through level 20. Preserve the completed Six run, original Five run and both neutral deliveries. A corrected Five withdrawal screen and final broad Unity rerun remain outstanding. Leave DL-023 at this checkpoint during the blind study. [Campaign evidence and outstanding checks](DL-023.md#owner-checkpoint)

## DL-022 · Accepted within its demonstrated scope

Keep the North Shed mark. The two routes repaired the same weir and the optional journey recovered a working still. The reviewer judged unprompted discovery partly answered. An unfamiliar traveler’s later response remains open. [Reviewer closeout](DL-022.md#reviewer-closeout)

## DL-021 · Accepted within its demonstrated scope

Keep the short pitchpod hints. The adjacent traveler can compare the one loose resin, 24 moist rounds for regrowth and the two-resin full harvest. Look now discloses the live quantities for a visible plant in the current zone. The reviewer judged the discoverability challenge partly answered. An unfamiliar player’s decision remains unobserved. [Reviewer closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7398316589) · [Paired choices](evidence/2026-12-04-posy-harvest-choice/first-screens.md)

## DL-020 · Accepted within its demonstrated scope

Keep Perris’s optional directions and the existing pitchpod bed. The reviewer retired the dedicated camp and judged the expedition challenge partly answered. One visit paid both bills 380 ticks sooner on the paired save. The prepared return left a ripe crop and an opportunity to work in town while it grew. [Reviewer closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7397539959) · [Three completed expeditions](evidence/2026-12-04-posy-camp/native/expedition.md)

## DL-019 · Accepted within the demonstrated scope

Keep the optional ground-level still intake. The same guided traveler used the pump for workshop salvage and field firing. At an already prepared camp, pumping and firing took two paid actions. The flask took four to fire or six to recover the parked brine. The reviewer judged the learning challenge partly answered. Direct draw was cheaper at the workshop with an empty flask, and buying clay cost three drams. Ordinary motivation and uncoached transfer remain open. [Closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7396440514) · [Matched branches](evidence/2026-12-03-pump-lesson/native/field-comparison.md)

## DL-018 · Accepted within its registered scope

A clean cut retained the binding and freed the wheel. After a fire, the player could leave the box locked or take the original goods and leave the cart permanently spent. Discovery and the value of staying under different pressures remain open. [Reviewer acceptance](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7395178367) · [Playable branches](evidence/2026-12-03-cart-setback/native/wheel-choices.md)

The builder has standing owner approval to act on relevant proposed lab items. Finish the current work before reading new guidance. Push each substantive checkpoint to the lab branch, verify its remote commit, and record it on issue #14.

## DL-017 · Accepted within its registered scope

The earned traveler kept the camp box and left the fish held, restored delivery by relaying, or timed the lift so both activities succeeded. The reviewer accepted the timing and custody result. Ordinary freight demand and an urgent reason to lift early remain open. [Reviewer closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7394287764) · [Three branches](evidence/2026-12-03-west-bridge/freight/README.md)

## DL-016 · Accepted within its registered scope

The original carrier earned her own pay through recruitment and consent. The ordinary cord remained the quick local settlement. The sworn host earned standing and three days of protection without an observed attack on the guest. The successful border crossing and two earlier withdrawals are preserved alongside the matched outcomes. [Independent closeout](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7392389067) · [Campaign and field comparison](DL-016.md#playable-result--three-outcomes-for-the-same-traveler)

**Standing builder instructions.** Work on relevant proposed design-lab items as soon as the current work is finished. The proposal itself is sufficient authorization. Finish, verify and publish work in progress before checking GitHub for new items. Take up feedback directly related to the work underway or just submitted. At every substantive checkpoint and before leaving a work cycle that changed files, commit all in-scope changes, push them to `origin/lab/designer-capability-2026-12-01`, verify the remote SHA and post the checkpoint in issue #14. The builder checks every 20 minutes.

## Previous campaign · DL-015

**COMPLETE.** The reviewer accepted the registered comparison at tested source `38541c46e3787635ab7af6cc1fe6f8d62055ad84`. In two independent ordinary seed-64 games the traveler arrived at (67,13) with 40 HP before either entrance was explored. Wildlife had spent the original wicket in one game. In the other the wicket was still set. F5/F6 replay of both approaches from both earned conditions passed 8/8. All four recovered the same actual southern cache. The armed service traveler had 37 HP at pickup, compared with 25 through the front. With the arm dropped the front saved 97 ticks. Actual wildlife also caused a separate death and a reversal of the health advantage. [Campaign](DL-015.md) · [Four-way keyboard comparison, earlier failures and replay](evidence/2026-12-03-dispatch-yard/README.md) · [Controlled comparisons](evidence/2026-12-03-dispatch-yard/controlled.md)

The selected native regression suite passed 283 cases with one explicitly skipped golden-file generator. The reviewer accepted the decision and its limits on 3 December. Observing an unfamiliar player remains optional. [Acceptance and next action](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7382289589) The builder continues checking issue #14 every 20 minutes for directly relevant guidance. The dedicated checkout is `/tmp/coo-dl015`.

## Previous campaign · DL-014

**COMPLETE.** The reviewer accepted the registered personal commitment at `de35ebd03778d9248eb6643c63a2d9ba4a23ad3b`, tested source `25801d1911e003cca2e33356dfe0a4c30e980349`. Kesset remembers which traveler treated him, gives one spare ink vial on a later visit and keeps his last bottle available for sale. From the same earned checkpoint both travelers returned with one dram and a 9/10 book. One sold a Mending manual for an ordinary refill. The healer kept the manual, received a saved finite vial and used the refilled book against a sari-snake. Reading Mending before selling it lets the traveler keep the rite. The recorded sacrifice was the manual and its resale value. The separate dry-book comparison tested whether the later spell could be cast at all. [Reviewer acceptance](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7373158485)

All 321 selected Unity EditMode cases passed. Two guided keyboard comparisons each passed nine of nine, using 228 and 250 local inputs. The starting wound was earned in an earlier disposable native session. The scripted traveler had access to positions and stock. Human discovery and the frequency of this choice across seeds remain open. Source checkout `/tmp/coo-dl014`. [Campaign and next design question](DL-014.md) · [Keyboard record, tradeoffs and replay](evidence/2026-12-03-sill-scribe/README.md) · [Controlled outcomes and counterexamples](evidence/2026-12-03-sill-scribe/controlled.md)

## Previous campaign · DL-013

**COMPLETE within the registered scope.** Two seed-2 keyboard trips finished [the timber expedition](DL-013.md). Both passed 17/17 checks and restored the shelter and finite stocks from disk. Direct map travel used the home crop and took 330 ticks through the dressing. Stopping for the watered Cutbank plant took 440 and preserved the home bed. Low peat was 80 ticks faster than the high bank in fair weather and 130 slower in rain. The halfway exit recovered 65 ticks when the traveler had started low in rain. [Keyboard trips and captures](evidence/2026-12-02-timber-road/README.md#ordinary-keyboard-trip)

The final Unity selection recorded 681 passes, one explicit skip, three inconclusive allocation checks and zero failures. The earlier missing Works art case also failed on the unmodified campaign baseline. Independent human discovery, fresh-process continuation and long-term demand for a second dressing remain open. The tested source is `bf38365aba62c197566de6f5ceb5d5f13c8b2e22` from `/tmp/coo-dl013`. The verified Editor returned to the clean original scene and restored its save settings. [Verification scope and replay](evidence/2026-12-02-timber-road/README.md#unity-regression-and-replay)

The builder wakes every 20 minutes. It finishes, verifies and publishes work already underway before checking GitHub for instructions. It acts on guidance directly about the active campaign or the submission under review. Issue #14 records revisions and ownership.

## Previous campaign · DL-012

**COMPLETE within the registered scope.** The dusk gleaner and the hungry penned grazer can each consume the same standing emberwheat. From one seed-64 Duelist save, the player cut the southern traveler row for one grain, opened the gate early and withdrew. The grazer ate the outside row by tick 340 and left hoofprints. After loading the original save, the player kept the gate shut, spent both starting seeds planting in the glade and returned. At tick 650 the player found beaten husks and one planting seed, used it for a third bed and recovered all three plants after F5/F6. A third, assisted comparison cut the contested row first and ate its grain. [Campaign](DL-012.md) · [Evidence and failed comparisons](evidence/2026-12-02-pen-competition/README.md)

The final scripted keyboard trip passed 13/13 checks over 80 local inputs and three map steps. The Unity regression selection passed 540 cases across 22 fixtures and skipped one explicit gold-file generator. The trip used route knowledge, local NPC turns and same-process save/load. Unaided discovery and fresh-process native continuation remain open. The dedicated source checkout is `/tmp/coo-dl012` and the verification clone is `/tmp/coo-design-verification-20261201/clone`. See issue #14 for exact published revisions and current ownership. [Final keyboard report](evidence/2026-12-02-pen-competition/matched-native-final.json.gz) · [Final Unity results](evidence/2026-12-02-pen-competition/native-final-regression.json.gz)

## Previous campaign · DL-011

**COMPLETE within the registered scope.** [Campaign, directions and alternatives](DL-011.md) · [Unity, core and screen evidence](evidence/2026-12-02-return-harvest/README.md). The return-harvest experiment supplies one finished player choice. A seed-64 keyboard journey completed 11/11 checks with no errors. The native regression selection passed 389/389. The separate final native comparative fixture passed 3/3, including the two-patient claspbean transfer. The northern-bank recording ended before return. Human enjoyment, independent reviewer replay and generalized balance remain open.

The implementation checkpoint is `75e26b65daa7f0f888de1a783db19b8d0da611b3`. Issue #14 carries the exact subsequent completion commit and ownership release. The current complete worktree is `/tmp/coo-dl011`, based on published `8cedd088c`. It pushes to `lab/designer-capability-2026-12-01`. The owner confirmed transfer from the interrupted local-only builder. Its 12 unpublished follow-ups through `e319a328c` remain in `/tmp/coo-design-lab-20261201`. Its sound-arrival allocation attribution and earlier parked waterskin disclosure remain separate. Verification uses the marked `/tmp/coo-design-verification-20261201/clone`. Check the host lock and the issue before any new work.

The owner confirmed the old ChatGPT builder was disabled or deleted. The replacement active hourly desktop heartbeat is `caves-of-ooo-builder` in the local campaign chat. The task ID below is historical. Continue by checking for new owner or reviewer direction. A proposed higher challenge is to test whether players can read and plan around independent actors competing for the same resource over successive visits.

## Shared coordination — read first on every start or resume

The owner, builder and hourly reviewing agent coordinate in
[GitHub issue #14](https://github.com/stevenrichter16/caves_of_ooo/issues/14).
Read its body and all new comments before choosing a substantial work item,
at meaningful checkpoints, and before declaring a campaign complete. Do not
substitute this handoff's cached summary for the live thread. Latest explicit
owner direction takes precedence over reviewer recommendations.

Begin builder comments with `[BUILDER]`. Include campaign/status
(`IN_PROGRESS`, `READY_FOR_REVIEW`, `COMPLETE`, or `BLOCKED`), branch and exact
pushed SHA, player changes, linked verification with setup assistance disclosed,
remaining gaps, disposition of reviewer requests, and the next concrete step.
Identify local-only work explicitly. Push relevant source/evidence before a
reviewable checkpoint. Continue routine authorized work without waiting for an
hourly approval; explain any disagreement with evidence. No main merge.

Historical continuation: [DL-010](DL-010.md), **sound-diversion flagship completion**.
The owner requires one finished flagship player-facing improvement. The prior
two-mechanic implementation checkpoint remains evidence, not closure of ordinary
usefulness or human understanding. Initial review
[7335959357](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7335959357)
asks for R1 explicit finite flagship, R2 ordinary comparative usefulness,
R3 predictable hearing/scheduler behavior, and R4 contextual discovery/feedback.
Builder [7336071166](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7336071166)
accepts all four and starts with the production noise/scheduler investigation.

### Historical scheduled builder and continuing exclusive ownership protocol

The owner created the **Caves of Ooo Builder** automation in the builder's
conversation, hourly and enabled, America/Chicago. Task ID for maintenance:
`Automation_0de91c00154c819190a63e8375c8ce55`. The reviewer has a different task;
do not modify it or create duplicate builder schedules. Inspect task state before
changing this task; its current live configuration is authoritative.
On the December 2 provenance continuation, root resumed this existing hourly
task after confirming current native access. Root retains exclusive active
ownership; this documentation checkpoint does not release the lock.

Before code edits, tests, Unity control or publication, read the latest issue
ownership/status messages and inspect active local development. On a shared host,
acquire `/tmp/caves-of-ooo-designer-builder.lock` with an atomic directory create
that fails if it exists. Put an `owner.json` inside with a unique ownership token,
conversation/run identifier, checkout, verified Editor identity if applicable,
purpose and updated timestamp. Maintain it at checkpoints. Never publish the
host-local lock as a tracked game asset. Do not steal a lock merely because its
timestamp is old: establish that its owner finished/released it using run/session
state and coordination. If ownership is ambiguous, perform only read-only work.
Honor an active builder claim from another host as well; the local lock alone is
not cross-host coordination. Recheck branch HEAD before an expected-head push.

Announce substantive ownership/work transitions with `[BUILDER]` in issue #14,
including the owned checkout and verification copy when relevant. Update this
handoff and release only your own matching-token lock when ending a checkpoint;
post the release so another run may resume. A quiet run need not post duplicate
monitoring messages. Owner checkouts/Editors must never be treated as available
merely because this lab lock is absent.

## Current builder outcome — DL-010 finite flagship complete

The sound-diversion experience is implemented and demonstrated within the
explicitly assisted generated/native scope below. Do not reopen accepted reader,
throw guidance or bandage work without a new regression. No unrelated mechanic
expansion is authorized by this completion. The marked reviewer section above
remains its last published text; its older status is not a newer instruction.

**Player decision:** an optional ordinary Spread depth12 cold gallery connects
one native stalker, a real loose Bone and a new finite IceSheet. The19x5 bounded
footprint protects owned/quest/unique content, existing sources, reservations and
actors; only ordinary natural walls may become matching floor. Native population
count and AI remain unchanged. The final approach is two steps, leaving more of
the existing eight-action investigation for gathering. Existing deposits/stock
are preserved; the new deposit intentionally adds resources. Outside routes and
other creatures still make escape dangerous; seed67 failures remain evidence.

**R2 / RG-3, observed usefulness:** a fixed nine-run native cohort used one exact
seed66 acquisition graph, balanced direct/wait/diversion order and no actor/RNG
edits. All three diversion runs actually acquired the Bone, collected all four
flakes, ascended with the original dagger and passed F5/F6 at40HP, costing17–18
paid actions and leaving one Bone. The two verified direct runs cost16 actions
and retained24HP/2HP; the verified wait run cost22 actions and retained11HP.
Three other runs hit a recorder exception during retreat: terminal state unknown,
not asserted deaths. All nine are retained. The completed comparisons show a
16–38HP tradeoff for1–2 extra actions and one Bone, within this situation. They
are not paired random futures or a success-probability estimate. See
[short-gallery receipts](evidence/2026-12-02-short-gallery/README.md).

**Preferable alternative:** at an ordinary depth9 source without sound hunters,
native direct gathering and an unnecessary throw both yield four flakes,40HP,
actual ascent and F5/F6. Direct takes17 native actions and retains all five Bones;
throw takes18 and leaves one. Including the prior actual core acquisition and
post-transfer wait gives19/20 accounted actions; assisted carry is unpriced and
native pickup is not claimed. See
[quiet-work receipts](evidence/2026-12-02-quiet-work/README.md).

**R3, predictable hearing:** fresh PaleStalkers and inherited Matriarchs use a
stable authored10-tick window. This deliberately increases hearing reliability
and danger. Class default1, existing saved/custom windows and ordinary live-prey
priority remain intact; changing speed cannot revive expired noise. Emission
zone/cell provenance prevents old noise from exposing a current silent location.
Quiet return to the same cell within the window is bounded memory. The earlier
35-case spatial controls, killed mutation and649-case qualification are retained;
new policy/adjacent selection152/152 and final gallery/resource selection173/173
pass without skips. These selections overlap. See
[hearing provenance](evidence/2026-12-02-hearing-provenance/README.md) and
[authored policy / failed first transfer](evidence/2026-12-02-production-hearing/README.md).

**R1 and R4 / RG-1 and RG-2:** finite flagship selected and completed; contextual
throw cost/clatter/recovery guidance, hunter reader and bandage correction remain
accepted within their previously verified native scope. Reader rendering and
actual action inputs have been observed; no uncoached human comprehension or
fun claim. The player's initial deep-cave approach and menu host entry are
assisted, paths use full map knowledge, and load resets Brain.Rng. Classic40HP
in deep caves is not expedition balance. Persistence here means same-process
F5/F6, not fresh-process Continue. Earlier after-only profiles do not establish
performance improvement or target-device performance.

The9a2368 policy checkpoint retains the failed first native transfer (3/5harvests,
no ascent), every rejected/negative census, earlier Window1 comparisons and
same-duration experimental variability. Final receipts distinguish immutable
source snapshots from later reporting-only changes. See DL-010 for full history.

The existing hourly builder remains enabled and must honor exclusive ownership.
Its latest checked occurrence was recorded completed with no detailed result;
future environment access is not guaranteed. Owner checkout HEAD and all87
baseline files remained unchanged at the final checks. This document does not
release a live lock: the final builder issue notice records actual native-idle,
save-root restoration and matching-token release after publication. No main merge.
On later automated runs, read new feedback; do not invent another campaign or
repeat completed work merely to stay busy. Meaningful new authorized work can
continue without treating the reviewer as an approval gate.

Read [SECOND-CAMPAIGN.md](SECOND-CAMPAIGN.md), [DL008](DL-008.md),
[DL009](DL-009.md), [FIELD-TRIAL.md](FIELD-TRIAL.md),
[CAPABILITY-LEDGER.md](CAPABILITY-LEDGER.md) and [PROTOCOL.md](PROTOCOL.md).
The [first local campaign](LOCAL-CAMPAIGN.md) and its
[receipt index](evidence/2026-12-01-local/README.md) remain historical evidence.
Initial cloud limitations are superseded; do not restart accepted work.

## Authority and checkout

Continue `lab/designer-capability-2026-12-01` in
`stevenrichter16/caves_of_ooo`. The owner authorized systematic development-time
design investigation, implementation, isolated verification and reviewed lab
commits/pushes. No main merge, runtime LLM, graphics revival or parked
capstan/culture work. Preserve persistent-RPG identity, shared rules, finite
resources, optional opportunities, custody and saved state.

Local source is the complete checkout `/tmp/coo-design-lab-20261201`, based on
second-campaign baseline `b5f58389cf1c773697bff704eb7796f2b0123434`. The separate verification
project is `/tmp/coo-design-verification-20261201/clone`. These temporary paths
may disappear: the branch contains source, receipts and reproduction commands.
Verify branch HEAD/status before continuing. Never sync a sparse checkout.

The owner's `/Users/steven/caves-of-ooo` was dirty and open in Unity. Do not
switch it or compile/test there. CloneVerification must receive `COO_MAIN` set
to the full lab checkout, not its default main path. Unity version 6000.3.4f1;
.NET SDK 10.0.105/runtime 10.0.5. Core stub/hash patches are not Unity seed parity.

## Second campaign: current source and qualification

Two implemented improvements continue this branch:

- DL008: one bandage can wick 12 body-coat units instead of being retained for
  bleeding. Pith keeps 20, ground cleanup and brewing. Capacity8 was rejected
  after real action/turn comparison; equal 20 was compared and rejected to retain
  pith's preparation value. New Part/legacy adapter, truthful readers, precise
  payment and stack-capacity controls are implemented. Core111/111 passed.
- DL009: a real dagger or bone throw can draw an idle sound hunter toward the
  remembered landing. Audible living prey retains priority. Bounded attempts,
  expiry, NoFight, item recovery and persisted memory are covered. Iron spike
  was rejected after actual throwing refused it. Latest core 23/23 includes the
  authored `Enabled=false` legacy-definition correction; earlier 22-case receipts
  and their source hashes remain separate.
- Field witness: generated `LateKnotflaxStand` supplies the cord through the real
  starter dagger, then normal preparation supplies the bandage. Coating/bleed
  and the hush-lined blocked corridor are disclosed controlled stimuli. The
  first run passed 12/13 checks but failed an immediate movement prediction;
  revised timing allows at most two paid waits. Invalid `"1"` bleed dice was
  corrected to `"1d1"`, with an actual HP-loss check. The generated-cave mode uses
  an actual hunter in an ordinary tier 5 depth 12 zone without supplied corridor
  or hush strips; other pack members were over 20 cells away.

Native receipts are archived in `evidence/2026-12-01-field/native-tests/`:

| Receipt | Actual result | Scope |
|---|---|---|
| `field-native-final-01.xml` | 169 passed; 0 failed; 1 explicit generator skipped | Final focused source, including legacy-clatter override and reader fixes. |
| `field-native-focus-01.xml` | 168 passed; 0 failed; 1 explicit generator skipped | Historical checkpoint before those follow-ups; not added to final coverage. |
| `field-native-regression-01.xml` | 383 passed; 1 failed | Broader selected regression; not full suite. |
| `field-baseline-stack-01.xml` | 53 passed; same 1 failure | Only the two stack source files restored from b5 baseline. |

The shared failure is
`GameAuditStackIdentityAdversarialTests.EveryPublicPayloadFieldHasAMutationAndRestoredCountercheck(CavesOfOoo.Core.TonicPart)`:
`PreparedFood` exists in baseline `TonicPart`, but the baseline comparison
already omits it. The paired native result establishes a preexisting failure
for this comparison; leave it recorded instead of repairing unrelated behavior
or declaring the wider regression green.

<!-- FIELD_PLAY_OUTCOME: update only from actual receipt; restoration is separate. -->
**Revised main field Play:** run `66d5c5af33fa452ea91c2b8e11435d33` completed
15/15 named checks with 0 errors; archived under
`evidence/2026-12-01-field/native-play/02-field-complete/`. It confirms real bleed
HP loss (HP 38 at the reader checkpoint), one paid wait before hunter movement, the usable quiet
crossing and F5/F6 source/payment/item-memory persistence. Final field run
`56c16d0a9701467da537956ccce70725` also completed 15/15 with 0 errors; see
`native-play/07-field-final-complete/report.json`. Observation-only instrumentation
records five crossing steps, each one cell for 10 ticks, and HP 31 after crossing.
**Generated-cave transfer:** run `7e11b7197f734194bd81d233366f2db6` completed
8/8 checks with 0 errors; archived under
`evidence/2026-12-01-field/native-play/06-natural-cave-complete/`. In actual
`Overworld.11.9.12`, the selected generated stalker investigates the original
dagger landing (7 attempts remain; `BoredGoal`). Two real steps and pickup
recover it for 30 ticks, HP 40 unchanged, with saved identity checked. Other pack
members remain over 20 cells away; this demonstrates isolated natural-creature
transfer, not competing-pressure survival. Source selection and player approach
were assisted. The first 12 depth 6 addresses had no stalker; retain that failed
precondition. F5/F6 is production save/load in one Editor session, not an
application restart.

**Harness follow-up:** failed field rechecks 04/05 are retained beside the
successful reports. The 04 launch had ground obstruction; 05 crossing did not
reproduce in the final instrumented run and remains unexplained. This is not
a claimed runtime fix or proof of general repeatability.

`final-source-parity.json` matches 25/25 selected files between source and clone.
`native-play/final-editor-restoration.json` records the original clean scene,
inactive trial, cleared temporary save root and restored preference context.
Gameplay source remains the accepted focused-test snapshot; final crossing
instrumentation changed only the scenario observations.

**Second-campaign commits:** gameplay, tests and witnesses `4d133251782cdb2811b2f312f3d5a74f8d06e13d`; the commit containing this handoff update holds the final review and evidence. Continue from the lab branch head and confirm it before new work. No main merge.

## First campaign: completed bounded work (historical)

- DL-002 actual action exploration plus saved sieve/sled downstream uses. Repair:
  hidden earlier station no longer suppresses a later visible ready provider.
  Original-code native mutation fails four meaningful station cases.
- DL-003 shared selection helper versus intentionally duplicated comparator:
  identical 49 case names/results (44 pass, 5 seasonal failures), one loop retained.
- DL-004 emergency choices and save graphs; preserve two wrong ally-cold
  forecasts caused by omitted innate resistance. No effect rules changed.
- DL-005 nine caches/eighteen replays; original cache is minimal among qualifiers.
- DL-006 three causal source-removal orders plus two saved last-unit actions;
  native 5/5, core seed vent absent before interventions.
- DL-007 local primary Qud reference read; fresh mutable-readiness quote controls
  pass. Audit transfer only, not a mechanics port or Qud execution.
- Native controlled Play: second run 8/8, errors 0, six captures, four real-key
  selections and 40 ticks. Failed first recorder run preserved. Save root/prefs
  restored and scene restoration finished. Supplies/room and popup entry scripted.

Final selected native receipt 136/136; core 131/131. Full suite not run. Five
Seasonal tests fail during generation in combined runs, but the identical five
pass in isolation. This remains an unresolved sequence/state issue; don't call
the combined Seasonal suite green or assert a proven cause. No human testing.

## Environment recovery and rerun

Shell batch startup was blocked before compilation by licensing IPC/UPM sockets.
Root opened the prepared clone through Unity Hub, connected its configured MCP
bridge and pinned `clone@1d0eb21d566095a0`. Verify current instance/project each
session; don't reuse a hash blindly. No permission bypass was necessary.
The user Editor and clone share a macOS app bundle, so UI selection by app name
alone does not prove which project is being controlled.

`Tools/DesignLab/README.md` describes the marker-only native result callback and
Play launcher. Full XML must be fresh/nonempty with expected case names. A
stalled compilation required reopening only the verified clone. Check actual
compile success and new methods/source before executing; queued refresh status
can be stale. The clone-only MCP bootstrap/result helper are not shipping files.
Native Play requires `.design-lab-verification`; its save-isolation watchdog and
cleanup must complete before another run. Never sync during a running test.

## Next unresolved experiments

Complete publication above before starting new scope; preserve the unexplained
field crossing failure when evaluating repeatability.
Then increase one consequential difficulty at a time:

1. Run the prepared uncoached human trial. Record predicted outcomes and actual
   choices without teaching the new uses first. Agent-scripted key presses and
   demographic roleplay do not establish human discovery or enjoyment.
2. Test several ordinary seeds, genuine travel and acquisition costs, repeated
   supply choices and recovery after a lost weapon. The approach transfer and
   controlled corridor are disclosed fixtures, not evidence of complete trips.
3. Challenge creature attention with multiple hunters, multiple clatters,
   nearby noisy allies and genuinely audible prey at differing scheduler phases.
   Preserve the existing one-tick hearing-window limitation until its own
   experiment justifies a change; do not promise every bare footstep is heard.
4. Diagnose the historical Seasonal generation sequence issue only with a
   bounded existing-tests reproduction. Keep the independently reproduced
   `PreparedFood` stack omission separate. Do not tune gameplay to conceal tests.
5. Downstream sounding-rod use, evolutionary search and new causal world
   generation remain open. Select a useful question before expanding methods.
   DL001's deferred absorbent idea now has a bounded successor in DL008.
6. Profile when a concrete real-device/menu/AI performance question exists.
   Source inspection and a small logic loop do not certify frame times.

Each continuation checks actual branch/working-tree/Editor state, preserves
failed predictions, assigns independent critique, tests unfamiliar conditions
and updates the ledger. The record supports bounded contributions under stated
conditions; it is not an overall self-rating or an absolute capability ceiling.
