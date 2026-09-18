# Caves of Ooo — release-candidate run, 2026-09-18T10:40:57Z: quiet run; guard now flags the maintenance lock

**Branch:** `release-candidate`, tip before this run `4871411a` (seven commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Ledger of all runs:** [RELEASE-CANDIDATE-RUNS](RELEASE-CANDIDATE-RUNS.md). Previous report: [T093958Z-quiet-run-ledger](RELEASE-CANDIDATE-2026-09-18T093958Z-quiet-run-ledger.md).

Eleventh unattended firing of the hourly task `game ideas` (`39 * * * *`; fired 10:39 UTC; next 11:39 UTC). Nothing on the game side changed: `main` is still `d98af95f`, `origin/main` is still `c7fdd5a7`, and the branch still cannot be pushed from any host a scheduled run can reach.

## 1. Verified, nothing re-implemented

- Guard (branch copy, `--repo`): exit 0. Quiet window satisfied by 57 minutes; no ref locks. Topology **AHEAD** by seven documentation/tooling commits. Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`.
- Push, both hosts, re-tested this run rather than assumed: cloud sandbox `git push --dry-run` → HTTP 403 (*stevenrichter16/caves_of_ooo is not in this session's authorized repository set*); VM `git push --dry-run` → *could not read Username for 'https://github.com'*. Same as every run since 07:51 UTC.
- R1 (`7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all on the branch; none re-run, re-applied or reverted. R4 material-use guidance not started (no Unity or C# compiler on either host a scheduled run reaches).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; 4,834 untracked report/cache/log files, untouched.

## 2. What this run added — and one leftover it caused

This run's `git fetch origin main` (done to confirm `origin/main` had not moved) triggered git's automatic maintenance, which on this host cannot unlink its lock: **`.git/objects/maintenance.lock` now exists** (zero bytes, 10:40 UTC), and stray `.git/objects/*/tmp_obj_*` files grew from 27 to 34. Neither affects correctness or the branch, but the lock makes `git maintenance run --auto` (and so automatic gc) silently skip on the Mac until it is deleted from a normal terminal.

So the one change this run makes is to the guard, `Tools/Release/release_candidate_status.sh`: section [4] now warns when `maintenance.lock` is present, prints the one-line remedy, and tells the host to run any fetch/hash-object/commit-tree as `git -c maintenance.auto=false -c gc.auto=0 …` so no new lock is left. (A first commit of this run claimed the flags also avoid the `tmp_obj_*` files; committing it disproved that — nine more appeared, 34→43. They are git's hard-linked temp names for each object written, which this host cannot remove: same inode, no extra space, unavoidable here. A second commit corrected the wording in the guard, the ledger and this report.) Still read-only; `bash -n` passes; run once after the edit (exit 0, `NEXT: PUSH-ONLY`, the new warning shown). The ledger's standing state, "left alone" list and commit recipe are updated to match, and `Docs/RELEASE-STABILIZATION.md` gains one dated bullet.

Committed by explicit path onto `release-candidate` through the no-checkout temporary-index path (`HEAD` stays on `main`; nothing written into the working tree; the open Unity Editor untouched), with the same `-c maintenance.auto=false -c gc.auto=0` flags. The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place.

## 3. Still yours to do

1. Push, from a normal terminal on the Mac: `cd ~/caves-of-ooo && git push -u origin release-candidate` — or add `stevenrichter16/caves_of_ooo` to the session's authorized sources in the Claude app so a later run can push from the cloud.
2. Decide what to do with the hourly task. Until the push happens every firing at :39 UTC re-derives this same result and adds one more report; after the push the guard reads `NEXT: IDLE`.
3. From that same terminal: `rm .git/objects/maintenance.lock`, delete the stray `.git/objects/*/tmp_obj_*` files, and delete `_to_delete/` (~3.1 GB of superseded bundles).

## 4. Explicitly not done

No Unity, tests or native harness; no change under `Assets/`; no change to `main`, spawn, camera, view or gameplay settings; no change to the scheduled task; no bundle regenerated or transferred; no deletion requested; no force, amend, checkout or reset; nothing staged by wildcard.
