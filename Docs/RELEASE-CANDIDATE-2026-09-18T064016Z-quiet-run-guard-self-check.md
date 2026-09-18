# Caves of Ooo — release-candidate run, 2026-09-18T06:40:16Z: quiet run, guard self-check added

**Branch:** `release-candidate`, tip before this run `f7d96860` (three commits ahead of `main` at `d98af95f`, documentation only). **Still not on `origin`** — same credential gap as every earlier run (section 3).
**Companions:** [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md), [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md), [T044334Z-r1-accepted-branch-synced](RELEASE-CANDIDATE-2026-09-18T044334Z-r1-accepted-branch-synced.md), [T054039Z-main-merged-guard-topology](RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology.md).

This is the seventh unattended firing of the hourly task (`game ideas`, `39 * * * *`; fired 06:39 UTC; next 07:39 UTC). It adds nothing to the game runtime. `main` has not moved since the 05:40 UTC run, so there was no branch operation to perform. The run's one substantive change is a small correction to the guard script, prompted by a false FAIL this run observed.

## 1. Nothing to implement twice — what was checked and left alone

- `main` is still `d98af95f` (regional opt-in), the same commit the previous run merged into the branch. Last ref write in the checkout was the attended session's return to `main` at 05:27 UTC and the previous run's documentation commit at 05:46 UTC; no lock files; the ten-minute quiet window was satisfied by a wide margin (54 minutes).
- Branch topology: **AHEAD** — `main` is an ancestor of `release-candidate`, three commits ahead (`f4df480a`, `a31dd2d6`, `f7d96860`), all documentation and the guard script. `git diff main release-candidate` still lists only report/handoff documents and `Tools/Release/release_candidate_status.sh`.
- R1 manifest at the branch tip: 96/99 exact, 3 `CHANGED-ON-MAIN` (byte-identical to `main`'s accepted later edits), 0 missing, 0 mismatched.
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications and 4,829 untracked report/cache/log files, unchanged from the previous run and left uncommitted as before.
- The R1/R2/fullscreen-UI/opt-in milestones were not re-run, re-applied or reverted. **R4 material-use guidance** (`Docs/RELEASE-MATERIAL-GUIDANCE-PLAN.md`) remains owned by the attended session and was not started: this VM has no Unity or C# compiler, and blind code into a 14,963-test project would be a liability, not an improvement.

## 2. What this run changed: the guard warns when you are running a stale copy of itself

The guard `Tools/Release/release_candidate_status.sh` lives on `release-candidate`; the copy in `main`'s working tree is the older 03:46 UTC version. This run first ran the checkout's copy, as any agent following the handoff prompt literally would, and got **exit 3** with three `MISMATCH` lines — the old copy does not know about `CHANGED-ON-MAIN`, so it reports the three accepted `main` edits as inconsistencies. Running the branch's copy (`git show release-candidate:Tools/Release/release_candidate_status.sh`) gave the correct **exit 0**. That is exactly the kind of false alarm that makes a future unattended run "investigate" and re-derive state, so the script now:

1. **Self-copy check.** Immediately after the `HEAD:` line it hashes the file it is running from (path resolved before `cd` to the repo root) and compares it with the blob at the `release-candidate` tip. If they differ it prints a `WARN` and the one-liner to run the branch copy instead. Verified on this checkout: the old copy warns; the branch copy is silent.
2. **`NEXT:` verdict line.** On exit 0 it now ends with a single machine-readable line: `NEXT: IDLE` (branch carries `main` and `origin` matches — an unattended run may stop without a report), `NEXT: PUSH-ONLY` (branch carries `main`; only the manual push is outstanding — today's reading), or a topology/remote summary otherwise. This is the stop condition the earlier reports asked the scheduled prompt to honour; the script now states it explicitly instead of leaving the reader to combine three sections.

Exit codes and all existing checks are unchanged; the script still performs no repository writes. `bash -n` passes, and it was exercised on this checkout from both a relative and an absolute script path, with and without `--no-remote`.

## 3. Push status — unchanged, one manual command

Re-tested this run from the VM: `git push --dry-run origin release-candidate` fails with `could not read Username for 'https://github.com'`; `git ls-remote` succeeds and shows `origin/main` still at `c7fdd5a7` with no `origin/release-candidate`. From a normal terminal on the Mac:

```sh
cd /Users/steven/caves-of-ooo
git push -u origin release-candidate
```

Because the branch contains `main` in full through `d98af95f`, that push also uploads everything `origin/main` is missing, and a following `git push origin main` is cheap. After it succeeds the guard reads `NEXT: IDLE`.

## 4. What this run committed

By explicit path only, onto `release-candidate` through the same no-checkout temporary-index path the previous runs used (`HEAD` stays on `main`; no tracked file in the working tree changes; the open Unity Editor is untouched): this report, the updated `Tools/Release/release_candidate_status.sh`, one dated bullet in `Docs/RELEASE-STABILIZATION.md`, and a two-line note in `Docs/RELEASE-AGENT-PROMPT.md`. The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place.

## 5. The hourly task — decision still open

Seven firings so far (≈03:26 ×3, 03:39, 04:39, 05:39, 06:39). Each future firing at :39 UTC will run the guard, find `NEXT: PUSH-ONLY` until the manual push happens, and then `NEXT: IDLE`. No run has changed the task; that remains the user's call. Options, unchanged: disable `game ideas`; convert it to a one-shot; or replace its prompt with a recurring check that stops silently on `NEXT: IDLE` and reports only on BEHIND/DIVERGED or a guard failure.

## 6. Explicitly not done

- No Unity, tests or native harness; the Editor and the attended session's clone were not touched.
- No R4 code, blueprint or asset authoring.
- No change to `main`, the spawn `Overworld.2.6.0`, camera, 1.2× view, reveal or any gameplay setting.
- No change to the scheduled task's schedule, prompt or enabled state.
