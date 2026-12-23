# Shutdown diagnostics and Starter B

[New authorization](Campaign-2-Starter-B-Authorization.md) · [Original stop](Campaign-2-Stop.md) · [Unchanged scoring](Campaign-2-Starter-A.md)

Fetched the branch again at `74f6f1d6c728225d1ac5699582d75179db848825`. No remote divergence. Reconciled the conventions, handoff, interruption, audit, scoring and Phase 3 guide before starting. The new authorization covers a separate zero-request investigation followed conditionally by one new Astra grant. No part of the 498 unfilled A slots carries over. Starter A and its fourth export stay immutable.

## Investigation plan

[Unity documents a bundle-specific preference file](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs) and [preference saving at quit](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/playerprefs/save). [Apple distinguishes the in-memory update from asynchronous persistence](https://developer.apple.com/documentation/foundation/userdefaults). Neither establishes the writer or cause of the stopped run. Do not change the database, flush it or touch another app. Compare read-only file snapshots of owned products with the private player receipts. Do not record raw installation or session values.

The [former guard](../player_sim/mac.py#L41-L53) waits for a saved game key. [The orchestration](../campaign2/engine.py#L254-L268) applies it to new parents, not to the Continue copies. Two parent files have the corresponding game key. Seven restored witnesses correctly lack it. Each has a separate 14-entry preferences file. The old process verified exit but did not establish that preferences were stable. That leaves a race with the next launch. A new audit must distinguish a modification to a sealed sibling from publication to a pending domain.

Plan the reproduction with independent post-exit observation, separated starts and the original witness scripts. Use a bounded settling rule informed by those observations. Independently replay every press, launch, exit, domain measurement and retirement. Validate ten complete alternating cycles and at least three paired witness orders in a new zero-request cohort. Only then check the old archives, rehearse a new 499-slot ledger, freeze the tested revision and begin B. Reuse the original request settings, scoring, attention and queue policies. No new subsample, tuning of behavioral rules or unregistered live work.
