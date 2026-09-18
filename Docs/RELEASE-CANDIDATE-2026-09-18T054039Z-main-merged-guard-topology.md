# Caves of Ooo — release-candidate run, 2026-09-18T05:40:39Z: main merged in (R2, fullscreen UI, opt-in), guard taught about topology

**Branch:** `release-candidate`, moved this run from `f4df480a` to a merge of `main` (`d98af95f`) plus this run's documentation commit. **Still not on `origin`** — same credential gap as every earlier run (section 4).
**Companions:** [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md) (candidate applied), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md), [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md), [T044334Z-r1-accepted-branch-synced](RELEASE-CANDIDATE-2026-09-18T044334Z-r1-accepted-branch-synced.md), and the acceptance records [RELEASE-R1-ACCEPTANCE](RELEASE-R1-ACCEPTANCE.md), [RELEASE-REGIONAL-OUTCOMES](RELEASE-REGIONAL-OUTCOMES.md), [RELEASE-FULLSCREEN-UI](RELEASE-FULLSCREEN-UI.md), [RELEASE-REGIONAL-OPT-IN](RELEASE-REGIONAL-OPT-IN.md).

This is the sixth unattended firing of the hourly task (`game ideas`, `39 * * * *`; fired 05:39 UTC; next 06:39 UTC). It adds nothing to the game runtime. It records what changed on `main` since the previous firing, the one branch operation that change required, and one improvement to the read-only guard the earlier runs built.

## 1. What changed since the 04:43 UTC run

The attended session (author timezone −05:00) finished and promoted three more bounded milestones to local `main`, each on its own `codex/release-*` branch and each with its own dated acceptance document. None of them was produced by this task; all three were verified in the independent clone, not against this checkout.

| Commit on `main` | Milestone | Accepted evidence as the acceptance documents state it (not re-run here) |
|---|---|---|
| `4aab2aac` 04:50 UTC | **R2 truthful regional outcomes** — state-aware Field Notes receipts for the five regional bindings | R109 RED 13 cases (11 intended failures); R110 focused 88/88; R111 native 62/62 with rendered post-reload receipt; **R112 full 14,931/14,931**, zero compiler errors |
| `816ed752` 05:07 UTC | **Fullscreen canvas repair** — trade/faction screens no longer leak terrain glyphs through empty rows | R113 RED 5/9 (both wrong canvas bindings, three stale-claim cases); R115 focused 107/107; R116 native 65/65 at 1920×1080; **R117 full 14,941/14,941** |
| `d98af95f` 05:27 UTC | **Regional opt-in** — `C` now *reads* an offer without accepting it; a separate explicit accept action takes on the work | R118 RED 21/21 expected; R121 focused 110/110; R122 native 70/70 with screenshot review; **R123 full 14,963/14,963**, zero compiler errors |

Consequence for the branch: `release-candidate` had one commit of its own (`f4df480a`, the previous run's report) on top of `519518b7`, and `main` had three new commits on top of the same base. That is a genuine divergence, so the fast-forward the previous run used was no longer possible, and the guard correctly reported `main is NOT an ancestor of release-candidate` (exit 3).

Per the handoff prompt's own instruction, the next milestone named on `main` — **R4 material-use guidance** (`Docs/RELEASE-MATERIAL-GUIDANCE-PLAN.md`, 18 tests staged externally in `/tmp/coo-r4-tests`) — is owned by the attended session and was **not** started here. The R1/R2/UI/R3 work was not re-run, re-applied or reverted.

## 2. What this run did

1. Ran the guard first. Last ref write in the checkout was 05:27 UTC (the attended session returning to `main`), thirteen minutes before this run began; no lock files. Quiet window satisfied.
2. Confirmed the only difference between `release-candidate` and its base was one added file (`git diff --name-status 519518b7 f4df480a` → one `A`). Because no path was touched on both sides, the merge is conflict-free by construction.
3. **Merged `main` into `release-candidate` without a checkout:** a temporary `GIT_INDEX_FILE` was populated from `main`'s tree, the one branch-only document was added to it, `git write-tree` / `git commit-tree` produced a two-parent merge commit (`a31dd2d6`, parents `f4df480a` and `d98af95f`), and `git update-ref` moved the branch with the old tip as the guard value. `HEAD` stayed on `main`; no tracked file in the working tree changed, so the open Unity Editor and the attended session's files were not touched. Verified afterwards: `git diff --name-status main release-candidate` lists exactly the one earlier report; both `main` and `f4df480a` are ancestors of the new tip.
4. Improved the guard (section 3) and committed it, this report, one dated bullet in `Docs/RELEASE-STABILIZATION.md` and a two-line note in `Docs/RELEASE-AGENT-PROMPT.md` onto `release-candidate` through the same temporary-index path. The modified tracked files were built from `main`'s blobs plus the appended text, outside the working tree, so `main`'s checkout still shows only the two `Assets/UnityMCP/Log/*.log` modifications it showed before.
5. Re-ran the guard on the final tip (section 5).

Not committed, deliberately: the two MCP log modifications and the ~4,830 untracked report/cache/log files, as in every earlier run. Stray `.git/objects/*/tmp_obj_*` files (12 after this run's two commits) are left by git on this host, which cannot unlink inside the connected folder; they are harmless zero-risk leftovers and the guard now counts them so a normal terminal can delete them.

## 3. Guard improvement: topology and post-acceptance manifest

`Tools/Release/release_candidate_status.sh` is still read-only and still uses the same exit codes, but two of its checks were too coarse for the situation that arose today:

- **Topology.** The old check answered only "is `main` an ancestor of the branch?" and printed the same `FAIL … history diverged` line whether the branch was merely *behind* (fast-forward needed, as at 04:43) or genuinely *diverged* (merge needed, as at 05:40). It now distinguishes **EQUAL / AHEAD / BEHIND / DIVERGED / missing**, lists the commits on each side, and prints the exact remedy for each state (`git update-ref … main OLD` for BEHIND; a merge of `main` into the branch, with the no-checkout recipe, for DIVERGED; `git branch release-candidate main` when the branch is missing). The remote comparison likewise now says whether `origin/release-candidate` is behind local (push) or unrelated (fetch and reconcile).
- **Manifest after R1 acceptance.** The 99-file R1 manifest was an exact-content contract while the candidate lived only on this branch. R1 has since been accepted onto `main`, and the accepted R2/UI/opt-in work legitimately edits three of those files (`ChunkGameplayNativeAudit.cs`, `ChunkGameplayNativeAuditBatch.cs`, `EnvironmentSpriteRenderer.cs`). The old check would have flagged those as `MISMATCH` and refused every future run. The check now reports a blob that differs from the manifest but is **byte-identical to `main`'s copy** as `CHANGED-ON-MAIN` (accepted later edit) and only fails on a blob that differs from both. Result on the new tip: 96/99 exact, 3 changed on main, 0 missing, 0 mismatched.
- **Smaller fixes.** The concurrency check now reads the reflogs of `release-candidate` and `main` as well as `HEAD`, because the no-checkout `update-ref` path used by these runs never writes `HEAD`'s reflog and was therefore invisible to the old check. A missing `main` no longer yields the literal string `main` as a SHA. `--repo DIR` lets the script run from a copy outside the checkout. The header now warns that piping the output through `tail` hides the exit code.

The new script was exercised on a throwaway repository in each of the BEHIND, DIVERGED, EQUAL and missing-branch states (exit 3, 3, 0, 3 respectively with the expected remedy lines) and on this checkout before and after the merge. It contains no repository writes.

## 4. Push status — unchanged, one manual command

Re-tested this run from both hosts. On the isolated VM: `git config credential.helper` unset, no `~/.git-credentials`, no `gh`; `git push --dry-run origin release-candidate` fails with `could not read Username for 'https://github.com'`. From the cloud sandbox: reads succeed (`git ls-remote` lists origin's branches; `origin/main` is still `c7fdd5a7`, ~372 commits behind local `main`), but a dry-run push is refused by the sandbox's git proxy with `access denied … not in this session's authorized repository set` (HTTP 403). Neither host can push. From a normal terminal on the Mac:

```sh
cd /Users/steven/caves-of-ooo
git push -u origin release-candidate
```

Because `release-candidate` now contains `main` in full (through `d98af95f`), that one push also uploads everything `origin/main` is missing, and a following `git push origin main` is cheap.

## 5. Final guard reading on the committed tip

Run after the documentation commit, remote check on: no lock files; **AHEAD** — `main` is an ancestor of `release-candidate`, three commits ahead (this run's docs commit, the merge `a31dd2d6`, and `f4df480a`); `origin` has no `release-candidate` (push pending); manifest 96/99 exact + 3 changed-on-main, 0 missing, 0 mismatched; working tree shows only the two log modifications. The only non-zero condition is the run's own recent ref write (exit 2 inside the ten-minute window), which is the intended reading for any firing that starts in the next ten minutes.

## 6. The hourly task — decision still open

Six firings so far (≈03:26 ×3, 03:39, 04:39, 05:39). Each future firing at :39 UTC will run the guard, fast-forward or merge as `main` moves, fail the push, write another dated report and send another phone notification. No run has changed the task; that remains the user's call. Least-surprise options, unchanged from the earlier reports: disable `game ideas`; convert it to a one-shot; or replace its prompt with a recurring check that stops silently when the guard reports `origin/release-candidate is up to date` and EQUAL/AHEAD with nothing new on `main`.

## 7. Explicitly not done

- No Unity, tests or native harness on the user's machine; the Editor and the attended session's clone were not touched.
- No R4 material-guidance code, no C#, blueprint or asset authoring (no compiler in this VM; unverified code into a 14,963-test project is a liability).
- No change to `main`, spawn `Overworld.2.6.0`, camera, 1.2× view, reveal, or any gameplay setting.
- No change to the scheduled task.
