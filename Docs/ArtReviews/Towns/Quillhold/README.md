# Quillhold

Keep the hood in sight across the road. A quill pointing up through the grass marks this place from a distance. The west jamb identifies the copying house. At the archives, distinguish the continuous spine of the shelves from the low blue loan counter outside. The aisle is always open through the middle of the survey mark.

## Direction and changes

[Six studies and initial read](Study.md). Start from feature/marrowstye-polish at 3d238152b. Use the Recension's physical work as a guide to the grass, marble, bindings, paired study cloths, public desk and the fine scales under the stacks. In the refectory fold the print along the table. The receiving room keeps the loose ends. The eastern entrance variant has an unbroken walk between the stacks. The north and south reversal shifts the cloths with the furniture, keeping the weave continuous.

The first specialist reads caught a broken shader. Throw out that build even though Unity reported success. On replay, the feather and hood were clear, but an unmarked street entrance, loan shelf hard against the corner, square pilgrim glyph and stepping bands of dim light needed work. Separate the counter, expose its books, mark the doorway, broaden the falloff around a desk. Use a particular sleeve for Hollin Vesk, fan cap for Nerrit Halm, ink-stained apron for the maker and travelling wrap for the existing pilgrim. Preserve the quest marker. Keep unrelated variants intact. One late pass removed stripes across the middle aisle, separated the third fire frame from the floor art and repaired the cut across the mat in the mirrored hall.

The flicker, stone warmth and light on figures close to the desk require a disclosed, genuine lamp. Use existing supply state. Rain remains outside. The rest of the building uses angled, cooler daylight. Record seen materials and use only remembered neighbours behind the veil. The save path was previously discarding some of the town materials when loading. Six failing round trips across Gantry, Tine, Cinderhold, Posy, Marrowstye and Quillhold now pass. 5c7a8a8dd carries the shared repair and the invalid byte and unknown-terrain cases. Earlier standalone town branches predate it.

## Reproduction

Flat16x24 at Overworld.14.9.0, seed 65, default zoom and sight, 1280×800 with HUD. Verify the well at 40,11 and archive at 59,6 at ticks 3010 and 9010. Look into the copy hall at 19,5, refectory 20,18, receiving 64,19, then rain at 57,7 and 40,9 at 4210. The separate survey overrides sight. At 1920×1080, repeat in LongArchiveSpine, seed 2 from 14,11, and in PairedReadingCourts, seed 1 from 19,17.

- 2,230 object rows unchanged against the regional intake. The 27 seed 65 marks retain position, tick, camera and visible cells against the local intake.
- 119 real steps from 40,11 to the quill, in through the stacks, F5 at 58,9 at tick 3410. Check the archive shelf, copy desk and refectory table, F6 back to the shelf. Actor identities stable, zero of 1,032 remembered out-of-sight cells changed.
- In a separate private night save at 23,4 switch the actual supply condition on, force paint, off, on. At 10,10 by the loan shelf seed 50 Ink, save, use BorrowVolume on the shelf at 9,10. Two books become one, 22 Ink remains. Force a redraw and reload. Both volumes and all 50 Ink restored. Walk to 23,5 again. 39 steps, 222 hidden cells retained. This is an effect and inventory test with supplied inputs. It does not play through the story to obtain the oil.
- In the working test build the 10×12 book area changed by a mean of 21.66 RGB levels at the loan. The forced draw differed by at most one level per channel and the reload by two while ambient effects ran. This live comparison is not a claim of bit identity.
- 549/549 EditMode tests passed including Quillhold, archive stock, wick light, earlier town coverage and terrain recall. 100/100 focused checks passed after correcting the reversed floor slices. Private movement review used three 18-frame advances sampled at 60 fps. The existing sideways step glides a little and the adjacency line drops as the next cell takes sight. Do not extend a silhouette past disclosure. No change to global timing. Frame rate of captures does not measure throughput.

Informed self-review and specialist feedback only. No player approval or claim of a locked frame rate.
