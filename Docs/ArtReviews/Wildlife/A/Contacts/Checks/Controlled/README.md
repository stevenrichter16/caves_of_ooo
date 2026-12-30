# Batch A contact checks

**126 matched pairs** from control `5e65468bc` and candidate `656bd1f33`. Each staged encounter ran in the game at 1280 × 800, normal zoom, world seed 65. The observer recorded 92 consecutive frames per take. The attack callback occurred on sample 18, counting from zero.

| Result | First takes |
| --- | ---: |
| Damage | 76 |
| Armor stopped the blow | 10 |
| Miss | 40 |
| Of these, intentional glyph controls | 4 |

Across the matched pairs, both builds agreed on the participant roles, order and causes of 608 combat records and 798 event payloads. These include separate hand rolls, messages, sound and impact receipts, damage and final HP. Energy and world tick stayed fixed. Both combatants remained visible and in their assigned cells on every sample. The four AR0 grazer controls `01cW`, `01cE`, `01cNW` and `01cSE` use the regional fallback glyph throughout.

## Coverage

The first takes cover all five attack windows in 121 encounters. A sampling gap affects 1. After 5 additional takes, 122 encounters have all five windows in a single recording. Glyph controls have no gesture.

- Paired cases still missing a time window — none
- Paired cases still missing a distinct drawing — none

| Phase | Time from contact | Drawing |
| --- | --- | --- |
| 0 | 0–60 ms | Reach or short miss |
| 1 | 60–106 ms | Press, second miss, or early release on armor |
| 2 | 106–160 ms | Release |
| 3 | 160–222 ms | Gather |
| 4 | 222–300 ms | Settle or turn |
| Rest | From 300 ms | Original standing tile and transform |

Each interval includes its start. Armor stops intentionally reuse the release cel in phases 1 and 2. A slow frame can skip a window even when every drawing appears. Coverage always describes one recording. No frames were combined across takes.

This build uses the 928 × 288 atlas. North-facing diagonal contacts must use cels 21 and 23. South-facing diagonals must use 22 and 24. This covers 30 of the 30 designated diagonal hits. Only the named cels pass during reach and press. The observer recorded both flanks on every diagonal frame. For every sampled diagonal reach and press, both cells had to be visible, explored and clear of a disclosed creature or player. The observer left cardinal entries blank. Occupied corners and fog are separate tests.

## Read the evidence

- [Actions.csv](Actions.csv) lists the 126 controls. `primary` describes take 1. `firstComplete` and `firstAllCels` identify the earliest complete takes by time window and drawing respectively.
- [Takes.csv](Takes.csv) keeps each candidate recording, including any repeats. `phaseSamples` gives five counts in time order. `firstRestMs` is the first observed return, which can fall just after 300 ms.
- [Submitted.csv](Submitted.csv) follows each candidate from sample 18 through the first sample at or beyond 300 ms. Offsets are whole game pixels, positive right and up. Sprite crops use the texture’s lower left. The twilight strip retains its day row name. The field grazer can sway among three native crops on its original tile. `clearV` refers to the animal’s column at the target’s row. `clearH` is the other corner.
- [Receipts.zip](Receipts.zip) stores controls and takes independently. Each case retains the normalized action, all samples and a tile lookup. Where recorded, `flanks` stores the vertical and horizontal flags in sample order. Per-action aliases preserve relationships between hands, targets and causes. Engine handles use local numbers. The metadata field `Valid` describes local weather support. Absolute timestamps and personal paths are omitted. [Index.json](Index.json) gives frame column order, revisions, counts and file digests.
- [Art.csv](Art.csv) compares 39 committed files with A14 `e9de244d3`. The five standing sources, nine idle sheets, four context sheets, their import settings, behavior manifest and two regional palette sources are byte-identical.

## Recheck

From this directory, run `python3 check.py --open-corners` under Python 3.10 or newer. The checker reads the archive and reconstructs the tables. Add `--repo` followed by a Git checkout containing all three revisions for the optional byte and pixel audit. This requires Pillow and checks the native sizes, resting artwork, idle endpoints, attack gutters, twilight masks and texture settings.

The RGB digests identify the source recordings. This check does not decode films or launch the game. Assess visual clarity, paid-turn behavior, saves and sustained rendering speed separately.
