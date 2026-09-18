# Caves of Ooo — release-candidate run, 2026-09-18T07:51:37Z: cloud push attempted, blocked at the git proxy

**Branch:** `release-candidate`, tip before this run `6e2d26b6` (four commits ahead of `main` at `d98af95f`, documentation and the guard only). **Still not on `origin`.**
**Companions:** [T032818Z](RELEASE-CANDIDATE-2026-09-18T032818Z.md), [T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md), [T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md), [T044334Z-r1-accepted-branch-synced](RELEASE-CANDIDATE-2026-09-18T044334Z-r1-accepted-branch-synced.md), [T054039Z-main-merged-guard-topology](RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology.md), [T064016Z-quiet-run-guard-self-check](RELEASE-CANDIDATE-2026-09-18T064016Z-quiet-run-guard-self-check.md).

This is the eighth unattended firing of the hourly task (`game ideas`, `39 * * * *`; fired 07:39 UTC; next 08:39 UTC). It adds nothing to the game runtime. `main` has not moved since the 05:40 UTC run. The run's one new result is that the branch can now be carried to the cloud sandbox in pieces, so the transfer limit the first report cited is no longer the obstacle — but the cloud sandbox's git proxy still refuses to push to this repository, so the push remains manual (or needs the repository authorized for the session; section 3).

## 1. Nothing to implement twice — what was checked and left alone

- Guard (branch copy) run first: exit 0, quiet window satisfied by 56 minutes, no lock files. Topology **AHEAD** (`f4df480a`, `a31dd2d6`, `f7d96860`, `6e2d26b6`). Manifest 96/99 exact + 3 `CHANGED-ON-MAIN`, 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`.
- `main` is still `d98af95f` (regional opt-in). `origin/main` is still `c7fdd5a7`; `origin` has no `release-candidate`.
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications and 4,829 untracked report/cache/log files, unchanged from the previous run and left uncommitted as before.
- R1/R2/fullscreen-UI/opt-in milestones were not re-run, re-applied or reverted. **R4 material-use guidance** (`Docs/RELEASE-MATERIAL-GUIDANCE-PLAN.md`) remains owned by the attended session and was not started: this VM has no Unity or C# compiler.

## 2. What this run tried: pushing from the cloud sandbox

The first report (T032818Z) noted that a bundle of `origin/main..release-candidate` is ~1.06 GB and exceeds the 400 MB per-file device-to-cloud transfer limit. This run tested the obvious workaround:

1. `git bundle create … c7fdd5a7..release-candidate` on the VM (380 commits; 1,090,234,404 bytes; SHA-256 `d7a7cf7f…be546`), split into four 300 MB pieces.
2. Each piece staged to the cloud sandbox in its own call (all four succeeded; about two minutes total), reassembled there, checksum identical.
3. In the cloud sandbox: bare clone, `git fetch origin main` (`c7fdd5a7`, 8.8 MB, succeeded — the repository is readable through the proxy), `git fetch <bundle>` imported `release-candidate` at `6e2d26b6`; no blob over GitHub's 100 MB limit.
4. `git push origin release-candidate` → **HTTP 403 from the git proxy:** *"stevenrichter16/caves_of_ooo is not in this session's authorized repository set, so the proxy will not inject a credential for it. To fix, add the repository to the session's sources."*

So the transfer works; the credential does not. Both hosts are blocked for different reasons: the VM has no GitHub credential at all (`could not read Username`), and the cloud sandbox has a token that the proxy will only use for repositories authorized for the session.

## 3. Push status — two ways to close it

**Either** (as in every earlier report), from a normal terminal on the Mac:

```sh
cd /Users/steven/caves-of-ooo
git push -u origin release-candidate
```

**Or** add `stevenrichter16/caves_of_ooo` to the scheduled task's / session's authorized repositories ("sources") in the Claude app. Once that is in place, a future unattended run can repeat section 2's bundle-in-pieces route and push from the cloud sandbox without a terminal. Either way, after the push the guard reads `NEXT: IDLE`.

## 4. Leftovers that need deleting by hand

The VM cannot delete inside the connected folder (the delete-permission request needs a person to approve it and none was there). These untracked files are in the ignored-by-convention `_to_delete/` folder and can go as soon as the push succeeds:

- `_to_delete/release-candidate.bundle` — 1.06 GB, from the 03:28 UTC run (tip `17b12dc7`, superseded).
- `_to_delete/rc-bundle/release-candidate.bundle` — 1.09 GB, this run (tip `6e2d26b6`).
- `_to_delete/rc-bundle/rc.part.00` … `rc.part.03` — the same bytes split into 300 MB pieces, 1.09 GB.

About 3.2 GB in total. None of it is tracked; none of it is needed after the push. If you authorize the repository for the session instead, a future run will regenerate the bundle anyway (50 seconds), so the pieces are not worth keeping.

## 5. What this run changed

- Guard `Tools/Release/release_candidate_status.sh`: the `NEXT: PUSH-ONLY` verdict now names both remedies (terminal push, or authorize the repository for the cloud session and push from there). No other change; still read-only; `bash -n` passes.
- This report, one dated bullet in `Docs/RELEASE-STABILIZATION.md`, a two-line note in `Docs/RELEASE-AGENT-PROMPT.md`.

Committed by explicit path onto `release-candidate` through the same no-checkout temporary-index path the earlier runs used (`HEAD` stays on `main`; no tracked file in the working tree changes; the open Unity Editor is untouched). The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place.

## 6. The hourly task — decision still open

Eight firings so far (≈03:26 ×3, 03:39, 04:39, 05:39, 06:39, 07:39). Each future firing at :39 UTC will run the guard, find `NEXT: PUSH-ONLY` until the push happens, and then `NEXT: IDLE`. No run has changed the task; that remains the user's call: disable `game ideas`, convert it to a one-shot, or give it a prompt that stops silently on `NEXT: IDLE`.

## 7. Explicitly not done

- No Unity, tests or native harness; the Editor and the attended session's clone were not touched.
- No R4 code, blueprint or asset authoring.
- No change to `main`, the spawn `Overworld.2.6.0`, camera, 1.2× view, reveal or any gameplay setting.
- No change to the scheduled task's schedule, prompt or enabled state.
- No force, amend, checkout or reset; nothing staged by wildcard.
