# Caves of Ooo — release-candidate run, 2026-09-18T044334Z: R1 accepted on main, branch fast-forwarded, R2 in flight

**Branch:** `release-candidate`, fast-forwarded this run from `f7a3edde` to `main`'s `519518b7`, then one documentation commit (this file). **Still not on `origin`** — same credential gap as every earlier run.
**Companions:** [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md) (candidate applied), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md), [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md), and the acceptance record [RELEASE-R1-ACCEPTANCE](RELEASE-R1-ACCEPTANCE.md).

This is the fifth unattended firing of the hourly task (`game ideas`, `39 * * * *`; fired 04:39 UTC; next 05:39 UTC). It adds nothing to the runtime. It records the one thing that changed since the last run and the one branch operation that change required.

## 1. What changed since the 03:46 UTC run

An attended session (author timezone −05:00, branch `codex/release-r1-acceptance`) finished R1 acceptance and promoted it to local `main` at **`519518b7`**, committed 04:31 UTC — nine minutes before this run fired. That commit's parent is `f7a3edde`, i.e. it was built *on top of* `release-candidate`, so `main` now contains the whole branch history (the 99-file candidate in `7622d71f` and the three dated docs) plus 170 new files: the native ground-sprite audit harness (`EquipmentGroundSpriteNativeAudit*.cs`, its batch and contract tests), the R104–R108 receipts, the ground-sprite BEFORE/AFTER captures and frame CSVs, the building-kit R1 art review, and `RELEASE-R1-ACCEPTANCE.md`.

The accepted evidence, as that document states it (not re-run here): R104 native opening 58/58 ending at 31 HP without F12 or synthetic healing; R106e/R107b ground-sprite before/after 67/67 each with equal work counts; all 72 installed FBXs match regenerated source and all 18 families have four distinct variants; R108 full suite 14,917/14,918 with one known nanosecond timing flake (`Diag_DisabledChannelOverhead_BoundedPerCall`, 252 ns vs 200 ns) and R108b whole-fixture retry 20/20. The six "still outstanding before promotion" items in the previous artifact and report are therefore closed, with the documented bounds: one deterministic journey, one Editor timing pair, no unfamiliar-player test.

Consequence for the branch: after `519518b7`, `release-candidate` was an **ancestor** of `main`, one commit behind. The guard script reported `FAIL main is NOT an ancestor of release-candidate` because it only checks the one direction; that is the expected reading when `main` moves first, not a conflict. Nothing on the branch diverged.

## 2. What this run did

1. Waited out the guard's ten-minute quiet window (last HEAD reflog write 04:31:37 UTC, the checkout back to `main`; no lock files).
2. Fast-forwarded `refs/heads/release-candidate` from `f7a3edde` to `519518b7` with `git update-ref` — verified first with `git merge-base --is-ancestor release-candidate main`. No checkout, no working-tree change: `HEAD` stayed on `main`, so the open Unity Editor and the attended session's files were not touched.
3. Committed this file onto `release-candidate` through a temporary index (`GIT_INDEX_FILE` + `commit-tree`), again without checking the branch out. `main` is unchanged.
4. Re-ran `Tools/Release/release_candidate_status.sh`: 99/99 manifest hashes still match at the new tip (the acceptance commit did not alter the candidate files); branch now one commit ahead of `main`; `origin` still has no `release-candidate`.

Not committed, deliberately: `Docs/RELEASE-REGIONAL-OUTCOMES.md`, `Docs/RELEASE-REGIONAL-OPT-IN.md`, `Docs/Verification/RegionalOutcomes/`, and the R109/R110 receipts — all untracked and all written by the attended session within the last hour (see section 3). Committing another agent's in-flight files from an unattended run would be exactly the "overwrite concurrent work" failure the handoff prompt forbids. The two `Assets/UnityMCP/Log/*.log` modifications and ~4,860 untracked report/cache files remain uncommitted as in every run.

## 3. R2 is already in progress — do not start it again

The next milestone named by the acceptance record, **R2 truthful regional outcomes** (state-aware Field Notes receipts for the five regional bindings), is being implemented by the attended session right now, in its clone, not by this task:

| Receipt | Time (UTC) | Result |
|---|---|---|
| R109 `RegionalSituationOutcomeTests` RED | 04:31:22 | 13 cases, 2 passed, 11 failed — the intended failing tests for misleading completed/released note text |
| R110 `RegionalSituation` focused | 04:32:57 | **88/88 passed**, zero compile errors, Unity exit 0 |

So the R2 implementation exists and passes its focused suite in the clone. It has **not** been published into this checkout (no tracked `.cs` is modified; `RELEASE-REGIONAL-OUTCOMES.md` is still untracked and ends at "Focused verification follows before publication"). Native acceptance (the seed-64 Morrowfast iron delivery with a rendered receipt after F5/F6) and the publication commit are the attended session's next steps. Any later firing of this task should treat R2 as owned elsewhere: if a commit touching `RegionalSituationNotes` / `RegionalRequestPart` appears on `main`, fast-forward the branch again; otherwise leave it alone.

## 4. Push status — unchanged

`git config credential.helper` unset, no `~/.git-credentials`, `git push --dry-run` fails with `could not read Username for 'https://github.com'` from the isolated VM. Reads work; `origin/main` is still at `c7fdd5a7`, ~369 commits behind local `main`. The cloud sandbox has neither the objects nor a credential for this repository. From a normal terminal on the Mac:

```sh
cd /Users/steven/caves-of-ooo
git push -u origin release-candidate
```

Because `release-candidate` now contains `main` in full, that single push also uploads everything `origin/main` is missing; a following `git push origin main` is then cheap.

## 5. The hourly task — one decision still needed

Five firings so far (≈03:26 ×3, 03:39, 04:39). Each future firing at :39 UTC will: run the guard, find `main` either unchanged (nothing to do) or advanced by the attended session (fast-forward the branch), fail the push, and write another dated report and phone notification. The task itself has not been changed by any run — that is the user's call. Options, in order of least surprise: disable `game ideas`; convert it to a one-shot; or replace its prompt with a recurring check that stops silently when `Tools/Release/release_candidate_status.sh` returns exit 2 or reports `origin/release-candidate is up to date` and `release-candidate` equals `main`.

## 6. Explicitly not done

- No Unity, tests or native harness on the user's machine; the Editor and the attended session's clone were not touched.
- No R2 code, no post-R2 milestone, no C#, blueprint or asset authoring (no compiler in this VM; unverified code into a 14,917-test project is a liability).
- No change to `main`, spawn `Overworld.2.6.0`, camera, 1.2× view, reveal, or any gameplay setting.
- No change to the scheduled task.
