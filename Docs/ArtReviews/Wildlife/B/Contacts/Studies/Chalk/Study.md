# A stronger leading edge for the common moth

At ordinary zoom the moth should extend a forefoot into the traveler with a pale eye above it and two distinct wing lobes behind. A reviewer saw dust in BR9 and used the damage number and recoil to infer a hit.

[Native projection](Projection.png) · [4× projection detail](ProjectionDetail.png) · [Source plates](Native.png) · [Optional drawing patch](Nightline.patch)

On the native board the original BR9 player crops sit above the proposed version. The three pairs show westward contact, eastward contact and a westward miss. The enlarged board puts the original on the left in each pair. The plates show BR9, the trial, then the unchanged Grove form. Each row begins with the unmodified rest body.

**Design.** A narrow line behind the eye still left it joined to the foot. The trial puts warm black under the eye and wrist, carries a pale rim to the leading tip and darkens the paired wing spots. The folded wing stays separate from the body on the first withdrawal. The principal risk is a bright horizontal mark reading as a tool.

The [projection script](preview.py) uses nearby dark and pale pixels in the [original frames](Original.png) to estimate the dust. It leaves the eastward tip covered by the traveler. At the rear eye pixel the estimated vertical contrast on an 8-bit scale rises from 0 to 56 westward and from 1 to 92 eastward. These are forecasts.

**Scope.** The [patch check](verify_patch.py) applies the patch to a temporary copy of BR9’s drawing source, renders the contact atlas in memory and compares all three takes. Only 95 color pixels change in common moth poses 0, 1, 2, 3, 5 and 6 of take 0. Alpha, Grove colors, the other attack takes and the rest pose remain identical. The patch contains no timing, idle or runtime edits.
