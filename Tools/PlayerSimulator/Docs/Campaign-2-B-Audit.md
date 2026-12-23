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
