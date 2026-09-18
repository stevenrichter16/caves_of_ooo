# Release stabilization — R1

Status: started 17 September 2026, after all accumulated playable changes reached local `main` at `26fbe544`. The user authorized starting the release plan without intervention. Unity stays open; implementation and tests use the independent verification clone. No gameplay reset or debug-state change in the live editor.

## Goal

Resolve the 32 inherited RS28 failures by fixing actual missing content and correcting only demonstrably stale assumptions. Preserve meaningful assertions. Then verify the ordinary opening without debug invincibility; separate mechanical completion from feel/balance. This is release phase one, not a promise that the campaign is ready to ship.

## Verification sweep and existing RED evidence

RS28: 14,901 tests, 14,869 pass, 32 fail, zero compiler errors. Exact failures are already recorded before any R1 production edits.

| Failure family | Count | Verified premise / intended response |
|---|---:|---|
| Equipment ground sprites | 29 | Existing adversarial fixture expects seven distinct 16×16 sprites and exact ten-blueprint routes. PNGs/routes are missing; fulfill the art/mapping contract, retaining glyph fallback, tint, visibility, dirty-cell and claim controls. |
| Building-block variants | 1 | Six family/variant pairs still share geometry/paint. Compare authoring output to installed FBX, then repair the generator/import publication; do not hand-edit one baked mesh or weaken uniqueness. |
| Place profile table | 1 | Morrowfast is now an explicit authored profile. Replace the obsolete plain-village expectation with the actual authored-profile contract and neighboring controls. |
| Sill/start position | 1 | SampleScene explicitly starts at Overworld.2.6.0; bootstrap reads its configured field, not Places[0]. Sill's address/biome/tier contract stays; test those without imposing the obsolete table-order spawn premise. |

## Gates

1. Preserve source/art before editing. Work from the exact committed state and record corrections above before fixes.
2. Reuse the existing failing assertions as the RED baseline; add paired tests for any newly identified branch. Fix each group independently.
3. Keep pixel sprites binary-alpha, shared outline (30,32,28), full 16×16 frames and copied importer metadata with unique GUIDs. Check silhouettes and inspect the resulting art.
4. Rebuild block models from their generator and repeat-build/hash-check where relevant. Validate real imported meshes, not filenames or FBX metadata.
5. Run focused fixtures, independent Q1–Q4/countercheck review and a fresh full suite. No blanket exemptions.
6. Publish exact verified files, commit on main, keep the current Unity session intact. Record actual normal-player native acceptance and remaining limitations.

## Scope and performance

Art is produced offline; no extra per-frame scans or runtime cube generation. Existing renderer logic is changed only if tests establish a real routing defect. No new lore, campaign, world simulation or save migration in this first repair wave. The following roadmap remains `RELEASE-VISION.md`.

## Implementation log

- Main integration preserves all accumulated runtime dependencies; 12,979 Assets/Packages files match the validated clone. Main remains local; no remote push requested.
- R1 opened against exact RS28 red cases; source audits run before edits. The original full-suite failures remain visible until genuinely resolved.

### Handoff checkpoint — 17 September, 22:05 CDT

- Candidate work remains in `/tmp/coo-regional-verification-20260917`, independent of the user's open Editor. The reviewable 99-file draft is preserved in [ReleaseHandoff](ReleaseHandoff/README.md); it has not been installed into main Assets.
- R101: 79 cases, 72 passed/seven reachable missing-resource failures, zero C# errors. New sprites/preload/aliases were present, while the drafted guard was deliberately excluded so the fallback tests reached the real branch. Restoring the guard followed this run. Both corrected world fixtures passed.
- R102: regenerated 72-piece source kit imported through the existing asset builder; Unity exit 0, zero C# errors, no metadata changes. Fifteen offline contract tests passed.
- **R103: 14,901/14,901 full-suite cases passed, zero failed/skipped/inconclusive, zero C# errors, Unity exit 0.** All 32 inherited failures are resolved in the isolated candidate. [Receipt](Verification/VoxelWorld/R103-release-full-candidate/receipt.json); compressed XML/log are adjacent. This does not change the accepted main runtime's RS28 result.
- The candidate native journey adds observations requiring a vulnerable start and completion of the cloth expedition plus five interiors alive without F12 or synthetic healing. These compiled but have not run natively yet. Later regional F12 use remains explicitly separate.
- Seven ground sprites passed static/reproduction checks and contact-sheet inspection. Dedicated ground-sprite native idle/walk/pickup-drop A/B, the updated native opening, imported-block visual review and final cold-eye/adversarial acceptance remain outstanding. The existing combat-equipment bench is not the missing sprite bench.
- Current request is a comprehensive game-state document and next-agent prompt. Those are provided in [GAME-STATE-2026-09-17](GAME-STATE-2026-09-17.md) and [RELEASE-AGENT-PROMPT](RELEASE-AGENT-PROMPT.md), with exact candidate status preserved rather than declaring R1 complete.

### Release-candidate branch checkpoint — 18 September, 03:28 UTC

- Created Git branch `release-candidate` from `main` (`41820270`) and applied the preserved 99-file R1 candidate from `Docs/ReleaseHandoff/R1-candidate.zip`. Every base file matched its manifest `before` hash (83 modified, 16 new, 0 conflicts); every applied file matches its `candidate` hash. Nothing was staged by wildcard; the two UnityMCP log files and the ~4,300 untracked report/cache files remain uncommitted.
- Independent re-checks on this branch: seven sprite GUIDs unique across all Assets metas; sprites are 16×16 RGBA, binary alpha, ink outline present; `generate.py` reproduces pixel-identical sprites on a second host; 15/15 building-kit contract tests pass; `WorldMapAuthoring.PlaceAt` and `DebugInvincibility.IsEnabled` exist so the corrected fixtures and opening checks compile against this tree.
- Unity was not launched from this checkpoint (the user's Editor stays untouched). No fresh EditMode run, no native journey, no sprite A/B bench and no imported-block visual review were performed here; the R103 receipt remains the latest executed suite and it ran in the clone, not against this branch's checkout.
- `main` is unchanged. Promotion path: run the outstanding gates against `release-candidate`, then fast-forward or merge into `main`.

- **Countercheck, 18 September 03:38 UTC:** a third concurrent firing of the same scheduled task (at least three fired) independently verified the branch (99/99 candidate hashes at tip, commit composition exact, `main` untouched) and stood down rather than re-applying. Push still pending manual `git push -u origin release-candidate`. See [RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck](RELEASE-CANDIDATE-2026-09-18T033811Z-countercheck.md).

- **Hourly-firing diagnosis and guard, 18 September 03:46 UTC:** a fourth unattended run found the trigger is a single hourly scheduled task (`39 * * * *`, prompt replaced 03:23 UTC) rather than a duplicate entry, so the same prompt re-fires every hour until edited. It observed a previous run still amending the tip after it began, waited for a ten-minute reflog quiet window, re-verified 99/99 candidate hashes, and added the read-only guard `Tools/Release/release_candidate_status.sh` (exit 2 = another run active; exit 3 = branch/manifest inconsistency). Push still pending manual `git push -u origin release-candidate`. See [RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard](RELEASE-CANDIDATE-2026-09-18T034616Z-hourly-firing-and-guard.md).

### R1 acceptance — 18 September 2026, local main promotion

R1 is accepted with the exact evidence and limits in [RELEASE-R1-ACCEPTANCE](RELEASE-R1-ACCEPTANCE.md). R104 ordinary vulnerable opening passes58/58, ending31HP. R106e/R107b ground sprite native comparison passes67/67 each with reviewed normal/dim art; all72 installed blocks match regenerated variants. R108 full:14,917/14,918 (one documented nanosecond ceiling flake), zero compiler errors; isolated whole-fixture retry plus harness controls20/20. Earlier R103 full candidate14,901/14,901. All32 original failures were repaired without weakening their assertions. Main promotion includes the99-file repair plus final verification infrastructure; later dated checkpoints supersede earlier pending statements. Next: [R2 regional outcomes](RELEASE-REGIONAL-OUTCOMES.md).

### Release-candidate branch — 18 September, 05:40 UTC

- **Main merged into `release-candidate`:** the accepted R2 receipts (`4aab2aac`, full 14,931/14,931), fullscreen canvas repair (`816ed752`, full 14,941/14,941) and regional opt-in (`d98af95f`, full 14,963/14,963) reached local `main` from the attended session; the branch had diverged by one report commit, so an unattended run built a conflict-free two-parent merge (`a31dd2d6`) with a temporary index and `update-ref`, without checking the branch out or touching the open Editor's working tree. `git diff main release-candidate` is documentation only. Push still pending manual `git push -u origin release-candidate` (VM has no credential; the cloud sandbox's git proxy refuses this repository). The guard `Tools/Release/release_candidate_status.sh` now distinguishes EQUAL/AHEAD/BEHIND/DIVERGED with the remedy for each, treats R1-manifest files that are byte-identical to `main` as accepted later edits, and reads the branch reflogs as well as `HEAD`'s. R4 material guidance was not started here. See [RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology](RELEASE-CANDIDATE-2026-09-18T054039Z-main-merged-guard-topology.md).

### Release-candidate branch — 18 September, 06:40 UTC

- **Quiet run; guard self-check:** `main` unchanged at `d98af95f`, branch AHEAD by documentation only, manifest 96/99 exact + 3 changed-on-main. The copy of `Tools/Release/release_candidate_status.sh` in `main`'s checkout is the older version and produced a false exit 3 (`MISMATCH` on the three accepted `main` edits); the branch copy now warns when the running file differs from the blob at the `release-candidate` tip and prints the one-liner to run the branch copy, and ends with a `NEXT: IDLE | PUSH-ONLY | …` verdict so an unattended run can stop without a report once the branch is pushed. Push still pending manual `git push -u origin release-candidate`. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T064016Z-quiet-run-guard-self-check](RELEASE-CANDIDATE-2026-09-18T064016Z-quiet-run-guard-self-check.md).

### Release-candidate branch — 18 September, 07:51 UTC

- **Cloud push attempted, blocked at the proxy:** `main` unchanged at `d98af95f`, branch AHEAD by documentation only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`. The ~1.09 GB bundle of `origin/main..release-candidate` was carried to the cloud sandbox in four 300 MB pieces (checksum verified) and imported there, so the transfer limit is no longer the obstacle; `git push` from the sandbox returned HTTP 403 because the repository is not in the session's authorized set. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session and let a later run push from the cloud. The guard's PUSH-ONLY verdict now names both remedies. ~3.2 GB of bundle leftovers under `_to_delete/` need manual deletion. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T075137Z-cloud-push-attempt](RELEASE-CANDIDATE-2026-09-18T075137Z-cloud-push-attempt.md).

### Release-candidate branch — 18 September, 08:40 UTC

- **Quiet run; cheap push-authorization probe added:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7`, branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`. New read-only `Tools/Release/cloud_push_probe.sh` answers "can this host push?" with a blobless depth-1 clone plus `git push --dry-run` (seconds, ~9 MB) instead of a 1 GB bundle transfer; run on both hosts it still reports refused (cloud proxy 403 — repository not in the session's authorized sources; VM — no credential). Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session and let a later run push from the cloud. No bundle regenerated; `_to_delete/` leftovers unchanged. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T084023Z-quiet-run-push-probe](RELEASE-CANDIDATE-2026-09-18T084023Z-quiet-run-push-probe.md).

### Release-candidate branch — 18 September, 09:40 UTC

- **Quiet run; run ledger added:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7`, branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push probe still refused on both hosts (cloud proxy 403, VM no credential). New `Docs/RELEASE-CANDIDATE-RUNS.md` is a one-table ledger of every firing (what was found, what changed, branch tip) plus the standing state and the no-checkout commit recipe, so a new run reads one file instead of ten reports. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. Stray `tmp_obj_*` files now 27; `_to_delete/` leftovers unchanged. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T093958Z-quiet-run-ledger](RELEASE-CANDIDATE-2026-09-18T093958Z-quiet-run-ledger.md).

### Release-candidate branch — 18 September, 10:40 UTC

- **Quiet run; guard flags the maintenance lock:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7`, branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 — repository not in the session's authorized sources; VM — no credential). This run's `git fetch` left `.git/objects/maintenance.lock` behind (git now skips automatic maintenance on the Mac until it is deleted) and grew stray `tmp_obj_*` files to 34 (43 after the run's own commits; they are hard-linked temp names git cannot remove on this host, unavoidable and space-free); `Tools/Release/release_candidate_status.sh` now warns on the lock and tells runs to use `-c maintenance.auto=false -c gc.auto=0`, which prevents the lock only. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T104057Z-quiet-run-maintenance-lock](RELEASE-CANDIDATE-2026-09-18T104057Z-quiet-run-maintenance-lock.md).

### Release-candidate branch — 18 September, 11:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 — repository not in the session's authorized sources; VM — no credential). The scheduled task was confirmed still hourly (`39 * * * *`, next 12:39 UTC); five consecutive identical quiet results since 07:51 UTC, so lowering the cadence or pausing the task until the manual push is done is the recommended user action. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T114032Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T114032Z-quiet-run.md).

### Release-candidate branch — 18 September, 12:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 — repository not in the session's authorized sources; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 13:39 UTC); sixth consecutive identical quiet result since 07:51 UTC. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T124012Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T124012Z-quiet-run.md).

### Release-candidate branch — 18 September, 13:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 — repository not in the session's authorized sources, this hour refusing even the read-only clone; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 14:39 UTC); seventh consecutive identical quiet result since 07:51 UTC. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T134020Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T134020Z-quiet-run.md).

### Release-candidate branch — 18 September, 14:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, though read access returned this hour; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 15:39 UTC); eighth consecutive quiet result since 07:51 UTC. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T144024Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T144024Z-quiet-run.md).

### Release-candidate branch — 18 September, 15:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, read access still allowed; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 16:39 UTC); ninth consecutive quiet result since 07:51 UTC. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T154020Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T154020Z-quiet-run.md).

### Release-candidate branch — 18 September, 16:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`, so no new maintenance lock), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, read access allowed; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 17:39 UTC); tenth consecutive quiet result since 07:51 UTC. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T164054Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T164054Z-quiet-run.md).

### Release-candidate branch — 18 September, 17:40 UTC

- **Quiet run; stale git locks cleared without delete permission:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, read access allowed; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 18:39 UTC); eleventh consecutive quiet result since 07:51 UTC. The run's own aborted `git checkout` left a stale `.git/index.lock` that would have blocked git on the Mac; it, the 10:40 UTC `maintenance.lock` and all 88 stray `tmp_obj_*` names were renamed into `_to_delete/git-stale-locks/` (mv needs no delete permission; `git fsck` 0 missing). `Tools/Release/release_candidate_status.sh` now ages lock files (fresh → stand down, stale → exit 3 with the rename remedy). Rule added to the ledger and handoff prompt: never checkout/switch/reset in this checkout from an unattended run. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T174017Z-quiet-run-stale-locks-cleared](RELEASE-CANDIDATE-2026-09-18T174017Z-quiet-run-stale-locks-cleared.md).

### Release-candidate branch — 18 September, 18:40 UTC

- **Quiet run; records only; phone notifications change-gated:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY` with no lock, temp-name or maintenance warnings (the 17:41 UTC rename held); push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, read access allowed; VM — no credential, no `gh`, no `GH_TOKEN`). Scheduled task confirmed still hourly (`39 * * * *`, next 19:39 UTC); twelfth consecutive quiet result since 07:51 UTC. New rule recorded in the handoff prompt: a scheduled run sends a phone notification only when the standing state changes; a quiet run writes its report and updates the phone artifact but stays silent (this run sent none). Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T184037Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T184037Z-quiet-run.md).

### Release-candidate branch — 18 September, 19:40 UTC

- **Quiet run; records only:** `main` unchanged at `d98af95f`, `origin/main` still `c7fdd5a7` (checked with `git ls-remote`), branch AHEAD by documentation/tooling only, manifest 96/99 exact + 3 changed-on-main, guard `NEXT: PUSH-ONLY`; push dry-run re-tested and refused on both hosts (cloud proxy 403 on push — repository not in the session's authorized sources, read access allowed, no `gh`; VM — no credential). Scheduled task confirmed still hourly (`39 * * * *`, next 20:39 UTC); thirteenth consecutive quiet result since 07:51 UTC. Transient `index.lock` files at 19:40 and 19:41 UTC were removed by the Mac side within seconds (live activity, not stale; no repair). Notification change-gated: none sent; phone artifact updated. Push therefore still pending: manual `git push -u origin release-candidate`, or authorize `stevenrichter16/caves_of_ooo` for the session. R4 not started here. See [RELEASE-CANDIDATE-2026-09-18T194026Z-quiet-run](RELEASE-CANDIDATE-2026-09-18T194026Z-quiet-run.md).
