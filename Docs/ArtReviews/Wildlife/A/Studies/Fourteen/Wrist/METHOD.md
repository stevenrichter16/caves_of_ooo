# W05 · Technical notes

At normal zoom the cue is brown ground between the rear and front supports, and a moving elbow clear of the darker far leg. All proposals start with Gleam, the W05 rig in `e9de244d329cc30ac84887c0611308f791fe66c8`. Trail is an earlier comparison from `79e8bd43e48e7b0264b8b55f60feb5e3d00f3287`. W05 alone is under study.

## Working files

The three studies were generated from separate copies of the same source. The proposed sheet shows Split with the ten open gestures. The trial generator edits remain separate from the game. Only the source drawings in Tools/Live16x24/Wildlife/pricklebrow.py varied. The standing body and shared crowd logic are unchanged.

The native pen draws on a 32 × 32 RGBA cel, with eight pixels added to each source coordinate. The 16 × 16 body origin lies at (18,13) in the reviewer's 44 × 41 screen crop. Thus the four-pixel opening x9–12 on body row 14 appears at crop x27–30, row 27. The elbow at (11,9) and (12,9) appears at crop (29,22) and (30,22). The 12 Hz poses start at zero. Position (15,11) on strike 17 is cyan in the A14 contact test, which puts it inside the old five-pixel opening.

## Field samples

A13 and A14 each have a recorded 128 × 80 sample around the actor and traveler. In Overworld.2.3.0 the traveler is at (39,11) and the actor at (42,11), centered at (518,316) on the 1280 × 800 display at tick 3610. At scale 1 the game cell begins at (80,32) inside the sample. Intervening sky, soil and player pixels come straight from the same source captures. The trials reuse the A14 frame and only replace positions whose source RGBA differs. Matching earlier paint at the same location takes precedence, then another matching A14 paint in the same pose. For newly visible dirt, the same ground position is sampled from a clear pose, another action or the unoccupied cell. The change comparison in `playback.py` tests that field overlays change only and all intended pixels.

The second open Tail Lure is from `special/05g` in Overworld.2.7.2, player at (14,15), gecko at (17,15), screen center (280,412). The compact control is `crowd/05h` in Overworld.2.3.0. These raw RGB files start at the lower left. The conversion checks pose indices, texture names and alignment of the bright eye. Newly visible ground under the lifted wrist at the dark site comes from the empty capture at this site. Neither site supplies a fresh run of a proposal.
