# Returning to the pause

[Art direction](README.md) · [What was measured](Evidence/README.md)

The two annotated tags below were pushed together to `origin` and checked against the peeled remote commit IDs. They are fixed reference points. The later planning documents live on `feature/beating-visual-overhaul`. None of the new paintings belongs to either saved project.

| Use | Annotated tag | Exact commit |
| --- | --- | --- |
| **Resume exactly where work stopped**, with the unfinished renderer experiment, tests and timing tools | `beating/checkpoint-2026-12-31` | [ecee28e29703981ab69dfd900228e3bb8a071260](https://github.com/stevenrichter16/caves_of_ooo/commit/ecee28e29703981ab69dfd900228e3bb8a071260) |
| Compare with the last published feature revision through B43 | `beating/published-2026-12-31` | [a1d5841ed420fa2bf8f4bbb97184553a028cf1eb](https://github.com/stevenrichter16/caves_of_ooo/commit/a1d5841ed420fa2bf8f4bbb97184553a028cf1eb) |

The exact checkpoint is one child of the published revision. It captures six edited files and three new ones, including the test source, its Unity metadata and `turns.tsv`. Its tree is `1a829c8a94380eb0bcb5a4f8294173b716a5bc92`. The published tree is `af911858c3645d7f13bb7532dca928ed5ff2ed96`. The snapshot used a separate index and left the feature branch’s original pending edits as they were. It preserves the unfinished brine test failure. [See the nine-file difference](https://github.com/stevenrichter16/caves_of_ooo/compare/a1d5841ed420fa2bf8f4bbb97184553a028cf1eb...ecee28e29703981ab69dfd900228e3bb8a071260).

## Safest recovery

When a return is wanted, start from the repository root. Choose a free worktree path and a new local branch name. This example restores the exact pause. It leaves later work, current local changes and `main` in place. The checks stop a checkout if the content differs.

~~~sh
git worktree list
git branch --all
df -h .
git fetch origin tag beating/checkpoint-2026-12-31 tag beating/published-2026-12-31 &&
  test "$(git rev-parse 'refs/tags/beating/checkpoint-2026-12-31^{commit}')" = ecee28e29703981ab69dfd900228e3bb8a071260 &&
  git worktree add --no-checkout --no-track -b recovery/beating-pause-20261231 \
    ../caves-of-ooo-beating-pause 'refs/tags/beating/checkpoint-2026-12-31^{commit}' &&
  cd ../caves-of-ooo-beating-pause &&
  git sparse-checkout set --cone Assets Packages ProjectSettings Tools Lore Docs/ArtReviews/Beating &&
  git checkout &&
  test "$(git rev-parse 'HEAD^{tree}')" = 1a829c8a94380eb0bcb5a4f8294173b716a5bc92 &&
  git status --short --branch
~~~

For the earlier published revision substitute the published tag, commit, tree and a different free branch and folder. If later changes are mixed with unrelated work, use this clean comparison to isolate the authored commits. Revert only those commits on a separate review branch. Keep the recovery tags fixed. There is no need to reset or force-push a shared branch. Neither tag backs up personal saves, generated Unity caches or the unrelated work in the main checkout.

## Rehearsal and secondary copy

- Verified the two tag objects on the remote as `3421e0e696afb3881d68a0487de9648c000123e2` and `c6495405700f341fde7f62dcce60d0d508538feb` respectively. Compare with `git ls-remote origin 'refs/tags/beating/*'`. The lines ending in `^{}` give the commits.
- Built an incremental Git bundle of both tags. It requires the original overhaul baseline `18d3de5428c3b2b78ee8ede46b863b4025aad5f4` in the receiving repository. The two remote tags work independently of this local copy.
- Verified and unpacked the bundle into a separate temporary repository with access to the project object store. Verified its pack. Applied the difference to a private index at the published tree, checked out the nine files there and compared each byte against the paused worktree. The complete forward tree matched the exact checkpoint. Reversing the difference reproduced the published tree.
- The local file `beating-before-next-art.bundle` has SHA-256 `b9b1ca33c5c7dbeaaf346e3a435691d56da93a04503746342fce31acc7c5e7ac`. If offline, run `git bundle verify` on it first. Fetch its two tag refs from the bundle path in place of `origin`, then use the checked worktree procedure above. The bundle contains the pause and previous revision only.
