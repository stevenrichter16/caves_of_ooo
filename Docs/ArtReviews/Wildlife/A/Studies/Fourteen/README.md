# Fourteen · The shooting test

[24 seconds of matched gameplay](Changes.mp4) · [Paired keyframes](Changes.png) · [The wheat field](Crop/Evidence.md) · [Independent review](Read/Review.md)

The two players share the same code. The left-hand game uses `79e8bd43e`, the right-hand game `e9de244d3`. The same traveler visits the same cells under the same weather rules. The six solitary shots are consecutive three-second selections from the two full gameplay reels. The last six seconds show the same gecko in the center of a row of three. In the small camera views each screen pixel occupies one pixel. The close views enlarge that recording sevenfold. The [larger set](../../Comparison.mp4) compares the original pilot baseline to the current version.

| Start | Look for | Decision |
| --- | --- | --- |
| 00:00 | Three rakes below a steady head | Keep the supporting feet. The old reach made a stronger downward bow. In the new version the first fleck is obscured twice. |
| 00:03 | Amber wrist beside the cheek | Keep the bent arm. The tips separate from the face as they lower. The initial lift can still look like a sniff. |
| 00:06 | Skin peeling off a rolling shoulder | Keep the downward back and peel. Reopen the space under the front foot. |
| 00:09 | A wrist rubbing the cheek | The old pose left the inside of the elbow open. A small stroke from the far leg now competes with it. |
| 00:12 | A fly following a pale tip | The moving fly reads on both. The new low silhouette did more for the still shape than for the moving tail. |
| 00:15 | A beetle jumping toward the jaws | The old brace had a larger gap. Preserve the moment when the tongue touches the beetle. |
| 00:18 | Tip rolling back toward the heel | Retain the dark break on 11 and 20. The three subjects stay distinct. |
| 00:21 | One mouth in a row of three | The beetle reaches its owner’s lip on 21 and clears at 22. No adjacent foot takes it. |

## Read without labels

The reviewer had read the required project documents and knew which animals might appear. They recorded [initial guesses](Read/First.md) before seeing the key. Try the [still](Read/0.png), [native sequence](Read/1.mp4) and [sampled pairs](Read/Native.png) in that order. The [larger sequence](Read/4.mp4) and the three frame studies of [shedding and washing](Read/Four1.png), [catching and digging](Read/Four2.png) and [unchanged controls](Read/Four3.png) reveal the tradeoffs. In this test the two versions switch sides. The sequence includes controls with identical art. A preference there can reflect a change in rain or grass.

## The production change

The [technical review](Contract/Technical.md) accounts for every changed pose. On the original ten subjects, 88 of 100 gestures match the A13 artwork. The changed twelve comprise the two paw actions and all ten gecko gestures sharing the new body. The earlier 50 additional C actions did not change. The [standing body](../../../../../../Tools/Live16x24/Wildlife/pricklebrow.py), [two paw strokes](../../../../../../Tools/Live16x24/Wildlife/pack.py) and [short curl](../../../../../../Tools/Live16x24/Wildlife/close.py) generated four changed PNGs. No new sprite resolutions or motion clocks were introduced.

[Import comparison](Contract/Import.txt) · [Pixel tests](Contract/results.txt) · [Deliberate fault trials](Contract/failures.txt) · [Save comparison](Contract/SaveChecks.csv)

To repeat the [pixel test](Contract/verify_paws_and_lure.py), run the wildlife generator with a separate output directory at each of the two indicated revisions. Pass the control export directory and then the revision export directory to the script. It tests this specific comparison. A deliberate future redraw requires new observations. Use the general [wildlife verifier](../../../../../../Tools/Live16x24/Wildlife/verify.py) for installed assets and metadata.
