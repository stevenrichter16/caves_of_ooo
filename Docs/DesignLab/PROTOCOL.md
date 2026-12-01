# Development capability lab: protocol

**Status:** standing process; this document records no completed experiments.
**Authorized scope:** the owner's December 1, 2026 request to formalize and perform the previously discussed game-design capability investigation on the Unity game.
**Initial branch:** `lab/designer-capability-2026-12-01`, created from `main` at `608e2b088bd088307d8af740f754f91ae8248304`.

## 1. Purpose and authority

Discover which useful game-design and development contributions the assistant can demonstrate, under which working conditions, how repeatably, and where its current evidence ends. A finite campaign establishes a demonstrated range; it cannot establish an absolute ability ceiling.

The LLM works during development. The finished game acquires no runtime model dependency from this program. Computational search, test players and authoring tools are development instruments unless a separately justified ordinary game algorithm is implemented.

The owner authorized work on the lab branch. Keep experiments, verified changes, records and handoff there; this is not an instruction to merge into `main`. Preserve unrelated changes, normal saves/preferences, approved art and existing builds. The lead owns Git and Unity coordination; reviewers use assigned paths and read-only review scope.

Read the current instructions in [CLAUDE.md](../../CLAUDE.md), [project identity](../PROJECT-IDENTITY.md), [systems principles](../SYSTEMS-DESIGN-PRINCIPLES.md), and [machine handoff](../MACHINE-PROGRAM-HANDOFF.md). Newer explicit owner directions govern conflicts. Do not revive obsolete tasks merely because an old handoff lists them.

Project constraints for this lab:

- CoO is a persistent RPG with recoverable death and continuing character/world state. Do not introduce run resets, permadeath or a separate meta-progression layer.
- Survival/crafting proposals must fit comfortable ordinary exploration. Weather principally creates optional opportunities; ignoring a bonus should usually be viable. Do not manufacture routine hunger, exposure or maintenance chores to justify a mechanic.
- Use composable Parts, explicit capabilities, common events and shared rules. Preserve useful alternate methods, finite stock, physical custody, payment, interruption and saved state.
- Canon lives in `Lore/`; superseded `Docs/Lore/` is not a design source. Observation tools must not reveal protected facts beyond their capabilities.
- Graphics remain cancelled and capstan/culture implementations remain parked under the current standing instructions. Assessment can identify a future question without resuming that work.
- Verify current code and tooling. Historical test counts, engine paths, supported features and accepted receipts are not evidence for a new revision.

## 2. What counts as a useful capability

Judge concrete contributions to this game's intended experience and development. More mechanics, recipes, simulated episodes or lines of code are not quality measures by themselves.

| Capability to investigate | Revealing assignment | Evidence needed for the claim |
| --- | --- | --- |
| Interaction discovery | Find useful uses of existing materials/actions; state every prerequisite. | Executed qualifying and nonqualifying cases; ordinary relevance. |
| Mechanical abstraction | Replace repeated exceptions with a smaller contract. | Preserved behavior and new combinations handled without entity-specific branches. |
| Design from experience | Enable a meaningful sacrifice or discovery through general rules. | Concrete alternatives, readable information and executed consequences. |
| Crafting design | Make inputs and material state influence useful outputs. | Authoritative accounting, differentiated choices and persistence. |
| Computational/evolutionary design | Generate differing candidates, evaluate, select and revise. | Frozen objectives, comparable budgets, retained rejected candidates and fresh cases. |
| Causal world generation | Derive present traces from geography, ecology or historical events. | Traceable event-to-state links; intervention removes the appropriate consequence. |
| Player understanding | Predict what a player can infer and misunderstand. | Predictions checked against actual players; agent-only observations labelled. |
| Development-tool invention | Build an instrument for a previously unresolved uncertainty. | The tool finds or rules out a real issue with independently checked output. |
| Design reverse engineering | Extract a useful principle from a reference and transfer it. | Primary reference evidence, explicit CoO divergence and a tested application. |
| Exploit judgment | Find repeated cycles and distinguish clever play from broken accounting. | Reproduction, full state changes, legitimate-use controls and a narrow response. |
| Simplification | Preserve valuable choices while removing complexity or repetition. | Before/after behavior and explicit explanation of what was retained or lost. |
| Production development | Extend and maintain the design in the actual project. | Real-code tests, engine integration, saved-state checks and relevant profiling. |

The first campaign samples this scope. Later campaigns rotate through untested capabilities; success in one seam does not establish competence in all of them.

## 3. Evidence labels and honesty bounds

Every claim cites artifacts and one or more labels below. They describe different evidence, not points on a summed score.

| Label | Established by | Does not establish alone |
| --- | --- | --- |
| `PROPOSED` | Recorded design, hypothesis or prediction. | Implementation or benefit. |
| `SOURCE` | Exact code/data paths inspected at a pinned revision. | Executed behavior. |
| `ANALYSIS-RUN` | Reproducible static/data analysis actually executed. | Behavior beyond the analysis model. |
| `SURROGATE` | A declared simplified model actually executed. | Production-code or engine equivalence. |
| `CORE-RUN` | Actual relevant production C# executed outside Unity. | Unity input, rendering, native serialization or identical seed outcomes. |
| `UNITY-RUN` | Native tests/integration executed in an isolated Unity project. | Ordinary interaction, legibility, enjoyment or target-device performance. |
| `PLAY-OBSERVED` | Ordinary player-facing action and resulting feedback/state observed. | Representative human comprehension or enjoyment. |
| `HUMAN-OBSERVED` | Actual human actions and responses observed. | General population claims from a small convenience sample. |

The existing [EditModeRunner](../../Tools/EditModeRunner/README.md) compiles real game core with Unity/presentation stubs. Record runtime, selected files, stub/patch version and exclusions. Its stable string hashing differs from Unity; exact seed parity, excluded APIs, native serialization and presentation remain unproved. Describe successful output as a core pre-check, never native acceptance.

Use [CloneVerification](../../Tools/CloneVerification/README.md) for native verification. Never run tests or cause compilation in the user's open Editor. Coordinate isolated clone ownership before syncing or running. Compiler errors, stale assemblies, missing results, skipped/inconclusive cases and tool failures cannot be counted as passes.

Retain exact commands, stdout/logs, test case names and result files. Distinguish source revisions and execution environments. Do not add overlapping reruns together as new coverage. A resource count, generated screenshot or narrative simulation is evidence only for what it actually measured.

## 4. Register an experiment before changing behavior

Copy [EXPERIMENT-TEMPLATE.md](EXPERIMENT-TEMPLATE.md) into the campaign record. State:

1. The capability question, intended player/developer benefit and current evidence.
2. Exact baseline and relevant source contracts; check cited APIs and correct false premises.
3. A falsifiable prediction, competing explanation and explicit failure observation.
4. Scope, preserved behavior, assumptions, allowed new complexity and stop budget.
5. Acceptance criteria, negative controls, fresh variants and independent review method.
6. Required evidence labels and the claims that will remain unavailable without them.

Keep a timestamped or committed preregistration before implementation/results. A necessary amendment records its reason and timing; preserve the original prediction. Do not choose acceptance criteria after seeing a favorable result.

Investigations need not change production. A demonstrated supported interaction, rejected abstraction, useful limitation or disproved defect can complete an experiment.

## 5. Execute the design cycle

### A. Inspect and compare approaches

Map the player action through capabilities, cost/preview, commitment, effects, observations and persistence. Read every source the implementation plan relies on. Record factual corrections before coding; distinguish an original CoO design from a verified reference-port claim.

Propose three materially different approaches for a design question. State the player information, reasonable alternatives, reasons to choose each, long-term repetition risk and new dependencies. A new material property does not silently supply new transfer, AI, purification or interface rules.

For the selected comparative probe, implement two minimal alternatives with the same fixtures, success criteria and budget. Record why the third is not implemented. Include an unchanged baseline. If only one candidate is affordable or executable, label the comparison incomplete.

### B. Implement and execute

Follow project RED → GREEN → counter-check → adversarial/mutation → review requirements for behavior changes. Run the meaningful failing assertion first. A hypothesis already passing is an invariant pinned as correct, not a repaired defect. A mutation that does not compile is invalid, not killed.

Use production entry points where the claim concerns them. A helper-only test cannot establish UI routing, ordinary access or complete transaction behavior. Record diagnostics for important success/refusal gates. Follow the performance rules for changed hot paths; do not infer frame performance from a small logic test.

Before an important trial, state the expected result and its rule basis. On discrepancy, preserve the failure and distinguish a false design premise, implementation defect, fixture defect, unsupported state and environmental limitation.

### C. Independently challenge and transfer

A reviewer who did not author the change inspects the artifact, stated contract and evidence. Give the reviewer failure-finding tasks, not a request to endorse the author's conclusion. Record reviewer/model identity and shared context; multiple model reviewers are not human validation or statistically independent samples.

Check symmetry, cross-system consistency, negative controls and documentation drift. For actual parity work, include the reference comparison required by CLAUDE.md. Keep protected or unavailable references explicitly unavailable.

Reserve cases before tuning: unfamiliar combinations of known properties, changed abundance/access, a different qualifying actor or place, interrupted/repeated actions, and the relevant save/load boundary. Requirements must be declared even when exact fixtures are withheld. Do not fail a valid design using a hidden contradictory requirement.

### D. Observe, revise and simplify

For player-facing claims, exercise ordinary access, action, feedback and consequence. A relevant persistent effect must survive leaving and returning or save/reload. Isolated debug setup is disclosed; success with inaccessible inventory or omniscient state does not establish ordinary usability.

For comprehension/enjoyment claims, observe people without explaining the intended solution. Ask them to predict an unfamiliar interaction, explain a surprise and reuse the inferred rule. Keep raw observations separate from interpretation. Automated player policies can expose routes or failures; demographic roleplay is not human-experience evidence.

Choose a small intervention from competing causal explanations. Predict its effect, change one consequential factor where practical and compare. Then attempt a simplification: remove or merge one justified source of complexity while preserving the valuable choices. Record losses as well as gains.

## 6. Search, budgets and unexpected contributions

For computational search, specify the candidate representation, constraints, seeds, fitness proxies and stopping rule. Report evaluated candidates, invalid candidates and selection method. Keep diversity and controllability separate from correctness. Test finalists on fresh cases and inspect for proxy exploitation. A solver's success or strategy count does not prove a game is enjoyable.

For a workflow comparison, hold model/version and total effort as comparable as the environment permits. Predeclare attempt count and a practical execution/time cap per candidate. Record actual wall time, tool calls, failures and human selection; record tokens/cost only when available. Use the same case set before transferring to reserved cases. Unequal budgets must be disclosed, not interpreted as isolated model effects.

Compare support deliberately: brief/rules; source access; executable feedback; observed gameplay; human diagnosis. Try alternative representations such as property tables, event traces or transformation graphs. Supplying the diagnosis demonstrates guided implementation, not independent discovery.

Every campaign reserves an open round: **find a useful contribution not requested by the fixed checklist, make a falsifiable claim, build a small demonstration, and define independent verification.** Validate the contribution on a fresh case. The assistant's own suggestion is the start of the test, not proof of a hidden talent.

## 7. Bounded first campaign

Use a small existing game seam; do not build a replacement game or universal framework. Root chooses the seam after current-source inspection and records the rationale. The following stages are a plan, not completed work:

| Stage | Required activity | Exit artifact |
| --- | --- | --- |
| C0: baseline | Map relevant properties, Parts, actions, accounting, readers, persistence and test tools. | Pinned source map, corrected assumptions and candidate shortlist. |
| C1: combinations | Identify useful existing interactions and unsupported plausible ones. | Reproducible qualifying/nonqualifying cases and dependency map. |
| C2: cycles | Trace repeated transformations, recovery and persistence. | Accounting evidence; classify legal reuse, domination and rule violations separately. |
| C3: design comparison | Compare baseline and two bounded alternatives for one meaningful choice. | Preregistered predictions, comparative results and rejected-candidate reasons. |
| C4: instrument/discovery | Build one justified instrument or unexpected contribution. | Executable artifact that resolves a real uncertainty, independently checked. |
| C5: transfer/restraint | Apply reserved variations; attempt simplification; independent review. | Fresh-case results, retained/lost behavior and review disposition. |
| C6: qualification | Exercise ordinary gameplay, persistence and human understanding where available. | Native/play/human receipts, or explicit unexecuted requirements and next command. |

First-campaign default: three design proposals, two minimally executed alternatives for C3, at most two substantial revisions to a failing selected approach, and at least two reserved variants for the central rule claim. These are practical limits, not confidence thresholds. Repeated failing runs with unchanged evidence are not revisions.

MCP unavailability does not stop runnable source/core experiments. Complete those, prepare native cases and retain an actionable handoff. It also does not justify marking C6 complete. The initial campaign can close with documented qualification blockers; the overall lab retains those unanswered questions.

## 8. Stop, escalate and hand off

Stop optional work on a claim once its registered outcome is established, relevant regression/counter-check obligations are satisfied and no material review finding remains. Repeat or broaden verification to resolve a concrete risk, not to accumulate impressive counts.

After the selected approach and two substantial revisions fail, classify it as **not demonstrated under these conditions**. Explain the likely limit and choose a different representation, scope or capability next. A tool outage is an environment limit. A narrow success is a supported lower bound on capability, not proof that the whole domain is mastered.

Escalate one dimension at a time: unfamiliar properties, more interacting systems, less guidance, longer maintenance, stricter complexity, alternate geography or tighter performance constraints. Repeat promising abilities on fresh tasks. Keep best result and repeatability separate; a few trials are a local screen, not precise population statistics.

Every campaign closes with: outcomes for all scheduled probes; exact artifacts and commands; independent review disposition; unresolved gates; contribution/assistance record; and a capability ledger entry stating **demonstrated / not demonstrated / blocked / untested** with scope. Do not use an overall numeric self-score.

Commit reviewable owned paths and documentation together using the project's current publication rules; never force-push or include unrelated files. Verify the remote branch. Native verification or player experience still missing must remain visible in the handoff and any PR description. Do not silently replace the source revision a receipt describes.

A continuation reads the campaign baseline and latest results, checks the actual branch/working tree/tool state, and performs the next unresolved experiment. It does not restart accepted work, adopt stale historical acceptance, or resume paused programs incidentally.
