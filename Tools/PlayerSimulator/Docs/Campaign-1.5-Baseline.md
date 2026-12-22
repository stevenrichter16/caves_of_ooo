# Campaign 1.5 · Baseline audit · 22 December 2026

The dedicated `feature/player-simulator` worktree was clean at `44f97b15edd2287aec20126d7d107c7b82961da0`. A fast-forward to `3d4c5acdf905721292c660ee0df4b358394a2cdd` added only the [guide](Campaign-1.5-Player-Simulator-Implementation-Guide.md). No runner, test, build, fixture or keyboard shim change since `1dfc9d3363acf1f0e7e4065339640d768504f165`. Game `e7eeaf9f8b47b130c1f19697be3c66efb5d3509d`, Assets tree `e8d3cb0b13f968abce21103d8de7e8958db4ba6d`, fixture tree `b7c53d2acf106ef30c07b5ec66c4f7e5e7c0e1c4`.

## Reproduction before fixes

The [A2 sequence](Campaign-1.5-Player-Simulator-Implementation-Guide.md#a2-reproduce-the-offline-checks) ran in order, retaining failures. Python socket and child process audit guards were active. The Linux guest had no network or shared host directories. The original suite and eight commands used no inference.

| Pinned Pillow 12.1.1 | Recording Mac | Separate Linux VM |
|---|---|---|
| System | Darwin 25.0.0 arm64 | Linux 6.12.76-linuxkit aarch64, Debian bookworm |
| Python | CPython 3.12.12 | CPython 3.12.16 |
| Pillow zlib / Python zlib | 1.3.1.zlib-ng / 1.2.12 | 1.2.13 / 1.2.13 |
| cp312 wheel SHA-256 | `adebb5bee0f0af4909c30db0d890c773d1a92ffe83da908e2e9e720f8edf3984` | `a0b1cd6232e2b618adcc54d9882e4e662a089d5768cd188f7c245b4c8c44a397` |
| Unit methods passed | 77/77 | 65/77, 12 distinct methods, including four subcases in one |
| Exit codes, suite then commands | 0 0 0 0 0 0 0 0 0 | 1 1 1 0 1 0 0 1 0 |
| r07 first view, stored → re-encoded | 5,158 → 5,158 bytes | 5,158 → 5,813 bytes, exact RGB match |

Doctor, fixture verification, replay and report stopped at image mismatch 1 on Linux. The generated fixture's file references differed too. Successful dry runs do not demonstrate actual comparisons. The archived probe was independently readable. Both hosts selected 1280×800 for curious and 1024×640 for livelihood. A synthetic first completion with a valid PNG and matching launch, batch and keys passed old `transport.reconcile` with `stable=true`, `pending=true` and `WaitingForFxResolution`. This is a reproduced validation defect.

## Read-only reproduction

Remote reviewers can reproduce the test and fixture results, inspect the synthetic payment and review source. Live evidence stays on the recording Mac. Start with each completed run's `visible.html` and write your own observations elsewhere. Use an active Python 3.12 environment installed per the README. From Tools/PlayerSimulator use a new temporary directory.

```sh
python3 -B review_baseline.py --inventory
python3 -B review_baseline.py
base=$(git rev-parse --show-toplevel)
snapshot=$(mktemp -d)
git -C "$base" archive 1dfc9d3363acf1f0e7e4065339640d768504f165 Tools/PlayerSimulator Tools/PlayHarness/nohid.c | tar -x -C "$snapshot"
(
  cd "$snapshot/Tools/PlayerSimulator" || exit 1
  export PYTHONDONTWRITEBYTECODE=1
  python3 -m player_sim audit-isolation --campaign functional-v1 --offline
  python3 -m player_sim audit-builds --campaign functional-v1 --offline
  python3 -m player_sim report --campaign functional-v1 --offline --check
  for i in 4 39 40; do
    python3 -m player_sim replay --run life-0233ea713f1d46599cea77680fe8c794 --offline --before-step "$i"
  done
)
python3 -B review_baseline.py --inventory
```

Inventory before and after A3 matched. There were 683,434 entries including 671,956 regular files and 21,886,415,323 logical file bytes under `~/coo-verification/player-simulator-v1/`. SHA-256 `667853b70a939c0b904bce59072563afbcb71fcadd66fa8b95bcfa1c7d9ab591` covers sorted relative paths, modes, sizes, nanosecond mtimes, symlink targets and file hashes. The ten-hour archive stayed outside this audit. Private A2/A3 logs and observer notes live separately under `~/coo-verification/sim-review-15-d217/`.

## What the local records establish

All four A3 commands and both additional prompt replays passed. The registered isolation ledger `c3c3ce5735f9b8fa9914d15956d9f911e0159c5360c46c70616b06a22943dc7f` matches A/B/A/B/A, 25 batches, two distinct domains, three cold resumes and recorded sibling digests. This cannot repeat the live sibling observation. Seven app digests and 2,146 source and assembly files per build checked against the pinned game. Six exports covered the isolation pair and five attempts.

The review used the visible pages and their linked pixels first. The builder knew the guide, so independent blinding remains open. The investigator check then matched 323 direct receipts, including initial and shutdown captures. None showed pending save, blocking UI or an unstable sample. Prior deadlines, cue visibility at dispatch and actual disk flushes remain unknown. The old engine clock was sampled just after capture. Ages below measure that stamp to keyboard down.

* Neutral opening, steps 2–5. Enter initiated aim, Enter left aim open, Right Arrow ended it with no visible target, Down Arrow moved. By step 38 the focus showed the timber shortcut. At 39 only the previous image retained it. At 40 neither did. The generic direction message remained. Forty-two C presses and one pause in 38–80 left the game at tick 300. The earlier response cautions against a general inability to enter directions.
* Livelihood, steps 2–8. The Q press came 10.382 seconds after the stamped opening image. The open empty journal had its own L and Tab footer. Q toggled the journal three times. Tab from the world opened Pause. The sampled UI field alone missed this overlay. Sixty F5 taps occurred at tick 10. Ages at 16, 55 and 80 were 1.335, 1.137 and 1.288 seconds. The log after 16 and the return to the world after Enter at 55 distinguish screen feedback from save persistence.
* Separate turns life, steps 5–80. All 76 Down presses changed position, crossing zones at 16, 41 and 66. Destination and effect of layout remain unknown.
* Guided, steps 60–73. The same bearing showed Chat before the wait and grass afterward. The operator declared the changed-context attempt before 66 and deliberate pour before 71. C and Enter opened examination. The flask stayed at four through the one-measure preview. Only 73 debited one and increased the target from zero to one. The adjacent twelve-measure pool stayed unchanged. Occupancy here comes from the visible menus. The original receipt did not enumerate actors.

All 242 call reservations match 240 autonomous responses, a failed startup before any keyboard input and a separate synthetic preflight. The startup is recorded as a refusal and attributed to Metal by the original handoff. Seventy-three guided actions used zero calls. The 313 matched pairs include 306 keyboard batches and seven pauses. Median model latencies were 18.132, 10.338 and 17.587 seconds. There is no evidence here for an effect of personality or for human validity.
