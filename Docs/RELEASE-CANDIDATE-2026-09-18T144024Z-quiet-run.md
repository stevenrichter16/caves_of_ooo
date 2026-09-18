# Caves of Ooo — release-candidate run, 2026-09-18T14:40:24Z: quiet run, one small change on the cloud side

**Branch:** `release-candidate`, tip before this run `cb4aebfd` (twelve commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Ledger of all runs:** [RELEASE-CANDIDATE-RUNS](RELEASE-CANDIDATE-RUNS.md). Previous report: [T134020Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T134020Z-quiet-run.md).

Fifteenth unattended firing of the hourly task `game ideas` (`39 * * * *`; fired 14:39 UTC; next 15:39 UTC, confirmed against the task list this run). Nothing on the game side changed and nothing on the repository side changed: `main` is still `d98af95f`, `origin/main` is still `c7fdd5a7` (checked with `git ls-remote`, not `fetch`, so no new maintenance lock), and the branch still cannot be pushed from either host a scheduled run can reach. This is the eighth consecutive quiet result since 07:51 UTC.

## 1. Verified, nothing re-implemented

- Guard (branch copy, `--repo`): exit 0. Quiet window satisfied by 59 minutes; no ref locks. Topology **AHEAD** by twelve documentation/tooling commits. Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`. Two standing warnings, both known: 70 stray `tmp_obj_*` files (was 64) and `.git/objects/maintenance.lock`. Note: the stale `main` copy of the guard, run without `--repo`, still reports the same three files as `MISMATCH` and exits 3; only the branch copy knows the CHANGED-ON-MAIN state. Read the branch copy (`git show release-candidate:Tools/Release/release_candidate_status.sh`) before trusting an exit 3.
- Push, both hosts, re-tested rather than assumed. **One difference from last hour:** the cloud sandbox's git proxy now allows *read* access to the repository again (`git ls-remote` returned `origin/main` = `c7fdd5a7`, and the blobless depth-1 probe clone succeeded), but the `push --dry-run` is still refused with HTTP 403, *stevenrichter16/caves_of_ooo is not in this session's authorized repository set, so the proxy will not inject a credential for it. To fix, add the repository to the session's sources.* No `gh` CLI in the sandbox either. VM `git push --dry-run` → *could not read Username for 'https://github.com'*, no credential helper. Net result unchanged: the push remains manual.
- R1 (`7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all on the branch; none re-run, re-applied or reverted. The assessment document in the task prompt (GAME-STATE-2026-09-17) is already committed on `main` and therefore on the branch; nothing in it was re-implemented. R4 material-use guidance not started (no Unity or C# compiler on either host a scheduled run reaches).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; 4,834 untracked report/cache/log files, untouched.

## 2. What this run changed

Only the records: this report, ledger row 15 (and the ledger's standing-state paragraph, which now says the cloud side can read but not write), and one dated bullet in `Docs/RELEASE-STABILIZATION.md`. No tooling change. Committed by explicit path onto `release-candidate` through the no-checkout temporary-index path (`HEAD` stays on `main`; nothing written into the working tree; the open Unity Editor untouched), with `-c maintenance.auto=false -c gc.auto=0`. The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place, and a push notification was sent.

## 3. Still yours to do

1. Push, from a normal terminal on the Mac: `cd ~/caves-of-ooo && git push -u origin release-candidate` — or add `stevenrichter16/caves_of_ooo` to the session's authorized sources in the Claude app; the proxy's own error text now says this is the fix, and a later run could then push from the cloud (bundle in 300 MB pieces, T075137Z report §2).
2. Decide what to do with the hourly task. Fifteen firings have produced one useful branch, a guard, a probe and a ledger, and — since 07:51 UTC — eight quiet results. Until the push happens every firing at :39 UTC re-derives this same result and adds one more report; after the push the guard reads `NEXT: IDLE`. Lowering the cadence (daily) or disabling the task until the push is done would stop the churn without losing anything.
3. From that same terminal: `rm .git/objects/maintenance.lock`, delete the stray `.git/objects/*/tmp_obj_*` files, and delete `_to_delete/` (~3.2 GB of superseded bundles).

## 4. Explicitly not done

No Unity, tests or native harness; no change under `Assets/`; no change to `main`, spawn, camera, view or gameplay settings; no change to the scheduled task; no bundle regenerated or transferred; no deletion requested; no force, amend, checkout or reset; nothing staged by wildcard.
