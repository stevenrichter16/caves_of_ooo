# Development design laboratory

**DL-024 is active.** The builder is developing and playing the companion expedition and the repairs identified by the blind study. [Campaign, evidence and next action](DL-024.md)

**DL-023 remains paused by owner redirection.** The field-share, original counterweight trip and both neutral deliveries are preserved. The corrected Five withdrawal screen and final broad Unity rerun remain outstanding. [Builder checkpoint](DL-023.md#owner-checkpoint)

DL-023 follows one disputed count from Gantry to a missing sack of filter sand at Wellmeet. Three travelers started beside the same registrar and put the same market back to work. What they had to carry, give up or leave on the scales depended on the count they backed. [Three playable choices](DL-023.md#three-trips-from-the-same-registrar) · [Decision for review](DL-023.md#decision-for-review)

The reviewer accepted DL-022 and opened DL-023 to investigate how backing a side can change a later decision. A timber frame’s brand links an ordinary trip to Tine’s weir with a field still waiting behind a jammed catch. Both branches mended the weir. The detour also turned mire into oil and filled the traveler’s torch. [What each route cost](DL-022.md#the-two-choices-in-unity) · [Decision and first-visit evidence](DL-022.md#decision-for-review)

The reviewer accepted DL-021’s harvest hints. Two native travelers made different harvest choices at the same pitchpod and both paid for the cast and the cloak. The default hint now shows the immediate resin, the full yield, and the time the surviving roots need. [Paired first screens](evidence/2026-12-04-posy-harvest-choice/first-screens.md) · [Decision](DL-021.md#decision-for-review)

The reviewer accepted DL-020 and opened DL-021 to investigate what a player can infer before choosing a harvest. A field bed and a single long visit both let the traveler seal Perris’s cast and lacquer their worn cloak. The prepared return left ripe resin for later. The single visit finished 380 ticks sooner. [Three native journeys](evidence/2026-12-04-posy-camp/native/expedition.md) · [Decision](DL-020.md#decision-for-review)

The reviewer kept DL-019’s still intake and judged the learning challenge partly answered. At the Causeway, aiming mire at a field still made the same clay as a flask route in two paid actions versus six. Both kept the workshop oil and the traveler’s brine. A merchant offered one clay for three drams. [Decisions and outstanding teaching question](DL-019.md#decision-for-review) · [Field comparison](evidence/2026-12-03-pump-lesson/native/field-comparison.md)

The reviewer accepted DL-018 within its registered scope. Trimming the fallen cart saved its leather. After the harness burned, the player could leave or use the loosened wheel to open the original strongbox. [Campaign](DL-018.md) · [Three playable choices](evidence/2026-12-03-cart-setback/native/wheel-choices.md)

DL-017 was accepted within its registered scope. Lifting Morrowfast’s bridge boards can outfit a camp and delay a paid shipment. One earned traveler played through keeping the boards, relaying them, and waiting for the porter to cross. [Campaign](DL-017.md) · [Three choices on one booking](evidence/2026-12-03-west-bridge/freight/README.md)

DL-016 was accepted for the demonstrated replacement carriage. The recruited salt-carrier could complete the delivery and earn the pay herself. [Campaign](DL-016.md)

[DL-015 · Reading the dispatch yard](DL-015.md) lets the traveler read the original front mechanism before choosing an entrance. Both naturally earned conditions and all four keyboard routes are [recorded here](evidence/2026-12-03-dispatch-yard/README.md).

[DL-014 · The scribe’s last bottle](DL-014.md) tests whether a resident remembers who treated him and will share a scarce supply on a later visit.

[DL-013 · The timber road home](DL-013.md) compares two ways back from the abandoned peat works as the weather changes.

[DL-012 · Who gets the last standing row?](DL-012.md) follows a frontier gleaner and a grazer competing for one crop.

[DL-011 · A harvest to come back to](DL-011.md) compares picking one fruit from a standing vine with uprooting the full crop for seed. The [handoff](CODEX-HANDOFF.md) gives current branch, ownership and continuation details. [DL-010](DL-010.md) retains the earlier sound-diversion results and their limits.

## Earlier field campaign

[Field improvisation and creature attention](SECOND-CAMPAIGN.md) continued from lab baseline `b5f58389cf1c773697bff704eb7796f2b0123434`. Two new
player-facing rules are implemented: [bandage body cleanup](DL-008.md) and
[thrown-object clatter investigations](DL-009.md). The first expands an existing
resource choice; the second connects real thrown equipment to sound-hunter
movement without overriding audible living prey.

Core checks and selected native tests have executed: the final focused receipt
has **169 passed, 0 failed and 1 explicit generator skipped**. Revised native
field Play completed **15/15 checks**, and a bounded natural-cave transfer
completed **8/8**, both with 0 errors. The final instrumented field run also
passed 15/15. Earlier failed rechecks are retained; one crossing failure was
not reproduced and its cause remains unexplained. See [the field trial](FIELD-TRIAL.md) for
setup, failed predictions and the distinction between natural acquisition
and controlled stimuli. No human understanding or enjoyment claim is made.
The [current handoff](CODEX-HANDOFF.md) is the entry point for continuation.

The [first local campaign](LOCAL-CAMPAIGN.md) remains historical evidence:
existing-action experiments and the visible-station selection fix. Its accepted
receipts are not rerun counts or acceptance for this campaign. The original
cloud-environment section below likewise records history, not a current blocker.

## Historical field verification checkpoint

- DL008 core: 111 passed, including 45 new absorption cases; meaningful RED and
  a compiled fixed 20 mutant are retained.
- DL009 latest core: 23 passed, including the later legacy-definition opt-out
  correction. Its earlier 22-case snapshot remains separately recorded.
- [Final native focus](evidence/2026-12-01-field/native-tests/field-native-final-01.xml):
  169 passed, 0 failed, 1 explicit contract generator skipped. It includes the
  legacy-clatter and reader follow-ups; the earlier 168-pass snapshot remains
  historical. Skips and overlapping reruns are not extra passes.
- Native regression checkpoint: 383 passed, 1 `TonicPart.PreparedFood` failure.
  Restoring the two baseline stack files reproduces that exact failure with
  53 passes. This bounded comparator attributes the failure; it does not make
  the regression green or certify a full baseline build.
- [Final scripted native field Play](evidence/2026-12-01-field/native-play/07-field-final-complete/report.json):
  15/15 checks, 0 errors, including earned cord and dressing, real bleeding HP
  loss, one paid wait before hunter movement and in-session F5/F6 persistence.
  Each of five crossing inputs moved one cell for 10 ticks. Setup is disclosed.
- [Natural-cave Play](evidence/2026-12-01-field/native-play/06-natural-cave-complete/report.json):
  8/8 checks, 0 errors. An actual generated stalker investigates the thrown
  starter dagger; two real steps and pickup recover it for 30 ticks at HP 40.
  Other pack members were over 20 cells away, so competing pressure is untested.
- [Source parity](evidence/2026-12-01-field/final-source-parity.json) matches 25/25
  selected files; [clone restoration](evidence/2026-12-01-field/native-play/final-editor-restoration.json)
  records the clean original scene, inactive trial and cleared temporary save
  root. Full suite, device performance and human testing remain unqualified.
  Publication receipts remain root-owned in [the campaign record](SECOND-CAMPAIGN.md).

## Purpose and authority

The owner authorized this work on December 1, 2026: use the Unity game on a new
branch from `main`, formalize the previously discussed process for discovering
the agent's upper limits as a game designer, and systematically perform it.
This is development-time research. The shipped game must not require an LLM.

- Repository: `stevenrichter16/caves_of_ooo`.
- Lab branch: `lab/designer-capability-2026-12-01`.
- Frozen baseline: `608e2b088bd088307d8af740f754f91ae8248304`.
- Baseline title: `Verify the cold-ground pour choice and its saved ice in Mac play`.
- Main remains separate. Publish lab work to the lab branch; do not merge the
  research into main as an incidental part of an experiment.

Read [the protocol](PROTOCOL.md), [initial findings and experiments](INITIAL-FINDINGS.md),
and [the continuation handoff](CODEX-HANDOFF.md). Register each new experiment
using [the template](EXPERIMENT-TEMPLATE.md). Maintain results in
[the capability ledger](CAPABILITY-LEDGER.md).

## What this program is trying to discover

Investigate interaction discovery, reusable mechanical abstractions,
computational design, searching and comparing alternative designs, causal world
generation, player understanding, development-tool invention, and transferring
design principles into original mechanics. Include open discovery rounds so the
program can reveal useful abilities absent from the initial checklist.

Use working artifacts, independent review and fresh cases. Record the strongest
demonstration separately from repeatability and assistance. Never infer enjoyment
from test counts, assign an unsupported expert rating, or call a tool outage a
capability ceiling. Technical correctness, design usefulness, discoverability,
presentation and human experience are distinct conclusions.

## Project requirements retained

[PROJECT-IDENTITY](../PROJECT-IDENTITY.md) defines a persistent RPG with
recoverable death. [SYSTEMS-DESIGN-PRINCIPLES](../SYSTEMS-DESIGN-PRINCIPLES.md)
requires composable Parts/capabilities/events, finite resources and physical
custody, multiple useful approaches and understandable consequences. Weather
primarily creates optional opportunities. Ordinary exploration and services
must remain comfortable. Do not add mandatory exposure upkeep to justify a tool.

Existing tools and recent gameplay work are the baseline, not discoveries to
claim again. Respect protected lore, approved art, existing saves and other
people's work. The cancelled graphics program and parked culture/capstan work
are not reopened by this lab plan. Broader rendering work requires a current
gameplay need and appropriate authorization.

## Verification

The latest machine handoff requires native tests in isolated verification
clones, never the owner's open Editor. Inspect the clone and actual process
before running it. Unity MCP access does not by itself establish the active
project, branch, compiled revision or permission to reset an active play session.

The existing [EditModeRunner](../../Tools/EditModeRunner/README.md) compiles
production core C# against Unity stubs. It can provide useful prechecks, but it
does not establish native engine correctness, exact Unity seed parity, input,
visuals, performance, or player enjoyment. Select explicit fixtures and retain
raw receipts and compiler logs. A process exit code alone is insufficient.

## Initial environment

The source checkout is available and the remote lab branch has been created.
Both configured Unity MCP services returned HTTP 404 during preflight. The
owner said they would reconnect them. No Unity state was modified.

This cloud environment has no discoverable `dotnet`, `mono`, `mcs` or Unity
executable. An attempt to retrieve the official .NET installer timed out.
Production C# and Unity tests have therefore not been run here. Python and shell
tests of development tooling are possible and must be labelled as such.

The owner subsequently asked whether to hand the work to Codex. The recommended
continuation is a local session with the repository, Unity installation and
isolated verification clones available. The handoff preserves this same program
and baseline; it does not certify experiments that remain unrun.
