# Campaign 2 · Preparation and Starter A

**Closed 23 December 2026 at 15:51:52 UTC.** The [safety stop](Campaign-2-Stop.md) supersedes every live instruction below. Commands that can launch, renew or collect are historical procedure only. Replays of completed units remain available. The standard whole-study verifier correctly refuses the interrupted export.

Read [the activation document](Campaign-2-Astra-Implementation-Prompt.md) in full. Steven authorized the kickoff on 23 December 2026 and separately confirmed credits disabled and the simulator weekly cap at 10% or less. That is an owner statement about controls. The exact cap and any consumption percentage are unknown. No API budget. Keep every previous study closed. The [versioned ledger](Phase-Ledger.md) and [handoff](../HANDOFF.md) carry the current disposition.

## Revision and evidence boundaries

The owning worktree had no edits. A branch-specific fetch and fast-forward from reviewed `ea4244db603fd924713663098dc9882da03d83a3` to `8aa618ed9fb83d39240fbae17fd59d488278924f` added only the kickoff document. Use game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d` throughout. No other worktree, editor or game is a data source.

An independent visible review on this Mac is **unverified**. The builder knows the earlier results. On the recording Mac first open only `~/coo-verification/player-astra-plan-v1/records/visible.html` and the corresponding `player-six-v4/records/visible.html`. Record your own observations elsewhere before opening any labelled material. Keep historical artifacts and gate decisions intact.

## Design and dependencies

1. Reconcile historical integrity and annotate decisions retrospectively. Preserve original labels. Vary timing independently in new isolated controls. Screen changes can miss a change in command, and identical keys may be productive.
2. Separate the simulator's existing verified selection from the one-use owner grant, study, assignment and generation ledgers. Serialize them behind all four historical locks. Detect rollback and uncertain work. Require independent stop, storage, transport, replay and failure tests before any account check.
3. Keep the pure public projection separate from the private game runner. Start with A1 and prompt E. Derive limited views only from incoming pixels and permitted history. Grade question responses separately. A natural language answer never becomes another turn's memory.
4. Exercise the full controller against synthetic fixtures. Freeze the plan, selection and scoring before a live clock starts. Match by restored state, scripted prefix and observed pixels. Skip unmatchable opportunities, preserve failures and stop collection on safety faults. Review unlabelled playback before joining investigator data.
5. Test within-life state and trait ablations offline. A fixture can test selection, recovery and leakage. Only a separately authorized live contrast could show an effect on real choices. Reserve new worlds and a different interaction family for later review.

The [new roster](../campaign2/plan.py) registers 1 synthetic action, 16 silent static choices then 16 change questions, 30 plant identifications, 12 three-action cells and four 100-choice lives. No reassignment. The player policy seed orders samples locally. Provider randomness is uncontrolled. Work before preflight uses neither the live clock nor any assignment.

## Safe checks

Use the recording environment from `Tools/PlayerSimulator` with Python 3.12.12. For portable fixture setup see the [installation notes](../README.md#install-and-verify-offline). The live environment already exists on this Mac. Never print a credential or source a profile to run a study.

```sh
. .local/astra-auth/bin/activate
python3 -I -B run_campaign2.py
python3 -I -B run_campaign2.py doctor --offline
python3 -I -B run_campaign2.py plan --study starter-a --dry-run
python3 -B -m unittest discover -s tests -p 'test_campaign2*.py'
```

Run the [kickoff historical sequence](Campaign-2-Astra-Implementation-Prompt.md#start-from-the-reviewed-branch) only with original recordings. Include `python3 -I -B run_subscription.py reference`. All commands are read-only at the evidence boundary. Keep raw output private.

## Returning account

Checked the [sign-in flow](https://developers.openai.com/siwc/token-sharing-open-source/sign-in), [profile and renewal lifecycle](https://developers.openai.com/siwc/token-sharing-open-source/profiles-and-sessions), [error recovery](https://developers.openai.com/siwc/token-sharing-open-source/errors-and-recovery), [model discovery](https://developers.openai.com/siwc/token-sharing-open-source/models-and-inference), [preview limitations](https://developers.openai.com/siwc/token-sharing-open-source/preview-limitations) and [terms, section 3.1](https://openai.com/policies/sign-in-with-chatgpt-terms/) on 23 December 2026. The only route is a direct user-authorized operation from the registered app on this Mac. Preserve the original client, host and subject. Recheck both permission scopes and the visible Astra model. Never automatically reconnect, switch accounts or replay an uncertain rotation. Keep independent owner controls and usage timestamps under [Settings → Usage → App limits](https://help.openai.com/en/articles/20001542-using-your-chatgpt-plan-in-other-apps-and-sites). Do not turn absent or rounded information into hours.

## Verified feature revisions

| Checkpoint | Remote commit verified before continuing |
|---|---|
| Activation | `8aa618ed9fb83d39240fbae17fd59d488278924f` |
| C2.29 | `64964fa8048a03f6768e83de6de1113b18604979` |
| C2.28 | `e4d6f0a8d883507bd86e4f35e17892153dafa8e4` |
| C2.27 | `d0194ae48bbf3f0a13ff2d034c73ab4928838552` |
| C2.26 | `52bde776d336fbf0bd29dd6e97361e2913f06446` |
| C2.25 | `e46506df81b03a51ffe59ba1c68f6964197b7297` |
| C2.24 | `3df5c826a21bb3285c38baaf1ea5b13b2f8ea17a` |
| C2.23 | `c4723de0192d692849bfafed12222661cd0f6978` |
| C2.22 | `f37799e4e1306e972af590162b7c90139d0ad33a` |
| C2.21 | `5c73c25fb6579dedf65c9291562a818984af794f` |
| C2.20 | `53dac8967987c16c177a6e01f5741c3adcf4db58` |
| C2.19 | `b4d569c9ef637374a3ceb15235cf98173c30f3e2` |
| C2.18 | `79bfe93edfb1323ca5c0f46871647599f8abd5c5` |
| C2.17 | `c35198b5cf41554e0c9e9b33b4e03f7b1b921388` |
| C2.16 | `74f6f1d6c728225d1ac5699582d75179db848825` |
| C2.15 | `283cc1ccfe564e05b0c88e72ba9482f5e8719e3b` |
| C2.14 | `a8f1513a40bedcd398a04d98b7f363efd32344ce` |
| C2.13 | `2421d45b60bf9b5baab4794ee4cf021cdf47cb8b` |
| C2.12 | `6456fba29bd5cd227d741b1cc8980ad8dcc6708b` |
| C2.11 | `d75422cf398662e5043bf877dab2bb36ace0ebb3` |
| C2.10 | `8d0901fb773a9b91fc51df3e6baee66990b55f7e` |
| C2.09 | `bc3a7394fba922013c247d0cd0df4c2ff373a696` |
| C2.08 | `479f88f690cd3df4db153d39e27e6baf45c46cee` |
| C2.07 | `67d03e4200cd399890253c19b523ad97fc101f10` |
| C2.06 | `a8b45212a454ce68d3eaf784e75c3baf712ba855` |
| C2.05 | `f7738bce46ae0c252cc1542992e4c3e23365bb5c` |
| C2.04 | `04b9249ed6d27e730d4bc6a9f5f24ea763d6bba0` |
| C2.03 | `2b584679c9b796009ae3dcb5bdf67a4fc37afd12` |
| C2.02 | `6034fe85381e019c2e1d75d173c63e3aa6306a58` |
| C2.01 | `7457d64c39b853e2ee8268171eb9da5c19d29487` |

## Grant and interruption

The four original locks open read-only, in order. Account, parent grant, short study root and assignment lease follow. `python3 -I -B run_campaign2.py status --study starter-a --offline` uses those locks for a consistent idle snapshot. It cannot attest Keychain state. During active work use the printed loopback address with its stop button, or from the installed environment use `python3 -I -B run_campaign2.py stop --study starter-a` without waiting for any lease. The stop file is permanent. A request already sent remains spent. The controller cannot sign in or submit work through that page.

The parent watermark in the simulator Keychain binds the enrollment, cap, study, first time and journal head. An unmatched intent, removed ledger, lost watermark, stale owner or interrupted publication prevents further dispatch. Unknown costs stay unknown. The 2,500,000 known-token monitor and 20,000 per operation threshold stop further activity. Neither is a remote generation cap. A success without total usage stops the study. The price ceiling remains zero.

Before new work reserve 25 GiB free plus 2 GiB shutdown on each volume after forecast growth. Peak admission includes the optional environment, private roots and newly created domains. Retain no more than 6 GiB. Never use a synthetic volume estimate outside fixture tests.

## Request and visual policies

The new [contract](../campaign2/contract.py) constructs prompts exclusively from assigned slots. A1 uses one stateless request, original image detail, low effort, default tier, strict JSON, streaming and no storage. Cache is provider controlled. The body omits the rejected cache option and API output limit. Retain text, schema, delivered history, image hashes and an exact canonical wire digest before dispatch. Record successful completion and compare every available echo. Unreturned fields stay unknown. The response envelope is bounded to 4 MiB and requests to 9 MiB. Never store raw streams or reasoning.

The silent player gets the original E wording, no added interest, the current 1280 × 800 image and up to eight confirmed prior inputs. From its second decision it also gets the exact previous presentation. The controller never refreshes a request in flight. Optional declarations, change probes and plant labels disappear after that draw. Pause and stop cannot carry queued actions. Any sequence has at most three taps including the first and shrinks to the remaining window. A report may be empty.

**Attention 1.** A 320 × 200 luminance preview scores 40 cells for contrast, distance, change, recent arrow displacement and familiarity over eight views. Seed 24122026 resolves ties. Keep two 384 × 256 native rectangles over a fourfold reduced periphery. Move each center by at most one cell per view, except one may jump after a deliberate pause or a mean absolute tile change of at least 45. Impose three views of cooldown after a jump. Retain the exact boxes and presented bytes. No gaze inference.

**Queue 1.** Compare only successive presented views after settlement. At 320 × 200 require at least 48 luminance changes of 24 or more and three 8 × 8 blocks with at least about 11% changed pixels. Exempt scrolling when a tested integer translation reduces summed absolute difference by more than 40%. A trigger discards the unexecuted tail only. This rule may miss a small glyph or trigger on ambient motion. Register both errors as possibilities. No key-specific exception or private signal enters the rule.

## Disposable export and clocks

`python3 -I -B Review/check-campaign2.py` compiles the full C# method bodies into a disposable library with local .NET, Unity 6000.3.4f1 and its 2D template. Requires the actual pinned scripts in the checkout. The initial reference-only check missed an incorrect inventory namespace and dialogue choice type. The full compile caught both. The corrected driver passed against all 2,146 pinned source entries. This checks types, with no claim about devices, handlers firing, pixels or isolation. No new project is opened. The compiled file lives only in a disposable temporary directory.

Additional synthetic tests exercise the production recording and verification path for a tap, pause and voluntary stop, then substitute five files separately. A separate test copies one fixture slot, refuses a second copy and checks the original is intact. A third checks both long-life eligibility gates. The child may discover one copied slot on boot without inheriting a preference. The private domain must be new and empty first. World 1 requires a witness opening the interaction menu. World 2 requires an item detail witness, with the list still eligible. Require the tested siblings to agree and each actual fork to match the initial exposure independently. Shuffle the ten target assignments before preparing the separate plant images and verify the visible foreground owner.

[Operations](../campaign2/operations.py) registers 15 serial exports, up to 61 distinct products, 64 launches including three restarts, at most 1,436 scripted and player actions, 540 additional observations and 128 launch and shutdown captures. Only one player and one export can be active. Reserve 30 GiB per shared clone plus forecast evidence and overhead, expect 4 GiB retained across the study. The upper bound of 6 GiB includes private domains left in place. Timing, farming and other arranged changes are investigator-only setup on disposable copies. A one-line passive call in the exported dialogue handler can record the actual reveal count and selection at keyboard handling. Verify byte recovery of the original inventory after removing the driver and exactly this call. Any other delta fails. The setup channel closes before player control. Neither the game's source tree nor the original build-only helper is modified.

## Restoration and investigator channel

[Scripts](../campaign2/scripts.py) describe inherited positioning, controlled inputs and the irreversible handoff. These are development opportunities. No opening is spontaneous. Two independently generated worlds use the historical nine input prefix, then a controlled adjacent character and filled flask in the first, a competing pile in the second. Save with F5, wait for settlement, shut down, verify preference, metadata and compressed slot, then hash the snapshot. A fresh product gets only that snapshot in its own empty Saves directory. Continue through the usual boot menu. An empty preference on a fresh product is expected.

The save reader reconstructs some brain random generators. At a controlled post-load fork reinitialize existing active brain streams in entity ID order and Unity presentation randomness once using 187031 or 920147. No requested world seed. Check the actual game, character, build, tick, location, settings, inventory, resources, local pools, private zone and nearby entity summaries, schedule, RNG fingerprints, cursor, available rows, modal and dialogue state, controls, permitted history and full raw exposure. On two disposable witnesses compare a further two-key suffix. Match each fresh arm against that evidence. Unavailable, diverging or missing copies receive no replacement. Equality covers the recorded projection, not every internal field.

Matched scripted transitions use fixed 1/30 simulation steps through the 15th settlement frame and fixed animation phase. Normal timing resumes before model dispatch. The diagnostic rain stills use the game's presentation at phases 24 and 71 of the current or next shower, preserving the real simulation clock. Record any presentation-only substitution, including a dry HUD. No inference from these controlled images about natural weather effects. After handoff only confirmed actions, legitimate pauses and clean shutdown are possible.

[Replay](../campaign2/capture.py) checks the original command and press traces, raw and normalized pixels, independent handler samples and every camera operation. [Build verification](../campaign2/engine.py) repeats the scripted setup from those receipts and checks the frozen tree, multiple-sibling digests and helper identity before staging, in quarantine and after manifest-only removal. Never retire the private game domains, original records, snapshots or build logs.

## Playback 2 and independent counts

Use `node Review/replay-campaign2.cjs` for the native-size toggle, recording changes, early endings, 1, 80, 81 and 100, missing steps and bounds. The [viewer](../campaign2/viewer.py) uses relative game-only files, text nodes and embedded data. The first reading sees pseudonymous recordings in a reproducible order with exact presentations and delivered actions. A separate page shuffles only the diagnostic answers. Preserve these before exposing conditions. The joined view adds request text, schemas, preceding and original pixels, action declarations, raw pre-key samples, consequences and measurement receipts. A step in the player viewer identifies a call, which can have multiple child actions. Script pages order the commands after startup.

The [independent recount](../campaign2/recount.py) reads the durable journal and native command files directly. Use median and nearest-rank p90. Record monotonic inference start to completion, UTC view publication to decision, Unity sample to actual press, last pre-key capture to press, press length, key to result and settlement. A pause has a settlement interval and no physical press. A stop sends nothing. A new dialogue record includes the precise displayed choices, scroll window, page, review state and offer flag at the settled exposure and consumption. Treat absent consumption as unknown. Never infer a payment or intention from the keyboard alone.

## Synthetic and owner commands

Use `python3 -I -B Review/campaign2-processes.py` for the two fresh-process tests. A first run of the historical suite correctly blocked their subprocesses. They now live in that separate check. Leave the historical guard intact. Run `python3 -I -B run_campaign2.py rehearse --fixture synthetic --offline` for the disposable full rehearsal. Its 499 fake generations use no real plan, network, vault or game. The canonical packet digest is `d53278fdf50385de3e3fa0de351f408bed4975f6ad0b5961c635e6c11249fb63`. An attempted 500th operation must fail.

The following are **owner operations**, recorded here for reproduction of the procedure. Never repeat a completed step, try a different identity or use them as smoke tests. One clean committed revision must be preserved until collection ends. Enrollment checks the owner statements, rehearsal and old seals before live access. The first preflight starts a durable clock, including any wait for owner intervention. Each live invocation has a temporary loopback status page with a stop button. Read the local command output. It is never published. An offline status alone does not open the Keychain.

```sh
python3 -I -B run_campaign2.py enroll --study starter-a --owner-credits-off --owner-cap-at-most-10 --authorize-starter-a
python3 -I -B run_campaign2.py preflight --study starter-a --use-plan
python3 -I -B run_campaign2.py preflight --study starter-a --use-plan
python3 -I -B run_campaign2.py pilot --study starter-a --use-plan --dispatch
python3 -I -B run_campaign2.py isolate --study starter-a --use-plan --launch
python3 -I -B run_campaign2.py setup --study starter-a --use-plan --launch
```

Only after verifying the scripted cues use `register-images --study starter-a --use-plan --seal --direction x,y,x2,y2 --context x,y,x2,y2` with the same command prefix. Use the two measured half-open pixel rectangles, or `unavailable` for a missing or inseparable case. Freeze the full order before exposing a new game image.

```sh
python3 -I -B run_campaign2.py fixed --study starter-a --use-plan --dispatch
python3 -I -B run_campaign2.py play --study starter-a --use-plan --launch --dispatch
```

In setup and play, `--unit` followed by the next registered export name restricts the invocation to that unit. Earlier stages cannot be repeated. A clean exit between units is resumable. An unexpected interruption is a safety stop. A preflight access denial may require the owner to unlock the Mac, then `unlocked --study starter-a --use-plan`. Only an established consent or unrenewable session problem permits `recover --study starter-a --use-plan --interactive` on the same issued registration before sampling. A successful recovery does not create another clock. An owner-issued stop between commands can close an active grant via `settle-stop --study starter-a --close`. An explicit post-closure owner request to sign out uses `disconnect --study starter-a --revoke-simulator`. Never disconnect as study cleanup.

## Sealed private review

Run only after closure. `verify` and `report` open the roots read-only with credentials, network, children and writes forbidden. Verification repeats the historical analysis, validates stage order and earlier chain heads, checks each retired export, replays inputs and receipts, checks availability exclusions and reconciles a second calculation starting from the source journals. If a writer, interrupted build or missing file prevents replay, report that specific gap. Never rebuild missing evidence.

```sh
python3 -I -B run_campaign2.py verify --study starter-a --offline
python3 -I -B run_campaign2.py report --study starter-a --offline
```

Three single-use writer operations have a separate purpose. All target only new files in `~/coo-verification/c2-a` with the seal journal pinned to the collection. None can start a player, contact an endpoint or read a credential.

1. `python3 -I -B run_campaign2.py publish --study starter-a --first-reading` publishes `records/visible.html` and `records/answers.html`. Open those only. The actor page presents decisions and delivered actions. The other shows shuffled answers, withholding the expected condition. Fictional identifiers conceal the assignment in the initial reading. Exposure to known results must be disclosed.
2. `python3 -I -B run_campaign2.py observe --study starter-a --seal` takes the builder's bounded JSON on stdin. Use the exact schema validated by [the viewer](../campaign2/viewer.py). One category per answer or a two-part plant and age code. Record at least one indexed observation per actual playback. This seals `seals/observations.json`. An independent reviewer must keep a separate reading.
3. `python3 -I -B run_campaign2.py join --study starter-a --publish` writes `records/joined.html`, `records/metrics.json` and `records/report.md`. All reports rebuild deterministically. The available, targeted, compatible and witnessed choices are separate columns. Repeated keys flagged by the [tabulator](../campaign2/evaluation.py) are candidates for inspection only. Check the first five deliveries in each world and the censored tails. Read the applicable [scoring rules](Campaign-2-Starter-A.md) before interpretation.
