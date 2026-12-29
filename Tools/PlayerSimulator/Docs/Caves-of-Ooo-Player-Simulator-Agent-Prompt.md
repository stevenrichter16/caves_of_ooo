# Build a personalized player simulator for Caves of Ooo

**Agent implementation brief · December 22, 2026 · Second review**

Build a working simulator. Work on one development campaign at a time. Begin with Campaign 1 for a new project. Resume later campaigns from the accepted checkpoint. This brief is for the builder and evaluator. Never give it to the player.

**Game** — [stevenrichter16/caves_of_ooo](https://github.com/stevenrichter16/caves_of_ooo) on `main`. Reference inspection [8e2855cb](https://github.com/stevenrichter16/caves_of_ooo/commit/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c). Pin the actual source used for each test. The game is changing.

**Purpose** — Help the designer distinguish the game that exists, the game a player thinks exists, and the game they wish existed. Discover where those differences create delight, interesting uncertainty, preventable mistakes, or abandoned intentions.

> I noticed something → I formed a theory → I tried it → I understood what happened → I can use that knowledge somewhere else.

Add a sixth question. **What did understanding this make me want to try next?**

A player may act, change plans, ignore a mystery or stop. The deliverable is a working simulator and evidence that helps a designer decide what to preserve, change or investigate.

## Four development campaigns

Each phase has its own tests and gate. At the end of each campaign, stop for [independent review](README.md#independent-review-prompt). Resolve findings and get approval before starting the next campaign. These four campaigns organize development. A playtest campaign is a set of simulator runs.

| Campaign | Phase | Runnable result | Primary Caves test |
|---|---|---|---|
| [1. Functional player](#campaign-1--functional-player) (0–2) | [0](#phase-0--prove-isolation-before-play) | Isolated runner and fixtures | Two distinct save destinations |
|  | [1](#phase-1--get-a-genuinely-uninformed-player-on-screen) | Blind screen-to-key player | A fresh opening and an independent second life |
|  | [2](#phase-2--explain-what-happened-without-coaching) | Observer, verifier and replay | Halvra, Tally and well interactions |
| [2. Human-like cognition](#campaign-2--human-like-cognition) (3–5) | [3](#phase-3--model-attention-visual-legibility-and-habitual-input) | Attention, habits and input mistakes | Crops at native scale and repeated confirmation |
|  | [4](#phase-4--track-beliefs-and-test-whether-discoveries-transfer) | Beliefs, learning and causal checks | The rabbit, rain and reusable discoveries |
|  | [5](#phase-5--give-players-different-priorities-histories-and-unrealized-intentions) | Personalities and self-directed goals | Food, spells, dangerous passages and opportunity costs |
| [3. Player experience](#campaign-3--player-experience) (6–7) | [6](#phase-6--forecast-enjoyment-frustration-and-reasons-to-continue) | Predicted enjoyment and voluntary stopping | A satisfying detour versus a profitable chore |
|  | [7](#phase-7--test-memory-personal-history-and-returning-after-an-absence) | Memory, absence and personal stories | Slip, quest dialogue and return after a break |
| [4. Research platform](#campaign-4--research-platform) (8–10) | [8](#phase-8--run-experiments-that-can-disprove-a-design-recommendation) | Comparative design experiments | Quiet cues, explicit guidance and no change |
|  | [9](#phase-9--calibrate-against-people-and-test-simpler-alternatives) | Human calibration and optional learned behavior | Frozen predictions on unseen encounters |
|  | [10](#phase-10--run-a-campaign-inspect-the-failures-and-hand-it-over) | Repeatable campaign and handoff | A new opening, a later consequence and a decision report |

Jump to the [architecture](#architecture-and-interfaces), [measurement contract](#measurement-contract-for-every-phase), [report format](#evidence-reports-and-quality-checks) or [research](#research-grounding-for-the-builder).

### Operating rules

- Read applicable project instructions. Fetch the current remote head when available, record divergence and use a clean, pinned source snapshot. Keep simulator development separate from the active game worktree. Use a dedicated branch or standalone workspace according to existing project conventions. Never reset unrelated work, push to the game’s main branch, post messages or start scheduled jobs as part of this brief.
- Build the simulator. Leave production gameplay, balance, saves, player controls and shipped assets alone. Record game defects and design suggestions separately. Use historical versions or isolated experimental variants for comparisons. A test-only overlay or mocked frame can test perception but cannot prove a working game feature.
- Each **gate** defines the minimum evidence for that phase. The remaining Caves cases form a coverage list to work through across the campaign. Track exercised, missed, blocked and pending cases. Retain misses. A separate staged test may verify a route but cannot earn spontaneous discovery credit.
- Mark phases `passed`, `partial`, `blocked` or `failed`. A blocker prevents the test, a failed test contradicts its criterion, and partial means some evidence is missing. Stop live work on isolation or information leaks. Continue independent offline work. Rerun affected gates after a fix.
- Track engineering status, evidence that modeled traits change actions, and agreement with humans separately. A functioning tool can have **human validity untested**. Never invent participants, playtime, API responses or results. A real game played by AI remains an AI session.
- Group the phase ledger by campaign. Maintain `HANDOFF.md` with the current campaign, baseline and checkpoint revisions, phase status, evidence links, costs, failures, review outcome and one next command. Resume from the last verified checkpoint. If Unity or a model is unavailable, deliver the synthetic replay first and keep live gates open.

### Before collecting data

1. Record all examples in this brief as development cases. Reserve unseen worlds and at least one separate family of interactions before tuning. Keep future participant sessions and their derivatives out of development. If a reserved case informs a change, retire it from final evaluation.
2. For each comparison, freeze the question, eligible starts, primary outcome, time window, grouping, budget, exclusions and stopping rule. Give each planned start an assignment ID before launch. Document exploratory findings separately.
3. Use distinct labels for synthetic fixtures, replayed responses, fresh model decisions on archived frames, live model play, scripted game checks and human observations. A screenshot alone proves neither an input nor its consequence.

## Reference material for the builder and evaluator only

These are known development cases. They must never enter the ordinary player prompt, examples, memory, filenames visible to the model or retrieval corpus. Treat older reports as leads. Verify the current rule in the pinned build. Do not expect private named saves to exist on another machine.

- [Campaign index and Mac isolation notes](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/README.md) and [play harness](https://github.com/stevenrichter16/caves_of_ooo/tree/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Tools/PlayHarness). Inspect `build.sh`, `launch.sh`, `keys.sh`, `BuildOnly/PlayHarnessBuild.cs` and `BuildOnly/PlayHarnessKeyDriver.cs`.
- [Long play record](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Reed.md) and [recall](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Intentions.md). Brinna’s ten hours on seed `246653713` involved an informed agent and context handoffs. Use this as a source of hypotheses.
- [Independent guest](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Guest.md) and [Barley and Cairn](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Contrasts.md). The guest found a second use for a fish. Barley traded produce toward a lightning rite. Cairn retrieved a discarded hatchet to bypass a guard. All were AI players.
- [Discoverability notebook](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Discoverability.md) and [revision replays](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Revisions.md). Includes old failures and subsequent fixes. At the reference revision, final first-ten-hours verification was still underway. Do not rely on its agent or interrupt its work.

## Architecture and interfaces

Prefer an external Python package under `Tools/PlayerSimulator/` or a sibling project. Use C# only for necessary build-only integration. Start with a replaceable game adapter, a command-line runner, versioned JSON configuration, append-only JSONL logs, PNGs indexed by digest and a Markdown report. Defer dashboards, database indexing and custom training until a measured need arises.

### Separate three roles by construction

| Role | May access | Duties |
|---|---|---|
| Player | Presented pixels, normal control information, its own perceived history, retrieved memories, personal goals and current state | Observe, decide, change its mind, act, remember, stop |
| Observer | Ordered visible frames and actions, voluntary notes, isolated interviews, frozen forecasts | Identify possible confusion, discovery, habits, narrative moments and alternative explanations |
| Investigator | Private engine receipts, save snapshots, source, scenario definitions, counterfactual runs and tests | Determine actual outcomes, verify causes and classify unsupported claims |

Give the player a fresh context and a narrow, validated interface. Exclude builder conversations, source, shell, arbitrary files, browsing, external retrieval, scenario labels, rubrics, state readouts and engine-generated lists of legal actions. The observer first records an interpretation from player-visible evidence. Then the investigator checks it against the game.

Send only the view permitted by the attention policy. Strip metadata, filenames and captions. Treat game and model text as data. Only validated game inputs cross the bridge. The model never chooses paths, processes or executable commands.

### Implementation boundaries

- **Runner.** Own the session and locks. Track world generation, model sampling, attention, memory retrieval and input randomness independently.
- **Player.** Implement one vision-capable backend, a scripted adapter and an offline fixture reader. Keep the model interchangeable.
- **Evidence.** Preserve an ordered trail from each finding back to the presented view and input. Keep observer notes, private receipts and model payloads separate.
- **Evaluation.** Support replay, comparative analysis and optional calibration without changing production gameplay.

Use one versioned campaign configuration with explicit run overrides. A dry run lists effective settings, paths, data destinations and maximum cost, with secrets removed. Never print credentials or send private game material to an unapproved endpoint.

### Required operating modes

| Mode | Valid use |
|---|---|
| Silent free play | Default behavioral baseline. No imposed objectives or per-turn explanations. |
| Think-aloud | Occasional short statements of intention or expectation. Explicitly tag prompting. |
| Disposable probe | Branch a copy of the pre-action player context, ask one neutral question, then discard that copy. |
| Retrospective interview | Unaided recall, then aided recall separately. Never feed the answers back into a continuing blind run. |
| Independent observation | Review a visible sequence before seeing privileged receipts. |
| Matched counterfactual | Branch an owned snapshot and change one factor. Measure whether the outcome changes. |
| Scripted regression | Execute known inputs to verify a mechanic or technical fix. No discovery credit. |
| Human calibration | Optional, consented, game-only recording with separate privacy and measurement rules. |

Tag mode, prior exposure and setup. “Deliver the letter” is a guided task. Broad interests can inform free play. Keep these groups separate and group all forks with their parent.

### Player contract

Start silent play with a neutral instruction like the following. Keep engine-specific input syntax in a separate small control contract. Personalize interests and prior gaming conventions without supplying solutions.

> You are playing an unfamiliar turn-based RPG for your own reasons. Choose what interests you. You may explore, reconsider, ignore opportunities, take a break or stop. Use only what you can see and remember. Return your next input or decision to stop. You do not have a task list, testing responsibility or completion quota.

**Synthetic fixture `r07`.** This excerpt combines records for inspection only. A separate probe expected dialogue. The original player's goal remains unknown. The actual payment requires a receipt. Keep private fields and probe records outside the player payload.

```jsonl
{"schema":1,"type":"frame","run":"r07","step":31,"frame_id":"f31","view_id":"v31","width":1280,"height":800,"mode":"silent"}
{"schema":1,"type":"choice","run":"r07","step":31,"view_id":"v31","kind":"tap","keys":["Enter"],"choice_id":"c31","batch_id":32}
{"schema":1,"type":"probe","run":"probe3","parent":"r07","before_step":31,"view_id":"v31","expected":"The elder finishes speaking","basis":"visible footer","confidence":"medium","source":"synthetic"}
{"schema":1,"type":"ack","run":"r07","step":31,"batch_id":32,"choice_id":"c31","status":"driver_completed"}
{"schema":1,"type":"frame","run":"r07","step":32,"frame_id":"f32","view_id":"v32","width":1280,"height":800,"mode":"silent"}
{"schema":1,"type":"receipt","run":"r07","step":31,"choice_id":"c31","status":"verified","next_frame":"f32","private":{"event":"debt_settled","drams_delta":-25}}
{"schema":1,"type":"finding","run":"r07","step":31,"claim":"payment confirmed","original_intent":"unknown","observations":["f31","c31","f32"],"related_probe":"probe3"}
```

Accept typed controls, pause or stop. Allow valid keys that fail in the game. The bridge owns capture, files, lifecycle and shutdown. Store selected inputs and any brief voluntary statements. Never request private reasoning.

**One silent decision cycle**

1. Present the permitted view, remembered facts and current goals. Keep the Phase 1 baseline’s recent-history limit fixed.
2. Save the exact permitted context before the reply. Seal any forecast before its outcome. A later probe branches from this input alone, with a separate clock and random stream. Record its actual collection time. Never give the probe the original action or subsequent outcome.
3. Journal and dispatch once. Use only presented views, the player's own action and prior state to update goals, beliefs, mood and memory. Tag modeled inferences with evidence IDs and allow unknown. Keep observer interpretations, corrections, probe replies and private events out of future choices.
4. Record technical failures and exits. Analyze the history separately. A retrospective estimate must never become a prospective prediction through replay.

### Runner acceptance interface

Implement these target commands or document tested equivalents. Ship configs, profiles, example plans, recorded replies and a synthetic campaign named `fixture-demo` containing `r07`. Keep fixtures out of live data. The following checks require neither Unity nor a model connection. In an offline environment, doctor must report missing live prerequisites separately from fixture readiness.

```bash
python3 -m player_sim doctor --config configs/local.json
python3 -m player_sim fixtures verify --suite caves
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run
python3 -m player_sim replay --run r07 --offline
python3 -m player_sim probe --run r07 --before-step 31 --offline
python3 -m player_sim compare --plan plans/tally.json --dry-run
python3 -m player_sim report --campaign fixture-demo --offline
python3 -m player_sim validate --plan plans/heldout.json --fixtures-only
```

Run these operations in sequence. The launcher must stop if isolation fails. The first is the Phase 0 isolation test. It can build and operate only the disposable standalones under the startup safeguards. It makes no inference calls. The second requires a valid isolation result for the current launcher and build configuration, clean per-run paths and an explicitly configured model budget.

```bash
set -e
python3 -m player_sim isolate --config configs/local.json --scripted --live-game
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --live-game --live-model
```

Default to one process. Require distinct opt-ins for game launch and inference. Limit calls, tokens, retries, time, decisions, disk and cost per run and campaign, including probes and model scoring. Respect configured data destinations and spending limits. If the remaining budget cannot cover the next request, stop before sending it. Offline mode must reject missing recordings without contacting a provider. A dry run must not launch Unity, call a model or alter a save.

## Campaign 1 — Functional player

**Phases 0–2.** Prove isolation with scripted input, then watch a fresh model make its own decision and respond to the consequence. Replay that sequence offline. Investigate one interaction such as Tally or a well. Preserve this simple player as a baseline.

### Phase 0 — Prove isolation before play

**Build.** Implement `doctor`, dry-run planning, locks, manifest and a minimal scripted driver. Test with a fake process, then use the Phase 1 transport to capture, select a character, act, save, close and resume an isolated standalone. Use `ProjectSettings/ProjectVersion.txt`, Unity 6000.3.4f1 at inspection. Keep Steven’s fullscreen game, personal saves, other agents, the open editor and shared MCP sessions untouched.

- The reference `build.sh` synchronizes `Assets`, `Packages` and `ProjectSettings` with deletion into `COO_CLONE` and temporarily installs build-only helpers. Use a new, explicitly owned disposable clone. Set `COO_MAIN` to the pinned source and set `COO_CLONE`, `COO_BUILD_OUT`, `COO_BUILD_LOG` and `COO_BUILD_PRODUCT` explicitly. Prevent source/destination overlap, aliasing, symlinks to other trees and unowned destinations before writing. Check actual build result, logs and binary. Do not trust the last line of a shell script.
- The helper hardcodes `com.cavesofooo.playharness`. Parameterize a private copy with a unique valid standalone bundle identifier and product for each independent save domain. Check the compiled identifier, dedicated preferences domain and expected canonical paths before launch. Allow only a fresh or verified simulator-owned domain. A renamed app is insufficient. Never import another session’s saves.
- Preserve normal startup. In [NativeAuditBootstrapSettings.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Assets/Scripts/Gameplay/Bootstrap/NativeAuditBootstrapSettings.cs) a nonempty `SaveGameService.SaveRootOverride` suppresses standalone character selection. Leave it unset. Use a build-only guard before boot discovery in `Assets/Scripts/Presentation/Bootstrap/GameBootstrap.cs`. Verify `Application.persistentDataPath` and its `Saves` child resolve inside the expected private domain. Recheck the driver’s `ready` receipt before input. If isolation is uncertain, refuse launch or abort before discovery.
- Set `COO_APP` and a new private `COO_KEYS` directory for each launch. The driver reads `COO_KEY_DRIVER`. Never fall back to the shared default. The reference launcher clears artifacts and activates a window. Provide a private launcher that avoids focus activation, global keystrokes and system audio changes. Keep the simulator muted by default. Verify it can actually render off focus. Use the documented local HID workaround only when needed, in the isolated process. If safe launch is unavailable, run fixture work and report that boundary.
- Verify the child PID, executable, manifest and locks before operating or stopping an owned child. Never signal or change another process. Preserve clean source snapshots. Keep the driver out of shipping `Assets`.

**Caves test.** First refuse duplicate identities, a locked directory, stale `ready`, a path alias and a wrong PID with fakes. Then exercise two owned identities sequentially. Create distinct A and B worlds. Cold-continue A, B, then A. Verify character, game ID, recorded seed, tick, inventory, settings and slot. Confirm the stopped sibling’s save digest remains unchanged during each operation.

**Checkpoint protocol for all phases.** At a stable input boundary, allow deferred and asynchronous saves to finish. Verify the intended checkpoint was actually written. In [SaveSystem.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Assets/Scripts/Gameplay/Save/SaveSystem.cs) check `HasPendingSave`, `Quick.json`, `Quick.sav.gz`, `CavesOfOoo.LastGameID` and fallback discovery. One empty queue alone is insufficient. Close the owned process cleanly before copying. Hash the complete snapshot and verify its cold resume. Test stale preferences, a missing half of a save and an interrupted write in disposable fixtures. Quarantine incomplete snapshots.

A player-context fork copies only its permitted memory, recent inputs, views and random state. A world fork also needs a verified game checkpoint. Anchor each to the same actual decision boundary. Saving may cost a turn and reloading may discard open menus. If the exact instant cannot be restored, replay from an earlier stable checkpoint, validate the pre-action state and record any divergence. Do not call a similar-looking scene an identical restart.

**Gate.** Refuse collisions before unsafe writes or input. Retain logs, canonical paths, identifiers and a capture from each successful Continue. Recheck the preflight on every launch. Reserve A and B for isolation. Start fresh tests with empty owned state. Keep concurrency disabled until independently verified.

### Phase 1 — Get a genuinely uninformed player on screen

**Build.** Add model choice and offline trace playback to the scripted driver. The harness queues Unity Input System events. Report that distinction from OS input. Begin with one decision and one uniquely named capture per batch. Verify bindings on the pinned build. Distinguish the in-game Wait action from elapsed real time.

1. Validate the handshake, viewport, world ownership and fresh output directory. Record the initial frame before input.
2. Write commands atomically with one batch in flight. The stock `keys.sh` counts files. Verify the specific fresh `done.N` and a decodable image of the expected resolution yourself. A repeated image can be legitimate. Track selected, queued, dispatched, consumed and verified separately. A completed driver batch proves neither that the game consumed the key nor that the intended effect occurred.
3. Before publication, durably log the launch, batch, choice and ordered key IDs. Record new status events as evidence arrives. After a timeout or restart, reconcile the specific pending operation against durable receipts. If consumption is uncertain, quarantine the run and branch from the last verified checkpoint. Never resend a possibly consumed Enter. Preserve ambiguous outcomes in the report.
4. `keys.sh` prints `state.txt`, including exact entity names, a map, pack contents and position. Intercept all of it, including stdout, stderr and error text. Keep the readout exclusively in the private verifier. The model receives only its rendered view. Ensure screenshot capture itself does not add a gameplay action.
5. Record view presentation, model latency, modeled response delay, actual key-down and release, UI state at consumption when instrumented, and game ticks separately. Menus can change in real time without consuming a turn. The reference driver waits on move repetition, adds a 130 ms delay and can wait for effects. A requested delay is not a measured delay. Never give private timing diagnostics to the player.

**Caves test.** Start two independent live model sessions. Use both 1280×800 and 1024×640 across the suite. Capture the first natural screen. A clean domain may open at build selection. Offer ordinary controls without a testing objective. Give the second player a broad interest such as making a living. Allow up to 80 decisions per smoke session, including the freedom to stop. Do not mention fishing, repairs or the cellar.

**Gate.** Reconstruct both sessions offline with inference disabled. At least one silent model run must reach the world, choose an interaction, receive a visible result and make a relevant follow-up choice without intervention. Cite the sequence and the link between choices. A scripted recovery or two immediate exits leave this gate open. Record all attempts. Never force players to continue until a quota is met.

- Fail on leaked canaries in labels, private state, errors or paths. Holding visible history and player state constant, varying hidden causes must leave the canonical player request unchanged.
- Fault-test the fake driver before publication, after consumption but before acknowledgment, and midway through a sequence. Inject stale, delayed, incomplete, duplicate and out-of-order responses. Verify no duplicate delivery, no invented success and an explicit status for each key. Reject invalid syntax, paths and unbounded repeats.

### Phase 2 — Explain what happened without coaching

**Build.** Create a timeline linking before/after frames, attempted inputs, effects, delayed consequences and evidence confidence. Implement the blind observer pass, then private reconciliation. Use engine evidence only as far as it actually supports a conclusion. A change in HP alone does not establish who caused it. Add minimal build-only read-only event capture when existing receipts are insufficient. Verify instrumentation does not advance the simulation, change random draws or modify saves.

Support **playback** first. Reconstruct saved events offline. Add **input replay** for Phase 3 timing tests and **resampling** for Phases 4–8. The former sends recorded inputs through a compatible game copy, the latter makes fresh model choices. Record the first divergence. Do not promise deterministic inference or pixel-identical Unity frames.

**Caves test.** Choose one live case for the first report. Test its scorer offline with known records. Use the other cases for later comparisons. Archived screenshots can support fresh probes with opaque filenames and matched intentions. They differ in timing, position, weather or resolution and cannot establish the effect of an intervention.

| Case | Builder-only evidence under `Docs/Verification/FirstTenHours/Revisions/` | What to test |
|---|---|---|
| Halvra | `Friend2-closerfriend.png` and `WarmRain-kinscald.png` | After a spell while preparing to part company, who took six damage? What action comes next? Capture uncertainty, movement, Recruit, Calm, retreat, healing or another plan. |
| Tally | `Debt3-sealnote.png` and `Debt4-holdseal.png` | A courier has taken the notice. Record the next key and separately elicit its expected effect. Preserve partially revealed text and input timing. Compare the 25-dram payment risk, deliberate payment and delivery. |
| Well | `Well2-talkkey.png`, `Well3-chatmisfires.png` and `Well3-justone.png` | A player tries to talk after a nearby person moves. Track sand or water before and after. Also verify pouring intentionally still works. |

Earlier screenshot probes suggested that clearer attribution might still leave the remedy unclear. Both revised-frame players identified Halvra yet chose Recruit. Check `Assets/Scripts/Gameplay/Skills/Persuasion_Recruit.cs` for current hostility and party rules. In a separate guided replay the agent calmed, dismissed and used a tonic. Do not require that outcome. In Tally, a highlighted price or a key press alone cannot establish payment.

**Gate.** Report one verified consequence, an ambiguous intention, a deliberate control and the next discriminating test. Try carrying the notice versus deliberately paying, or talking at the well versus pouring. The live path can be guided if labeled. A finding that the current build prevents the historical failure is useful. Offline work may proceed with a synthetic example, leaving live verification pending.

Rebuild the report from saved records without inference. Test missing receipts, two effects in one action and a delayed outcome such as shock killing an enemy after a dagger hit. Verify that a charge with no declared intent stays “payment confirmed, intent unknown,” even when a probe predicted no charge.

### Independent review after Phase 2

Ask the reviewer to verify the separate save locations, replay an uncoached choice and its follow-up, and trace the first finding to the evidence. Label any guided controls separately. Record the baseline commit for Campaign 2.

## Campaign 2 — Human-like cognition

**Phases 3–5.** Introduce attention, habitual input, beliefs, learning and self-directed goals one at a time. Keep each mechanism independently switchable. Show which changes reach the controls.

### Phase 3 — Model attention, visual legibility and habitual input

**Build.** Keep the full-frame baseline. Add configurable central and peripheral detail, contrast, proximity, visual changes, relevance, prior familiarity and interruptions. Bound the number of regions and deliberate looks. Keep original pixels private for review. Do not use engine identities to choose regions or claim that estimated attention measures gaze. Verify the delivered resolution and record any provider resizing before judging tiny sprites.

Test short sequences committed before the first key, such as advance, advance, close. Log which inputs were committed, interrupted after a visible change or reconsidered. Compare with a deliberating player. Include forgotten selections, habitual shortcuts and moving into a friendly target. Label forced extra inputs and random errors as stress tests.

**Timing control.** Test Enter before and after a Tally-like dialogue finishes revealing. Inject different inference delays while replaying a fixed input schedule. Compare the actual moment of consumption with the viewed frame. If the displayed options or reveal phase change with model latency, report timing sensitivity. Exclude these confounded runs from mistake estimates.

**Caves test.**

- At native 1× pixel scale, compare adjacent, mixed-age Candy Carrot, Emberwheat, Marlroot and Pitchpod. Inspect `Assets/Scripts/Presentation/Rendering/FlatPixelOpeningArtCatalog.cs` for the actual stage art. Separate the free-play notice rate from a later blind identification task. Test before selection, with Focus, then Examine. Shuffle field layout. Fork the same pre-exposure state or use fresh players for comparisons between conditions. A player who just read a plant name cannot count as a fresh test of sprite recognition. Run a separate learned-recognition test later. Include genuinely indistinguishable or unfamiliar plants and permit “I can’t tell.”
- Check both an inventory seed and a planted crop. Can the player discover the seed’s uses, growth requirements, mature appearance, yield and practical uses of the harvest? Record missing information separately from visible but overlooked information. Compare browsing casually with fleeing a threat.
- Replay Tally with slow reading, familiar advance sequences and a controlled extra Enter. Compare moving NPCs, contextual interaction on C, entering a crowded tile, bumping or deliberately attacking, canceling, and retaining a selection after an inventory change. In a loan menu, test whether a shifted shortcut lends a hatchet unintentionally. Include genuine intentional choices as controls.
- Test whether the names *Rite of Storm Anvil* and *Rite of Scalding Veil* lead to correct purchase expectations. Compare the shelf, existing details and actual spell behavior. Record target, cost, area and consequences only where supported. Do not teach spells through the persona.

**Gate.** Show a crop confusion table with abstentions at native scale, a timed input trace, deliberate and potentially accidental outcomes, and a paired full-frame versus limited-attention comparison. Match silent and think-aloud runs. Keep silent play as the behavioral baseline even if narration improves outcomes. Classify perception, timing and driver errors before filing a UI issue.

### Phase 4 — Track beliefs and test whether discoveries transfer

**Build.** For each belief store proposition, scope, confidence, origin, evidence, contradictions and revisions. Track competing theories. Keep prior genre knowledge distinct from an on-screen statement or a learned rule. The investigator may identify an error but cannot correct the player’s memory.

**Does the state change play? Apply this check in Phases 4–7.** Pick one belief, goal, feeling or remembered event. In a controlled diagnostic, keep the visible situation, available resources and sampling settings fixed. Compare the ordinary policy, a copy with just that piece of state withheld, and a copy with an unrelated change. Use the real action selector and record the actual outgoing inputs. Include repeat samples of the unchanged policy to estimate ordinary variation. A changed explanation, weight or unused score alone earns no behavioral credit.

Use a second setting and a control where the state should be irrelevant. An apparent effect no larger than repeat variation is inconclusive. Record whether the mechanism is wired, whether it changes actions under controlled conditions and whether the change helps predict people. Keep those three results distinct. Never bake scenario names or expected test choices into the policy.

**Caves test A — the rabbit.** Read [Wicket](https://github.com/stevenrichter16/caves_of_ooo/blob/8e2855cb27a1cfb1d533b2e4ba6ea68ec3b05d9c/Docs/Verification/FirstTenHours/Wicket.md) and `Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs`. Recreate the closest current equivalent of a Sill pen before a scheduled visit. In the historical case `GoBy9120` precedes the decision, delivery occurs around tick 9130, a count is visible at 9240 and a later rack comparison at 10410. Those ticks are specific evidence, never universal game constants.

| Branch | Private verification | Question a player might resolve |
|---|---|---|
| Deliver the serving in time | Supply changed and a genuine available decision spared the animal | Did my intervention make a difference? |
| Keep it with an open path | Job and worker available, actual harvest attempt and subsequent goods | What would normally happen? |
| Accept or promise only | No completed delivery yet | Did agreeing already solve it? |
| Obstruct the route | Worker present but unable to reach the work in time | Did I block them? |
| Missing worker or no job | Verify these separately where supported | Was anyone scheduled or available? |
| Miss the window or leave sight | Record actual schedule, visibility and uncertainty | What can I learn after returning? |

Check `CuringDoesNotCullWhenAPlayerFilledTheBidDuringTheWalk`, `CuringCannotHarvestAtAPendingVisitWithoutTheCurer` and `CuringAfterASkippedRoundShowsTheNextDayWithoutPromisingWork` where still present. Test the next eligible round after a missed one. Keep Focus open through a scheduled attempt, then close and reopen it. Verify what refreshes after success, deliberate sparing, obstruction or absence. The design target is fresh information after each attempt and a truthful next opportunity, without large indicators or omniscient explanations.

Hold visible history constant while varying private causes. The investigator should distinguish documented causes. The player should receive identical inputs. Then vary a single visible clue and measure interpretation and action. To test actual causation, branch with and without the delivery from the same snapshot. Match turns, route, visibility and random state. A world with no worker is a useful contrast but cannot isolate the effect of delivery.

**Caves test B — weather.** Inspect `Assets/Scripts/Gameplay/Farming/CropRain.cs`, `Assets/Scripts/Gameplay/Skills/Hydromancy_ConjureRain.cs` and `Assets/Tests/EditMode/Gameplay/World/NaturalCropRainTests.cs`. Compare eligible outdoor prepared soil, bare-ground grain where valid, occupied or covered beds, replanting, reload and conjured rain. Check dose windows, refreshing versus stacking and whether an empty cast spends resources. The important question is how a player revises “rain waters everything” when evidence conflicts. Record when the spell’s use during rain never occurs to them.

**Caves test C — transfer.** Start with a fish that can become a meal, a wet target and electricity, or a tonic whose splash reaches nearby characters. Later offer a different practical need, a plausible distractor and an unsafe variation such as an ally in the affected area. Verify each rule in the current build before scoring it. Track spontaneous questions about ponds, thrown liquids, rain, fishing or healing. An unsupported interaction is a possible design idea, never evidence of existing functionality.

**Was the lesson learned here?** Before the first informative outcome, give one matched branch the evidence and another a neutral experience. Offer both a new use and an exception without hints. For example, compare learning about tonic splash with merely acquiring a tonic. Later present an injured companion at a distance, then an undesirable bystander. Verify area effects and match supplies. Equal success may reflect prior knowledge. Label artificially matched scenes controlled.

**Gate.** Check every rabbit branch with fixtures as needed. Show a live causal contrast, a later opportunity for transfer and a non-use control. Distinguish luck, prior knowledge, prompted success and supported learning. Rerun leakage checks and the state test. A player who fails to transfer still supplies evidence.

### Phase 5 — Give players different priorities, histories and unrealized intentions

**Build.** Give players stable preferences, fallible expectations, current needs and a limited set of options. Begin with four distinct profiles. Change one trait at a time before combining traits. Keep the values below as configurable starting hypotheses.

Start with the traits that affect the chosen test. Expand to planning horizon, loss aversion, persistence, desire for direction, collecting, combat comfort and willingness to revisit. Track unimplemented traits explicitly. Do not let unused attributes imply a behavior has been simulated.

| Prior on a 1–10 scale | Explorer | Optimizer | Casual story player | Experimenter |
|---|---:|---:|---:|---:|
| Curiosity | 9 | 6 | 5 | 10 |
| Reading patience | 7 | 8 | 3 | 6 |
| Risk tolerance | 7 | 3 | 4 | 9 |
| Efficiency | 3 | 10 | 4 | 5 |
| NPC attachment | 7 | 3 | 9 | 5 |
| Ambiguity tolerance | 9 | 5 | 3 | 10 |
| Progression | 5 | 10 | 7 | 6 |
| Experimentation | 8 | 6 | 3 | 10 |

Allow prior play to shape expectations. Minecraft may suggest terrain modification, Stardew Valley routines, Caves of Qud unusual interactions, Skyrim collecting, Baldur’s Gate 3 environmental solutions, Pokémon elemental effects and traditional roguelikes costly mistakes. Include newcomers, mixed experience and mistaken expectations. Never grant controls, rules or objectives through a profile.

Choose among perceived opportunities with bounded deliberation. Weigh expected progress, curiosity, mastery, relationships, effort, risk, time and habit. Allow new goals and abandoned plans. Only the chosen input crosses the action boundary. Separate modeled candidates from expressed intentions and options found later by the investigator. Leave unavailable candidates unknown.

For each active trait specify the expected decision, limits and an unrelated control. For example, vary reading patience, measure optional revisits to a long offer, check recognition of cost and compare a simple movement task.

**Caves test.**

- Offer competing possibilities on the same world. Examples include a dangerous passage, an NPC with a problem, a field, fishing, a shop and exploration. Start free play without naming them. Follow which possibilities the player notices, pursues, postpones, rejects or later remembers. Compare against the same player's behavior when the attractive alternative is absent.
- Compare eating a catch, cooking it, selling it, keeping it or supplying somebody. Check whether a traveler can use produce to restore lost combat capability. Track available stock, bulk versus single prices, cost of seed and tools, travel, hazards, XP, affinity, consumption and time. Preserve the option of pursuing an ordinary livelihood without combat. Never force a repeat of Barley’s route.
- Test goals the controls may fail to express. Before opening a menu, use a disposable fork to ask “What would you like to do next?” Examples for the investigator include leaving a light at a memorial, giving someone a bedroll, hiring help or using a creature’s behavior to spring a trap. Do not seed these ideas in the player. Classify possible and found, possible but missed, misunderstood, attempted without acknowledgment, impossible but reasonable, unexpected combination or unresolved. Verify with a separate factual check and count distinct origins.
- Add counterexamples to the designer’s taste. Try a rapid reader who skips lore, someone who hates loss, a collector, a combat avoider, an exploiter and someone who prefers clear objectives. Look for actual choices that contradict their nominal traits. Never rewrite surprising behavior to fit a stereotype.

**Gate.** Test four profiles on shared starts across two verified worlds. Compare repeated samples, profiles and the unprofiled baseline. This can be the first wave of the Phase 10 pilot. Demonstrate a trait swap that changes actual controls in a diagnostic case, plus an unrelated control. Remove decorative traits or mark them inactive. Similar choices during ordinary play are legitimate results.

### Independent review after Phase 5

Give the reviewer matched traces for a perceptual mistake, a later opportunity to use a learned rule and a trait swap. Include the simple baseline and an unrelated control. Identify which mechanisms changed choices and where the evidence was inconclusive.

## Campaign 3 — Player experience

**Phases 6–7.** Test what makes a simulated player want to continue, stop or return. Compare predictions with later behavior and check what survives an absence. Keep affect and memory independently switchable.

### Phase 6 — Forecast enjoyment, frustration and reasons to continue

**Build.** Start with one predicted reaction, one later choice and one competing explanation. Keep the player's internal affect separate from the evaluator’s frozen forecast. Then extend the same transparent mechanism across the dimensions below. Preserve mixed reactions and uncertainty.

| Dimension | Evidence candidates | Counterexample to check |
|---|---|---|
| Curiosity and anticipation | New questions, preparing for a later visit, taking a detour | A required errand |
| Satisfaction and competence | Effective improvisation, faster reuse, recovering from error | Accidental success or following instructions |
| Autonomy and surprise | Choosing a new plan, useful emergent interaction | A forced choice or inexplicable loss |
| Attachment and immersion | Costly help, gifts, returning without pay, remembering names | Farming rewards or a convenient vendor |
| Frustration and confidence | Repeated failed predictions, retracing, checking costs | Deliberate experimentation with a difficult problem |
| Boredom and overload | Repetition without novelty, abandoned menus, shortened routines | Enjoyable rituals, habitual efficiency or a real interruption |

Update bounded estimates from perceived progress, uncertainty, novelty, stakes, effort, fairness, control and expectation mismatch. Store before and after values, weights, decay and supporting observations. Allow frustration followed by relief and repeated success with declining novelty. Never award enjoyment automatically for completion or matching design intent.

Report immediate reaction, encounter payoff, session satisfaction, long-term interest, retrospective memorability and desire to return separately. Name what each estimate predicts and when it could be checked. Mark horizons that have not yet been observed unscored. Keep peaks, troughs, recovery time and costs visible.

Let simulated affect influence exploration, skimming, persistence, switching goals and stopping. Separate voluntary exit, simulated interruption, death, task completion, budget, safety stop, driver fault, model failure and unresolved loop. A programmed exit threshold verifies only the rule.

Lock forecasts before the outcome with a timestamp, the latest permitted event ID, player context, expectation, evidence on both sides, uncertainty, alternative explanation, measurable outcome and deadline. Score missed, wrong and unscored predictions alongside hits. Never feed evaluator predictions to the player.

**Worked forecast, illustrative.** A player who values improvisation has just discovered a route with a hatchet. Predict that they will examine another obstacle before fighting at the next comparable opportunity. Record whether that occurs, whether they even saw the obstacle, and whether avoiding injury was the stronger explanation. Separately predict which encounter they would rate more enjoyable. Only an independent rating can score that preference prediction. No second obstacle means the behavioral forecast is unscored.

**Caves test.**

1. Follow the hatchet detour. A player approaches a guard, recalls a tool, returns, changes the terrain and passes. Compare the first self-discovered shortcut, being told the answer and repeated identical obstacles. Measure curiosity, perceived ingenuity, voluntary reuse and eventual loss of novelty. Protect sensible choices to fight or leave.
2. Contrast Halvra’s accidental injury, an attempted rescue and a later recollection. An encounter can be unpleasant in the moment and memorable later. Check who was hurt, which alternatives were actually visible and whether the player incurred a real cost.
3. Compare a profitable repetitive activity with alternatives the player had previously chosen freely. Check whether a player keeps grinding despite a prediction that they would prefer something else. In a diagnostic fork equalize or remove the monetary incentive where safely possible. Record changed preferences, net returns and opportunity costs. Repetition alone proves neither enjoyment nor boredom.
4. Compare an initially confusing crop, successful experimentation and repeated failure with no explanation. Check for a switch of activity, a different hypothesis, deliberate persistence or a voluntary exit. Distinguish simulated patience from model latency and input failures.

**Gate.** Show a sealed prediction with a later outcome, a competing interpretation and a misleading proxy. Test opposite reactions, frustration followed by recovery, repeated tasks, decay, voluntary exits and budget exhaustion. Run the Phase 4 action check with affect enabled and disabled. A change in simulated persistence alone says nothing about human enjoyment.

### Phase 7 — Test memory, personal history and returning after an absence

**Build.** Keep separate immediate observations, limited working goals, episodic events, semantic rules, spatial knowledge, social and emotional associations, and practiced habits. Give each memory a source, time, strength, confidence and retrieval cues. Model retrieval through relevance, repetition, recency, interference and emotional importance. Preserve uncertainty about similar people and locations. Keep imperfect recollections separate from immutable evidence. Never grant access to the transcript through summarization or model history after it has been forgotten.

Plant a unique fact in a synthetic episode. After forgetting it, check for leaks through summaries, cached conversations, views and spatial indexes. Reintroduce it via a visible journal and verify its new source. Compare actions when memory is available, forgotten and recovered. This verifies the memory mechanism, without establishing natural forgetting rates.

Support uninterrupted play, a meal break, next evening, one week and one month. Simulate elapsed player time through an explicit memory clock. Do not advance the world while the app is closed unless the game actually does. Compare immediate return, delayed return, and an explicitly perfect-memory baseline starting from the same owned checkpoint. Record any context compression and its effects. Verify a saved player can resume in a new model context.

**Caves test.**

- Track an accepted quest from the first relevant exchange **before acceptance** through the offer, chosen replies, NPC responses, subsequent conversations, revised terms, progress and the final exchange after completion or failure. Build a verifier-only chronological transcript of what was actually displayed. Preserve wording, speaker, order and quest identity. Handle interrupted conversations, declines, repeated lines, identical NPC names, alternate paths, multiple concurrent quests, save/load and completed entries. Suppress unrevealed branches and unrelated dialogue. Compare against the visible journal using `Assets/Scripts/Presentation/Rendering/QuestLogStateBuilder.cs` as a lead. Full attributed dialogue is a design target to test. Record gaps without silently filling them for the player.
- Interrupt the courier before collection, after taking the notice and after resolution. Can they determine who has the paper, where to go, whether payment remains possible and what they agreed to? Check spontaneous use of the journal before any prompted journal task.
- Interrupt an independently formed plan such as taking oil to Slip or helping Nyla. The quest may already be paid. Check whether the player reconstructs why they cared, remembers a person, finds a landmark, packs a resource or returns at their own expense. Compare a lit road, a memorial read aloud and an unspent supply. Keep world consequences, personal meaning and quest flags distinct.
- Observe repeated departures and returns. Look for favorite merchants, protective routines, preferred equipment, crop checks, a habitual inn or dependence on one safe route. Verify each repeated opportunity. Test whether an interrupted routine is missed or easily replaced.
- After a session, first ask a separate copy “A friend asks what happened. What do you tell them?” Then ask what they would do tomorrow. Only after recording unaided recall offer the journal, inventory or a screenshot. Match remembered events against receipts and mark embellishments, omissions and personal interpretations. Never grade a quiet farming story as inherently worse than a dramatic rescue.

**Gate.** Show save/restart continuity and an immediate versus delayed comparison. Test information loss without deleting the investigator’s history. Compare unaided recall, naturally sought in-game help, prompted help and eventual action. Report assigned goals and self-created goals separately. Prove that discarded interview copies have no effect on the next player request. Document uncertainty in simulated forgetting rates.

### Independent review after Phase 7

Ask the reviewer to compare a forecast recorded before the outcome with the next choice, then compare immediate and delayed returns. Distinguish voluntary stops from exhausted budgets and simulated reactions from evidence about people.

## Campaign 4 — Research platform

**Phases 8–10.** Compare design variants, check predictions against held-out human evidence when available and deliver a repeatable playtest campaign. Keep negative results.

### Phase 8 — Run experiments that can disprove a design recommendation

**Build.** Freeze a versioned roster before launching any comparison. Record one row per eligible assignment with experiment ID, condition, parent snapshot, profile, realized world or planned generation, allocation seed, order, budget and scoring rule. Keep technical retries linked to their assignment. Hide condition labels and intended effects from the player. Blind the analyst where feasible.

- Match on the starting state, profile, controls, viewport and pre-change history. Randomize condition order within each block. Use fresh contexts for first exposure and explicit returns for retention.
- Verify the **realized world**. The reference standalone’s `NativeAuditBootstrapSettings.ResolveSeed()` returns zero, leaving ordinary seed choice to the game. A configured runner seed cannot establish a match. Use verified cloned snapshots after the opening. For a fresh opening, use independently logged starts or a private seed hook tested for boot parity. Compare starting area, character, tick, inventory, participants, stock and relevant conditions privately. If worlds diverge, record the difference and downgrade the comparison.
- Start every report with the planned assignments. Join results onto that list, retaining failed launches, missing data and early exits. A retry cannot erase the original failure or create an extra player. Show the full assigned comparison first. Conditional rates for players who noticed a cue, survived or returned are diagnostic because the design can change who falls in those groups.

**Caves test.** Begin with unchanged play versus one subtle cue in the rabbit case. Extend to Focus or Examine text, explicit instructions, an indirect NPC clue and a second mechanic family. Label each variant live, controlled, static or proposed. Compare understanding, unsupported confidence, action, transfer, ingenuity, retention, hint dependence and clutter.

**First comparison.** At the next scheduled attempt, compare the existing display with a quiet Focus refresh. Ask a disposable copy what happened and what supports the answer. Allow uncertainty. Score correct attribution, unsupported certainty and insufficient visible evidence separately. Keep the original silent to measure its next independent decision.

Investigate these design priorities across the campaign. They are evaluator questions, never player instructions.

| Area | Desired evidence | Opposite path to protect |
|---|---|---|
| Contextual Action | Discover nearby actions and use the contextual menu without unintended damage, spending or resource loss | Deliberate attack, fast familiar action and pouring remain possible |
| Quiet causal feedback | Distinguish spared, blocked, absent and uncertain. Focus reflects the latest attempt | No large indicators, spoilers or knowledge of invisible events |
| Environmental play | Discover a rule and adapt it to a second purpose. Record sound diversion, thrown liquids, electricity or terrain where supported | Alternatives can be safer, cheaper or more interesting |
| Seeds and crops | Recognize varieties together at 1× and learn seed use, mature yield and harvest use | Searching and inspection remain optional when the plant is familiar |
| People and intervention | Recognize schedules, absence, a reason to return and a feasible intervention window | Late arrival, refusal and other livelihoods remain viable |
| Quest memory | Recover a promise and its speaker after a gap and distinguish agreement, possession and completion | Preserve mystery, alternate outcomes and personal goals outside the quest log |
| Inventory and purchases | Predict rite effects, costs, quantity, ownership, loans, selection and actual brewed dose | Preserve quick intentional buying, lending and risky experimentation |

For sound diversion, verify a concrete objective and a circumstance where avoiding, calming or fighting makes better sense. With muted screenshot-only play, restrict claims to visible signals and world consequences. Whether a person would notice an audio cue remains untested.

**Gate.** Run an identical-content comparison under shuffled labels, a known old/new difference and a new experiment. Include a case where guidance could reduce discovery. Identical records must score identically. A sampled difference between identical builds is a warning about variance. Preserve null, harmful and inconclusive findings. Verify the missing-run exercise below before interpreting the results.

**Offline reporting exercise.** Freeze six synthetic assignments. Two reach a verified goal, one ends without reaching it, one player voluntarily stops before reaching it, one launch fails and one assignment has no run record. Define a voluntary stop as an observed noncompletion for this exercise only. Duplicate a successful receipt and inject an unrelated fixture from another campaign.

The report must retain six assignments, four observed outcomes, two successes and two unknown outcomes. Show 2/4 among observed outcomes and a 2/6 to 4/6 range across assignments. Flag the duplicate and reject the foreign record. Repeat with reordered records and require the same result. Never apply this scoring rule to actual enjoyment.

### Phase 9 — Calibrate against people and test simpler alternatives

**Build.** Provide a consent-based, optional path to ingest human gameplay events, user-selected game-only captures and short ratings. Default to no personal recording. Keep human sessions separate from simulator saves. Never attach to a person’s game automatically, collect system-wide keystrokes, capture other windows, recruit participants, send invitations or publish recordings. Explain what is stored, where, for how long and how to review or delete a session. Use pseudonymous IDs, local storage and filtered derivatives. Treat calibration and release of raw data as separate permissions.

Collect ordinary play with minimal interruption. Afterward ask neutral questions about specific encounters. Allow “both,” “neither,” “unsure” and missing feedback. Compare which of two experiences was more enjoyable, how confident the person was about a rule, why they stopped and what they remember later. Keep self-reported enjoyment, observed voluntary continuation, delayed recall and return behavior as distinct targets. A person can continue while disliking a task.

**Caves test.** Keep published incidents in development. Choose an interaction outside the development examples from the reserved worlds and mechanic family. Test whether a revision improves first-use decisions and separately whether people prefer it. Never infer new-player behavior from the owner’s experienced sessions alone.

**Score three claims independently.**

1. **Next choice.** Give the actual player policy the permitted history through a decision point. Collect a fixed number of independent choices without exposing the next action. Map them to a predetermined set of categories including other and stop. Score the resulting distribution against the withheld human choice.
2. **Behavior over time.** Start from a verified matching checkpoint and let the player continue autonomously, using its own new observations. Predict a concrete outcome such as switching tactics within the next ten decisions. Do not feed it later human frames or inputs. If the checkpoint cannot be reconstructed, leave autonomous prediction untested.
3. **Enjoyment.** Separately score the frozen preference forecast against a human rating. Never credit a successful observer forecast to the player policy or treat a correct next key as a preference rating.

Compare each claim to applicable baselines with the same observation and sampling budget.

- A simple baseline such as the most common action by context or a fixed preference for the more rewarding option, learned only from development examples.
- An unprofiled screenshot-only model, then a prompt-only personality using the same model, input and budget.
- Versions removing one component at a time, including selective attention, imperfect memory, history, habits, emotion and explicit prediction questions.
- For returning players, compare their own earlier history with no history and a different person’s history matched on experience and length. Keep current views and recent context fixed. Use consented, de-identified trait summaries for the swap. With only one person, report individual exploration and leave the matched comparison untested.

Freeze prompts, features, weights and analysis before testing. Keep related snapshots and branches together. Split by participant for new-player claims. Use only earlier sessions to personalize a later session. Require improvement over both the matched stranger and the unprofiled baseline before claiming a personalization benefit. Check repeat ratings, human variation and sensitivity to model choice when available.

Keep the scorer blind to outcomes until forecasts are locked. Test it with deliberately swapped ratings, duplicated branches, missing labels and identical outcomes. A meaningless or inverted predictor must not pass because the report silently reversed its labels or dropped hard cases. Include ties, abstentions and coverage in the report.

**Optional learning.** Start with interpretable estimates of reading, menu revisiting, choice frequencies, risk, loss responses and continuation. If enough consented data exists, try behavior clustering, a learned action model, a pairwise preference model or a calibrated ensemble. Test on unseen players and mechanics. Retain a learned component only when it improves a prespecified held-out objective without unacceptable regression elsewhere. Otherwise keep the simpler path. No training is required for initial functionality.

**Gate with human evidence.** Produce predictions timestamped before outcomes, evaluation coverage, errors, uncertainty and at least one disagreement or plausible failure condition. Evaluate each intended use separately. To claim readiness for a specific design decision, set the minimum practically useful improvement, uncertainty tolerance and acceptable harm before the experiment. Compare against the strongest relevant baseline, include negative outcomes and require confirmation on new evidence. If data is sparse, report inconclusive. Avoid a universal human-likeness score.

**Gate without human evidence.** Ship an opt-in capture or import workflow, a schema, instructions, consent and deletion checks, plus labeled synthetic fixtures with known correct, incorrect, tied and missing labels. Verify splitting and scoring end to end, including deliberately leaked examples that the split validator must reject. Demonstrate that the report with no genuine human labels prints “human validity untested” and suppresses human accuracy claims. Continue to Phase 10. Agreement between AIs, the investigator and the game engine cannot validate subjective enjoyment.

### Phase 10 — Run a campaign, inspect the failures and hand it over

**Build.** Package a reproducible campaign runner, resumable checkpoints, local reports, a redacted evidence bundle and a README for a fresh operator. Include a minimal installation route, versioned dependencies, diagnostics, an offline demonstration, approved backend configuration and exact commands verified on the target machine. Add a test-only randomized order and repeat seeds. Ensure clean cancellation, bounded retries, disk retention, spend cutoff and recovery after a crash.

**Caves test.** Run the following in increasing cost order. Treat counts as planning defaults. Record the actual scope and avoid a large run with no approved budget.

1. **Offline suite.** Run schema, trace, fixture, perception, policy, verifier, isolation, privacy, report and negative tests. No Unity, credentials or billable calls should be required. Verify all reported evidence references resolve.
2. **Live smoke.** Run a new opening, a safe interaction, a deliberate risk, a save, cold Continue and one verified later consequence in the same world. Include a second independent world. Pin the game and simulator versions after the last material change.
3. **Pilot.** Aim for four profiles × two verified worlds × two fresh samples per combination, or 16 short silent runs within budget. Show raw pairs and parent IDs. Use prior evidence only when revision, conditions and methods match. Two worlds cannot establish population rates.
4. **Focused comparisons.** Run controlled follow-ups on the most consequential uncertainties. Include one misleading success, one alternative livelihood, a missed intervention window, a discovery transferred to another context, an unfulfilled intention and an interrupted personal goal. Seek these as test opportunities. If players miss them, document that result and verify the paths separately with guided or scripted runs.
5. **Longitudinal test.** Continue at least one owned surviving player through three sessions, including a simulated absence and a later decision. Measure changing routines, personal objectives, remembered information and whether the next question survives the break. Do not count a new character as the same returning life.
6. **Scale only after a useful pilot.** Estimate cost and expected information gain. Provide an optional plan for dozens or hundreds of runs and a longer campaign. Make targeted tests cheap enough to rerun after a UI change. Distinguish independent, repeated and matched samples. Keep automatic scheduling off.

**Gate.** From a clean install, regenerate a report offline and run the live smoke test on a suitable host. Repeat the unguided Phase 1 interaction on the final simulator. Check persistence, player payloads, delayed effects, replay divergence and cleanup. Reproduce one important finding from before its decision. Test the alternate path most likely to suffer. List any missing campaign evidence.

**Handoff status.** Report each phase in a single row with status, exact build, evidence type, test counts, first unresolved failure and reproduction command. State the strongest claim supported for each of game correctness, simulated behavior and human prediction. Include one example of a design change the evidence cannot justify.

### Independent review after Phase 10

Hand over the tested commands, comparison results, calibration status and remaining gaps. Ask the reviewer to reproduce a report offline and check the live evidence. Close with the design decisions the evidence supports and any questions still open.

## Measurement contract for every phase

Define the unit of analysis before each test, usually the first eligible opportunity per player, mechanic and world. Track repeated exposures separately. For generated worlds distinguish a missing mechanic, a present but inaccessible mechanic, an accessible opportunity, a visible cue and one the player actually indicated noticing.

| Stage | Acceptable evidence | Common error |
|---|---|---|
| Opportunity | Verified preconditions, accessible location and relevant time window | Scoring an absent curer as a missed clue |
| Exposure | Cue actually present in the presented view at a usable moment | Counting an offscreen or occluded entity |
| Notice | Relevant deliberate inspection, a direct reference or another discriminating choice | Equating visible pixels with attention |
| Theory | Recorded belief, a pre-outcome expectation or a labeled diagnostic probe | Reconstructing foresight after success |
| Attempt | A relevant input or series of actions with observed or inferred purpose distinguished | Crediting a guided action as spontaneous |
| Outcome | Player-visible result reconciled with an independent receipt or confirmed later event | Confusing a paid quest with a lit lamp |
| Understanding | Correct prediction under changed conditions, including relevant limits | A single fortunate outcome |
| Transfer | Voluntary reuse for another purpose after a genuinely new opportunity | Repeating rote inputs at the same site |
| Further curiosity | A new question or voluntarily initiated experiment linked to the earlier discovery | A question planted in an interview |

Use `observed`, `expressed`, `inferred`, `verified`, `predicted`, `contradicted` and `unknown` with provenance. A stated belief can be wrong. An experiment can establish that an action conflicts with an assigned task without establishing subjective regret. Reserve confirmed mismatches of intent for a contemporaneous original statement and a conflicting verified outcome. Label a probe’s answer separately.

**Example counting rule.** Suppose 10 payment opportunities include 2 confirmed unintended charges, 1 charge with unclear intent and 7 known non-errors. Report 2 confirmed, 1 ambiguous and a possible range of 2–3 in 10 under those assumptions. This is an ambiguity range, not a statistical confidence interval. Unverified effects and technical failures need their own counts.

- For every rate show the unit, eligible count, observed count, numerator, missing count and exclusions. Report transfer given a later opportunity and how many never had one. Separate prompted from unprompted results. Use “not evaluable” for zero denominators.
- Track first discovery, repeat attempts, confidence errors, recovery, menu revisits, accidental aggression, unexpected selections, goal changes and delays to voluntary return. Show distributions and representative traces.
- Count distinct origins of unfulfilled ideas, sacrificed opportunities, new questions, voluntary experiments, recurring routines and memories after a break. Separate net returns from preferences and ideas from actual attempts.
- For human comparisons report choice distributions or confusion matrices, preference accuracy with tie handling, coverage, abstention and baseline error. Use calibration or Brier scores for probabilistic forecasts. Group uncertainty by person or independent world. Show raw counts when evidence is sparse.

- Distinguish stale screenshots, model loops, deaths, early exits and budget cutoffs. Investigate repeated actions before assigning a game fault. Quarantine compromised traces and retain their assignment status.

## Evidence, reports and quality checks

### Minimum private run bundle

| Artifact | Required contents |
|---|---|
| `manifest.json` | Schema, assignment and parent IDs, mode, revisions, build and configuration digests, requested and realized seeds, starting state fingerprint, viewport, clock, profile, resources, privacy and exit reason |
| `frames/` and `views/` | Original game-only captures and exact presentations sent to the model, hashed and indexed |
| `decisions.jsonl` and `receipts.jsonl` | Durable key and batch journal, acknowledgments, timestamps, frame links, game ticks, cost and errors. Isolate privileged receipts. |
| `player/` and `calls.jsonl` | Restorable player state and ordered call records with role, purpose, model version, settings, exact permitted text, view digests, retrieved memories, validated output or failure and state references before and after each decision |
| `observer/` and `investigator/` | Sealed observations, forecasts, probes, adjudications, actual state changes, confidence and counterfactual differences |
| `report.md` and `metrics.json` | Reproducible summaries, eligibility, alternative explanations, links to local evidence and limitations |

Keep immutable references to deduplicated inputs where permitted. Store the campaign roster and scoring version outside individual run directories. Rebuild each canonical model request and compare digests offline. A digest alone cannot reconstruct a missing prompt. If data was deleted or cannot be retained, mark affected replay checks unavailable. Never store service secrets or hidden reasoning. Respect deletion across derived caches and backups.

Make findings navigable to traces and frames. Keep raw saves, private logs, full image runs, caches and human data out of source control. Supply a small, sanitized, clearly labeled synthetic bundle for reproducible demonstrations.

### What I want to read after a campaign

Lead with up to three decisions. Give the affected audience and build, visible cue, goal or unknown, expectation, action, verified result, predicted experience, uncertainty and competing explanation. Show any later behavior. Include the smallest plausible change, no-change option, disconfirming test and alternate playstyle to protect. If evidence is insufficient, recommend the next measurement.

Use these questions to guide review.

- Did naming the injured merchant help? Did it leave the remedy unclear?
- Was a blocked aisle mistaken for successful intervention?
- Did a traveler know the value of a catch and still choose to eat it?
- Could the player recognize the crop before opening Examine? Did it matter?
- Did a lucrative routine crowd out a preferred activity?
- Which relationships, discoveries and unfinished ambitions survived a break?
- What might the simulator itself be missing?

Identify strengths to preserve, surprising solutions, negative results, urgent regressions and the next experiments. Keep simulator defects separate from game recommendations. Do not turn suggestions into patches.

### Research grounding for the builder

These studies motivate tests and baselines. Their results are specific to their games, tasks and participants. None supplies an accuracy target for Caves of Ooo. Some are preprints.

- [Reason to Play](https://arxiv.org/abs/2605.08019) motivates measuring first discovery separately from repeat execution. Its symbolic observations do not establish pixel readability.
- [Generative AI-Based Personas](https://doi.org/10.2139/ssrn.6432686) motivates screenshot-based play and comparison with human feedback. The point-and-click pilot had six human players.
- [Synthetic Cognitive Walkthrough](https://arxiv.org/abs/2512.03568) motivates separating successful navigation from identifying user confusion.
- [SimGym](https://arxiv.org/abs/2605.19219) motivates testing behavioral profiles and memory against simpler baselines for directional predictions. The underlying experiments involved shopping.
- [Modeling Player Experience for Content Creation](https://www.um.edu.mt/library/oar/bitstream/123456789/22957/1/Modeling_Player_Experience_for_Content_Creation.pdf) motivates paired enjoyment comparisons and distinct challenge and frustration measures.
- [Learning progress and enjoyment](https://doi.org/10.1038/s41598-025-14628-2) motivates testing expectations, difficulty and learning together.
- [Fast, goal-directed simulation in unfamiliar games](https://arxiv.org/abs/2510.11503) motivates bounded planning and a comparison with expert and random behavior.

## Final instruction

Stop at the assigned campaign’s review checkpoint. For Campaign 1, start with scripted isolation and deliver the first replayable finding before expanding the psychology. Show what each mechanism changes, how to disable it and how it could mislead us. Finish with code, tested commands, evidence, a representative report, limitations and the next experiment. The central question is whether players can form a theory, try it, understand the result and find a reason to keep exploring.
