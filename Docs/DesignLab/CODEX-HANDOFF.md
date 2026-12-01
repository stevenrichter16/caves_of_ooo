# Continue the development design lab in local Codex

## User goal

Discover and demonstrate the upper practical limits of the development agent's
game-design and development abilities using the existing Unity game. The owner
approved the entire proposed investigation: interaction discovery, mechanical
abstraction, computational/evolutionary design, causal world generation, player
understanding, tool invention, creative transfer and simplification. The agent
should formalize the process, then actually execute it systematically.

There is no request to add an LLM to the finished game. Do not replace execution
with another long design essay or redefine the project around a benchmark.

## Branch and baseline

- Repository: `https://github.com/stevenrichter16/caves_of_ooo`.
- Continue branch: `lab/designer-capability-2026-12-01`.
- Branch started from main commit `608e2b088bd088307d8af740f754f91ae8248304`.
- That baseline is titled `Verify the cold-ground pour choice and its saved ice in Mac play`.
- The cloud checkout was isolated. No game code, native saves, art or user Editor
  state was changed. The only existing-file change is the headless runner's
  exit-status propagation. New documents and five controlled tooling tests are
  on the lab branch.

Fetch the branch and inspect status, worktrees and running Unity processes.
Use an isolated complete checkout/worktree for this branch. Preserve all
pre-existing changes and saves. Do not switch an actively open project to the
lab branch or blindly sync a partial/sparse checkout into a verification clone.
The old cloud checkout is sparse and unsuitable as a full Unity project.

The repository records the usual Mac project at
`/Users/steven/caves-of-ooo`, Unity at
`/Applications/Unity/Hub/Editor/6000.3.4f1/Unity.app/Contents/MacOS/Unity`, and
verification clones under `/Users/steven/coo-verification`. Verify current
locations and instance state; these paths were read from the repo, not checked
on the Mac during this session.

## Read in this order

1. `Docs/DesignLab/README.md`.
2. Current top of `CLAUDE.md` and applicable normative sections.
3. `Docs/PROJECT-IDENTITY.md` and `Docs/SYSTEMS-DESIGN-PRINCIPLES.md`.
4. `Docs/DesignLab/PROTOCOL.md` and `EXPERIMENT-TEMPLATE.md`.
5. `Docs/DesignLab/INITIAL-FINDINGS.md` and `CAPABILITY-LEDGER.md`.
6. `Tools/CloneVerification/README.md`, `env.sh`, and
   `Tools/EditModeRunner/README.md`.

Latest project directions take precedence over historical diary entries in
CLAUDE.md. Current session authority is to perform the lab on its branch.
Persistent RPG identity, optional environmental opportunities, finite resources,
custody, saved state and shared Parts/events remain central. Preserve protected
lore and existing art. Do not revive cancelled graphics or parked projects.

## What actually happened

Completed: branch creation; selected source reconnaissance; formal protocol;
initial campaign and evidence ledger; a reproduced and fixed shell-tool fault.

DL-000: `Tools/EditModeRunner/run.sh` previously returned its final summary
grep's status, masking worker failures. Controlled tests showed worker exit 1
and 70 both became 0. Capturing and returning the worker status made all five
contract cases pass. An independent reviewer reran them and checked shell
syntax. Evidence is in `Docs/DesignLab/evidence/`.

Not done: production C# compilation/tests, native Unity tests, gameplay
experiments, screenshots, save/load playtests, performance measurement or human
playtesting. The only executed experiment was the shell contract test.

Both cloud Unity MCP endpoints returned 404. The owner offered to reconnect
them, then asked whether to hand the work to Codex. A local session with the
installed engine and clone infrastructure was recommended. The cloud environment
had no .NET SDK/Unity; downloading the .NET installer timed out. Do not report
these infrastructure failures as limits of design ability.

## Immediate next work

1. Record the local model, reasoning settings, tools, branch HEAD and dirty
   state. Confirm actual Unity/SDK availability and the correct project.
2. Rerun the five lightweight tooling tests:

   ```sh
   python3 -m unittest discover -s Tools/DesignLab -p 'test_*.py' -v
   ```

3. Establish a targeted native/core baseline for the chosen gameplay experiment.
   Never use the owner's open Editor for automated tests. Use an idle isolated
   verification clone. Crucially, `Tools/CloneVerification/env.sh` defaults
   `COO_MAIN` to the usual main checkout: override `COO_MAIN` to the **full lab
   worktree** so the clone receives this branch. Verify all copied source inputs.
   Use unique output names and inspect compiler logs and fresh case receipts.
4. Start with DL-002: explore actual alternative uses of one recovered tool or
   a bounded supply set. Use `FiftyWorldFixture` and production menus/commands.
   Read `GeneralScreeningTests`, `MachineMaterialProcessActionTests`,
   `MaterialProcesses.json`, `MaterialProcessPlan`/`Service` and
   `PackRecipeCatalog`. The first instrument must add real reachable action
   traces and context-sensitive comparisons beyond existing recipe lists.
5. Freeze a small question, competing approaches, predictions, costs, input
   states and success/failure criteria before implementation. Test different
   resource/station/carrying conditions. Validate a few traces by hand before
   expanding search. A small exploration can be complete within its stated
   bounds; do not claim exhaustive game coverage.
6. Select one useful design improvement from evidence. Follow repository
   RED→GREEN, counter-check, adversarial/mutation, independent-review and
   living-document requirements. Preserve failed hypotheses and scope changes.
   DL-001's material capability is a candidate only after a second useful
   substrate earns the abstraction.
7. Have a separate reviewer choose fresh cases. Check ordinary action feedback,
   saved state and an actual downstream use. Then attempt simplification. Do
   not credit existing recently shipped features as novel results.
8. Complete an open discovery round and extend into the other protocol domains.
   Escalate where success is reproducible; classify blocked or failed attempts
   honestly. Human comprehension/enjoyment requires real observations.
9. Update the ledger and push bounded reviewed work to the lab branch. Keep the
   branch reviewable; merging to main is a separate action.

## Evidence gates that remain important

The runner fix only preserves process status. A zero exit does not establish
the intended tests ran. Inspect fresh nonempty XML, expected case identities,
compiler success, excluded files, skips and inconclusives. `select_tests.py
--all` intentionally removes files that do not compile outside Unity; do not
use its survivors as evidence that the complete native suite passed.

The headless runner patches copied string hashes and uses Unity stubs; its seeds
and serialization behavior can differ. Native verification remains separate.
MCP availability alone does not guarantee correct project routing or current
assemblies. Native play requires the actual lab source and preserved user state.

## Suggested opening instruction

Continue the authorized development-design lab on
`lab/designer-capability-2026-12-01`. Read this handoff and the linked protocol,
verify the local project and isolated test environment, then execute the next
bounded experiments against real game actions. Record predictions before
changes, independently review evidence, test fresh cases and simplify successful
designs. Continue through the protocol instead of stopping at planning. Preserve
the persistent RPG's shared-rule design, ordinary alternatives, finite resources
and saved state. Keep each claim within what was actually executed. No runtime
LLM, incidental main merge, or new graphics program.
