# Campaign 1 · Phases 0–2

Pinned game e7eeaf9f8 on feature/player-simulator. [Ledger](Docs/Phase-Ledger.md) tracks open gates. Phases 0 and 1 passed. At 75334f111 both baseline timelines passed the read-only replay check. See [findings](Docs/Findings.md). Review the separate engineering trial and guided comparison next. Phase 2 is partial. Independent review is pending. The prior Metal failure and one synthetic image preflight stay separate from behavioral evidence. All inference is local at zero provider cost. From the installed package, the next safe command is `python3 -m player_sim audit-isolation --offline`.

## Earlier trials

Transport milestone after cb86393e8. Ten offline tests pass, including late receipt reconciliation without dispatch, incomplete snapshots, stale preferences and path/lock refusals. Build ownership and cold resume still need live checks.

Build trials after 5223db411. The first export needed the locked Newtonsoft dependency promoted when excluding the shared Editor bridge. The first two-build attempt refused an empty legacy folder from the second batch Editor. A standalone startup probe on the untouched second identity refused a false mute receipt before any keys. Use a dedicated batch product on every invocation, zero private master volume and check both listener volume and pause. Keep the failed records under the private root. No discovery claims.

At 221ad7493, both builds succeeded. The first startup and inputs reached turn 20. Quarantined the attempt because Unity reported logical focus despite prohibited activation. The next launch requires an AppKit receipt and process exit on actual activation. Verified that the F5 save also has an intact backup pair. The new runner copies only digest-checked Unity import caches from its own closed export. Offline synthetic playback, missing and double effect checks are now available.

The 77feec252 run confirmed background policy and normal startup, but the on-disk preferences lagged clean exit by about four seconds. A separate scripted cold probe on that exact identity then matched all recorded fields and the complete save digest. Add a bounded wait for missing preferences and refuse an actual mismatch. The full five-launch test must still pass.

At c716a4738 all five launches are covered by a fake. The previous physical run had completed the first checkpoint but hit a ledger argument collision. Full synthetic provider-to-bridge tests also caught a voluntary stop preceding the shutdown batch. Keep a voluntary stop separate from an operator shutdown. The replay viewer and 29 offline tests now cover these cases. Fresh isolation rerun registered.

Phase 0 passed at c716a4738. See [v1.1](Docs/Phase-Ledger.md#v11--phase-0-passed). Rechecked all 25 bridge completions. 29 tests pass. Next run the two fresh silent lives from the README. No human claims.
