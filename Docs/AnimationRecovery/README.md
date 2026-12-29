# Caves of Ooo animation recovery

Use [Grovelands lighting](https://github.com/stevenrichter16/caves_of_ooo/tree/feature/grovelands-lighting) for the game with all the animation and lighting fixes. [World animations](https://github.com/stevenrichter16/caves_of_ooo/tree/feature/world-animations) contains the same gameplay work before the Grovelands lighting pass. Both use the original Gin Frog and Reedback Grazer artwork.

The [review archive](https://github.com/stevenrichter16/caves_of_ooo/tree/archive/animation-reviews) and [spell frames archive](https://github.com/stevenrichter16/caves_of_ooo/tree/archive/spell-animation-frames) preserve earlier snapshots. The 3× wildlife experiment and its preview are still in the review snapshot. Use the feature branches for play.

## Recover the game

From a directory with room for a separate checkout, run

```sh
git clone --single-branch --branch feature/grovelands-lighting https://github.com/stevenrichter16/caves_of_ooo.git caves-animation-copy
```

The Unity project uses a local MCP package at `/Users/steven/unity-mcp/MCPForUnity`. On another computer, supply that package or update the local package path before opening the project. Media recovery only requires Git, Bash and standard command-line tools.

## Recover recordings and spell frames

Run the following from any full-history clone with GitHub access. A single-branch clone works. The script fetches missing snapshots, leaves your checked-out branch alone and writes to a fresh directory beside the clone. Allow about 5 GiB for extracted files plus space for any missing Git objects.

```bash
(
  set -euo pipefail
  git fetch origin refs/heads/archive/animation-reviews
  kit=$(mktemp -d)
  git archive --format=tar FETCH_HEAD -- Docs/AnimationRecovery | tar -xf - -C "$kit"
  bash "$kit/Docs/AnimationRecovery/restore.sh" ../animation-recovery
)
```

If you already have this guide, [restore.sh](restore.sh) and [Files.tsv](Files.tsv) together, you can run `bash /path/to/restore.sh ../animation-recovery` directly from the repository. Substitute the script's actual path. Use a new parent directory outside the project if you prefer.

The script prints the recovery directory and checks 3,969 files against their Git blob IDs, including **824 MP4s and GIFs** and **1,627 raw spell frames**. Look for the final verification message. The script also extracts supporting files from the same folders. Only the entries listed in the output's `Media.tsv` are verified.

| Contents | Location under the new session directory |
| --- | --- |
| World visuals, Grovelands lighting, spell previews and studies | `review/Docs/Verification/WorldVisualPass`, `review/Docs/Verification/SpellFx`, `review/Docs/Verification/StarterSpell3D` |
| Seasonal world, afflictions and combat momentum | `review/Docs/Verification/SeasonalWorld`, `review/Docs/Verification/StatusAfflictions20261129`, `review/Docs/Verification/CombatMomentum` |
| Starter spell renders and revisions | `review/ArtSource/StarterSpell3D` |
| Raw Unity spell captures | `spell-frames/Docs/Verification/StarterSpell3D/Integration/NativeAudit` |

## What the inventory covers

[Files.tsv](Files.tsv) records the **original 4,881 backup entries** by commit, path and file ID. Its pinned revisions preserve the earlier source and the 3× study even as the feature branches advance. Three rendering paths have both pre-lighting and lighting revisions. Two entries cover the animation changes in files with separate local sidebar work.

Before clearing local review exports, play a selection from the verified restore. Keep runtime assets, importer metadata, source files and uncommitted work. The inventory covers files in the project. Separate Downloads packages and temporary captures may contain additional material.
