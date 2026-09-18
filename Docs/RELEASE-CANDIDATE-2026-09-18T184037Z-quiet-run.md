# Caves of Ooo — release-candidate run, 2026-09-18T18:40:37Z: quiet run, records only; notifications now change-gated

**Branch:** `release-candidate`, tip before this run `feeca1d9` (sixteen commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Ledger of all runs:** [RELEASE-CANDIDATE-RUNS](RELEASE-CANDIDATE-RUNS.md). Previous report: [T174017Z-quiet-run-stale-locks-cleared](RELEASE-CANDIDATE-2026-09-18T174017Z-quiet-run-stale-locks-cleared.md).

Nineteenth unattended firing of the hourly task `game ideas` (`39 * * * *`; fired 18:39 UTC; next 19:39 UTC, confirmed against the task list this run). Nothing on the game side changed and nothing on the repository side changed: `main` is still `d98af95f`, `origin/main` is still `c7fdd5a7` (checked with `git ls-remote`, not `fetch`), and the branch still cannot be pushed from either host a scheduled run can reach. Twelfth consecutive quiet result since 07:51 UTC.

## 1. Verified, nothing re-implemented

- Guard (branch copy, `--repo .`): exit 0. Quiet window satisfied by 55 minutes (last reflog write was the previous run's own branch advance at 17:45 UTC); no lock files of any age; no stray `tmp_obj_*` names and no `maintenance.lock` — the 17:40 UTC rename held, and this run's own commits are the first since. Topology **AHEAD** by sixteen documentation/tooling commits. Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`.
- Push, both hosts, re-tested rather than assumed. Cloud sandbox: blobless depth-1 probe clone succeeded (read access allowed), `push --dry-run` refused with HTTP 403 — *stevenrichter16/caves_of_ooo is not in this session's authorized repository set, so the proxy will not inject a credential for it. To fix, add the repository to the session's sources.* VM: `git push --dry-run` → *could not read Username for 'https://github.com'*; no credential helper, no `gh`, no `GH_TOKEN`. Net result unchanged: the push remains manual.
- R1 (`7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all on the branch; none re-run, re-applied or reverted. The assessment document in the task prompt (GAME-STATE-2026-09-17) is already committed on `main` and therefore on the branch; nothing in it was re-implemented. R4 material-use guidance not started (no Unity or C# compiler on either host a scheduled run reaches).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; 4,934 untracked report/cache/log files, untouched. `HEAD` still on `main`; no `git checkout`, `switch`, `reset` or `stash` was run (the 17:40 UTC rule was followed).
- `_to_delete/` still holds ~3.1 GB (bundles, `rc-bundle/`, `_transfer-empty/`, `git-stale-locks/`); nothing added to it this hour.

## 2. What this run changed

- Records only in the repository: this report, ledger row 19 (and the ledger's standing-state paragraph), one dated bullet in `Docs/RELEASE-STABILIZATION.md`, and one **notification note** in `Docs/RELEASE-AGENT-PROMPT.md`. No tooling change. Committed by explicit path onto `release-candidate` through the no-checkout temporary-index path (`HEAD` stays on `main`; nothing written into the working tree; the open Unity Editor untouched), with `-c maintenance.auto=false -c gc.auto=0`.
- **Phone notifications are now change-gated.** The earlier quiet runs' reports each record sending a near-identical push notification. From this run on, a scheduled run sends a phone notification only when the standing state changes: the push succeeds or becomes possible (probe exit 0), `main` or `origin/main` moves, the guard exits non-zero, a run has to repair something, or a run fails outright. A quiet result still gets its dated report, ledger row and the updated phone artifact "Ooo Release Candidate" (which is where a quiet run's evidence lives), but no notification. **This run sent none.**

## 3. Still yours to do

1. Push, from a normal terminal on the Mac: `cd ~/caves-of-ooo && git push -u origin release-candidate` — or add `stevenrichter16/caves_of_ooo` to the session's authorized sources in the Claude app so a later run can push from the cloud (bundle in 300 MB pieces, T075137Z report §2).
2. Decide what to do with the hourly task. Nineteen firings; twelve quiet results in a row since 07:51 UTC. Every firing at :39 UTC re-derives this result and adds one more report commit to the branch. Pausing the task, lowering it to daily, or giving it a prompt that stops on `NEXT: PUSH-ONLY` would end the churn without losing anything.
3. Delete `_to_delete/` (~3.1 GB of superseded bundles plus the stale git locks and temp names moved there at 17:41 UTC).

## 4. Explicitly not done

No Unity, tests or native harness; no change under `Assets/`; no change to `main`, spawn, camera, view or gameplay settings; no change to the scheduled task; no bundle regenerated or transferred; no deletion requested; the only renames were the seven `tmp_obj_*` names this run's own commit created, moved into `_to_delete/git-stale-locks/tmp_obj/` afterwards (`git fsck --connectivity-only`: 0 missing); no force, amend, checkout or reset; nothing staged by wildcard; no phone notification (see §2).
