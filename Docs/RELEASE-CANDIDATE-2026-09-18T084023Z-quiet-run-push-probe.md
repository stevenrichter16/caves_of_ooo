# Caves of Ooo — release-candidate run, 2026-09-18T08:40:23Z: quiet run; cheap push-authorization probe added

**Branch:** `release-candidate`, tip before this run `0995ee87` (five commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Companions:** [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md), [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md), [T044334Z-r1-accepted-branch-synced](RELEASE-CANDIDATE-2026-09-18T044334Z-r1-accepted-branch-synced.md), [T054039Z-main-merged-guard-topology](RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology.md), [T064016Z-quiet-run-guard-self-check](RELEASE-CANDIDATE-2026-09-18T064016Z-quiet-run-guard-self-check.md), [T075137Z-cloud-push-attempt](RELEASE-CANDIDATE-2026-09-18T075137Z-cloud-push-attempt.md).

This is the ninth unattended firing of the hourly scheduled task (`game ideas`, `trig_015PM4RxWRDFb2RPPsDeJUox`, `39 * * * *`; fired 08:39 UTC; next 09:39 UTC). It adds nothing to the game runtime. `main` has not moved since the 05:40 UTC run and `origin/main` is still `c7fdd5a7`. The one new thing this run contributes is a probe that answers "can this host push?" in seconds instead of by transferring a 1 GB bundle; it was run on both hosts and both still say no.

## 1. Nothing to implement twice — what was checked and left alone

- Guard (branch copy, `--repo`) run first: exit 0, quiet window satisfied by 47 minutes, no lock files. Topology **AHEAD** by five documentation/tooling commits (`f4df480a`, `a31dd2d6`, `f7d96860`, `6e2d26b6`, `0995ee87`). Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`.
- `main` is still `d98af95f` (regional opt-in). `origin` has `main` at `c7fdd5a7` and no `release-candidate` (checked from both the VM and the cloud sandbox).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; 4,834 untracked report/cache/log files (five more than last run, all under report folders), left uncommitted as before. Nothing staged by wildcard.
- R1 (99-file candidate, `7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all already on the branch and were not re-run, re-applied or reverted. **R4 material-use guidance** (`Docs/RELEASE-MATERIAL-GUIDANCE-PLAN.md`) remains owned by the attended session and was not started: this VM has no Unity or C# compiler, so nothing in `Assets/` could be verified here.
- The 18 stray `.git/objects/*/tmp_obj_*` files and the ~3.2 GB of bundle leftovers under `_to_delete/` are unchanged. The earlier run's delete-permission request went unanswered, so this run did not ask again.

## 2. Push status — verified cheaply, still blocked on both hosts

The 07:51 UTC run learned the hard way (1.09 GB bundle, four 300 MB pieces, ~2 minutes of transfer) that the cloud sandbox's git proxy will not push to this repository. That question does not need the bundle to answer it. A blobless, depth-1, no-checkout clone (~9 MB, a few seconds) followed by `git push --dry-run` negotiates with GitHub's receive-pack service — which is where the credential is checked — and sends no objects.

Result this run:

| Host | Probe result | Meaning |
|---|---|---|
| Cloud sandbox | HTTP 403: *not in this session's authorized repository set* | repository still not authorized for the scheduled task's session |
| VM (this checkout) | `could not read Username for 'https://github.com'` | still no GitHub credential on the VM |

So the push is still manual, exactly as in every earlier report. **Either**, from a normal terminal on the Mac:

```sh
cd /Users/steven/caves-of-ooo
git push -u origin release-candidate
```

**Or** add `stevenrichter16/caves_of_ooo` to the scheduled task's / session's authorized repositories ("sources") in the Claude app. Once that is done, the next hourly run's probe reads `AUTHORIZED` and it can use the bundle route from the T075137Z report to push from the cloud without a terminal. After the push the guard reads `NEXT: IDLE`.

## 3. What this run added

- **`Tools/Release/cloud_push_probe.sh`** (new, read-only): the probe described above. Exit 0 = push authorized from this host (dry run only; nothing is pushed); exit 3 = refused (403 or no credential) — leave the push manual and do not transfer the bundle; exit 4 = clone/environment failure. It pushes to a dry-run ref name `release-candidate-probe` that never exists on origin. `bash -n` passes; exercised on both hosts this run with the results in the table above.
- A **Push note** in `Docs/RELEASE-AGENT-PROMPT.md` telling the next run to use the probe before considering any bundle transfer.
- This report and one dated bullet in `Docs/RELEASE-STABILIZATION.md`.

Committed by explicit path onto `release-candidate` through the same no-checkout temporary-index path the earlier runs used (`HEAD` stays on `main`; no tracked file in the working tree changes; nothing new is written into the working tree; the open Unity Editor is untouched). The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place.

## 4. The hourly task — decision still open

Nine firings so far (≈03:26 ×3, 03:39, 04:39, 05:39, 06:39, 07:39, 08:39). The task runs with approvals bypassed and is still enabled. Each future firing at :39 UTC will run the guard, find `NEXT: PUSH-ONLY` until the push happens, then `NEXT: IDLE`. No run has changed the task; that remains the user's call: disable `game ideas`, convert it to a one-shot, or replace its prompt with one that runs the guard and probe and stops silently on `NEXT: IDLE`.

## 5. Explicitly not done

- No Unity, tests or native harness; the Editor and the attended session's clone were not touched.
- No R4 code, blueprint or asset authoring; no change under `Assets/`.
- No change to `main`, the spawn `Overworld.2.6.0`, camera, 1.2× view, reveal or any gameplay setting.
- No change to the scheduled task's schedule, prompt or enabled state.
- No bundle regenerated or transferred; no deletion requested; no force, amend, checkout or reset; nothing staged by wildcard.
