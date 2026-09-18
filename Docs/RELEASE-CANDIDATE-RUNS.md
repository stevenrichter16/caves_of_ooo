# Caves of Ooo — release-candidate run ledger

One row per unattended firing of the hourly scheduled task `game ideas` (`trig_015PM4RxWRDFb2RPPsDeJUox`, cron `39 * * * *`, approvals bypassed). Read this before opening any of the dated `RELEASE-CANDIDATE-*.md` reports: it says what each run found and changed, so a new run does not have to re-read ten reports to learn that the only open step is the push. The dated reports remain the source of record for each run; `Docs/RELEASE-STABILIZATION.md` carries the same facts as dated bullets.

**Standing state (as of the 09:39 UTC run, 18 September 2026):** `main` = `d98af95f` (regional opt-in), unchanged since 05:40 UTC. `release-candidate` carries `main` in full plus documentation/tooling commits only. `origin/main` = `c7fdd5a7`; `origin` has no `release-candidate`. Guard verdict `NEXT: PUSH-ONLY`. The push cannot be made from either host a scheduled run can reach (VM: no GitHub credential; cloud sandbox: git proxy 403 because `stevenrichter16/caves_of_ooo` is not in the session's authorized sources), so it is a manual step: `git push -u origin release-candidate` from a credentialed terminal, or authorize the repository for the session and let a later run push from the cloud.

## Runs

| # | Fired (UTC) | Report | Branch tip after | What the run found | What it changed |
|---|---|---|---|---|---|
| 1–3 | ≈03:26 (three concurrent firings of the same task) | [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md) | `e5af1c70` | No `release-candidate` existed; the 99-file R1 candidate was intact in `Docs/ReleaseHandoff/`. The second and third runs found the first still writing and stood down | First run: branch from `main` at `41820270`, apply the R1 candidate (`7622d71f`), report (`fe24212d`); produced a 1.06 GB bundle now under `_to_delete/`. Second run: published the phone artifact "Ooo Release Candidate". Third run: independent countercheck (99/99 hashes), recorded the concurrent firing (`e5af1c70`) |
| 4 | 03:39 | [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md) | `f7a3edde` | The trigger is one hourly task (`39 * * * *`, prompt replaced 03:23 UTC), not a duplicate entry; a previous run was still amending the tip when this one began | Added the read-only guard `Tools/Release/release_candidate_status.sh` |
| 5 | 04:39 | [T044334Z-r1-accepted-branch-synced](RELEASE-CANDIDATE-2026-09-18T044334Z-r1-accepted-branch-synced.md) | `f4df480a` | The attended session had accepted R1 onto `main` (`519518b7`, built on top of the branch), leaving the branch one commit behind `main` | Fast-forwarded the branch to `519518b7`, then one report commit |
| 6 | 05:39 | [T054039Z-main-merged-guard-topology](RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology.md) | `f7d96860` | `main` had moved again (R2 receipts `4aab2aac`, fullscreen canvas `816ed752`, regional opt-in `d98af95f`); branch diverged by one report commit | Conflict-free two-parent merge `a31dd2d6` via temporary index; guard learned EQUAL/AHEAD/BEHIND/DIVERGED and treats byte-identical-to-`main` manifest files as accepted edits |
| 7 | 06:39 | [T064016Z-quiet-run-guard-self-check](RELEASE-CANDIDATE-2026-09-18T064016Z-quiet-run-guard-self-check.md) | `6e2d26b6` | Quiet; the `main` copy of the guard is stale and reports a false exit 3 | Guard warns when a stale copy runs and prints a `NEXT:` verdict |
| 8 | 07:39 | [T075137Z-cloud-push-attempt](RELEASE-CANDIDATE-2026-09-18T075137Z-cloud-push-attempt.md) | `0995ee87` | A 1.09 GB bundle can be carried to the cloud sandbox in 300 MB pieces, but the sandbox's git proxy refuses the push (403, repository not authorized) | Guard's PUSH-ONLY verdict names both remedies; bundle leftovers added under `_to_delete/` (~3.2 GB total) |
| 9 | 08:39 | [T084023Z-quiet-run-push-probe](RELEASE-CANDIDATE-2026-09-18T084023Z-quiet-run-push-probe.md) | `dd752139` | Quiet; both hosts still refuse the push | Added `Tools/Release/cloud_push_probe.sh` (blobless clone + `push --dry-run`, seconds instead of a bundle) |
| 10 | 09:39 | [T093958Z-quiet-run-ledger](RELEASE-CANDIDATE-2026-09-18T093958Z-quiet-run-ledger.md) | see report | Quiet; guard exit 0, `NEXT: PUSH-ONLY`; cloud probe 403, VM no credential; 27 stray `tmp_obj_*` files (was 18) | This ledger; report; one bullet in RELEASE-STABILIZATION; a note in RELEASE-AGENT-PROMPT |

## What every run has left alone

- `main`, the configured spawn `Overworld.2.6.0`, camera, 1.2× view, reveal, and every gameplay setting.
- Anything under `Assets/` (no Unity or C# compiler is available to a scheduled run; R4 material guidance stays with the attended session).
- The open Unity Editor and the attended session's clone; the two modified `Assets/UnityMCP/Log/*.log` files and the ~4,800 untracked report/cache files (never staged by wildcard).
- The scheduled task itself (schedule, prompt, enabled state). Disabling it, making it a one-shot, or giving it a prompt that stops on `NEXT: IDLE` is the user's call.
- The ~3.2 GB of bundle leftovers under `_to_delete/` and the stray `.git/objects/*/tmp_obj_*` files: both need a normal terminal (the VM cannot delete without a permission grant that was not answered).

## How a run commits without touching the working tree

`HEAD` stays on `main`. New or edited files are prepared outside the checkout, hashed with `git hash-object -w`, placed in a temporary index (`GIT_INDEX_FILE`) read from the branch tip, written with `git write-tree` / `git commit-tree`, and the branch ref is advanced with `git update-ref refs/heads/release-candidate <new> <expected-old>` so a concurrent run cannot clobber it. Nothing is written into the working tree, so the Editor never sees a change.
