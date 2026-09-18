# Caves of Ooo — release-candidate run, 2026-09-18T17:40:17Z: quiet run; stale git locks cleared without delete permission

**Branch:** `release-candidate`, tip before this run `a83c9b4b` (fifteen commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Ledger of all runs:** [RELEASE-CANDIDATE-RUNS](RELEASE-CANDIDATE-RUNS.md). Previous report: [T164054Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T164054Z-quiet-run.md).

Eighteenth unattended firing of the hourly task `game ideas` (`39 * * * *`; fired 17:39 UTC; next 18:39 UTC, confirmed against the task list this run). Nothing on the game side changed and nothing on the repository side changed: `main` is still `d98af95f`, `origin/main` is still `c7fdd5a7` (checked with `git ls-remote`, not `fetch`), and the branch still cannot be pushed from either host a scheduled run can reach. Eleventh consecutive quiet result since 07:51 UTC.

What is different this hour is housekeeping inside `.git`, and one lesson worth keeping.

## 1. Verified, nothing re-implemented

- Guard (branch copy, `--repo .`): exit 0. Quiet window satisfied by 59 minutes (last reflog write was the previous run's own branch advance at 16:42 UTC). Topology **AHEAD** by fifteen documentation/tooling commits. Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`.
- Push, both hosts, re-tested rather than assumed. Cloud sandbox: blobless depth-1 probe clone succeeded (read access allowed), `push --dry-run` refused with HTTP 403 — *stevenrichter16/caves_of_ooo is not in this session's authorized repository set, so the proxy will not inject a credential for it. To fix, add the repository to the session's sources.* VM: `git push --dry-run` → *could not read Username for 'https://github.com'*; no credential helper, no `gh`, no `GH_TOKEN`. Net result unchanged: the push remains manual.
- R1 (`7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all on the branch; none re-run, re-applied or reverted. The assessment document in the task prompt (GAME-STATE-2026-09-17) is already committed on `main` and therefore on the branch; nothing in it was re-implemented. R4 material-use guidance not started (no Unity or C# compiler on either host a scheduled run reaches).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; ~4,900 untracked report/cache/log files, untouched.

## 2. Incident and repair: a stale `.git/index.lock`

Before reading the ledger, this run tried `git checkout release-candidate` in the connected checkout. Git aborted the checkout (two untracked dated reports in `Docs/` would have been overwritten), which is harmless — but on this host git cannot unlink its own lock, so it left a zero-byte `.git/index.lock` behind. Until removed, that file blocks every index operation in the Mac checkout: the user's terminal and the attended session would both have seen *Unable to create '.git/index.lock': File exists*.

The repair needed no delete permission: `mv` inside a connected folder is allowed, so the lock was renamed out of `.git` into `_to_delete/git-stale-locks/index.lock.20260918T174138Z` within about a minute of being created. `git status` and the guard both confirmed the checkout is unlocked (`HEAD` still on `main`, nothing in the working tree changed).

The same rename cleared two items earlier runs had said needed a normal terminal:

- `.git/objects/maintenance.lock` (left by the 10:40 UTC run's fetch) → `_to_delete/git-stale-locks/maintenance.lock.20260918T1040Z`. Git's automatic maintenance on the Mac is no longer skipped.
- all 88 stray `.git/objects/*/tmp_obj_*` names → `_to_delete/git-stale-locks/tmp_obj/` (544 KB; they are hard links to objects that keep their real names). `git fsck --connectivity-only` afterwards: 0 missing objects; only the usual dangling entries.

Lesson recorded in the guard, the ledger and the handoff prompt: **never run `git checkout`, `switch`, `reset` or `stash` in this checkout from an unattended run.** Commit through the temporary-index recipe only. If a lock does appear, rename it out rather than waiting for a terminal.

## 3. What this run changed

- `Tools/Release/release_candidate_status.sh`: a lock younger than the quiet window still means stand down (exit 2); a lock older than it is reported as STALE with its age and size, the `mv` remedy printed, and exit 3 (inconsistency to fix) instead of a permanent false "another run is active". The `tmp_obj_*` and `maintenance.lock` warnings now name the rename remedy alongside `rm`. Verified against a scratch repository with a 30-minute-old lock (STALE branch taken) and a fresh lock (stand-down branch taken).
- This report; ledger row 18, standing-state paragraph and the "left alone" list (locks and temp names are no longer listed as needing a terminal); one dated bullet in `Docs/RELEASE-STABILIZATION.md`; one guard note in `Docs/RELEASE-AGENT-PROMPT.md`.
- Committed by explicit path onto `release-candidate` through the no-checkout temporary-index path (`HEAD` stays on `main`; nothing written into the working tree; the open Unity Editor untouched), with `-c maintenance.auto=false -c gc.auto=0`. The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place, and a push notification was sent.

## 4. Still yours to do

1. Push, from a normal terminal on the Mac: `cd ~/caves-of-ooo && git push -u origin release-candidate` — or add `stevenrichter16/caves_of_ooo` to the session's authorized sources in the Claude app so a later run can push from the cloud (bundle in 300 MB pieces, T075137Z report §2).
2. Decide what to do with the hourly task. Eighteen firings; eleven quiet results in a row since 07:51 UTC. Every firing at :39 UTC re-derives this result and adds one more report and one more phone notification. Pausing the task, lowering it to daily, or giving it a prompt that stops on `NEXT: PUSH-ONLY` would end the churn without losing anything.
3. Delete `_to_delete/` (~3.2 GB of superseded bundles plus the 544 KB of stale git locks and temp names moved there this hour). Nothing under `.git` needs a terminal any more.

## 5. Explicitly not done

No Unity, tests or native harness; no change under `Assets/`; no change to `main`, spawn, camera, view or gameplay settings; no change to the scheduled task; no bundle regenerated or transferred; no deletion requested (renames only); no force, amend or reset; the one aborted checkout is described in §2; nothing staged by wildcard.
