# First Phase 4 Astra study · c2-p4-first-v1 · closed

**24 December 2026. The first memory update failed during the two-request compatibility pilot.** The controller closed the grant before autonomous play. Both responses arrived. The simulator correctly rejected an update that referred to nonexistent recollections. Its response format had allowed those references. All 298 unused positions are unavailable. Stop for independent review.

The [approved plan](Phase-4-Live-Plan.md) and [operating supplement](Phase-4-First-Protocol.md) remain frozen. Enrollment recorded release `1accfec2048c19b76b8088019b74bdb0386c2705`, which includes the runner at `789ca9fbeaf0c863bf38d577077d4e89d740c21d` and a separate deferred design document. Game source `6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8`. The enrolled implementation fingerprint is `46cd185cb5ed3ab8d7031fcc0cf9bfdd4ca58b7a5b223c3e38505f05c25b35dc`.

## What ran

| UTC on 24 December | Evidence |
|---|---|
| 06:17:08.257 | Enrolled once with a 300-attempt, eight-hour maximum. |
| 06:17:14.800 and 06:17:18.209 | Two independent non-generating checks succeeded. The first renewed the existing simulator session, the second reused it. No browser or owner action. |
| Before the pilot | One private export, two products, five muted, off-focus launches in A–B–A–B–A order. Both fresh saves and all three cold returns passed. |
| 06:33:41.426 | Reserved the pilot action. Astra selected Enter on an artificial screen offering “Enter to unfold”. |
| 06:33:45.115 | Reserved the pilot update. Astra returned three references to absent memories. |
| 06:33:48.811 | Automatic `infrastructure` closure after 1,000.554 seconds. No retry, recovery or reassignment. |

The [pilot](../phase4/live/pilot.py) used rendered test cards. The action saw a stone and then a paper bird. The updater saw the bird before and after an **artificial acknowledgment** showing it open. No Astra input reached a keyboard or game. The earlier isolation controls were scripted. Neither counts as a played decision.

| Subscription role | Attempts | Input tokens | Output tokens | Elapsed per receipt | Outcome |
|---|---:|---:|---:|---:|---|
| Action | 1 | 3,028 | 17 | 3.514 s | Valid simulated choice |
| Update | 1 | 2,877 | 38 | 3.553 s | Parsed, rejected before state commit |

Both were `gpt-6.3-astra` with low reasoning. **5,960 known tokens, zero unknown or outstanding requests, $0 API and $0 additional credits.** No attributable percentage reading was available. The app limit is a ceiling. Token totals do not establish subscription percentage used.

## Why it stopped

1. The action and update shared an empty belief state. The only structured player data in the update was the simulated Enter input. With zero supplied impressions the serializer omitted the recollection list.
2. [The response format](../phase4/contract.py#L55) used the configured recall **capacity** of three. It still permitted `use` on 1, 2 and 3. [The prompt](../phase4/live/dispatch.py#L19) restricted references to existing slots but the format did not enforce this.
3. The output marked all three as used. It passed the structural parser. [State application](../phase4/memory.py#L196) resolved zero actual slots and refused the first one with `unavailable recall slot`. The proposed update never became an intent or committed note. [The stop rule](../campaign2/owner.py#L67) closed the grant. No fabricated correction was substituted.
4. Offline replay reproduced the same request bytes, images, receipts, error and recorded failure location. The two successful receipts in `status` count provider completions. `active: pilot` marks the unfinished stage. `stopped: false` means no manual stop file. The authoritative fields are `usage.closed: true` and `remaining: 0`.

**Engineering inference.** The format exposed impossible choices. We cannot tell why Astra chose them or whether a more precise format would elicit a useful belief. Authentication, transport and OCR do not explain this recorded guard failure. A valid key matching an explicit instruction says little about independent discovery.

**Synthetic regression.** With both planned memory configurations A and D, an empty list and a one-note list each reproduced the format mismatch. With one real slot the valid first edit was also rolled back when the next was invalid. No subsequent key could be reserved. An independent artificial control accepted no change, creation of a grounded note, then use of that actual note. These checks exercise the frozen validator only.

## Isolation, storage and preservation

Each launch has 129 post-exit samples over 26.07–26.11 seconds. Metadata changes occurred on all five. The third and fifth also showed permitted session-key writes. The registered checks accepted the settled results and protected sibling state. Replay verified the archived build, save separation, launch and post-exit evidence after retirement. This covers the two isolation products only. The Classic opening, gameplay controls, update latency in a running game and native transfer conditions were never exercised.

| Measure | Bytes | Approximate |
|---|---:|---:|
| Peak counted | 7,256,672,392 | 6.76 GiB |
| Minimum free sampled | 177,455,210,496 | 165.27 GiB |
| 10 manifest-bound disposable items retired | 6,772,910,414 | 6.31 GiB |
| Counted at closeout, including the existing environment and protected domains | 107,119,496 | 102.16 MiB |

The peak, retired bytes and retained sample cover different times and categories. Retired sizes come from the manifest. The disk space actually reclaimed was not measured. Evidence, private saves, receipts, leases and previous studies remain in place. Only the empty, owner-checked scratch directory for preliminary reports was removed separately.

## Reporting boundary

- **Track A** had zero completed autonomous lives. No eligible preliminary gameplay cards or narratives exist.
- **Track B** has an engineering incident only. Zero of 112 free decisions, zero of 16 controlled decisions and zero of 36 fixed selections ran. There are no eligible relevance ratings or behavior comparisons. Learning, forgetting, contextual cue yield, use of irrelevant recollections, transfer, and human likeness remain unmeasured. No new game design finding follows.

## Reproduce without service access

From `Tools/PlayerSimulator` in the existing environment, the first command exercises fresh synthetic data only. The last two require the unchanged private collection Mac. They have no send, browser, game or credential operation.

```sh
. .local/astra-auth/bin/activate
python3 -B -m unittest discover -s tests -p 'test_phase4_first_close.py' -v
python3 -I -B run_phase4_live.py status --study c2-p4-first-v1
python3 -I -B Review/phase4_first.py --offline
```

The [read-only verifier](../Review/phase4_first.py) pins the release and the aggregate digest of eight journal heads, verifies registration, the isolation archive and both pilot receipts, and requires the same halt. The current retained sample can change with the local environment. A successful replay verifies the original **failure**. It never opens a new grant. Private images and raw receipts stay local.

## Recommendation for independent review

Keep v1 closed. For a separately approved successor, derive the allowed operations and slot numbers from the exact recollections shown on that turn. Send an explicit empty list when none are shown. Then allow only no change or a new impression at slot 0. With recollections present, allow revisions, use and forgetting only for the shown numbers. Keep local provenance, unique-touch and slot-order checks. Do not silently discard unsupported references, supply a belief or retry a spent action.

First verify empty, partial and full lists offline, including mixed invalid edits and a stale ticket. Keep the action format, player information boundary and task order. A new, independently registered two-role pilot should precede any new autonomous collection. Reuse compatible isolation evidence subject to fresh product and save checks. No new grant, implementation change, live test, Phase 5 or Campaign 3 is authorized by this report.
