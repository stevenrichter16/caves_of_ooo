# Who occupies the corner?

All ten encounters were paired. These encounters are separate from the 126 ordinary controls. In build `656bd1f33` the same animal struck the same traveler with the same roll, first with both flanks clear and then with a third animal present. The normalized damage, messages, receipts, tick and energy also matched the original control `5e65468bc`.

| Direction | Bystander | Clear reach and press | Occupied reach and press |
| --- | --- | --- | --- |
| Northwest | Glasspane Frog in the attacker’s column | 21 and 23 | 10 and 20 |
| Southeast | Scorpion in the attacker’s row | 22 and 24 | 11 and 19 |

The observer checked both flanks and the identity of the visible bystander for all 92 submitted samples. In 10 of 10 comparisons both versions showed all five time windows in a single take per version. [Pairs.csv](Pairs.csv) gives the first complete take on each side. [Takes.csv](Takes.csv) keeps any gaps. [Submitted.csv](Submitted.csv) shows the geometry at each observed attack sample. The first return sample is included.

The opaque bodies shared no pixels across 196 occupied attack samples. Their edges touched in 50 samples. `nearestManhattan` gives the shortest horizontal plus vertical distance between occupied pixel centers. A distance of one means edge contact. This projection uses the submitted sprites, crop rectangles and transforms. It excludes lighting, shadows, interaction outlines and floating text. Judge the composited result in the game films.

Run `python3 -B check.py` in this directory with Python 3.10 or newer. The checker reads [Corners.zip](Corners.zip) and reconstructs the tables from normalized observations and binary masks. Add `--repo` followed by a Git checkout containing the candidate revision to rebuild those masks from the source PNGs with Pillow. [Index.json](Index.json) records the sample column order and digests.
