# Autonomous art direction

Use this workflow when asked to run an autonomous art pass. A focused edit still follows the [sprite and animation standards](SPRITE-AND-ANIMATION-STANDARDS.md) without starting a campaign. The [wildlife queue](ART-PRODUCTION-BACKLOG.md) lists the original pilot and the user’s Batch C extension. The user retains creative approval and controls publication to `main`.

## Start or resume

1. Read [AGENTS.md](../AGENTS.md), the standards, the [decision library](ARTISTIC-DECISION-LIBRARY.md) and the latest backlog. Inspect the actual game code, lore, approved references and any prior review for the current subject.
2. Fetch the remote. Check the branch, working tree, existing worktrees and latest checkpoint. For a new wildlife run, start the dedicated `art/wildlife-pilot` branch from current `origin/main` in a separate full worktree. On resume, reuse the existing branch and its worktree or track the remote pilot branch. Preserve unfinished work, including local commits. Resolve discrepancies by inspecting the changes before proceeding. Never reset the user's checkout, force-push or overwrite another run.
3. Record the baseline revision and the next unfinished row. Record the start time in UTC. Spend at most two hours iterating on one batch before switching. If unfinished at the limit, mark it **Still in progress**, record the exact outstanding checks and continue with the next batch in scope. Use one coordinator to update the backlog and publish the batch. Give parallel artists separate assets and keep shared sheet generation, Unity runs on a given clone and Git operations serialized.
4. Work forward through the assigned batches without pausing for routine choices. Give every batch a first pass before returning to an earlier one. If blocked, try another supported approach, record the exact obstacle and continue independent subjects. Do not lower quality targets to close a row. A request to pause or stop takes priority.

## From observation to a candidate

| Responsibility | Work | Evidence |
| --- | --- | --- |
| Art director | Capture the original at normal zoom. Identify the closest lookalike, the cue players need, what must survive and why this case matters. Rank the observed issues. | One-line brief, baseline shot and reproducible route |
| Concept artist | For new designs, explore six structural alternatives. Develop the best three. Use ImageGen when useful, especially for scene composition. | Neutral lineup, labeled alternatives, reference IDs, exact prompts and reasons for selection |
| Pixel artist | Refine a winning redesign through silhouette, value and final pixel passes. For a correction, target the demonstrated defect. Check the real player, backgrounds and variants. | Editable source, native frames, value and silhouette comparisons |
| Animator | For new motion, block three distinct performances and critique each. For existing motion, preserve successful poses and change only what the evidence warrants. | Normal-speed comparison followed by key poses and timing |
| Independent reviewers | Have a pixel artist, animator and art director inspect the candidate separately. Give a fresh reviewer neutral files and no design brief for the first read. Then reveal the intent and collect specific corrections. | Actual guesses, confusions, failed frames and retest results. Label informed critique and self-review accurately. |
| Integration engineer | Connect the candidate to its real owner and playback rules. Verify movement, interaction, visibility, transitions, saves and frame cost as applicable. | Real gameplay, test results and relevant before/after measurements |

These responsibilities can be shared across agents. The coordinator owns the final judgment. Apply corrections, replay the failed case and check for new problems in nearby states. If a second pass still fails, change the shape, staging or timing behind the problem. Retain work that already reads clearly and explain why. Use the [rubric](SPRITE-AND-ANIMATION-STANDARDS.md#6-quality-rubric) and flag unverified criteria. A high average cannot excuse misleading gameplay.

## Wildlife pilot specifics

- The [manifest](../Tools/Live16x24/Wildlife/behaviors.json) defines the ten gestures per species. The [generator](../Tools/Live16x24/Wildlife/build.py) maps source bodies and produces [native sheets](../Assets/Resources/Sprites/Live16x24/Wildlife/). Keep original bodies and the 16×24 world scale. Leave the experimental 3× art out of production.
- [FieldBehaviorArt](../Assets/Scripts/Presentation/Rendering/FieldBehaviorArt.cs) uses 32×32 frames, a centered pivot, 16 pixels per unit, 18 columns and 36 frames per gesture at 12 Hz. The transparent margins let limbs extend beyond the body. Inspect the rest pose at both ends of each gesture and the transition back to the actual static sprite. Check the grazer and frog regional day/night sheets and the moth's Grove sheet.
- For controlled footage in an isolated save, set the animal's integer property `WildlifeStudy` to 1–10 to repeat one gesture or 11 to cycle the full set. Record which clips were forced. Reset the property to 0 for ordinary play. Review all ten behaviors for each subject in sequence and test ordinary idle spacing and interruption. On dry banks the Riverwarden has six eligible idles. Use shallows for the full set.
- Check [wildlife playback](../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wildlife.cs) while the game tick stays fixed. Test real feeding or danger where supported, movement, lost sight, injury, a new occupant and returning to the zone. Watch for a stale pose, a moving shadow detached from its owner or a cosmetic event that looks like real loot. Never change AI, spawn tables or the world clock to improve a clip.

### Reproduce the checks

From the full production worktree, export a separate set of sheets with Python 3 and Pillow. The output argument is important. Omitting it rewrites the live sheets and manifest.

```sh
scratch=$(mktemp -d)
python3 -B Tools/Live16x24/Wildlife/build.py "$scratch"
```

Compare the manifest, sheet names, dimensions, first and last poses and pixel differences against the baseline. Explain every changed sheet. Keep source changes and their generated assets together.

Use [clone verification](../Tools/CloneVerification/README.md) on this Mac. Set `warm_source` to the name of an idle, populated source clone. Check that the Unity version, local package paths and source assets are available. The sync replaces the clone's contents, so point it only at a new disposable destination. Set `COO_MAIN` to the production worktree to avoid testing unrelated local edits.

```sh
export COO_MAIN="$PWD"
run="wildlife-$(date +%Y%m%d-%H%M%S)"
bash Tools/CloneVerification/new_clone.sh "$run" "${warm_source:?Choose an idle warm clone}" &&
  bash Tools/CloneVerification/clone_run.sh "$run" \
    'FlatPixelSoddenTravelTests\.(WildIdles|Wildlife)' "$run"
```

Inspect compile errors, matched test names, result XML and logs. A zero-test run proves nothing. Check the [idle](../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.FieldBehaviors.cs), [reaction](../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Wildlife.cs) and [contact](../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.WildlifeContact.cs) cases. Extend coverage for the behavior changed. Report failures, skips and inconclusive results separately.

Measure rendering changes in a standalone build using the same scene, active population, seed, inputs, camera, resolution, weather and pacing. Keep recording and profiling separate from timing. Use a committed candidate and its baseline with the [frame study](../Tools/FrameStudy/README.md) as applicable. Report frame count, p95, p99 and frames over 16.67 ms against the 60 FPS goal. Reproduce any regression and address it without sacrificing visual quality.

## Deliver, checkpoint and continue

1. Save a compact review page per batch under `Docs/ArtReviews/Wildlife/`. Put the real-time gameplay first. Include matched before/after views, unlabeled and labeled lineups, keyframes, test results, frame timings and known limitations. Provide playable or downloadable links. Keep large raw captures outside the code commit and verify that every shared link opens.
2. Update each [backlog](ART-PRODUCTION-BACKLOG.md) row and the next action. Record the tested commit in the subsequent report commit to avoid a self-referencing hash. Record explicit user decisions in the library. A candidate may be verified while awaiting approval.
3. Review the exact staged paths. Keep saves, caches, unrelated changes, test-only overrides and private files out of commits. When publication is authorized, push verified work to the production branch and confirm the remote SHA. Keep blocked experiments separate. Never merge the pilot into `main` or permanently replace approved work without user direction.
4. Proceed to the next batch. Finish the pilot when every row is verified, retained with evidence or explicitly approved, and all assigned reports are available. If all remaining work is blocked, provide the evidence and smallest missing dependency. End with the branch, commits, comparison links, unresolved issues and the next five proposed subjects. Wait for a new scope before expanding the campaign.
