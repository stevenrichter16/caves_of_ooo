# Shutdown diagnostics and Starter B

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
