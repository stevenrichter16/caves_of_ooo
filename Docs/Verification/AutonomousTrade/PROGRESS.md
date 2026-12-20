# Autonomous trade implementation

**20 December 2026 · [Current state and release decisions](README.md)** · [84 iterations](../../DesignLab/TRADE-ROUTE-ROADMAP.md) · [Acceptance checks](../../DesignLab/TRADE-ROUTE-IMPLEMENTATION.md#delivery-sequence)

This is a chronological work log. Later runs supersede earlier counts and next steps. The six walking services and a separately funded watch are enabled by default on eligible new worlds. Existing worlds keep their own saved appointments. Automatic intertown sleds and the conditional Morrowfast service stay disabled. Keep performance findings visible when evaluating the build.

## 01 · Reproduced generation order drift

At c1435edc6 with [concurrent changes](01/relevant-changes.txt), run `python3 Tools/TradeRouteStudy/generation.py`. Six fresh processes passed one ReviewGeneration probe each. The [two identical baselines](01/baseline/generation.json) offered Mending Rite and Ward Gleam. The [extra porter](01/extra/generation.json) produced Purify Water and Mending Rite, and [early Gantry](01/early/generation.json) produced Ward Gleam and Watering. The two independent repeats reproduced those differences. The [semantic comparison](01/differences.json) reported selection and stock only. It detected both a unit change and equal-count ink content change. Exit 1 denotes repeatable drift, 0 parity and 2 inconclusive. The original cause was the allocation-dependent merchant ID used to rotate special stock.

## 02 · Stable generated shops

New generated stock keys include world seed, original zone, floor, cell, role, table and occurrence. Live IDs and existing saves keep their old meaning. The [four seed-64 comparisons](02/differences.json) agree and still detect both injected changes. [41 standalone tests passed](02/tests.log), including low shelves, moving the owner, serialization and legacy behavior.

## 05 · Retail calendar control

[59 of 62 passed initially](05/base05.log). Three Quillhold tests used a 1,200-tick rotation. After using the actual day length and checking the existing lot at due time minus one, [62 passed](05/calendar05.log). Repeat at 19. Native editor validation is pending. The compiler asset list omitted the existing Loamyard files despite successful asset imports.

[107 isolated shop and workshop tests](05/surplus05.log) passed including two readers of one surplus, no execution callbacks, local and special stock, player views and the Quillhold condition floor.

## 06 · New-world opening goods

[Seven tests](06/opening06.log) cover stock projection and the new-world allocation. The real seed-64 Sill provisioner held three ordinary oils, then four and then three after removal. Continue, restock and repeat enrollment left three. The grant consumes only a shortfall. Existing sufficient stock closes the grant. Tight weight or funding permits no partial grant. Enrollment is an explicit call, still disabled in gameplay.

## 07 · Commission and site observations

[35 isolated checks](07/job07.log) passed. Duplicate reports of one inbound allocation count once. Valid alternative reagents share room. A contaminated sample cannot fill a job. A full incoming commission still leaves the smith free to use choir-iron. Missing, expired and full repair sites remain untouched.

## Native verification

The [first 331 Unity EditMode results](Unity/edit-controls.xml) passed in a private Unity 6000.3.4f1 project with the project's scripts, tests, content, packages and settings as of 05. This includes the UI-dependent MerchantConsignmentTests. Separate graphics probe shaders referred to a missing Village include in the private copy. No gameplay or graphics approval follows from this run. Continue to use MCP on the target project as available. Avoid relying on the shared editor for a green result while unrelated scripts are being imported.

## Work in progress

03–04 passed the initial 192 geometry controls but seed 5 exposed a reverse-order terrain mismatch. Fix and repeat before using those results. The independent travel planner belongs to step 11. Trade 08 is next in the isolated economy. WorkerCalendarPart is the joint booking point for 08, 12 and W06. W01–W05 have passed local controls. Cargo is progressing through C09. Refer to [cargo](Cargo.md) and [patrol](Wardens.md) for evidence.

## 08–09 · Standalone booking and direct sale

[Funding and stock controls](08/funds08.log) pass. Committed and pending contributions use one wallet. Cancellation around ticks 300 and 301 ends at 100, including after serialization. A wage leaves a nonmerchant resident at two. The ordinary Villager blueprint has a real shop, so the control explicitly compares with and without that capability. [Five initial order controls](08/order08.log) cover competing suppliers, reversed order, exact division, outer rollback, changed worker capacity and consent reentry. Complete 08's temporary pickup refusal with 10. [16 combined sale, booking and funding checks](09/exchange09.log) pass. Tests use actual tender, physical stock, event vetoes, hostile refusal, an absent player and opposite standings, comparing serialized player and narrative state.

Next work is 10 local handoff, repeated site work and a physically required forge. The 03 reverse survey now excludes wilderness stamps capable of claiming a unique resident, pending 04 proof of every path. Work on 11 independent walking and 12–13 journey binding remains unactivated. C01–C11 passed 453 local checks, W01–W05 passed 224 expanded controls. C12 requires 19. W06 requires 12.

## 10–15 · Local proof, walker and elapsed work

[47 local checks passed](10/use10.log), including the 08 pickup restriction. Zero capacity preserved the reservation. A save in transit restored the actual holder and one payout. Mixed stock went to the workshop in recipe priority. The free, forge-only and expired orders spent material once and reopened demand.

[Survey and independent walking](Survey.md) cover 03–04 and 11, including all 192 combinations, quarantined unique-resident terrain, and real Sill–Quillhold landings. [Binding and seam tests](Journey.md) cover 12–13. [Ownership](TravelTime.md) describes 14. For 15 the [21-test run](15/time15b.log) checks enrolled turns, 900 energy through Continue, dawn, world-map movement, rest, active and dormant time, repeated employee claims, reverse-order landing contention, handover and exact patch expiry. Step 16 is under test. No user world has been enrolled.

[Expanded isolated Unity check](Unity/booking08.xml) initially passed 557 of 561. Two missing settlements came from a missing SceneArt/Morrowfast resource in the test copy. The Wellmeet check now uses the authored 150% day and the worker calendar fixture resets its inherited tick. [886 of 886 passed](Unity/commerce10.xml) in the expanded native run including commerce through 10, cargo controls, planner and initial binding. This does not verify the subsequent scheduler or release integration.

Next work is opt-in 17–20, an initial paid circuit. Keep the calendar claim through the return. The world enrollment gate remains shut. No user confirmation is needed. W06 onwards and sparse terrain cost work proceed alongside 16.

## 16–20 · First commercial trips

[134 of 134 native Unity controls passed](Unity/circuit17.xml) in the isolated copy, including environment, time, journey ownership, crossing, appointments and four [first circuit cases](17/proof17.xml). The seed 64 porter delivered oil for six drams and carried back ink for ten. The payer added two per leg. Net change was −6 at Sill, +2 at Quillhold, +4 for the porter, with three protected oils left. The outward-only control settled +6, −8 and +2 respectively. These prices prove transfer and still need a recurring business case. No live enrollment yet.

Next are expanded cancellation and Continue checks, recurring demand, paid production and an underway start. Work on C12 and W08 continues alongside this. See [founding](Survey.md) for the cost and exclusions of validating roads.

## 20–21 · A month of independent trade

[Cancel and rehire check](21/cancel20.xml) preserves the first payment through Continue after crossing, booking and cancellation of the ink. [20 time and service checks](21/service21.xml) include a paid use restarting a cashless shop, outer rollback and an unused delivery stopping orders. [Thirty days](21/month21.log) passed with one porter, one opening every two days and the player underground. The first fixture initializes the two settlement shops at tick zero, with no subsequent entry or purse top-up. Each merchant pays 18 for the incoming unit plus two delivery, earns 18 on exports and commissions one local batch. The oil maker receives 18 and spends 17 on records. The ink maker receives 12 and spends 11 on lamp time. Per circuit both merchants spend three net. After 15 circuits the purses totaled 300, including 60 earned by the carrier and 15 per producer. Sill retained four oils and Quillhold five inks at each review. Finite inputs and the expense of labor limit this run. Do not project it to an indefinitely profitable business.

22 underway. Verify the actual new-world path with no town upkeep before enabling it. C12 and W09 passed isolated tests. Next include controls for removing either producer, authenticated receipts, then 23–28. Use the independent editor workaround until the shared Unity compilation includes the missing Loamyard files.

## 22 · Underway and 26 · interruption controls

[387/387 passed in isolated Unity](Unity/opening22.xml) including simultaneous changes through C12 and W09. For 64, 2026 and 938721 the new-game assembly generates actual ground, opens only the two workshops, makes a funded pickup and moves one verified step with zero global clock ticks. The same debit, energy balance, goods and position survive a native round trip with the content factory. All three worlds completed four trips through day seven. The player's Look readout offers a local heading and dated receipt. Removing either workshop bench independently stopped commerce. No enrolled service in an old save.

[An adjacent defense](26/fight26.xml) produced the same real hit, cost and position nearby, away and after Continue. [One paid or free meal](26/meal26.xml) used an owner's named permission, consumption, healing, fee and worker receipt. A failing outer debit left all unchanged. An uninjured carrier walked on. No absent-player message. 26 death and reporting tests still outstanding. 23–25 and 27 in progress alongside these. Next is 28 with SearchAimPart, then network 29–34 and wider systems 35–52. The 30 minute task is active.

## 23–31 · Evidence, intervention and recovery

[Choice tests](23/choices.jsonl) favor the west Sill approach on 64 and the east on 1. Both share exposure on 10. [663/663 isolated Unity checks](Unity/care26.xml) include 26, 24–25, C14, W12 and regression coverage for the original meal cache and combat paths. [18 checks](26/loss26b.xml) caught a stale visible tile revealing a death in a cached zone. Direct and delayed death now both leave the original marked lot, no player message, no double payout and no turn grants for the deceased. See [custody](Recovery.md) for 27. [28 linked controls](28/fund28d.xml) exercised the search vacancy and fee, limits, repeated hire refusal, retrieval, recall and return with no lot. An individual sighting must reach the issuing sponsor first.

[First Tally test](31/south31b.xml) works from the same loading position and worker with a different departure time. On seed 64 a second waiting body can seal the only shop exit. Sill uses one real porter for non-overlapping appointments. Oil to the archive at tick zero, ration at 7600, oil to Gantry at 14500, nominally repeating every 24000 ticks, subject to independent holds. With unrelated meat at Tally, removal of the delivered lot did not satisfy forwarding or release a second purchase after Continue.

Next are the real Wellmeet exchange, Intake preservation and six-way proof before enabling the bootstrap. Parallel work covers 29–30, C15 and W13–14. Keep the planned C16, W15–16 and 35–52 criteria separate. No automatic activation on existing saves.

## 32–34 · A working network and its limits

[Three southern cycles](34/south33.xml) traced a delivery to Tally, a real two-way barter with Wellmeet and the onward sale to Intake. Only the pan crew's agreed export funds the next exchange. [A returned load](34/return34b.xml) survived a second save after loss. Handing it to Tally pays the recovery carrier once. The ordinary market does not accept a different unit as fulfillment.

[Initial 6, 30 and 100 days](34/network34b.xml) ran all six services with the player underground. Another [seven-day check](34/absent.csv) retained every row. Four delayed Sill departures now follow the measured homeward walk before starting the next duty. A client placed before a commissioning counter was registered could block its own delivery, so all published walks protect those placements. 179 of 192 lines delivered including all six on 28 seeds. 10 and 20 must hold the shared Sill approach. Seed 16 holds at Wellmeet. 13 lacks smithing space. 9 exhausted the opening salt without a suitable supplier. [Initial Warden comparison](34/watches.csv) caught four losses to blocked approaches. Testing the revised placement now.

Progress covers 01–34, C01–15 and W01–15 at different test levels. 35–40, 41–46, C16, W16 and 51 remain in progress. 47–50 and 52 now under combined tests. Active code is in the project working tree. Autonomous intertown hauling stays on foot per C15. The long-run checks include funded player-independent Warden duty and a real one-dram fourth-job reduction at Intake. Next steps include stress trials, new-game enrollment, combined Unity confirmation and recording the final release decision. The 30-minute check remains active.

## 34, 47–52 · Release trials

Ordinary fresh games now opt in at GameBootstrap.SetupTurns with 50 funded cycles and a separately switchable Warden desk. Scenarios and Continue retain their own state. Keep the default C15 decision. [Following the real carrier](34/follow34.xml) succeeded through all ten boundaries, including a player standing on the landing, Continue and a retry. [Drain controls](34/shutdown.xml) refund an uncollected load, allow an earlier pickup to finish, decline its unbooked return purchase and later reopen just one service.

[First 100 days with compaction](52/history52.xml), [365 and 1,095 days](52/long52.xml) and [first standalone wire checks](52/wires52.xml) passed. On seed 64, the full and reduced runs reached the same 17,400 drams, 27 zones and no active workers from day 365. At day 100 every line had done 50 trips and both directions of the oil and ink circuit had paid use. In the finite control the opening grants eventually ran out. [Full](52/full.csv) and [reduced](52/compact.csv) saves measured 55,613,859 and 54,864,841 bytes after exhaustion. No claims on the financial sustainability of an isolated settlement without new supplies or paying clients. [51](51/Morrowfast.md) remains off.

The real editor now includes all three Loamyard scripts after a reversible reindex (both source and meta checksums unchanged). Unity MCP's test job timed out while preparing, but its actual TestResults.xml later showed 211/217 on an intermediate build. Earlier private Mono batch 795/798. The pickup memory, explicit upper writer and different generation assumptions need a fresh combined native run. [The editor counter survey](34/editor-counter-options.csv) measures seed-specific eligibility in Unity. It writes real positions and stock. The editor's 400 surface-zone seed values are captured [here](34/editor-addresses.csv) to enable closer private testing, without changing a real world's generator. Use python3 -B Tools/TradeRouteStudy/network.py --unity-addresses Docs/Verification/AutonomousTrade/34/editor-addresses.csv to run both staffing settings.

C16, 35–40, 41–46 and W16 have focused working controls. Remaining validation includes a joint C15/W15 trial, additional safe barter and ration desks, both 32-seed rosters, native controls, practical fresh start, final coverage/hold notes. Do not use the intermediate counts as the release counts.

## Final integration review

Use [the current release record](README.md). All three tracks are in the working tree. The provisional performance targets remain unmet, with early Continue deferral, bounded closed receipts and historical comparisons recorded. The [Play Mode record](Unity/play64.txt) covers actual boot choice, Continue, both directions of the oil road and player-funded check-in. The [initial combined run](Unity/releaseE.xml) had one failing seed, 17. The revised watch planner disqualifies exposure and selects a different post on the same approach in the replay. Keep that case in the final suite. [The earlier menu and movement run](Unity/traffic.xml), [late order and balance checks](Unity/lateNative.xml) and [guard rerun](Unity/checkpoint.xml) are supporting trials, with overlapping coverage.

The last native pass uses three independent 6000.3.4f1 EditMode projects and the same game sources, with exact coverage checked against the combined run. Keep the three test XML files in Unity and the staffed, absent and endurance outputs with editor inputs in 52/editor-inputs. Run python3 -B Tools/TradeRouteStudy/verify.py from the project root after recording the final files. All private Play Mode sessions have ended, the active scene is clean and the editor console had zero errors after the last compile.

**Final result · 20 December 2026.** All three implementation tracks are complete with the stated qualification decisions and performance limitations. All 1,210 selected native checks passed, including the original 1,159. The evidence checker matched all 192 trade results in both staffing modes and confirmed the seed 17 correction. Three-year history parity passed. See the [current summary and original outputs](README.md). Do not restart the implementation from the historical assignments.
