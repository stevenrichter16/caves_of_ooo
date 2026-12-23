# Campaign 2 · How does an Astra player notice, learn and choose?

**Implementation prompt for the Caves of Ooo simulator agent · 23 December 2026**

**Wait for Steven to explicitly start this prompt.** Finding it on the branch, fetching it, reviewing it or seeing a scheduled task grants no permission to run anything. The previous Astra study is closed. All 199 assignments were spent. None of its 500-attempt ceiling carries forward.

## Message Steven can send to start

> Start Campaign 2 on feature/player-simulator. Follow Tools/PlayerSimulator/Docs/Campaign-2-Astra-Implementation-Prompt.md. Implement and test the preparation and Phases 3–5 under its gates. I authorize one Starter A on my Mac, including saved-session checks, isolated background builds and play, scripted timing and setup, stimulus capture, diagnostic forks and four matched lives. Reuse my existing simulator sign-in and renew it automatically when possible. Use up to 499 Astra attempts from my included ChatGPT allowance, with $0 API spending and no additional credits. Send only the specified player inputs to OpenAI. Keep previous studies closed. Push tested simulator checkpoints to that branch. Stop live work at the first safety limit or the end of Starter A. Continue independent offline work and report the evidence and a request budget for the next block. Wait for my approval before more live work or Campaign 3.

**Optional launch confirmation.** If Steven has checked the current app limits, he can add “I confirm that additional credits are disabled for this app and its weekly limit is 10% or less.” If no cap is offered, say so instead. Omission is not confirmation.

If Steven authorizes a narrower scope, honor it. A request to work offline grants no account access, builds, game launches or inference. Do not request another approval for work already covered. Tell Steven when a browser sign-in or account control needs his direct participation. Continue any independent offline work while waiting.

## What you are building

Act as the simulator engineer. **Implement a reusable subscription-funded Astra player and demonstrate what each cognitive mechanism changes in the game.** Start with the simplest working player. Keep a way to turn off every addition.

Follow one discovery from the player's perspective. What did they notice? What might they believe? What did they try? Which consequence was visible? Could they apply that knowledge somewhere else? What did they want to try next? Unknown is a valid answer. A character who abandons the well to investigate a chest may be making an interesting choice.

Use the [original implementation brief](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#campaign-2--human-like-cognition) for the phase gates, [measurement contract](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#measurement-contract-for-every-phase) and [evidence requirements](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#evidence-reports-and-quality-checks). This prompt specifies the next implementation and funded sample. Preserve the four-campaign numbering.

| Deliverable | Decision it must support |
|---|---|
| Preparation | Can we run another bounded study, attribute its usage, replay it offline and distinguish a changed command from a mistake? |
| Phase 3 | What did the presentation make difficult to notice? What did habit or latency change? |
| Phase 4 | Did evidence change a belief and later behavior when the original cue was gone? |
| Phase 5 | Do different priorities change choices in the same world beyond ordinary variation? |

Keep beliefs and goals within a life, including faithful process recovery. Defer enjoyment forecasts, durable personal memory across visits and absence experiments to Campaign 3. Human calibration and population estimates belong later. No Qwen–Gemma run, local substitution, Terra comparison, paid baseline rerun, production changes or new scheduled job.

## Start from the reviewed branch

1. Fetch `origin/feature/player-simulator` in its owning worktree. Check status and ancestry. The reviewed simulator head is [ea4244db6](https://github.com/stevenrichter16/caves_of_ooo/commit/ea4244db603fd924713663098dc9882da03d83a3). The prior study ran against game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`. Record the full actual revisions. Use that game pin for the initial replication and matched comparisons. Keep any later game revision in a separate named cohort. Never reset unrelated work or move a running agent's checkout.
2. Read [AGENTS.md](../AGENTS.md), [handoff](../HANDOFF.md), [campaign map](README.md#four-campaigns), [Phase Ledger](Phase-Ledger.md), [architecture decisions](Architecture-Decisions.md), [Campaign 1.5 gate](Campaign-1.5-Player-Simulator-Implementation-Guide.md#g3-apply-the-review-gate-and-stop), [remaining control](Campaign-1.5-Findings.md#decision-for-independent-review), [Astra protocol](Astra-Subscription-Protocol.md) and [audit](Astra-Subscription-Audit.md). Reconcile new changes before implementing. Once activated, record Steven's new scope in current instructions and the handoff. Preserve the old closures, manifests and historical gate decisions verbatim.
3. Treat the remote code review as evidence about implementation. The independent visible review on the Mac remains unverified. For a fresh reviewer, supply only the unlabelled local pages first. Keep new notes outside the closed roots. Someone who knows the published results must disclose that exposure. The builder may do a separate informed check. Never relabel it blind. Read the [findings](Astra-Subscription-Findings.md) and [live account](Astra-Subscription-Live.md) after that independent pass where feasible.
4. Run the read-only checks below from `Tools/PlayerSimulator`. Use the recording Mac's existing environment and original evidence stores for historical verification. Where a path or revision check requires its original location, leave it there. Never create a replacement to obtain a pass.

```sh
sh Review/offline.sh
node Review/replay-ui.cjs
python3 -B -m unittest discover -s tests -p 'test_subscription*.py'
```

Only on the recording Mac with the original stores, use the [historical sequence](Astra-Subscription-Audit.md#reproduce-without-inference), one command at a time.

```sh
sh Review/offline.sh --recordings
python3 -I -B run_six.py verify
python3 -I -B run_subscription.py parity
python3 -I -B run_subscription.py status
python3 -I -B run_subscription.py verify
python3 -I -B run_subscription.py compare
python3 -I -B run_subscription.py report
```

Check 160 historical inputs, 34 fixed registrations, 199 spent attempts, four failed pilots, 195 successes, zero pending and collection closed. Reconcile the 592,532 known tokens, including 496,317 in live play. Missing failure usage stays unknown. The recorded ten minutes and 21 seconds of play do not predict a weekly allowance. Never reissue an old call.

**Gate.** Record a separate verdict for integrity, player ability and evidence about people. A missing store blocks the affected historical audit. A compromised archive, shared ownership conflict, unverified save isolation or leak stops dependent live work. Continue safe implementation and fixtures. Preserve the outstanding independent review as a limitation until actually performed. Starter A can resolve outstanding behavioral questions. Never mark the previous campaign retrospectively passed on account of new results.

## Preparation A · Give each study an identity and budget

Build under `Tools/PlayerSimulator`. Keep the existing command paths, local default, paid accounting, v1 validators, replay templates and evidence readable. Make the first new command dry-run by default. Suggested new names below are implementation targets. Document tested equivalents if you choose different names.

| Existing coupling to inspect | Required change and proof |
|---|---|
| [Plan](../subscription/plan.py), [attempt ledger](../subscription/runtime/budget.py), [life assignment](../sixway/design.py) | Define an immutable new plan with a unique ID, parent grant, schema, registered phases, role-specific calls, starts, time, disk and stop rules. Enumerate allowed operations before execution. Test 80, 81, 100 and cap plus one. The historical 80-step plan must still reject 81. |
| [Study root](../subscription/study.py), [Keychain attempt counter](../subscription/runtime/static.py), [control panel](../subscription/panel.py) | Give each new study its own owner-bound short root, counter, stop file and closure. Share a durable grant limit across all subprocesses and substudies. Show actual limits and spent, outstanding and remaining counts. Generating another ID, removing a directory or restarting cannot renew a grant. Keep the original Keychain registration separate from attempt counters. |
| [Connection](../subscription/network.py), [stream](../subscription/stream.py), [player contract](../player_sim/player.py) | Reuse validated sign-in, request checks and streaming. Register each new payload and schema by purpose. Preserve strict action-only validation on the baseline. Never turn the adapter into an arbitrary prompt, URL or proxy facility. |
| [Live loop](../sixway/play.py), [comparison](../subscription/analysis.py), [recount](../subscription/recount.py), [replay](../sixway/exhibit.py) | Generalize the new path beyond two lives. Preserve early exits, unmatched starts and branches. A new versioned viewer must show exactly what each player received, including transformed previous views and bounded state. Reconstruct old pages in memory with their original templates. Compare bytes and hashes without writing to closed stores or republishing them. |

Prefer explicit dependencies for the provider, storage root, clock, policy, roster and UI. Check import-time globals and the separate runtime namespaces. In the same process, open two synthetic studies successively, then verify both original study imports still point at their original roots. Test lock contention with a second owner, interrupted writes, duplicate IDs, lost counter, rotation, quota exhaustion, early termination, the last possible request and a restart after closure.

### First priority · Reuse Steven's saved connection without a Connect click

Make returning use the normal path. A new study needs a new attempt ledger. It should reuse the **same simulator registration on the same Mac**, with no browser login, account picker or Connect button when the account is unambiguous and its grant works. Keep authentication, study authorization, spending controls and usage telemetry separate.

The existing [Keychain wrapper](../subscription/keychain.py) has a simulator-specific service. [Session](../subscription/session.py) already loads a saved account, exposes its verified binding and can renew access. [Connection.prepare](../subscription/network.py) checks the catalog against the session generation. The old [connect handler](../subscription/panel.py) starts interactive OAuth, and the [old CLI](../subscription/cli.py) intentionally prevents reconnecting a started study. Leave those historical guards intact. Do not run the old connect, enroll, disconnect or live commands to start Campaign 2.

Implement this sequence in the **new** entry point.

1. **Default offline.** Help, dry-run, fixture tests, status, analysis and replay must never consult real credentials, open a browser or contact OpenAI. An explicit authorized live preflight may check the session and model catalog before gameplay. It sends zero inference requests. Reuse the existing signed executable and local environment when available to avoid needless Keychain access prompts. Never bypass macOS access controls.
2. **Select the saved account.** Under a shared account lock, read only this app's previously verified selection. Bootstrap from the closed study's read-only account label and binding if needed. Compare against the matching simulator Keychain entry, host identity, issued client and verified account subject. Keep active selection in protected app settings separate from studies. A real conflict or missing selection with several profiles requires Steven to choose. Never guess by email, first slot or remaining quota. No new host ID on a failed lookup. Check this before constructing a Session that might create one.
3. **Reuse and renew.** Validate the original account binding and permitted scopes, including `chatgpt.tokens.use.direct` and `resource.invoke`. On a valid token take the normal saved-session path. Near expiry use the app's supported refresh flow before reserving a generation. Serialize rotations across processes, reread under lock, preserve the issued registration, validate identity and scopes, atomically persist the replacement and verify it. Rediscover Astra after renewal. A lost rotation result stays uncertain and must never replay the old grant. A request already dispatched cannot be retried by reconnecting.
4. **Bind the new study.** Store only the local label and opaque binding in private study controls. Never copy tokens into a worktree, grant, evidence folder or agent prompt. Continue automatically on a matching account with still-valid controls. Accept a current, explicit owner confirmation of blocked credits and cap in the launch instruction when applicable. Do not ask for it twice or force OAuth to record it. If fresh spending confirmation alone is missing, ask only about that setting and continue offline work. A past checkbox or successful catalog call alone cannot confirm current controls.
5. **Recover narrowly.** Distinguish a locked Keychain, temporary service failure, unavailable model, quota exhaustion, account mismatch, revoked grant and missing consent. Do not clear healthy credentials on transient errors. Stop model work and report a precise category. Only ask for interactive reauthorization when actually required, using the original issued client and host when present. Keep an explicit sign-out/revoke control. Ending a study releases locks and closes its ledger without signing Steven out. Respect intentional disconnection. Never read credentials from the ChatGPT app, Codex, browser storage or an API key.
6. **Keep the stop control accessible.** Show the selected app profile locally, a visible stop command, the study ID and remaining assignments. A local status page may be available without forcing a browser to open. Distinguish who is signed in from which run Steven approved. No idle daemon or background token refresh after the approved work ends.

[OpenAI session lifecycle](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions) · [Error recovery](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery)

**Acceptance tests.** Extend [the current auth fixtures](../tests/test_subscription_auth.py) with a fake vault and stub transport. Start two distinct studies in fresh processes against the same simulated registration. Fail the test if interactive start, callback, browser, new registration, paid route or model generation is reached during preflight. Assert two catalog reads and zero exchanges for a valid session. In the near-expiry case require one successful refresh across both starts, stable binding and use of the replacement. Exercise concurrent refresh, crashed rotation, distinct accounts sharing an email, missing host, denied access, lost scope, terminal revocation, service outage and operator disconnect. Ensure previously closed ledgers and counters remain byte-identical. Use fake secrets to test redaction.

**Mac check.** After authorization and offline success, run the new preflight twice from separate processes using the same saved connection. Do not force expiry, revoke anything or create a second real grant to prove this. Report only reuse or renewal status, verified model availability, browser launches, zero inference attempts and any required owner action. If the recorded setup needs one interactive recovery, repeat the clean-process check afterward. Report what actually happened.

### Funding and usage

- Only use the simulator's registered **Caves of Ooo Player Simulator** connection on Steven's Mac. Confirm [plan permission](https://developers.openai.com/siwc/token-sharing-open-source/sign-in), the selected account and the visible `gpt-6.3-astra` slug through [model discovery](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference). Reuse the authorized identity if valid. If renewed consent is necessary use the documented local browser flow. Protect rotating credentials in macOS Keychain. Never inspect Codex credentials or ask for a token in chat.
- Verify current [transport restrictions](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) and [authorization terms](https://openai.com/policies/sign-in-with-chatgpt-terms/). Keep plan-only routing even with a dummy API key in the environment. Test that paid paths, paid input counting, shell profiles, proxy overrides, automatic retries and silent model changes are unreachable. Preserve code that rejects incompatible settings.
- Use the historical A1 settings that worked after the stream reader was fixed. One stateless user request, original image detail, low effort, default tier, strict schema, `store=false` and `stream=true`. Omit the rejected `prompt_cache_options` and old API output cap. No continuing thread, tools or extra context. Log requested, accepted, echoed and unknown fields separately. Treat cache behavior as provider controlled.
- Before the first inference confirm additional app credits are off and preserve a weekly simulator cap of **10% or less** where offered. Do not raise limits, buy credits or change account settings. If the app is absent before its first use, require verified credit blocking before the single pilot and recheck immediately afterward. Stop if paid use cannot be excluded. A user's confirmation must be labeled as such.
- Under [Settings → Usage → App limits](https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites) record the app-specific reading, unit, precision, reset window and timestamp before the pilot, after fixed work, between matched pairs and after final settlement. Use an authorized visible reading or Steven's values. Never scrape private account endpoints or save account screenshots. Mark unavailable readings unknown. Keep unrelated Codex usage out of attribution. Do not stop safe work merely because percentage resolution is poor.
- When the display measures percent of the app cap, convert only using the actual cap. For example, a rise from 20% to 25% of a 10% cap equals 0.5 percentage points of weekly allowance. Preserve the raw readings. An unchanged rounded reading is below resolution or delayed. A reset, cap change, unrelated use of the same app or unisolated setup work invalidates attribution. Report measured tokens per decision and minutes per life separately. Project hours only from repeatable, attributable live-only changes with a range and stated workload.
- Write and sync an attempt intent and advance a separate protected counter before sending. Count successes, failures, refusals, probes, interruptions and unknown outcomes. An unmatched intent is spent. Stop on ambiguity. Never infer zero tokens from missing usage or add reasoning tokens twice. No automatic retry, account switching, retry after reset or replacing a failed assignment.

### Safety and evidence

1. Acquire the existing locks in order, legacy, Campaign 1.5, six-way, then the original subscription study root. Use read-only descriptors for historical locks. Only then acquire the shared account, campaign and assignment locks. The original CLI uses the subscription root lock for catalog and disconnect. Cover preflight, renewal and dispatch with that lock as well. Test contention in both directions. Only one owned player may run at a time. Reprove two private bundle identities, clean save roots, mute, background operation and keyboard confinement using the alternating isolation check and cold restarts. Verify sibling state before and after. Never send desktop keys, capture the desktop, attach to a running game, use shared Unity services, close another session or change global settings. Use an isolated export and build-only instrumentation.
2. Keep at least **25 GiB free plus 2 GiB shutdown reserve** on each affected volume after forecast growth. Enforce **40 GiB peak** and **6 GiB retained** for the new study including builds, evidence, temporary files and optional environment. Sample before and during builds, requests, input and cleanup. Verify actual available space. Simulate disk capacity only in offline tests. Stop before a required artifact would be lost.
3. Deduplicate within the new study by content. Keep actual presented frames and links to private originals. No bulk video export. Retire only manifest-listed disposable artifacts created by this study after ownership, writer, symlink, intact verification, staged removal and replay checks. Preserve uncertain paths. Never clean earlier stores, the ten-hour evidence, existing builds, credentials, personal saves, other agents' files or originals needed for review.
4. Use a visible stop button and documented independent local stop command. Block new reservations, dispatches and game inputs on stop, account drift, quota, stale ownership, disk or time exhaustion. Retain in-flight ambiguity. Buffer to clean stream end and require exactly one valid completed result. Test partial text, late failure, duplicate terminal, metadata, refusal, changed model, malformed JSON, disallowed chord and timeout. No key on any failed validation. A valid pause or stop remains legitimate.
5. Journal a validated input before dispatch. Link selected action, physical press and release, pre-key sample, settlement and result. Append to recent history only on confirmed delivery. Never resend an uncertain key. Capture the last pre-key view for investigators only. Never refresh an in-flight choice, filter repetitions, fix direction, suppress a valid mistake or insert an action to help the player.

## Preparation B · Resolve timing and measurement gaps

### Dialogue means more than Enter

During offline preparation, analyze historical evidence and design the scripted checks. Run the new game controls only inside Starter A after isolation. Build a versioned annotation layer in the new root with read-only access to the originals. Leave prior reports, archives, evidence hashes and labels untouched. Review all eligible dialogue inputs, including stable ones. [The existing recount](../subscription/recount.py#L167) selects bare Enter only. In the pinned [dialogue handler](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/DialogueUI.cs#L223-L298), Enter, Space and assigned letters can complete the text while it is revealing, then select a response once it finishes. Check [the actual shortcut mapping](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/UI/MenuShortcutMap.cs). A visible letter can have a changing effect.

- Trace step n to its decision inputs, the final sample before key-down, physical events and result at batch n + 1. Record the actual input or chord, active context, reveal status, visible option, highlight, effective binding, target, consequence, sample gap, clock and evidence ID. Account for closed overlays, scroll windows, unavailable letters, offer inspection, navigation, cancellation and changed selection. Include only inputs supported by the bridge.
- Classify each as stable action and target, changed action, changed target, both changed, unavailable or uncertain. Distinguish a sampled display from the actual consumption state. Use separate host and Unity intervals. If needed, add passive build-only recording of consumption to the investigator channel and test that it cannot alter normal handling. Never reconstruct a missing old consumption measurement.
- Reconcile the reported **6/14 plan** and **3/5 API** dialogue Enter changes. Review [plan E17 C and E24 D](Astra-Subscription-Live.md#dialogue-timing-and-a-game-design-finding) and [API E42 C and E45 B](Six-Way-Live.md#dialogue-changed-the-meaning-of-enter) separately. Compare E14 with E21 and E15 with E23. Distinguish the stable plan E19 quest acceptance from API E44. Retain the Enter denominator. Report lettered shortcuts and other keys with their own denominators. The two historical image bands are screening aids. Require a visible reading and independently checked result.
- In isolated Tally-like copies, replay an identical key sequence before, near and after the observed reveal boundary. Choose offsets from measured game time, including one controlled extra confirmation. Pair deliberate finish, deliberate choice and withdrawal. Include letter, Space and Enter cases, the trade menu and an unrelated movement control. Seal operator intent before dispatch. A changed outcome with controlled timing establishes sensitivity. Only a contemporaneous declaration from that actor and a conflicting verified consequence establish an unintended action. Keep these trials out of spontaneous play.
- Build regression cases for unchanged pixels with new history, moving weather with unchanged controls, a changing command inside the same panel, a stale target, an absent pre-key frame and valid repeated inputs. Preserve the original decision even when the pre-key sample shows a mismatch. No intervention or extra look during inference.

### Baselines and scoring

Rebuild the seven fixed contexts with their recorded actions and [scoring rules](../sixway/score.py). Compare action validity, exact key, direction equivalence, compatibility, correct interpretation and executed outcome separately. Reproduce 29/29 matched choices and the one unpaired API failure where the recordings allow. Show how constant Down satisfies six of seven broad contexts. Reproduce the stricter fixture result for both prompt versions. Check southwest vs Down, east vs Right, the downward journey, empty Quests to Learn, Pause and aim cancellation. An alternate target may be intentional. Do not manufacture a harvesting outcome from a static choice.

Independently expand the [four previous cloud sequences](Six-Way-Live.md#delivered-input-record) and [two plan sequences](Astra-Subscription-Live.md#delivered-inputs). Verify the common first nine inputs and first divergence. Treat identical early keys as an empirical baseline. Strong guidance and shared opportunities can yield identical choices even among distinct profiles. Never reward random divergence. For repeated keys, inspect movement, dialogue, equipment, target and visible feedback before assigning a loop. Retain the chest interaction, flask versus waterskin comparison and changing Arc Bolt target as development examples. Keep recovery after failure distinct from knowing why something worked.

**Gate.** For the offline audit emit a stable/changed/unknown timing table, one replay of each observed category, a fixed-input confusion table and a negative-control comparison. Include missing and unscorable cases. Run the new analysis twice offline and compare deterministic output. Report live timing controls separately at the Phase 3 gate. Quarantine any cross-channel leak. No production UI change follows automatically.

## Starter A · One fresh grant, four matched lives

These numbers are prospective ceilings for the kickoff above. They have no connection to unused slots in an older study. Freeze the slots, selection procedure, scoring and control conditions before the first live operation. Bind the realized worlds and stimulus hashes as they become available, before exposing them to the model. Use one blocking process at a time. A request is one dispatched or durably reserved generation attempt, across every role. A game action and a request need not be one-to-one.

| Ordered block | Calculation | Maximum |
|---|---|---:|
| Block 0 · Compatibility | One harmless two-image action, keyboard disabled | 1 |
| Block 1 · Notice a change | 2 settings × 2 earlier cue states × 2 motion conditions × 2 samples × 2 tasks | 32 |
| Block 2 · Native crop recognition | 10 targets × 3 independent information conditions | 30 |
| Block 3 · Habit and timing | 3 contexts × 2 policies × 2 reporting modes × up to 3 calls | 36 |
| Block 4 · Longer attention comparison | 2 matched worlds × 2 policies × up to 100 decisions, one call per decision | 400 |
| **Total** | **99 setup and diagnostic attempts plus 400 live choices** | **499** |

- Apply the lowest of the approved grant, assigned roster, account allowance, timer and resource limits. No general reserve. Calls for extraction, interviews, scoring or recovery outside the table have zero allocation. One approved synthetic pilot, zero paid calls, zero paid counting calls, zero retries. Seal unsuccessful and unfilled slots. No pooling, topping up or substituting extra lives.
- Set a 12-hour elapsed ceiling from the first authorized live operation including account preflight, 4,200 seconds per life, 1,500 seconds per build and 90 seconds per model operation. Include waiting, restarts and setup after that point. Keep hard deadlines across processes. Before execution, register finite build, fixture launch, action, request-size, response-size, token-monitoring and shutdown limits. Include isolation, timing trials, stimulus capture, world preparation, snapshot checks and all diagnostic forks in this same manifest, clock and disk budget. Scripted controls use zero model calls. The 12 short controlled forks in Block 3 are separate from the four lives in Block 4. Leave any unfilled slot visible. Account for possible unknown token use. The plan transport lacks the previous server-side output cap. Never promise an exact prepaid token limit from local estimates.
- Implement the whole offline rehearsal before starting the live clock. Show a dry-run breakdown by stage with preconditions, stop controls, maximum calls, expected storage and ownership. Rehearse the 499 ceiling, rejected 500th attempt, skips, first failure, stop, interrupted cleanup and replay in fixtures. Protect any stricter owner limits. No full-size study or weekly scheduling from a successful pilot.
- Validate the new study authorization and run both saved-session checks. Use Block 0 on a harmless synthetic pair to verify the existing transport and a completed legal action without delivery. Stop on an incompatible setting. Recheck account binding, model, time, stop flags and capacity before operations without making Steven reconnect.
- Verify isolation before any real game collection. Prepare new stimuli and snapshots under the registered plan. Freeze their hashes, assignments, order and scoring before exposing the corresponding model. Do not send any historical private recording, unrelated screen or old answer to a provider. Only the registered new game-only views, bounded player-visible context and task schema may leave the Mac.
- Save every result, including poor responses, refusals and missing opportunities. A voluntary stop, death or normal early ending closes its assignment. A compromised input, unexpected billing route, malformed or incomplete stream, ambiguous delivery, missing receipt, unsupported model, account failure or infrastructure fault stops further live work for diagnosis. Do not let success on a later attempt overwrite an earlier failure.

## Phase 3 · Attention, legibility and habitual input

### 3.1 · Preserve a neutral player and prove matching

Start with the original E wording, `curious` with no added interest text, 1280 × 800, current-only first frame, chronological previous then current images afterward, and the last eight confirmed delivered actions. Use fresh stateless requests. Keep the action-only contract for silent play. No diagnostics, game source, hidden roll, seed, profile label, study name, path, clock, legal-action list, observer correction or scoring rule goes to the player. Never request hidden reasoning.

The investigator can inspect game state and arrange controlled starts in the isolated export. The observer sees presented views and delivered inputs, seals a reading, then joins the private evidence. A separate diagnostic question forks exactly the saved pre-choice input. Give it its own clock and sampling record. Discard its answer from the player's future. Remove metadata and treat screen text as game content.

Build a snapshot and restore test before calling two starts matched. A requested seed alone does not establish a shared world. Fork an owned checkpoint before the exposure. Use different disposable identities for each copy. Compare realized game revision, world, tick, zone, location, actor resources, inventory, stocks, NPCs, schedule, hazards, random state where accessible, modal state, prior controls, permitted history and raw initial frame. Verify an identical short scripted prefix on disposable siblings, then restore fresh copies. Stop a matched claim on divergence. Record an independently reproduced start as descriptive only. Never copy Steven's saves.

Record any inherited play or scripted positioning. If a restored start has no previous permitted history, start both arms with no earlier frame or actions. If using a shared prefix, reproduce each arm's own transformed history from that prefix. Never describe these as fresh opening choices. If a setup cannot be cloned, keep the unmatched assignment visible, finish other safe checks and report the missing contrast. Do not spend those slots on a replacement.

### 3.2 · Block 1 · Separate visual motion from a change of action

Use a fresh decision in each of two settings, such as an interaction-direction prompt and a newly available contextual action. Verify the actual control in the pinned game before registration. Hold the current frame, key history and public contract fixed within a setting. Cross two facts about the previous frame.

| Previous cue | Previous background | Expected recognition |
|---|---|---|
| Absent | Matched | The cue appeared |
| Absent | Ambient animation changed | The cue appeared despite motion |
| Present | Matched | The cue persisted |
| Present | Ambient animation changed | Only the surroundings changed |

Prove the differences with pixel regions, hashes, command checks and unchanged unrelated UI. Exclude unrelated log or target changes. Use genuine captured motion where possible. Label composites or substituted regions as controlled images. No claim about game behavior from a mock. If rain itself changes a control, it cannot be the motion-only condition.

For each of the eight cells collect two fresh, independent silent choices. Seal all 16, then collect 16 separate responses to the same neutral question about what changed in available actions. Blind graders to the expected condition where feasible. Score appeared, persisted, other, uncertain and unsupported change. Naming the current action alone leaves onset unknown. Compare exact targets and compatibility separately. The same action can be sensible in both histories.

**Decision rule for this small diagnostic.** Pre-register the following descriptive standard. Within each setting require at least three of four correct onset and three of four correct persistence judgments, including at least one correct in each motion condition for each cue state. Unknown counts as unresolved. Compare against constant onset and constant persistence. Show all cells. Failure to meet this threshold leaves recognition unresolved even if movement works. This threshold alone establishes neither human performance nor statistical reliability. Continue the safe Phase 3 comparisons and report the deficit. Do not credit beliefs or personality with explaining a perception failure.

### 3.3 · Block 2 · Identify the plant before reading its name

Use actual pinned rendering via [the art catalog](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Presentation/Rendering/FlatPixelOpeningArtCatalog.cs) and verify the final visible art in game. Do not assume all crops share a resolver or have visually distinct stages. Use Candy Carrot, Emberwheat, Marlroot and Pitchpod at two verified ages each, plus two ambiguous or unfamiliar controls. Vary adjacency, position and field mix. Keep native 1× scale. Record source and submitted dimensions. Unknown downstream resizing stays unknown.

For each target present three independent forks, before selection, with Focus and with Examine. Identify the same position neutrally. Do not name the candidate species in advance. Ask once for identity and stage, allowing “cannot tell.” Preserve the two answers separately. Distinguish missing render, absent text, unsupported stage, occlusion, misidentification and abstention. A printed name is aided recognition. No reuse of a named exposure as a first look. Show the species-by-response and stage-by-response tables by information condition with empty cells visible.

In separate scripted tests compare seed inventory, planted crop, later stage and harvested item. Check growth requirements, yield, appearance and practical uses. Record what is missing and what was shown. Use naturally occurring free-play exposures for spontaneous inspection. Include browsing versus danger in the coverage ledger. No unseen crop counts as ignored.

### 3.4 · Block 3 · Reconsidering versus committing to a sequence

Prepare three short controlled situations. Use a Tally-like reveal, a moving neighbor that leaves a different target under the interaction key, and a loan or inventory list whose selection changes after an action. For each situation run the four combinations of deliberation versus prior commitment and silent versus brief intention reporting. Use fresh copies. Balance order. Allow up to three calls and three physical actions per cell. Unused calls expire. These are controlled measurements outside the free-play baseline.

- Deliberation chooses one action from each new view. A habit may precommit up to three ordinary taps before the first key using a separately validated sequence schema. Cap every sequence, including a replan, at the number of action slots left. Permit a single tap or no sequence. Pause and stop are standalone. Always issue one key, confirm and settle, then evaluate the queue. Record the original commitment and distinguish model-selected habits from imposed stress sequences.
- After settlement, evaluate interruptions locally on the public view available to that policy. Do not call the model for the check or use a private pre-key sample. Freeze the change rule before testing, log when it fires, and use a remaining call to reconsider or end the cell. No investigator flag may cancel a queue. Keep safety stops separate. Test ordinary travel and deliberate repeats so expected movement does not automatically suppress habit.
- Match the silent control with a diagnostic that permits a short, optional pre-action intention or expected visible consequence in the same response. No rationale or running commentary. Render the declaration inaccessible to future turns. Record whether this changed the key and timing. Never infer silent intent from the other arm. Keep the live player schema unchanged.
- Score progress, interrupted queues, selection drift, intended commits, confirmed mismatches and ambiguous commits. Score recovery only over the zero to two remaining actions in each cell. Mark incomplete observation windows as censored. Reserve recovery within three and five later inputs for Block 4 or separately scripted controls with enough observations. Contrast cancel, deliberate lend, moving into a friendly, deliberate attack and an already moved NPC with Chat versus Pour. Preserve the fast intentional route. Check actual inventory ownership, water and target privately.

Exercise unmet cases with scripts or offline fixtures. For the two rites, record what the shelf and details actually reveal about target, area, cost and consequence, then compare with verified casts. One future diagnostic should collect uncoached expectations for Rite of Storm Anvil and Rite of Scalding Veil before purchase. Never seed spell effects into a persona.

### 3.5 · Block 4 · Do attention limits change what happens?

Use two distinct development worlds. In each, restore a common pre-opportunity checkpoint into separate identities. Give each arm up to **100 actual decisions**. Record recovery at three and five later delivered inputs when a failure is independently verifiable and the window exists. Censor shorter traces. In world 1 run full-frame then limited attention. Reverse order in world 2. Register both worlds before seeing responses. Use the same E prompt, action schema, start, timeouts, history policy and sampling settings within each pair. No habitual queue, active personality, persistent belief store, automatic extra look or narration in this contrast.

**Full frame.** Match the working subscription player exactly. Compare canonical payloads against the successful provider-controlled cache configuration. The historical API request is a reference for input construction.

**Limited attention.** Define a bounded, reproducible image transformation. Begin with one or two native-detail regions over a reduced-detail periphery, keeping the same canvas and key contract. Select regions with a versioned, causal pixel policy using contrast, proximity, visible change, prior familiarity and recent actions. Limit shifts, interruptions and deliberate looks. Avoid hard-coded test coordinates or priority for the desired answer. Log a heat map or boxes privately, with the policy seed and exact presented raster. These are modeled attention choices. No gaze claim. Reuse the precise earlier view as previously delivered. Never reconstruct it from the raw frame using the current focus.

**Test before rollout.** Turn the transformation off and require byte equality with the baseline. Change only pixels outside the permitted view after masking and require identical player inputs whenever the presented bytes and state are equal. Mutate private receipts, future frames, withheld names and outcomes. No request or policy decision may change. Test a quiet control, rain, a salient peripheral change, repeated travel, unreadable text and revisiting an identical image.

**Primary comparison.** Before sampling, pick one eligible opportunity per world with a specific observable consequence. Examples include reaching an intended interaction menu on the first direction request and inspecting a competing item while both are available. Define qualifying inputs and consequences, including legitimate alternatives. Measure whether the player reaches the registered consequence within five delivered decisions of the shared start. Report separate worlds and the paired differences. A player may ignore the opportunity. Show the full assigned table and distinguish demonstrated alternatives from evidence of a mistake.

**Secondary observations.** Compare raw cue availability, presented legibility, likely notice, first voluntary inspection, recovery, unproductive repeats, interruptions, changes of target and continuation after a detour. Keep productive repetition. For each apparent failure test perception, chosen priorities, timing, driver and world opportunity as competing explanations. Preserve new paths after divergence. Matching ends at the shared decision point. Later scenes may differ.

**Phase 3 gate and first stop.** Require the native-scale confusion tables, timed traces with intentional controls, a matched silent versus reporting comparison, habit on/off evidence, paired full versus limited attention, exact replay and the motion-control verdict. Show where agent controls diverged and identify at least one counterexample to the favored account. Four lives are a feasibility check. Stop live collection when Starter A ends. If a gate is partial or fails, retain it and deliver a focused follow-up plan. Do not tune against the same held-out scenes until a desired answer appears.

## Phase 4 · Beliefs that can be wrong and knowledge that can transfer

Implement and exercise the following with offline fixtures under the kickoff. Keep real Phase 4 collection in a separate prospective plan. Show the expected calls, builds, minutes and disk before seeking a new grant. Advance live evaluation only after checking the Phase 3 evidence.

### 4.1 · Evidence and revision

Build a bounded, per-life belief store. A candidate record needs a proposition in player terms, scope, confidence band, origin, first and latest supporting presented evidence, competing theory, contradiction, revision history and last use. Distinguish a genre prior, an on-screen statement, a prediction and an inference from observed results. Allow “unknown.” Begin with at most eight active propositions and retrieve up to three per decision. Make those settings configurable and test eviction.

Use a small, typed update from the exact permitted before/after views, confirmed action and earlier player state. Input may include visible statements and a false belief. Exclude investigator facts, evaluator judgments, names never seen, hypothetical probe answers and future events. Store short claims with evidence references, never hidden reasoning. Validate references, schema and length. Unsupported claims may persist only as explicitly speculative player hypotheses. The investigator cannot repair them. Keep an action-only selector. If a separate Astra update is used, preassign every call, count latency and cost, and keep it out of Starter A.

Require deterministic reconstruction from recorded updates and state hashes, including an interrupted update, contradictory evidence, a forgotten fact, confidence reduction and a failed prediction. Verify no influence from another life, save or funding route. With all state mechanisms off, restore the Phase 3 baseline. Test a delayed opportunity after more than eight inputs and after the original clue has left both views.

### 4.2 · Does the state change real choices?

Use this test in Phases 4 and 5. For a given public decision, freeze permitted history, pixels, resources, policy, model and sampling settings. Generate independent copies with ordinary state, only the target state withheld, or a comparable unrelated edit. Include unchanged repeats and shuffle order. Remove duplicate references to the target from the player state without altering the visible evidence. If the screen already supplies the answer, label that exposure.

Run the real action selector. Capture outgoing actions and their verified consequences where live. Test a second relevant setting and a third where the state should have no effect. Register the target action category in advance. Compare its frequency under the relevant edit, unrelated edit and unchanged variation. Report ties and uncertain outcomes. Credit an effect only if it exceeds observed repeat variation and unrelated change in the predicted direction in both relevant settings, with no comparable drift in the irrelevant control. With sparse evidence say inconclusive. A change in wording, candidate score or self-description alone earns no credit.

A compact diagnostic proposal for one state is three settings × three conditions × four independent samples = **36 choices** before any state-update or follow-up calls. Keep the resulting 36 rows clustered by their three origins. Distinguish a selected key on a frozen view from a dispatched key in a separately restored game.

### 4.3 · Required Caves comparisons

**The rabbit at Sill.** Start from [Wicket](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Docs/Verification/FirstTenHours/Wicket.md) and [curing tests](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs). Establish eligibility privately before interpreting an intact rabbit.

| Controlled branch | Verify privately |
|---|---|
| Deliver in time | Bid filled, reachable worker, eligible animal and real opportunity to spare |
| Keep the serving | Same open route and demand, actual visit and observed outcome |
| Promise only | Acceptance without delivery, continuing demand and visit result |
| Block access | Worker present, failed route and later round after the obstruction clears |
| Absent worker or no job | Separate missing worker from schedule removed. Keep the unresolved no-market case distinct |
| Miss the window or leave | What happened offscreen, what is knowable on return and the next opportunity |

Fork before delivery, match turns, visibility, route and randomness, and compare delivery with non-delivery. An absent worker cannot isolate the effect of delivery. Check Focus left open across the attempt, then reopened, next eligible visit, animal count and later goods. Compare identical visible histories under different private causes, then independently vary a single visible clue. The first must not change the player payload. The second may change interpretation and action. Preserve uncertainty. Propose subtle truthful feedback only where the player could know the cause.

**Rain.** Use [CropRain](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Gameplay/Farming/CropRain.cs), [Conjure Rain](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Scripts/Gameplay/Skills/Hydromancy_ConjureRain.cs) and [natural rain tests](https://github.com/stevenrichter16/caves_of_ooo/blob/e7eeaf9f8b47b130c1f19697be3c66efb5d3509d/Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs). Check eligible outdoor beds, bare ground where valid, covered or occupied plots, replanting, reload, dose windows, refresh versus stacking and empty casts. Measure whether observed exceptions narrow a broad theory. Record cases where using the spell never occurs to the player. Separate rain's mechanical effects from its visual motion.

**Transfer.** Verify a rule in the actual build, such as tonic splash, wet targets and electricity, or fish used for food. Fork before learning. Give one copy real evidence and the other a matched neutral experience. Match supplies at the later test. Offer a new use with a distractor, an exception where use could hurt an ally and a situation where the rule is irrelevant. Never suggest the solution. Score voluntary reuse, correct restraint, testing a theory, unsupported generalization and missed opportunity. Equal success may indicate prior knowledge. A non-use only supports understanding when the player had an opportunity and evidence distinguishes restraint from indifference.

**Gate.** Check every rabbit branch, using fixtures where necessary. Require a verified live causal contrast, a later opportunity and non-use control, the state comparison and repeated leakage checks. A failed transfer is a legitimate finding. A fixture alone cannot close a live gate.

## Phase 5 · Players with different priorities and unfinished plans

### 5.1 · Make profiles testable

Use the [canonical trait table](Caves-of-Ooo-Player-Simulator-Agent-Prompt.md#phase-5--give-players-different-priorities-histories-and-unrealized-intentions). Implement an unprofiled baseline plus Explorer, Optimizer, Casual story player and Experimenter. Start with one active trait at a time. Make the rest visibly inactive until wired. Names and evaluator predictions stay on the investigator side. A player may receive broad dispositions and fallible prior experience. Never supply a game-specific solution, quest, build, class, route, key or reward.

Represent a small set of perceived options and at most two active goals, with provenance, current need, tentative expectation, confidence, effort, risk and reasons to postpone or abandon. Do not fabricate candidates the player never saw. Track attention, familiarity, loss tolerance, reading patience, persistence, attachment, efficiency and desire to experiment separately. Preserve the ability to ignore a promising action, choose a familiar solution or stop. Keep decision and state calls separate, bounded and auditable.

Pre-register one prediction and an unrelated control per active trait. For example, vary reading patience before an optional long offer. Check revisits, price recognition and resulting choice against an unrelated short movement decision. Swap only that trait, apply the Phase 4 state test and look for counterexamples. If the same choices recur, inspect exposure and evidence before revising the model. Never force varied openings or choose a key to make a profile look distinctive.

### 5.2 · Caves opportunities

- In each shared world, offer competing opportunities without naming them. A danger, an NPC seeking help, a field, fishing, trade and unexplored terrain can compete. Record discovery, inspection, pursuit, delay, rejection and voluntary return. Compare with a matched branch where the attractive alternative is absent. Track opportunity costs and legitimate changes of plan.
- Verify the available choices for a catch. Can it be kept, eaten, cooked, sold or supplied? Include an ordinary livelihood without combat. Test whether produce can restore a lost combat capability. Verify actual prices, quantities, stock, time, hazards, relationships and resource costs privately. A profitable action may have displaced a preferred one.
- From a disposable pre-menu copy ask “What would you like to do next?” without suggestions. Never deliver its answer to the original player. Label found, possible but missed, misunderstood, attempted without acknowledgment, impossible but reasonable, unexpected combination or unresolved. Check feasibility separately. Count distinct origins. Protect counterexamples such as a lore skipper, collector, combat avoider, risk taker or player who wants clear guidance.
- Compare the common nine-key opening descriptively where a natural opening exists. Prefer a later fork with genuinely competing affordances for the main test. Report the first divergence, the sustained pursuit that followed and the opportunity sacrificed. A different first key alone is insufficient.

**Gate.** Compare five conditions in two verified shared worlds with repeated fresh contexts, balanced order and an unprofiled reference. At two repetitions per condition this is 20 starts. At 100 choices each that is at most 2,000 selector requests before state updates, probes or diagnostics. This is sizing for a later proposal only. At least one controlled single-trait swap must change actual selections beyond ordinary variation, with an unrelated control. Mark decorative traits inactive. Report similar free play honestly. Stop at independent review after Phase 5. No Phase 5 live work is included in Starter A.

## Validation, artifacts and stopping

### Before every block

Freeze the hypothesis, revision, roster, allowed input channels, eligibility, scoring version, first opportunity, endpoints, matching rules, cutoffs, role budgets and exclusions. Reserve unseen worlds and one separate interaction family before tuning. A case used to tune becomes development evidence. Track requested and realized game seeds, policy randomness and provider settings independently. Do not claim reproducible provider sampling from the runner seed.

Keep a coverage matrix for all canonical cases, with exercised, missing, inaccessible, blocked and pending entries. A gate is the minimum evidence for a phase. Name the missing evidence when a gate remains open. Continue independent offline construction under the kickoff. Never skip a live prerequisite or treat an inconclusive measurement as a reason to spend additional calls.

### Verification to ship

Document and test real equivalents of the following proposed commands. Make offline verification reject writes to evidence, network connections, child launches, credential access and silent fallback. Dry-run should print only redacted effective settings, operation totals, reserve requirements, approved outputs and stop conditions.

```sh
python3 -I -B run_campaign2.py doctor --offline
python3 -I -B run_campaign2.py plan --study starter-a --dry-run
python3 -I -B run_campaign2.py rehearse --fixture synthetic --offline
python3 -I -B run_campaign2.py verify --study starter-a --offline
python3 -I -B run_campaign2.py report --study starter-a --offline
```

Rehearsal may create disposable test fixtures in an isolated temporary directory. Historical audit and verification are strictly read-only. A report writer uses an explicit new output location and immutable seals. Document separate owner-only operations for authentication preflight, enrollment, scripted isolation, inference, live game, stop and disconnect. Require explicit opt-ins for actual game launch and model dispatch. Ordinary help and tests must remain safe.

- Run the existing test suite and README checks plus new campaign-specific unit, negative, integration and end-to-end synthetic tests. Record exact dependencies and skips. For synthetic Linux fixtures supply a temporary home with a Library directory, the required repository assets and injected free-space readings. Never substitute fake free space in a real run.
- A clean offline process must rebuild every canonical request, state version, action, delivery and report from retained evidence without inference. Tamper one frame, action order, crop mask, history, selected profile, queue, state reference, usage entry and press receipt separately. Each relevant verifier must fail. Missing private files are unavailable evidence.
- In a second calculation read source journals and game receipts independently. Reconcile assignments, intents, failures, known tokens and unknown usage, selected versus delivered inputs, pause, stop and nondelivery, median and nearest-rank p90. Separate inference, total decision time, capture-to-key, pre-key gap and settlement using the correct clocks.
- Provide unlabelled local playback first. Seal observations before joining investigator truth. Show the exact ordered player inputs, raw and presented views, last pre-key image and result on the private review page. Test step 1, 80, 81, 100, early termination, alternate assignments and no access past the actual last step. Keep public commits to code, synthetic fixtures, sanitized aggregates and evidence references.

### What to deliver to Steven

At each meaningful checkpoint update the campaign ledger, architecture decisions, README and handoff. Commit and push only tested simulator changes to `feature/player-simulator`. Record the remote commit actually verified. No force-pushing, merging to main or publishing private material.

Lead with at most three decisions. For each, show a specific Caves moment, what was visible, the action, actual consequence, competing interpretation, smallest disconfirming test and a behavior worth preserving. Link the private replay by local assignment and step. Give a no-change option for game recommendations.

Report all assigned starts, opportunities, outcomes, missing data, exclusions, ordinary variation and early endings. Separate availability, exposure, notice, prediction, attempt, result, understanding, transfer and further curiosity. Label observations, expressions, inferences, verified outcomes, contradictions and unknowns. Repeats and forks remain linked to their parent. Mark zero denominators not evaluable.

End with engineering status, demonstrated player behavior and human validity separately. Use passed, partial, blocked or failed for each gate. Include exact commands, checks that failed, storage before/peak/retained, attempted and successful requests by purpose, measured allowance or unknown, any manual sign-in required and why, the verified stop state and one next action. Leave the reviewer a perceptual mistake, a transfer opportunity, a trait swap, simple baselines and unrelated controls as they become available.

**Stop at the authorized boundary.** Starter A is the only live collection in this kickoff. Report the smallest informative next block with an explicit attempt breakdown. No additional life, model, quota extension, background schedule or subsequent campaign is implied by a passing result.
