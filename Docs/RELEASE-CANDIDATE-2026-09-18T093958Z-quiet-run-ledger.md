# Caves of Ooo — release-candidate run, 2026-09-18T09:39:58Z: quiet run; run ledger added

**Branch:** `release-candidate`, tip before this run `dd752139` (six commits ahead of `main` at `d98af95f`, documentation and release tooling only). **Still not on `origin`.**
**Ledger of all runs:** [RELEASE-CANDIDATE-RUNS](RELEASE-CANDIDATE-RUNS.md) (new this run). Previous report: [T084023Z-quiet-run-push-probe](RELEASE-CANDIDATE-2026-09-18T084023Z-quiet-run-push-probe.md).

Tenth unattended firing of the hourly task `game ideas` (`39 * * * *`; fired 09:39 UTC; next 10:39 UTC). Nothing on the game side changed: `main` is still `d98af95f`, `origin/main` is still `c7fdd5a7`, and the branch still cannot be pushed from any host a scheduled run can reach.

## 1. Verified, nothing re-implemented

- Guard (branch copy, `--repo`): exit 0. Quiet window satisfied by 56 minutes; no lock files. Topology **AHEAD** by six documentation/tooling commits. Manifest 96/99 exact + 3 `CHANGED-ON-MAIN` (byte-identical to `main`), 0 missing, 0 mismatched. Verdict `NEXT: PUSH-ONLY`. (The stale `main` copy of the guard was run once first, by habit, and gave its known false exit 3; the branch copy is authoritative, as the 06:40 UTC report says.)
- Push probe: cloud sandbox HTTP 403 (*not in this session's authorized repository set*); VM has no GitHub credential. Same as 08:43 UTC.
- R1 (`7622d71f`), R1 acceptance (`519518b7`), R2 receipts (`4aab2aac`), fullscreen-canvas repair (`816ed752`) and regional opt-in (`d98af95f`) are all on the branch; none was re-run, re-applied or reverted. R4 material-use guidance not started (no Unity or C# compiler here).
- Working tree: only the two `Assets/UnityMCP/Log/*.log` modifications; 4,834 untracked report/cache/log files, untouched. Stray `.git/objects/*/tmp_obj_*` files have grown from 18 to 27 (harmless; delete from a normal terminal). `_to_delete/` still holds ~3.1 GB of bundle leftovers.
- Scheduled task confirmed via the task API: `game ideas`, enabled, last run 09:39:14 UTC succeeded, next 10:39 UTC. Not modified.

## 2. What this run added

The nine earlier reports say the same thing in progressively longer form, and a new run had to read most of them to learn that the only open step is the push. **`Docs/RELEASE-CANDIDATE-RUNS.md`** is a one-table ledger: one row per firing with the report link, branch tip, what was found and what changed, followed by the standing state, the list of things every run has left alone, and the no-checkout commit recipe. Future reports can stay short and point at it. `Docs/RELEASE-AGENT-PROMPT.md` gains a two-line note telling the next run to read the ledger first; `Docs/RELEASE-STABILIZATION.md` gains one dated bullet.

Committed by explicit path onto `release-candidate` through the no-checkout temporary-index path (`HEAD` stays on `main`; nothing written into the working tree; the open Unity Editor untouched). The phone-readable copy is the existing artifact "Ooo Release Candidate", updated in place.

## 3. Still yours to do

1. Push, from a normal terminal on the Mac: `cd ~/caves-of-ooo && git push -u origin release-candidate` — or add `stevenrichter16/caves_of_ooo` to the session's authorized sources in the Claude app so a later run can push from the cloud.
2. Decide what to do with the hourly task. Until the push happens every firing at :39 UTC re-derives this same result and adds one more report; after the push the guard reads `NEXT: IDLE` and a run has nothing to do.
3. Delete `_to_delete/` (~3.1 GB) and the stray `.git/objects/*/tmp_obj_*` files when convenient.

## 4. Explicitly not done

No Unity, tests or native harness; no change under `Assets/`; no change to `main`, spawn, camera, view or gameplay settings; no change to the scheduled task; no bundle regenerated or transferred; no deletion requested; no force, amend, checkout or reset; nothing staged by wildcard.
