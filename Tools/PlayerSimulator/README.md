# Caves of Ooo player simulator

## Stage B v2 closed · C2.51

Collection has ended. The following command is read-only on the collection Mac. Run from `Tools/PlayerSimulator` with the existing interpreter. It checks registration, the pilot, replay, shutdown, the outer release and the closed budget without launching the game, opening a subscription session or sending a request.

```sh
.local/astra-auth/bin/python3 -I -B run_p4_b2.py audit --study c2-p4-stage-b-v2
```

The [closeout](Docs/Phase-Ledger.md#campaign-2--c251--stage-b-v2-verified-closeout) records the pinned versions. The local `preliminary` reader returns only action views and inputs. The private post-closure `timeline` links each delivered choice to the updater's second image in `after`. The next choice's last view is a separate refresh. Never publish those records. All previous operating instructions are historical. Stop for independent review.

## Stage B v4 · C2.50

The [one-study protocol](Docs/Phase-4-Stage-B2.md) defines the release, prerequisites and emergency stop. The earlier runner and the fixture identity cannot operate the fresh grant. From `Tools/PlayerSimulator` the default invocation is read-only. Use the [existing test environment](#offline-acquisition-checks) for the integration checks.

```sh
.local/astra-auth/bin/python3 -I -B run_p4_b2.py
PY="$HOME/.cache/uv/archive-v0/qGReww0sY7iPfDtpGCY4G/bin/python3"
for pattern in 'test_p4_b2.py' 'test_p4_v4*.py' 'test_p4_stage_b*.py' 'test_phase4_live*.py' 'test_subscription_stream.py' 'test_isolation.py' 'test_shutdown*.py'
do
  "$PY" -B -m unittest discover -s tests -p "$pattern" -q || exit 1
done
```

After enrollment use `.local/astra-auth/bin/python3 -I -B run_p4_b2.py status --study c2-p4-stage-b-v2` between commands. The `audit` reader verifies the closed ledger. A verified halted prefix stays incomplete. Private gameplay cards and the detailed memory timeline stay on the collection Mac.

## Offline Stage B repair

**C2.49 · Stop for independent review.** Read the [results and limitations](Docs/Phase-4-Stage-B-Repair.md). Stage B is closed. Do not use the historical runner to resume it. `p4_stage_b_v2` is for offline fixtures only.

Run from `Tools/PlayerSimulator` with the existing [offline test environment](#offline-acquisition-checks). A skipped schema test is incomplete. The following 131 tests use temporary fixtures, including simulated provider responses and product domains. For just the 11 closeout tests, use the pattern `test_p4_v4_closeout.py`.

```sh
PY="$HOME/.cache/uv/archive-v0/qGReww0sY7iPfDtpGCY4G/bin/python3"
for pattern in 'test_p4_v4*.py' 'test_p4_stage_b*.py' 'test_p4_acquisition*.py' \
  'test_p4_restart*.py' 'test_phase4_first_close.py' 'test_phase4_live*.py' \
  'test_phase4_recovery.py' 'test_subscription_stream.py' 'test_isolation.py' 'test_shutdown*.py'
do
  "$PY" -B -m unittest discover -s tests -p "$pattern" -q || exit 1
done
```

On the original collection Mac only, these offline checks require the enrolled interpreter and preserved archives. Keep the results local. The last command returns a partial audit pinned to the one frozen halt. Expect `completed=false`, `remaining=0` and `post_exit=missing` even though both shutdowns verify.

```sh
P=.local/astra-auth/bin/python3
"$P" -I -B Review/phase4_first.py --offline
"$P" -I -B Review/p4_restart_report.py audit --offline
"$P" -I -B Review/p4_restart_report.py report --offline >/dev/null
"$P" -I -B Review/p4_stage_b.py --offline
```

## Offline acquisition checks

**C2.47 · Review only.** Read the [repair, comparison and limitations](Docs/Phase-4-Acquisition-Repair.md). No model, game, sign-in or enrollment is needed. Use `Tools/PlayerSimulator` as the working directory. Use an existing Python 3.12 environment with Pillow 12.1.1 and jsonschema 4.26.0, plus local Tesseract 5.5.1 with English data. `PY` below names the already provisioned offline test interpreter on the collection Mac. On another machine set it to the equivalent interpreter.

```sh
PY="$HOME/.cache/uv/archive-v0/qGReww0sY7iPfDtpGCY4G/bin/python3"
for pattern in 'test_p4_acquisition*.py' 'test_p4_restart*.py' 'test_phase4_first_close.py'
do
  "$PY" -B -m unittest discover -s tests -p "$pattern" -v || exit 1
done
```

The following require the original Mac, private collections and enrolled interpreter. The first three replay historical records without new recognition. The fourth reviews the recorded setup. The final comparison runs new, local text recognition on the permitted pairs and includes the isolated old checks. Keep all outputs local.

```sh
P=.local/astra-auth/bin/python3
"$P" -I -B Review/phase4_first.py --offline
"$P" -I -B Review/p4_restart_report.py audit --offline
"$P" -I -B Review/p4_restart_report.py report --offline
"$P" -I -B Review/p4_transfer.py --offline
"$P" -I -B Review/p4_acquisition.py --offline summary
```

`summary` requires the checksum-bound private grade sheet at `.local/stage-a-v1/grades.json`. `baseline` runs the older diagnostic alone without labels. `private` emits sensitive per-edit receipts for local review only. No command writes to a study. Earlier release and launch instructions below are historical.

## Campaign 2 · C2.46 · Phase 4 results

The [formal report](Docs/Phase-4-Restart-Results.md) follows two autonomous players through 112 decisions, explains why none of their proposed notes reached a later choice and identifies the missing transfer control. **Collection is closed for independent review.** Use the playback and verification instructions below.

## Campaign 2 · C2.45 · Closed Phase 4 restart

**Stop for review.** Both Phase 4 grants are closed. On the collection Mac, open `~/coo-verification/c2-p4-2/records/phase4-playback.html` locally, keeping the directory together. Select A or D and use the arrow keys. Each pair shows the exact selection screen and settled consequence. Expand the evidence to see recent input, supplied notes, applied edits and rejected proposals separately. The selector also received its prior selection view when available. The two original preliminary accounts are preserved in the formal report. Keep all private outputs local.

From `Tools/PlayerSimulator` the following commands read the sealed record, with no access to credentials, network, games or fresh text recognition.

```sh
. .local/astra-auth/bin/activate
python3 -I -B Review/p4_restart_report.py audit --offline
python3 -I -B Review/p4_restart_report.py report --offline
python3 -I -B Review/p4_restart_report.py windows --offline
python3 -B -m unittest discover -s tests -p 'test_p4_restart_report.py' -v
```

`audit` checks the release, receipts, pilot, native recordings, comparison exclusion, accounting and retirement. `report` verifies both original accounts, chain of review, memory counts, actual inputs, rejected wording and local viewer. `windows` reconstructs the five prompt variants on D’s recorded post-opening states without requesting any answers. Optional `deck`, `joined` and `decisions` expose the underlying review on this Mac only. The earlier launch instructions are historical. The next section’s offline tests still reproduce the corrected schema.

## Campaign 2 · C2.44 · Corrected Phase 4 study

[c2-p4-first-v2 operating supplement](Docs/Phase-4-Restart.md). From this directory use the original Mac environment. These commands check the plan and the actual outbound grammar on artificial responses, with no sign-in, game or model.

```sh
. .local/astra-auth/bin/activate
python3 -I -B run_p4_restart.py
uv run --offline --with jsonschema==4.26.0 --with pillow==12.1.1 --python .local/astra-auth/bin/python3 python -B -m unittest discover -s tests -p 'test_p4_restart*.py' -v
```

The validator runs only in the separate offline test environment. During the registered grant the emergency command is `.local/astra-auth/bin/python3 -I -B run_p4_restart.py stop --study c2-p4-first-v2`. Between operations use `status` in place of `stop` for read-only accounting. Keep the first release frozen for its own reader.

## Campaign 2 · C2.43 · First Phase 4 study closed

[Results, accounting and review recommendation](Docs/Phase-4-First-Results.md) · [handoff](HANDOFF.md). Five isolation launches passed. The first artificial pilot update referenced absent memories. The grant closed before gameplay. All live instructions below are historical. **No active authorization.**

Run the synthetic regression here with the existing environment. The final two read-only commands require the original private collection on the Mac. A successful incident check means the recorded rejection was reproduced.

```sh
. .local/astra-auth/bin/activate
python3 -B -m unittest discover -s tests -p 'test_phase4_first_close.py' -v
python3 -I -B run_phase4_live.py status --study c2-p4-first-v1
python3 -I -B Review/phase4_first.py --offline
```

## Campaign 2 · C2.42 · Scoped first study release

See [the grant, execution order and exclusion rules](Docs/Phase-4-First-Protocol.md). From this directory use the existing registered simulator environment. Keep the private recording on the collection machine. These commands do not launch Unity or contact the provider.

```sh
. .local/astra-auth/bin/activate
python3 -I -B run_phase4_live.py
python3 -B -m unittest discover -s tests -p 'test_phase4_live*.py'
python3 -B -m phase4.live.check
```

The last check compiles the current pinned C# tree against the installed Unity template in a disposable directory. It requires the matching game sources, .NET SDK and the registered Mac setup. During the study the independent emergency command is `python3 -I -B run_phase4_live.py stop --study c2-p4-first-v1`. For read-only accounting between stages use `python3 -I -B run_phase4_live.py status --study c2-p4-first-v1`. No other grant is open.

## Campaign 2 · C2.41 · Phase 4 live runner

The [first study](Docs/Phase-4-Live-Plan.md) was authorized separately. Only its preparation is implemented at this checkpoint. Run `python3 -B -m unittest discover -s tests -p 'test_phase4_live*.py'` from this directory in the simulator environment. All responses in these tests are substitutes. The prior offline instructions below remain reproducible.

## Campaign 2 · Phase 4 · Offline implementation

The [first study proposal](Docs/Phase-4-Live-Plan.md) awaits separate permission. No live runner is enabled. The prospective [game condition](phase4/game-v1.json) is `6f9349af2`. Keep earlier players, grants and evidence sealed.

From `Tools/PlayerSimulator` use Python 3.12 and [the existing environment](#install-and-verify-offline) with `requirements.txt`. On the recording Mac use `. .local/astra-auth/bin/activate`. These commands use no account, model or game. The read-only reports require the flags shown.

```sh
python3 -I -B run_phase4.py memory --offline
python3 -I -B run_phase4.py controls --offline
python3 -I -B run_phase4.py choices --offline
python3 -I -B run_phase4.py cases --offline
python3 -I -B run_phase4.py capacity --offline
python3 -I -B run_phase4.py plan --offline
python3 -B -m unittest discover -s tests -p test_phase4_plan.py
```

See [4A–4D evidence and limitations](Docs/Phase-4.md), [memory comparisons](Docs/Phase-4-Memory.md), [ledger](Docs/Phase-Ledger.md) and [handoff](HANDOFF.md). Select tests according to the affected boundary. The complete Phase 4 suite uses `-p 'test_phase4*.py'`. Tesseract 5 English is optional for the fresh recognition check. The saved receipts work offline without it. The optional standalone rule checks require a cached .NET toolchain and are independent of the Python reports.

Use [Phase 3.5 recovery and reporting](Docs/Phase-4.md#recovery-and-reporting) for every future release. Separate the study permission from its verification level. The historical notes below grant no new access.

### C2.30 · Phase 3.5 · Offline recovery and reporting

**Stopped for review.** Steven accepted the gaps in [Phase 3](Docs/Campaign-2-Finish-B-Results.md). The [Phase 3.5 brief](Docs/Player-Simulator-Checkpointing-and-Recovery.md) applies prospectively. All grants remain closed. Older instructions below are historical.

From `Tools/PlayerSimulator` in the [offline environment](#install-and-verify-offline), run the one-life example and focused checks. On the recording Mac use `. .local/astra-auth/bin/activate`. No account access is needed. The example uses a temporary synthetic store. It prints only the selected cards and anonymous image references, which expire with the fixture.

```sh
python3 -I -B Review/recovery_example.py --offline
python3 -B -m unittest discover -s tests -p test_finish_b.py
python3 -B -m unittest discover -s tests -p test_recovery.py
```

#### Plan and recover

Before a future study, use [prepare](Review/recovery.py) with its dry summary. Save the returned plan in the existing `qualified` assignment entry before any launch. The example below reads only the roster template. It reports **Standard** and withholds eligibility because no current safety proof was supplied.

```python
from finish_b.plan import summary
from Review.recovery import prepare

work = {"trial": {"mode": "autonomous", "arm": "example"}}
print(prepare(summary(), work, {"routine"}, {})["verification"]["trial"])
```

* Register each arm separately. `controlled` requires advance `match` criteria, including synchronized randomness where material. Set `exact=True` only for required pixels. `autonomous` preserves natural variation. Check the intended view, delivery and consequences. Never switch modes after an outcome. Declare dependent work in `depends`. A different consequential result excludes the continuation and its dependents. Continue only separately funded, permitted work in original order.
* Record [verification](Review/recovery.py) again before recovery. Use `outage` only under a registered `bounded_503` policy. Quick needs an unchanged approved `release` and current proof. Routine edits use Standard. A phase label alone adds no comprehensive gate. A new `campaign` or material `saves`, `isolation`, `authorization`, `accounting` or `delivery` change requires Comprehensive validation of that dependency. Keep existing release requirements. Supply `validated` only for the level actually completed. Unknown scope, a stop, uncertain delivery or conflicting records block dispatch.
* For a future locked study, `recovery(book, run, plan.BY_ID, checks, watermark=current, changes=changes, checkpoint=point, memory=life)` reads the usage journal, launch deadline and settled receipts. Supply existing current safety results, the independently reconciled watermark and any verified checkpoint reference (`identity`, `decision`, `sha256`, `verified`). Use the already restored per-life memory if registered. See the [fixture](tests/test_recovery.py). The summary is private. `views` identifies the last submitted pair. `context` contains the post-action presentation and up to eight genuine inputs. Keep the source frame, attention record, memory heads and spending information private. A replay count estimates physical work only. Automatic restoration stays off.

#### Two reporting tracks

Register both before play. The current agent calls `Review.life.preliminary(book, run, plan.BY_ID)` at the first stable life exit, then writes to Steven in this conversation without waiting for another player or unrelated grading. [The reader](Review/life.py) selects only the submitted views and confirmed actions, pauses or explicit gaps. Respect any embargo and announce its restriction and release point. Never substitute an unrestricted or later image.

**Track A template · Preliminary · player-visible evidence only** — In 100–200 words give the alias and completeness, opening choice, obstacle or recovery, any supported discovery or detour, and ending by decision range. Flag gaps. Separate visible changes from possible explanations. End with a concrete design question where warranted.

**Synthetic Track A · Preliminary · player-visible evidence only**

Session RA2A27E21 ended voluntarily. At 1 the player pressed Right with an orange marker visible in a row of rings. At 2 the marker was still in the same place and the player paused. At 3 the player tried Right again. The final view at 4 looked the same, and the player stopped. The repeat could have been a check for delayed movement. The sequence also fits two ordinary attempts to move. There is no visible detour or discovery here, and no evidence of why the player stopped. How could the screen distinguish a blocked move from a command that took effect without moving the marker?

Preserve that message verbatim outside memory, runs, test selection, blind materials and scoring. Use a clean review context or seal that life’s preregistered visible notes first. Disclose exposure. The same observer cannot claim independence.

**Track B** follows collection closure. The assigned reviewer seals visible observations and shuffled grading before joining conditions and private measurements. The reporting agent uses the verified original records, then `Review.life.compare` to keep corrections beside Track A. Report exclusions, alternatives and whether causal comparison is supported.

**Synthetic Track B** — At 1–3 the unchanged marker is **confirmed**. The suggestion of no effect is **revised** because the synthetic record includes one unit of damage. Which input caused it and why the player repeated Right remain **unresolved**. One artificial sequence cannot establish a treatment effect.

### C2.29 · Phase 3 closed for independent review

All live grants are closed. Start with [the private reading order and reproduction commands](Docs/Campaign-2-Finish-B-Audit.md#c228--visible-reading-and-joined-consequences), then see [all four lives and control results](Docs/Campaign-2-Finish-B-Results.md) and [World 2 by decision](Docs/Campaign-2-World-2.md). The proposed Phase 3.5 assignment is on hold. No older launch instructions are active.

### C2.28 · World 2 play and sealed first reading

Read [the World 2 playthroughs](Docs/Campaign-2-World-2.md) after opening the local anonymous playback. `python3 -I -B Review/finish-b.py --offline` reproduces the movement, pixel and display-name tables from the sealed join on the recording Mac. Keep the original scores.

### C2.27 · Starter B collection closed with both World 2 lives

The completion grant is closed. Run `python3 -I -B run_finish_b.py verify --offline` and `python3 -I -B Review/check-build-recovery.py --offline` in the recording environment. See the [completion record](Docs/Campaign-2-Finish-B-Audit.md) for the one approved exception. Earlier launch commands are historical only.

### C2.26 · Rehearsed the interrupted life and gameplay-first completion

Use [the execution record](Docs/Campaign-2-Finish-B-Audit.md) and `python3 -I -B run_finish_b.py status --offline`. Keep both earlier grants closed. Use `python3 -I -B run_finish_b.py stop --study finish-b` to request a stop during the new grant.

### C2.25 · New grant for the unattempted suffix

[Completion grant](Docs/Campaign-2-Finish-B.md) · [Audit and checks](Docs/Campaign-2-Finish-B-Audit.md). The earlier B closure remains final. Use `python3 -B -m unittest discover -s tests -p test_finish_b.py` for these offline controls.

### C2.24 · Phase 3 stopped for independent review

**Stop for independent review.** Read [the Starter B field report](Docs/Campaign-2-Starter-B-Results.md) and [interruption ledger](Docs/Campaign-2-B-Audit.md#starter-b-closed). Start with `~/coo-verification/c2-b-review/visible.html` on the recording Mac. The report maps moments to the private joined replay and gives exact reproduction steps. No remaining live assignments.

### C2.23 · Reconstruct changes between the screen and the key

On the recording Mac use `. .local/astra-auth/bin/activate` and `python3 -I -B Review/starter-b.py analysis --offline`. The [read-only analysis](Docs/Campaign-2-B-Audit.md#offline-measurements) first verifies the review seal. `sh Review/offline.sh` includes all seven interruption tests without private data.

### C2.22 · Starter B closed after 169 gameplay decisions

**B is closed.** No live action or cleanup. From this directory on the recording Mac use `. .local/astra-auth/bin/activate`, `python3 -I -B Review/starter-b.py pages --offline`, then `node Review/replay-campaign2.cjs --starter-b-index`. See [the interruption and reproduction commands](Docs/Campaign-2-B-Audit.md#starter-b-closed). Open `~/coo-verification/c2-b-review/visible.html` first, then `joined.html`.

### C2.21 · Gameplay first, 499 assignments intact

From the simulator directory use `. .local/astra-auth/bin/activate` on the recording Mac. `python3 -I -B run_starter_b.py plan --dry-run` shows the 499 assigned slots by block. `python3 -I -B run_starter_b.py rehearse --fixture synthetic --offline` exercises them without a game, account or network. Use the [prospective protocol](Docs/Campaign-2-Starter-B-Protocol.md) and [audit](Docs/Campaign-2-B-Audit.md) for scope, one-time owner steps and offline checks. All shutdown diagnostics are complete.

### C2.20 · Measured exit policy and shortened validation

`python3 -I -B run_shutdown.py verify --offline` replays the new measurements. See [the audit](Docs/Campaign-2-B-Audit.md) for the revised 32-start total and safety checks.

### C2.19 · First delayed writes and a rejected seal

`python3 -I -B run_shutdown.py incident --offline` verifies the three failed-leg starts. The [audit](Docs/Campaign-2-B-Audit.md) records the observed timing, preserved failure, and bound continuation.

### C2.18 · Prospective shutdown matrix

`python3 -I -B run_shutdown.py plan --offline` lists the [finite investigation](Docs/Campaign-2-B-Audit.md). The diagnostic reader and tests require no account or running game.

### C2.17 · Shutdown investigation authorized

See [the diagnostic audit](Docs/Campaign-2-B-Audit.md). `python3 -I -B Review/starter-a.py screen --offline` analyzes recorded scripted images. It cannot run a game or model.

### C2.16 · Private replay of scripted controls

On the recording Mac, use `python3 -I -B Review/starter-a.py pages --offline` then `node Review/replay-campaign2.cjs --stop-index`. See [local playback](Docs/Campaign-2-Stop.md#local-playback-of-the-surviving-controls).

### C2.15 · Independent replay of the interrupted run

Use `python3 -I -B Review/starter-a.py verify --offline` and `python3 -I -B Review/starter-a.py report --offline` on the recording Mac. See the [stop analysis](Docs/Campaign-2-Stop.md#read-only-replay-of-the-stop).

### C2.14 · Starter A closed at the sibling check

**Collection closed.** The [safety stop](Docs/Campaign-2-Stop.md) overrides earlier execution directions. Use `python3 -I -B run_campaign2.py status --study starter-a --offline`. The ordinary end-to-end verifier must reject this unfinished export.

### C2.13 · Last rehearsal and native compilation

Use `python3 -I -B Review/check-campaign2.py` for the pinned driver compiler check. See [the audit](Docs/Campaign-2-Audit.md) for the historical checks, current owner-only procedure and replay commands. The one-time enrollment binds one clean revision.

### C2.12 · Synthetic state comparisons and Caves coverage

`python3 -I -B run_campaign2.py state-fixtures --offline` and `python3 -I -B run_campaign2.py case-fixtures --offline` exercise the [synthetic comparisons and coverage matrix](Docs/Campaign-2-State.md#offline-results).

### C2.11 · Bounded within-life state and choices

Read the [offline state protocol](Docs/Campaign-2-State.md). `python3 -B -m unittest discover -s tests -p 'test_campaign2_memory.py'` checks reconstruction and isolation.

### C2.10 · Staged review and reproducible scoring

After closure use `python3 -I -B run_campaign2.py verify --study starter-a --offline`. Only after [the one-time reading](Docs/Campaign-2-Audit.md#sealed-private-review) use `python3 -I -B run_campaign2.py report --study starter-a --offline`.

### C2.09 · Owner controls and complete request rehearsal

Run `python3 -I -B Review/campaign2-processes.py` separately from `sh Review/offline.sh`, then `python3 -I -B run_campaign2.py rehearse --fixture synthetic --offline`. See [owner operations](Docs/Campaign-2-Audit.md#synthetic-and-owner-commands) for the distinct opt-ins and stop.

### C2.08 · Playback 2 and independent recount

Run `node Review/replay-campaign2.cjs` and the [Campaign 2 checks](Docs/Campaign-2-Audit.md#safe-checks). [Playback and clocks](Docs/Campaign-2-Audit.md#playback-2-and-independent-counts) documents the evidence boundary.

### C2.07 · Bounded autonomous controller and fixed tasks

[Starter A scoring](Docs/Campaign-2-Starter-A.md) defines the endpoints before sampling. Test fixed images, sequence delivery, recorded replay and failure veto via `python3 -B -m unittest discover -s tests -p 'test_campaign2_player.py'`.

### C2.06 · Snapshot and delivery checks

See [restoration and investigator channel](Docs/Campaign-2-Audit.md#restoration-and-investigator-channel) for the fixed controls and evidence standard. Exercise the offline bridge with `python3 -B -m unittest discover -s tests -p 'test_campaign2_game.py'`.

### C2.05 · Disposable exports and registration

Check the export without opening Unity using `python3 -I -B Review/check-campaign2.py` on the pinned Mac. See [operations and prerequisites](Docs/Campaign-2-Audit.md#disposable-export-and-clocks).

### C2.04 · Historical timing and negative controls

Run `python3 -I -B run_campaign2.py history --offline` only with the original closed stores. The [retrospective](Docs/Campaign-2-Retrospective.md) discloses the builder’s prior exposure and shows all sampled bindings.

### C2.03 · Public views and action contracts

Use [request and visual policies](Docs/Campaign-2-Audit.md#request-and-visual-policies) and `python3 -B -m unittest discover -s tests -p 'test_campaign2*.py'`. The original subscription suite checks the unchanged default grammar.

### C2.02 · Protected grant, storage and stop

Check idle status with `python3 -I -B run_campaign2.py status --offline`. During active work the independent command `python3 -I -B run_campaign2.py stop --study starter-a` permanently stops new work. See [interruption handling](Docs/Campaign-2-Audit.md#grant-and-interruption).

### C2.01 · Historical integrity and returning account

See [Campaign 2](Docs/Campaign-2-Audit.md) for the authorization and returning sign-in design. Run `python3 -I -B run_campaign2.py` for a dry plan or `python3 -I -B run_campaign2.py doctor --offline`. The first checkpoint has no live command. Historical sections below apply to their original studies.

**Astra subscription study closed for independent review.** Start with the [private recording guide and audit](Docs/Astra-Subscription-Audit.md) and [handoff](HANDOFF.md). Review the visible sequences before the [decision](Docs/Astra-Subscription-Findings.md) or [live comparison](Docs/Astra-Subscription-Live.md). Both real lives and all 199 assigned attempts are closed. The [protocol](Docs/Astra-Subscription-Protocol.md) records the original opt-in process. The local default is unchanged.

From the installed environment in `Tools/PlayerSimulator`, the first command uses only repository fixtures. The second command requires all three closed recording roots on the Mac and refuses network, child processes and file writes.

```sh
python3 -B -m unittest discover -s tests -p 'test_subscription*.py'
python3 -I -B run_subscription.py parity
```

On the recording Mac, use these read-only checks after your visible pass. They use the local records without signing in, running the game or sending a request.

```sh
python3 -I -B run_subscription.py status
python3 -I -B run_subscription.py reference
python3 -I -B run_subscription.py verify
python3 -I -B run_subscription.py compare
python3 -I -B run_subscription.py report
```

`reference` reads the historical API pair. `verify` audits both archives and all receipts, including the unsuccessful pilots. `compare` scores the fixed draws and `report` compares play, latency and delivery. Keep their output private.

For the optional macOS tests install a separate environment. It uses the native Keychain and verifies signed ID tokens locally. No API key, shell profile, Codex sign-in or Unity session is required.

```sh
python3 -m venv .local/astra-auth
.local/astra-auth/bin/python3 -I -B -m pip --isolated install --only-binary=:all: -r requirements-subscription.txt
.local/astra-auth/bin/python3 -B -m unittest discover -s tests -p 'test_subscription*.py'
```

**Recording Mac only.** The study is enrolled once in `~/coo-verification/player-astra-plan-v1`. Do not re-enroll, move, reconnect or reset it for review. The initial sign-in used the optional interpreter with `run_subscription.py connect`, a separate local browser tab and **Continue with ChatGPT**. ChatGPT **Settings → Usage → App limits → Manage limits** was the owner control for a weekly cap of 10% or lower if offered. The simulator required confirmation that additional credits were disabled. Never share credentials or callback URLs.

The same entry point accepts `catalog` for an authenticated model-list check without generation. `disconnect` revokes the renewable session and clears local tokens while retaining the registration for future sign-in. If remote revocation is unconfirmed, disconnect the app in ChatGPT Settings. To stop independently of the worker lock, use the local stop button or `python3 -I -B run_subscription.py stop`. The stop is permanent for this study. Already sent requests and keys cannot be recalled.

**The six-way investigation has stopped for independent review.** Start with the [handoff](HANDOFF.md) and [offline checks](Docs/Six-Way-Audit.md#reproduce-without-a-model-or-game). Inspect the unlabelled playback before the [comparison](Docs/Six-Way-Findings.md) or [live evidence](Docs/Six-Way-Live.md). Use `python3 -I -B run_six.py dry` to inspect the original schedule. The private study is closed. No cloud credential is required for review. The historical commands still use the zero-cost local provider.

**Campaign 1.5 has stopped for independent review.** Begin with the [review instructions](Docs/README.md#independent-review-of-campaign-15). See the [guide](Docs/Campaign-1.5-Player-Simulator-Implementation-Guide.md), [historical audit](Docs/Campaign-1.5-Baseline.md), [findings](Docs/Campaign-1.5-Findings.md) and [handoff](HANDOFF.md). Both campaigns are closed. Never append to them or regenerate their reports.

Campaign 1 runs a fresh player from rendered frames. It uses a **virtual keyboard inside a private Unity standalone**. There is no OS input or desktop capture. Live data stays on this Mac. See [handoff](HANDOFF.md), [brief](Docs/Caves-of-Ooo-Player-Simulator-Agent-Prompt.md), [acceptance ledger](Docs/Phase-Ledger.md) and [decisions](Docs/Architecture-Decisions.md).

## Install and verify offline

Use these checks on macOS and Linux. A pinned Pillow release can use different compression libraries. Replay checks both original PNG hashes, then the [versioned pixel conversion](player_sim/pixels.py). The exact archived images remain the inputs to request and wire verification. Keep the original fixture intact.

Use Python 3.12. From the repository root run the following. All other commands start in Tools/PlayerSimulator with this environment active.

```sh
cd Tools/PlayerSimulator
python3 -m venv .venv
source .venv/bin/activate
python3 -m pip install -r requirements.txt
python3 -m unittest discover -s tests
python3 -m player_sim doctor --config configs/local.json
python3 -m player_sim fixtures verify --suite caves
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --dry-run
python3 -m player_sim replay --run r07 --offline
python3 -m player_sim probe --run r07 --before-step 31 --offline
python3 -m player_sim compare --plan plans/tally.json --dry-run
python3 -m player_sim report --campaign fixture-demo --offline
python3 -m player_sim validate --plan plans/heldout.json --fixtures-only
```

After installation, `sh Review/offline.sh` runs the same suite and eight commands above plus the two pilot checks below. It reports every exit code on stderr and exits nonzero if any check fails. Append `> /dev/null` to keep only the summary. It uses separate Python processes with audit hooks that reject socket operations and child processes. They catch accidental access. They do not provide OS isolation.

[r07](fixtures/fixture-demo/r07/report.md) is a synthetic, one-decision excerpt. Its probe is a separate recording. Offline commands require no Unity, model server, credentials or paid calls. Compare and validate check the example plans only. The holdout check covers the registered fixture IDs, with no claim of validation on people.

## Local game and inference

New assignments accept `--viewport 1280x800` (default) or `--viewport 1024x640` with either profile. Select `--history 0`, `--history 1` or `--history 8` independently from `--previous` or `--no-previous`. The combined layout with eight inputs and the previous screenshot is the reference. The separate turns layout needs both a prior frame and a retained input. Inspect settings with `--dry-run` before a new authorized trial.

### Pilot checks with no live services

```sh
python3 -m player_sim compare --plan plans/pilot-v15.json --dry-run
python3 -m player_sim pilot fixture --offline
```

The first command lists all registered groups, randomized order, seeds, paired conditions, settings, destinations and cost ceilings. The second executes two shuffled synthetic trials in temporary directories. It checks exact wire replay, duplicate reuse, an absent partner and a changed starting point. Neither command generates gameplay evidence.

### Campaign 1.5 evidence on the recording Mac

Start with the [protocol](Docs/Campaign-1.5-Protocol.md) and the visible sequences. Keep investigator data closed during a first visual review. All paths in the following offline checks point to already recorded data. Missing private data is a dependency, never an invitation to rebuild a historical run.

Open each local `pilot-v15/life-*/visible.html` first. For the subsequent review use `~/coo-verification/player-simulator-v15/study-v15/catalog/index.html`. Open as a local file. No server is needed. Select a session or origin and use the arrow keys to move through the recordings. Click a frame for native size. The URL fragment identifies the assignment. Reveal investigator evidence only after the first pass. That switch exposes the pre-press image, controls, links to measurements and buttons for the same-seed comparisons. Static responses have no dispatch or result. An unavailable frame stays blank.

For the retained pilot plus the historical water control, run `sh Review/offline.sh --recordings`. This mode adds Python audit checks for writes and filesystem changes. Its output includes private paths. Keep it on the recording Mac. Use the [pinned snapshot](Docs/Campaign-1.5-Baseline.md#read-only-reproduction) for the complete historical audit. For a narrower check use one of the following commands.

```sh
python3 -B -m player_sim report --campaign pilot-v15 --offline --check
python3 -B -m player_sim audit-pilot --offline --check
```

The second command also checks retained apps, isolation, operator sequences, archived choices, costs and the local catalog against its underlying evidence. It needs the complete private store. It does not rewrite any report. In the catalog, RGB change bounds are left, top, right and bottom in native pixels with the right and bottom excluded. Different pixels can reflect idle animation. The freshness assessment is a reviewer judgment. The single-use `--seal-notes FILE` operation is for the original recorder only. Never seal again during review.

```sh
python3 -m player_sim audit-instruments --offline
python3 -m player_sim pilot verify --group g01 --offline
python3 -m player_sim pilot review --group g01 --offline
```

Use the group ID from the ledger. The groups cover recent keys and frames (g01), diagnostic cue images (g02), weather (g03), last pre-dispatch refresh (g04) and capability tests (g05). Verification reconstructs the original byte-level model inputs and recorded responses. Review additionally checks the private classifications, source links and paired counts. Private material lives in `~/coo-verification/player-simulator-v15/study-v15/`. Look under `origins/<group>`, `<group>/registration.json` and `review/<group>.json`. A static fork has no delivered key or game outcome. The controlled schedule and raw render variants are under `r01`. Timing rows include separate host response times and engine ages. The delay and override fields exist only in the operator harness.

For provenance, the original collection used `python3 -m player_sim pilot register --offline` once after isolation. Registration writes the immutable plan and refuses existing work. A private operator sealed only permitted pre-action frames and keys. The single-use command was `python3 -m player_sim pilot sample --group g01 --live-model` with the allocated group substituted on each collection. It refuses missing or mismatched inputs. The archival commands above cannot invoke this path.

The measurement run used `python3 -m player_sim instruments --scripted --live-game`. After its four timed cold resumes, the operator supplied ordinary key names, one controlled sequence per line. `burst capture` records a stationary presentation series. `pair` followed by one chosen key or `pause` requests two presentations using the measured phase target. `finish` shuts down the owned process. This procedure creates fresh evidence and must never be used to check existing recordings. No repeated measurements are authorized by these examples.

### Water control

```sh
python3 -m unittest discover -s tests -p 'test_water*.py'
python3 -m player_sim audit-well --legacy guided-97538dc561df476294a19e3aa2ec6065 --offline
python3 -m player_sim audit-well --offline
```

The legacy command cross-checks the original evidence with both scorers. The other reads the separate [v2 plan](plans/well-v2.json), new build, operator declarations, quantities and free choice. Look at the linked occupied and vacated views before treating an empty-ground case as a departed person. A stable coordinate alone cannot establish occupancy.

The collection command was `python3 -m player_sim well --guided --live-game --live-model`. The `free OCCUPIED_BATCH BEARING` instruction submitted one stateless choice on the current and immediately preceding screens with the staged input history. The bearing and batch numbers stayed private. To freeze an operator comparison use `begin LABEL INTENT BEARING SOURCE OCCUPIED_BATCH VACATED_BATCH` before selecting a neighbor. Use `chat`, `cancel` or `pour`, a physical direction key, the intended item ID for a transfer or `-` otherwise. Use zeroes for an unverified empty tile. Each marked key carries the same declaration. Inspect P separately. Use `commit KEY` only on the proposed committing input. Use `end` to close a window and `finish` to end the recording. The measurement is evaluated against the entire sequence even when the final total looks correct.

### Worker pre-check

On a full checkout, `sh Review/worker.sh` copies the [core test runner](../EditModeRunner/README.md) to a fresh directory and keeps its logs. It needs a local .NET SDK with .NET 8 reference packs and the cached NUnit 3.14.0, NUnitLite 3.14.0 and Newtonsoft.Json 13.0.3 packages. NuGet sources are cleared. It compiles the additional investigator tests only into this copy. It never opens Unity or a player. The exit is nonzero if **either** suite has failures. See the [ledger](Docs/Phase-Ledger.md#campaign-15) for two observed failures among the existing tests. Stubs and the runner's deterministic hashing limit comparisons to the Editor.

### Autonomous development starts

The two one-time commands on the recording Mac were `python3 -m player_sim autonomous --assignment a01 --live-game --live-model` and then the same command with `a02`. These are collection commands. Never repeat them to reproduce a result. They use the shared registration and budget. Each start binds the neutral interest, combined request, full-size viewport, sampling base, ordinary world generation and 60-choice ceiling before building. There is no runtime task, seed override or continuation. Repeating a key is permitted. Only after play do the reports flag triples and alternating sequences for inspection.

Use [the public views first](#replay-and-review). The observer notes were sealed before reconciliation. The reviewed replay provides a private link to the last pre-press capture and its age at key-down. A long response alone does not mean the relevant information went stale.

### Private Mac setup

Use a clean checkout on macOS Apple Silicon with Xcode command line tools, a licensed Unity 6000.3.4f1 with Mac support in the Hub default location, the pinned Git objects, and a logged-in graphical session. Allow room for new builds, private trials and the model. The runner refuses to attach to an existing player. It creates a separate application, preferences domain and saves for each new life. Initial asset import may take several minutes. All five isolation launches must succeed before live play.

The default campaign is `pilot-v15`. Its registered groups share one ledger. Keep all Campaign 1 evidence in place and use the [pinned export](Docs/Campaign-1.5-Baseline.md#read-only-reproduction) to audit it. For a separate future playtest create an unused campaign name in a local copy of the config, then append `--config .local/trial.json` to the run and replay commands and use the new name for reporting. This example creates the file exclusively and prints the effective settings without launching anything.

```sh
mkdir -p .local
python3 - <<'PY'
import json, uuid
from pathlib import Path
cfg = json.loads(Path("configs/local.json").read_text())
cfg["campaign"] = "trial-" + uuid.uuid4().hex
with Path(".local/trial.json").open("x") as output:
    json.dump(cfg, output, indent=2)
PY
python3 -m player_sim run --scenario opening --profile curious --mode silent --max-decisions 80 --config .local/trial.json --dry-run
```

For a separately authorized trial on a fresh installation, the smallest live check is scripted isolation. It reserves two builds on the new trial ledger for five launches with no inference. During review on the recording Mac use only the offline audit commands below.

```sh
python3 -m player_sim isolate --config .local/trial.json --scripted --live-game
```

Use `python3 -m player_sim audit-isolation --offline` to recheck an existing local proof. It verifies the original launch, keyboard, screenshot and checkpoint files for all five runs. It does not start a process, read current preferences or inspect a live save. The launcher records a sibling digest and requires a match before completing each trial. An offline audit cannot repeat that real-time check.

For a recorded campaign add `--campaign pilot-v15` to both audit commands. The reviewer then follows the isolation digest in the roster and each original manifest. This continues to work if a later isolation trial replaces the current launch approval. Use the matching simulator revision and keep the original `iso-*` directory. After a new isolation trial, use a new campaign name for new play.

Use `python3 -m player_sim audit-builds --offline` if the original exports and binaries are still present. Add `--campaign pilot-v15` after all trials close to include those builds. This optional check reads only retained files. It checks the compiled identities, native helpers, build success lines, app digests, runtime script inventory and build-only driver. Removing the disposable builds prevents this audit but leaves recorded playback available.

The live baseline is local Qwen3-VL 8B Instruct Q4_K_M via Ollama 0.40.25. The service needs the exact model digest in [local.py](player_sim/local.py). Use a dedicated model store and loopback port. Do not repoint a shared server. The following example uses the existing private installation on this Mac. On a new machine, install the matching Mac CLI and its libraries under `$P/cli` first. The tested Darwin CLI archive has SHA-256 `156f23311c9c6fe4c103f9f8dcbb9333856993d670991ab77205cfe23eadd988`.

```sh
P="$HOME/coo-verification/sim-inference-d217"
env -i PATH="$PATH" HOME="$P" TMPDIR="$TMPDIR" OLLAMA_HOST=127.0.0.1:19571 \
  OLLAMA_NO_CLOUD=1 OLLAMA_NUM_PARALLEL=1 OLLAMA_KEEP_ALIVE=90s \
  GGML_METAL_TENSOR_DISABLE=1 OLLAMA_MODELS="$P/models" "$P/cli/ollama" serve
```

If the approved model is absent, record a blocker. The pilot has no download or cloud authorization. A different tag digest fails closed. There is no cloud fallback. The chosen server must be trusted. Do not run an HTTP forwarder on this port. Each request contains a neutral instruction, optional broad interest, public key grammar, at most eight recent inputs, one previous full frame when available and the current frame. Each application runs alone. Ctrl-C ends the runner and requests shutdown of its verified child. Keep failed runs for review.

The following standalone examples apply only to a separately authorized future trial. Do not use them to extend the current pilot.

```sh
python3 -m player_sim run --config .local/trial.json --scenario opening --profile curious --mode silent --max-decisions 80 --live-game --live-model
python3 -m player_sim run --config .local/trial.json --scenario opening --profile livelihood --mode silent --max-decisions 80 --live-game --live-model
```

Both baselines default to `--layout combined`. For the [separate engineering trial](plans/turns.json) add `--layout turns` to the curious command. The previous frame, actual prior action and current frame then occupy distinct messages. No additional history is sent.

For a separate, operator-guided verification, use the following. Type one physical Unity key or a chord such as `LeftShift Comma` at each prompt. Open the printed game image after each key. Use `pause` for one second without a key and `stop` to exit. No model calls or discovery credit.

```sh
python3 -m player_sim run --config .local/trial.json --scenario opening --profile curious --mode guided --max-decisions 180 --study well --live-game
```

The `--study well` flag records the [water comparison](plans/well.json) and its canonical digest before launch. Omit it for general guided play. It is unavailable in silent mode. Type `mark LABEL STATEMENT` before a key to record the current view and time in a private operator log without dispatching input. Use each label once. With one filled vessel, mark `context` after opening a neighboring ground menu with C and a direction and before trying the talk shortcut there. Reopen that same menu without moving. Mark `deliberate` before the explicit pour control. Stop immediately after its result. The scorer checks the prior declarations, selected directions, identity and amounts through the last input. Verify target occupancy and actual menu labels visually. Report any difference in setup. There is no automatic route to this case.

## Reading the new readiness evidence

Version 2 journals record the selected input, its dispatch, the observed press and release and the driver completion separately. The private pre-dispatch PNG and `input.N` show what remained at queue time. The sampled keyboard down follows a Unity update. Exact handler time is unavailable. A completed driver batch still has an unknown gameplay outcome until reconciliation.

An eight-second wait uses the Unity clock. A settled image must precede its deadline with no pending save or blocking effect and have a player turn or input-capable modal. The journal keeps pending, timed-out and unknown observations. A late transport acknowledgment also stops play. A separately journaled zero-input observation cannot authorize resumption. See [the decision log](Docs/Architecture-Decisions.md#017--monotonic-wait-gate-and-private-pre-dispatch-frame).

## Replay and review

The [configuration](configs/local.json) caps each silent run at 80 choices and each guided run at 180. Every launch reserves its entire decision window against 640 per campaign and 15 GiB of free build space against 96 GiB of cumulative reservations, including failed launches. This is an admission estimate for Unity, which runs outside the evidence directory. Evidence budgets are 1 GiB per run and 8 GiB per campaign. The elapsed limits are 40 minutes per run including build time and four hours total. Time and disk checks are at operation boundaries. Cleanup and an in-flight engine operation can overrun a boundary. No paid inference or automatic retries are enabled.

The two recorded lives are under `~/coo-verification/player-simulator-v15/pilot-v15/`. Playback verifies delivered PNGs, the public request, recorded action and ordered batches. It does not regenerate the world or ask for a new model decision.

```sh
python3 -m player_sim replay --run life-d5f7201b4ac84d4e95910fbdf34eebac --offline
python3 -m player_sim replay --run life-f96429e0c40b4a7f8c62979a2985ea34 --offline
python3 -m player_sim report --campaign pilot-v15 --offline --check
```

The following writes are **only for new, separately authorized recordings** with an unused campaign name. The live collection configuration and the offline commands must name the same campaign.

```sh
NEW_CAMPAIGN=$(python3 -c 'import json; print(json.load(open(".local/trial.json"))["campaign"])')
python3 -m player_sim replay --config .local/trial.json --run "$RUN_ID" --offline --visible-html
python3 -m player_sim observe --config .local/trial.json --run "$RUN_ID" --notes "$NOTES_JSON" --offline
python3 -m player_sim reconcile --config .local/trial.json --run "$RUN_ID" --offline
python3 -m player_sim report --config .local/trial.json --campaign "$NEW_CAMPAIGN" --offline
```

For a new observation, open the printed `visible.html`. It shows only views and inputs. Use the arrow keys and Space to compare before and after. Append `#4` to the URL to start at step 4. Supply one JSON object keyed by step number with short visible observations. The observe command creates a write-once record. Skip observe when the run is already sealed. Reconcile joins the separate receipts and writes `report.md`, `metrics.json` and `replay.html` with observation markers. The campaign report retains unreviewed and missing assignments. Technical acknowledgments establish keyboard events. Check the before and after views and effects for gameplay conclusions.

To inspect what went into an individual model decision, run `python3 -m player_sim replay --run "$RUN_ID" --before-step 4 --offline`. This reconstructs the public text, schema and ordered frame references from the pre-action record alone. The local paths and digest are for the reviewer. The provider received PNG bytes without paths. A guided session has no player model context.

Expand **Measured effects and original receipts** in a reviewed live replay for the two raw samples and the keyboard or player context when present. Key times are observations of Unity updates. The sampled input mode can stay Normal while Pause is visible. A lack of measured change does not exclude a menu or log change.

Use `python3 -m player_sim report --campaign pilot-v15 --offline --check` for read-only review of existing reports. It reconstructs the recorded decisions, reconciles the raw evidence and compares the saved metrics, Markdown and reviewed HTML without overwriting them. If `visible.html` is present it must also match the reconstruction from frames and inputs alone. It checks the roster, distinct save domains and budget log. Explicitly quarantined attempts remain excluded. A matching report can contain negative results.

For the original Campaign 1 audit keep the private `engineering/` sibling with its registered synthetic preflight. The read-only check matches reservations to individual calls, including quarantined requests and the earlier three-image calibration. Reported model tokens cover reconciled lives. The separate reservation totals also cover calls without usable results.

For an optional accelerated movie, install FFmpeg with drawtext and libx264 support. Run `python3 export_replay.py --run "$RUN_ID" --offline` after sealing. Add `--steps 1 5` to make a separate `replay-1-5.mp4` with the starting frame and all five resulting views. Each frame is held for two seconds. The key label beneath it names the input that preceded that frame. The PNGs and journal remain the reference for pixels and timing.

Do not commit live evidence, logs, saves, model files or identifiers from personal games. The store is private to the local account. An unresolved active.json blocks new launches. Check the exact child and its launch record before recovery. Inspect the final batch using `python3 -m player_sim delivery --run "$RUN_ID" --offline`. This command checks for a late input or completion without resending, releasing locks or declaring gameplay success. Keep ambiguous cases quarantined. Do not remove another process's lock, reset preferences or operate an existing session.
