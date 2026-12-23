# Shutdown diagnostics and Starter B

[Gameplay findings, experimental limitations and review decision](Campaign-2-Starter-B-Results.md)

**Closed 23 December 2026.** See [the interruption record](#starter-b-closed). All launch, enrollment, collection and publication commands below are historical. The only permitted review of the partial B archive is offline. No retry or retirement.

[New authorization](Campaign-2-Starter-B-Authorization.md) · [Original stop](Campaign-2-Stop.md) · [Unchanged scoring](Campaign-2-Starter-A.md)

Fetched the branch again at `74f6f1d6c728225d1ac5699582d75179db848825`. No remote divergence. Reconciled the conventions, handoff, interruption, audit, scoring and Phase 3 guide before starting. The new authorization covers a separate zero-request investigation followed conditionally by one new Astra grant. No part of the 498 unfilled A slots carries over. Starter A and its fourth export stay immutable.

## Investigation plan

[Unity documents a bundle-specific preference file](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs) and [preference saving at quit](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs/save). [Apple distinguishes the in-memory update from asynchronous persistence](https://developer.apple.com/documentation/foundation/userdefaults). Neither establishes the writer or cause of the stopped run. Do not change the database, flush it or touch another app. Compare read-only file snapshots of owned products with the private player receipts. Do not record raw installation or session values.

The [former guard](../player_sim/mac.py#L41-L53) waits for a saved game key. [The orchestration](../campaign2/engine.py#L254-L268) applies it to new parents, not to the Continue copies. Two parent files have the corresponding game key. Seven restored witnesses correctly lack it. Each has a separate 14-entry preferences file. The old process verified exit but did not establish that preferences were stable. That leaves a race with the next launch. A new audit must distinguish a modification to a sealed sibling from publication to a pending domain.

Plan the reproduction with independent post-exit observation, separated starts and the original witness scripts. Use a bounded settling rule informed by those observations. Independently replay every press, launch, exit, domain measurement and retirement. Validate ten complete alternating cycles and at least three paired witness orders in a new zero-request cohort. Only then check the old archives, rehearse a new 499-slot ledger, freeze the tested revision and begin B. Reuse the original request settings, scoring, attention and queue policies. No new subsample, tuning of behavioral rules or unregistered live work.

## Prospective diagnostic matrix

[Executable schedule](../starter_b/lab/operations.py) SHA-256 of the canonical matrix `e61f9f79752c48e628fd118eef6423e2c2286645de0ee739a382c6a5fdee923f`. Independently owned `~/coo-verification/c2-d`, no account calls or model requests. Reuse the pinned unaltered game and A setup driver for the observation block. Refuse a second registration. Time from first diagnostic execution through the last validation, maximum 14,400 seconds by both wall and monotonic clocks. One active export, up to six distinct products built and launched serially. Existing compiler handle and no-focus checks stay mandatory. Forecast 30 GiB per shared export plus records and overhead. Charge retained diagnostics to the combined budget for B.

| Stage | Starts | Arrangement |
|---|---:|---|
| Isolation | 5 | Independent A B A B A, three cold resumes. No further start until each observation ends |
| Saved origins | 2 | W1 and W2 scripted parents, separate observation |
| Samples | 6 | Single W1 then single W2, then W1→W2 pairs with requested minimum gaps of 0 and 2 seconds |
| Gaps | 4 | W1→W2 pairs at 6 and 12 seconds |
| Alternation | 20 | Ten consecutive A B cycles under the correction including 18 cold resumes |
| Witness pairs | 6 | Three fresh W1→W2 arrangements under the correction |
| Other witnesses | 6 | Two copies of each scripted conversation, displaced neighbor and shifted list |
| Compatibility | 4 | Direction and menu stills, one native crop, one growth chain, one dialogue clock |
| Conditional | 6 | Three fresh W1→W2 comparisons **only** after a diagnosed rendering incompatibility and revised setup driver |

53 required, at most 59 of 60 authorized starts. No discretionary retry. Before the first measurement the corrected policy is undecided. The observation cohort requires 18 seconds after verified exit, six quiet seconds, and a 45-second maximum. Sample roughly every 200 ms, refuse gaps over 1.5 seconds. Keep wall modification times separate from monotonic first-observed intervals. Record typed value digests, exact bytes by digest, inode, time, length, launch identity, save and support hashes. Neither raw session identifiers nor private plist copies enter reports. A changed support or save tree fails immediately. Unknown preference keys, malformed data, missing final settings or foreign game IDs fail. Compare the saved slot with the final private receipt and retain the pre-existing positive preference check. Empty LastGameID in a Continue witness requires absence of that key in a complete verified plist.

In a registered measurement pair both fresh products start as pending subjects under **one** reservation. The first player has exited before the second may launch. A local reader continues sampling the first product during the second start. No domain is declared sealed until the entire observation, source replay and independent read agree. Nothing else may start during the pair. All earlier seals remain protected. Once sealed, a domain is immutable except for the specifically authorized return to the same application from a verified cold checkpoint. During validation and B only singleton reservations are permitted. A reservation, durable seal and post-seal comparison are three separate transitions. Incomplete records never grant a launch.

Process attribution is limited to the launches, exits and file history available without elevated privileges. A late change with no later process is evidence against the *necessity* of an adjacent run. It cannot identify the writer. Compare saved bytes, serialization, decoded settings, timing and all sealed siblings. Archive the changing subjects without retroactively altering a baseline. Probe artificial interference exclusively in temporary fixtures.

From Tools/PlayerSimulator, activate the existing private environment with `. .local/astra-auth/bin/activate`. The following first commands are offline. The last two are the single authorized intake and observation block, never replay commands.

```sh
python3 -I -B run_shutdown.py plan --offline
python3 -B -m unittest discover -s tests -p 'test_shutdown*.py'
python3 -I -B run_shutdown.py register
python3 -I -B run_shutdown.py observe --launch
```

Use `python3 -I -B run_shutdown.py stop` to signal the diagnostic owner stop. Use `status`, `verify` and `report` with `--offline` between operations. They never start a game. A completed unit requires a source reconstruction before, during and after manifest-limited retirement. Keep the original incident and its disputed export outside this inventory.

## Observation amendment following a distinct failure

Diagnostic clock started 16:23:45 UTC on December 23 at `79bfe93edfb1323ca5c0f46871647599f8abd5c5`. Three starts count, including the interrupted third. The initial qualification **failed** at 16:37:38. Both original saves returned successful receipts. LastGameID appeared in a newly replaced plist by 1.641 and 3.876 seconds respectively with no later player running. Their file modification times were 1.553 and 3.676 seconds after the launcher observed exit. First file status time (ctime) then changed by 6.729 seconds. Second file status time changed at +18.673, 14.997 seconds after its content write and during the cold return to the first product. The strict, newly added ctime check stopped before third-exit sampling. No subsequent game in this export.

The protected second file retained identical inode, mode, length, mtime, typed settings and byte digest. The support inventory and saved files also match. This is a metadata-only failure, distinct from A's sibling byte change. No basis for treating this status time as a second content write or for naming a process. Read-only inspection showed com.apple.macl and com.apple.quarantine on both preference files. Across the 11 A files, ctime trailed mtime by approximately 5 seconds on three and 15 seconds on five. Two targeted unified-log queries found no cfprefsd entries naming these new domains or preference writes under those two identifiers in the post-exit windows. The lack of such entries is inconclusive. No elevation, flushing or settings changes.

[The negative-result reader](../starter_b/lab/incident.py) rechecks the exact failed comparison, complete two series, all three process journals, eight taps, 17 batches, two original snapshots, single cold resume and no missing build consumers. It cannot issue a passing isolation proof. Two independent reads agreed on `03d2a733b0e3a175cb2fecfa63c4e65e3683bfad95fe93e793e4efe8bd60e468`. The third state's digest only attests to the inspection after the interruption. Preserve all three records, both preference and save domains, and the unresolved reservation. Only the two new generated products and related verified disposable artifacts may retire after source and consumer checks and identical staged verification. This has no path to the retained A export.

Before further execution, amend the diagnostic matrix to three spent starts plus 53 assigned fresh starts, maximum 56. Drop the six conditional runs. Keep the clock, owner, stop, root, zero requests, 60-launch outer limit and the original rejection. New measurement journals bind the immutable failed history, the removal receipts and the inherited spending. No failed identity is reused. Extend measurement to 32 seconds minimum, 10 seconds of continuous stability and 60 seconds maximum, including status timestamps. This keeps a margin above the longer status change and preserves the strict detector. Re-evaluate the policy on all collected samples. The initial intake commands above are now historical only.

```sh
python3 -I -B run_shutdown.py incident --offline
python3 -I -B run_shutdown.py retire-incident --verified
python3 -I -B run_shutdown.py measure --launch
```

## Completed observation cohort

At `b4d569c9ef637374a3ceb15235cf98173c30f3e2`, the earlier diagnostic products retired after verifying all 17 batches and all ownership records. 6.735 GiB measured before retirement and 0.084 GiB retained. The earlier failure remains terminal. Its reader now recognizes a subsequent isolation proof **only** if that proof points to its own separately journaled, non-overlapping pair. The original two entries cannot qualify. The 17 fresh observations finished at 17:46:36 UTC, 4,970.57 seconds into the original window. No model use. All 17 verified through retirement including the three cold returns. Four exports, 52 disposable items removed (29,384,348,854 listed bytes), 8.315 GiB peak and 0.243 GiB retained at that checkpoint. Minimum free 175.586 GiB. No changed sealed sibling.

The 2,694 samples had a maximum gap of 0.212 seconds rounded up. Nine true changes to decoded fields and 18 metadata-only events. No byte-only serialization difference seen. Eight of nine content changes were observed with no subsequent player started, including one of the two single restored witnesses. The second solo copy was already complete. Seven content changes involved Unity's session identifiers. Two involved LastGameID. An update can touch several fields at once.

| W1 → W2 condition | Actual separation | W1 decoded change after exit | W2 decoded change after exit |
|---|---:|---:|---:|
| Separate | 32.328 s | one field to 14 by 1.862 s | none observed |
| Minimum | 0.214 s | one to 14 by 3.466 s | eight to 14 by 1.259 s |
| 2 seconds | 2.254 s | none observed | none observed |
| 6 seconds | 6.225 s | none observed | none observed |
| 12 seconds | 12.270 s | one to 14 by 2.047 s | none observed |

A's 3.534 and 1.326 second offsets describe file modification times. The corresponding times for the minimum-gap pair were 3.450 and 1.142 seconds. The replacement inode, decoded field additions, occurrence in solo trials, preserved parent snapshots and exact save trees strongly support asynchronous publication. Single trials per gap cannot estimate a safe gap or establish a rate effect. A retained only the first digest. Its exact changed fields and writer remain unknown.

## Shortened validation and measurement-based correction

[Revised authorization](Campaign-2-Starter-B-Revision.md) received during the 17 observations, SHA-256 `aebae3041c6c8ebfb09fc73efac62e15ed2a12facdb0eee291eba274a8412d97`. Respect the original clock and grants. Preserve earlier matrix records byte for byte. Before any further start, bind three alternating cycles (A B A B A B with four cold returns) and three separate W1 → W2 pairs. Total 3 rejected-leg starts + 17 completed + 12 assigned = 32. No extra diagnostic repeats. Starter B's existing two witness batches include six conversation, neighbor and list checks. Its timing, controls, fields and harvest batches include the four remaining compatibility cases.

The last measured decoded update was at 6.542 seconds. The last status change came by 21.618 seconds. Require 26 seconds minimum (latest observed change plus four seconds rounded up, with a 24 second floor), six continuous quiet seconds and a 50 second hard timeout. Keep the original sampling cadence and timeout for unobserved gaps. A status-only update during this window is recorded separately and restarts the quiet period. No exception permitting post-seal changes is needed. Preserve raw byte, mode, owner, inode and tree checks. Require expected screen settings, installation identity, launch count and the application's own final slot and preference receipt. The latter reads only the fixed list of game settings, at shutdown, in the private process. The additional verifier correctly classified all 17 historical sequences using the expected empty optional settings. It never consults player actions to improve a choice.

The original five copies per world produced zero of ten and six of ten exact full witness pairs respectively. All differences were in the raw or presented images. The private driver now uses [Unity's animation frame control](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/tilemaps/tilemap/setanimationframe) during synchronized scripted exposures and [returns the running time](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/tilemaps/tilemap/setanimationtime) before continuing. No tile, image, score, game source or player policy is substituted. The six new witnesses test this hypothesis.

```sh
python3 -I -B run_shutdown.py incident --offline
python3 -I -B run_shutdown.py plan --offline
python3 -I -B Review/check-campaign2.py --starter-b
python3 -B -m unittest discover -s tests -p 'test_shutdown*.py'
python3 -I -B run_shutdown.py validate --launch
python3 -I -B run_shutdown.py verify --offline
python3 -I -B run_shutdown.py report --offline
```

The validation launch command is one-time only. The older intake and measurement commands are superseded. On December 23 at 17:35 UTC Steven additionally requested the four autonomous lives immediately after the prerequisites if a prospective reorder preserves all 499 assignments, counterbalancing, scoring, evidence and protections. Rehearse this change before enrollment. Keep a failed match out of the paired comparison and report independent exploratory play separately.

## Verification and the prospective gameplay order

Revision `53dac8967987c16c177a6e01f5741c3adcf4db58` finished the original diagnostic clock at 18:22:30 UTC, 7,125.10 seconds from first start. Thirty-two launches counted. Three remain on the rejected leg. The continuing series sealed 17 observations and 12 corrected launches, with no requests. Three complete alternating A/B cycles, four cold returns and three W1 → W2 pairs passed all protected-domain checks. The 1,555 corrected samples had a maximum gap under 0.211 seconds. Nine content and 13 metadata events. The last content change came by 5.768 seconds and the last metadata change by 20.853 seconds. This includes a cold return whose full quiet interval only finished after 26.9 seconds.

The read-only verifier reproduced qualification `59d418b6307ea483dcf6e1a9b43709b3fa4fa0629f6eeae4d55a3d5d864300d9`. The continuing records contain 4,249 samples, 18 content changes and 31 metadata changes across the 29 completed observations. Peak 9,047,464,488 bytes, minimum free 173.60 GiB. Six verified exports retired 80 listed items totaling 44,459,546,047 bytes. Retained diagnostics at B's precheck cost 309,505,952 bytes excluding the shared environment. Keep the rejected leg, every measurement, save and protected domain. These are sampled storage figures, not exact momentary maxima.

### Screenshot limitations

All six corrected opportunities were available. In world one all three exposures matched. Their full proofs matched 0/3 because of alignment and first-suffix frames. World two matched 1/3, with only the third initial exposure different. Every mismatch was confined to the image fields. The scripted camera logged seven and ten animated tiles respectively. Comparing the verified rendered views pixel by pixel gave the following differences at 1280 × 800. Coordinates use half-open bounds.

| Frame | Copies differing | Pixels | Bounds | Observed change |
|---|---|---:|---|---|
| W1 alignment | 2 vs 1 and 3 | 32 | (226,270)–(234,276) | A small green-grey patch |
| W1 first suffix | 1 vs 2 and 3 | 5 | (485,152)–(490,512) | Red channel by one |
| W2 exposure | 3 vs 1 and 2 | 20 | (490,141)–(606,513) | Red channel by one |

All changed pixels fell inside the map. No change was measured in eligibility, state, target, history, menu or consequence. The discrepancies are consistent with residual rendering variation. These data do not establish a sole water or shoreline cause or guarantee exact matching. Preserve every comparison without selecting a convenient pair. These diagnostic worlds cannot supply a Starter B match.

### Registration and use

The [prospective protocol](Campaign-2-Starter-B-Protocol.md) replaces the order only for the new study. The assignment digest is `40599641f0bd1b1a9d42b8d7b83fd129b8e395014e9a816ebe7694eb5088af97`. The operation digest is `64209f2115f69d18c5514755c415e4fb610d20ba4ea47e92d09154c5884d4633`. The final full rehearsal reproduced the original digest by assignment and the new ordered digest, including denial of attempt 500. No provider call, account access or launch. A partial or unverified pair cannot supply the primary contrast.

Use Python 3.12.12 from the existing simulator environment, in `Tools/PlayerSimulator`. These checks require no credentials. Full archive checks need the original Mac.

```sh
. .local/astra-auth/bin/activate
sh Review/offline.sh
node Review/replay-ui.cjs
python3 -I -B Review/campaign2-processes.py
sh Review/offline.sh --recordings
python3 -I -B run_six.py verify
python3 -I -B run_subscription.py verify
python3 -I -B run_shutdown.py verify --offline
python3 -I -B run_starter_b.py doctor --offline
python3 -I -B run_starter_b.py plan --dry-run
python3 -I -B run_starter_b.py rehearse --fixture synthetic --offline
python3 -I -B run_starter_b.py status --offline
```

The following single-use owner procedure is recorded for accountability. Do not repeat completed operations. Keep a single clean pushed revision throughout collection. For each live invocation use its own local status and stop page or `python3 -I -B run_starter_b.py stop --study starter-b`. No saved credentials or private URLs belong in source control.

```sh
python3 -I -B run_starter_b.py enroll --study starter-b --owner-credits-off --owner-cap-at-most-10 --authorize-starter-b
python3 -I -B run_starter_b.py preflight --study starter-b --use-plan
python3 -I -B run_starter_b.py preflight --study starter-b --use-plan
python3 -I -B run_starter_b.py pilot --study starter-b --use-plan --dispatch
python3 -I -B run_starter_b.py isolate --study starter-b --use-plan --launch
python3 -I -B run_starter_b.py setup --study starter-b --use-plan --launch
python3 -I -B run_starter_b.py play --study starter-b --use-plan --launch --dispatch
python3 -I -B run_starter_b.py setup --study starter-b --use-plan --launch
```

Select only the fresh cue records and seal the two measured half-open rectangles using `register-images --study starter-b --use-plan --seal --direction x,y,x2,y2 --context x,y,x2,y2` with the same interpreter and entry point. Use `unavailable` if the registered case is inseparable or missing. Then run `fixed --study starter-b --use-plan --dispatch` and the second `play --study starter-b --use-plan --launch --dispatch` for the controlled arms. Commands stop at the next change of task. No late setup or inference after a safety halt.

After a verifiable closure use `verify --offline`, then `publish --study starter-b --first-reading`, review the visible materials and use `observe --study starter-b --seal` with the private JSON on standard input. Only then `join --study starter-b --publish`, `verify --offline` and `report --offline`. Record missing evidence explicitly. The read-only path never dispatches, reconnects or reopens a grant.

Before enrollment the offline suite passed 399 tests including the 13 new order, exclusion, release and separation checks. The replay UI and two process checks passed. Both historical recording checks and the six-way verifier passed. The prior subscription ledger still showed 199 closed attempts, 592,532 known tokens and no outstanding request. The parity check recovered 80 input and body pairs for each earlier arm, 34 fixed cases and 29 common silent choices. The interrupted A reader and full diagnostic replay are also required inside the enrollment gate before creation of a new grant.

## Starter B closed

The pushed [prospective protocol](Campaign-2-Starter-B-Protocol.md) and the verified code at `5c73c25fb6579dedf65c9291562a818984af794f` governed collection. Enrollment succeeded once. The first saved-session preflight at 18:28:29 UTC renewed the existing connection. The second reused it. Both verified availability without a browser or manual sign-in. The one synthetic compatibility pilot succeeded. Five alternating isolation launches and all four world witnesses passed their ownership and integrity checks. The two source worlds were distinct. Both witness comparisons had image differences. Both W1 players therefore ran under the registered exploratory permission. No paired difference can be estimated.

At 19:39:29 UTC on December 23 the 70th limited-view request in W1 returned HTTP 503 with `subscription_sharing_user_unavailable`. [OpenAI's error reference](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery) describes temporary unavailability of user or workspace information. This response establishes neither exhausted allowance nor revoked consent. The simulator stopped and closed B. No credential change, reconnect, retry, replacement, new grant or late task. All 328 unfilled slots expired.

| Purpose | Assigned | Attempted | Verified responses | Delivered decisions | Known tokens |
|---|---:|---:|---:|---:|---:|
| Compatibility, synthetic | 1 | 1 | 1 | 0 | 3,046 |
| W1 full | 100 | 100 | 100 | 100 | 305,421 |
| W1 limited | 100 | 70 | 69 | 69 | 210,222 |
| W2 limited | 100 | 0 | 0 | 0 | 0 |
| W2 full | 100 | 0 | 0 | 0 | 0 |
| Silent notice and separate change | 16 + 16 | 0 | 0 | 0 | 0 |
| First look, Focus and Examine | 30 | 0 | 0 | 0 | 0 |
| Timing and habit | 36 | 0 | 0 | 0 | 0 |
| **Total** | **499** | **171** | **170** | **169** | **518,689** |

The last failed attempt has unknown usage. The 169 deliveries comprise 166 physical taps and three voluntary pauses. No API or additional credit spending. The weekly percentage and any change in it are unknown. There is no usage reading after a completed pair.

### Interrupted verification

Thirteen clean process exits across ten applications. Twelve stability releases. The last process produced a shutdown receipt and one observation at +0.033 s. The live capacity check consults the grant guard. The fault prevented the rest of the observation period and final release. The retained domain still agreed exactly when rechecked. This cannot establish six continuous quiet seconds, minimum elapsed time, or the missing final sibling check. No post hoc seal or retirement. Preserve both A and B fourth exports. The standard `run_starter_b.py verify --offline` correctly refused the unfinished record.

[This restricted reader](../Review/b_interruption.py) pins the journal heads, interrupted tree, single sample and exact attempted prefix. It rebuilds the previous three retirements against their recorded shutdown history, then checks the twelfth release and the open reservation separately. It reconstructs the handoffs, fresh-world proofs, public packets, recorded answers, timing, physical events, saved state and the registered retained build inventory. Its separate recount includes the synthetic pilot, the last withheld action and every successful choice. Repeated replay digest `5f8a7b024b1c53ab998bd261c68e380a3cb05517f0034d266f5ac7a30be440c3`. A positive result applies only to this interruption. The reader must still return `whole_study_verified=false`, `tail_sealed=false`, `remaining=0`.

```sh
. .local/astra-auth/bin/activate
python3 -B -m unittest discover -s tests -p 'test_starter_b_stop.py'
python3 -I -B Review/starter-b.py verify --offline
python3 -I -B Review/starter-b.py report --offline
python3 -I -B Review/starter-b.py pages --offline
node Review/replay-campaign2.cjs --starter-b-index
node Review/replay-campaign2.cjs --stop-index
```

On the recording Mac open `~/coo-verification/c2-b-review/visible.html` before `joined.html`. Arrow keys move between views. The last card has no delivered input. The first reading used unlabelled public frames and choices. The builder knew the design, counts, earlier experiments, setup discrepancies and stop. This was an informed review. The reader wrote 31 observations linked to individual steps before joining the investigator images. There were no separate question answers to grade. Four files totaling 818,457 bytes were written once in a private sibling directory. Reconstruction verified the same seal `a887dd25d9e829c366498939db8aaa1591ba40f77509b52d3111aae71a31f90b`. The viewer checked 338 public and 843 joined links, both recordings' boundaries and all earlier A links. Four new fixture tests passed. The review tools cannot interact with the account, game or owner ledger.

## Offline measurements

The [measurement code](../Review/b_behavior.py) runs only after verifying the interrupted record and matching the four-file review seal. It counts consecutive decisions, changes to position and inventory, silent inputs, reveal progress, presentation geometry and exact RGB differences. It uses the original pinned [timing classification](../campaign2/recount.py) and [unmatched rule](../campaign2/evaluation.py). Its observations never become player context.

```sh
. .local/astra-auth/bin/activate
python3 -I -B Review/starter-b.py analysis --offline
sh Review/offline.sh
```

Two isolated runs returned identical data, SHA-256 `83ed8a5cfcc3f2387fd9ab48e19c85f5f1a074ab2b255a9e663790d14ad868b3` for the canonical measurements. All 406 tests, fixture replays and dry checks passed. The seven specific interruption tests include a reproduction of the first-sample halt using a simulated grant fault, rejection of an image taken after enqueue and separate tests for diverging, exchanged and converging RGB values.

The live [capacity guard](../campaign2/owner.py#L85-L90) checks spending eligibility before access to the connection. [A recorded fault stops it](../campaign2/budget.py#L218-L224). This guard is also reached through [the shutdown checkpoint](../starter_b/shutdown.py#L216-L222), immediately after [the first durable observation](../starter_b/watch.py#L128-L140). This explains the single sample without any file mutation. For a future grant, keep fault handling terminal while allowing the bounded local observer to finish without permission to spend, reconnect, seal for reuse, clean up or launch. Independently test refusal to dispatch through that separation. Do not backfill B.

The two scripted opening frames differed by 304 pixels in W1 and two in W2. Both differences disappeared entirely across the two respective samples before the next key, with the same input mode and turn. The W1 alignment difference did not disappear as a whole. Seven autonomous dialogue keys included two changed Enter bindings and one changed C. The quest acceptance remained stable. The analysis reports evidence for these cases without changing the frozen eligibility.
