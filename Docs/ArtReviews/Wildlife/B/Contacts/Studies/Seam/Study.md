# W08 · Source study before the retest

At ordinary zoom the pale eye should lead two separate wings toward the traveler. The original moth sometimes looked like a puff of dust. This study tests a darker line behind the eye.

[Native comparison over dust](Dust.png) · [Exact source plates](Plates.png) · [Editable pattern](seam.py)

The first three pairs in the dust comparison show a westward hit, eastward hit and westward miss. Each pair starts with real gameplay above a projected change. The last row is the unaltered Grove moth. Columns run from the preceding pose through contact or miss, compression, withdrawal, lift, settling and the return to rest.

**Finding.** A thin three-pixel line vanished in the thickest dust. A two-pixel shoulder tapering to a single row makes the body easier to follow on the eastward hit and the miss. The westward hit is still faint. The miss can still look like a response to the traveler’s stripe. Retain the tapered version for a matched gameplay test.

The source rows show the original common moth, the trial and the Grove form. Each starts with the body followed by poses 0–9. Only 24 moss or brown pixels in common poses 0, 1, 2, 5 and 6 change to the existing outline ink. Alpha, light markings, contact extent, timing, return to rest and Grove bands stay intact.

**Evidence and limits.** BR7 uses world seed 65 at tick 3610. The common moth is at (20, 8) in Overworld.2.3.0. Shots 08CW and 08CE use combat seed 2. Shot 08CM uses 14. The Grove comparison is 08W in Overworld.6.5.0. The 80 × 66 crops come from the original 1280 × 800 frames at 1×. The estimated pixels interpolate nearby outline colors on the same row. At onset, the mean grayscale difference across the last two seam pixels and the wing below goes from 20 to 42 in 08CW, 29.5 to 73 in 08CE and 30 to 95 in 08CM. The second values are projections. Recognition in motion and the exact appearance under live dust need a player retest.

Run `python3 -B seam.py` with Pillow beside [the source rows](Source.png) and [the captured crops](Control.png) to rebuild both boards. [The extractor](capture.py) can rebuild the crops from the original BR7 recordings using zstd.
