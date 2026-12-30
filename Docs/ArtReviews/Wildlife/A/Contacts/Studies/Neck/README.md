# Reedback Grazer · Keep sight of the muzzle

[Watch the 12-second source study](Motion.mp4) · [Follow the eye](Path.png) · [Native comparisons](Clear.png) · [Silhouettes and values](Shape.png)

At gameplay size the bright lip should leave the boot or hood first. The neck stays aimed at the shove for a beat as the grazer finds its footing. A sudden turn on release made the animal look as if it had lost its head.

## What changed

The AR3 northwest shove used the same release as a missed upward reach. The pale eye dropped from y 4 to 13 in a single pose, then to 15. In the [new drawing](Path.png) the bent neck carries the eye through y 9. The near hoof comes down as the reeds spring back. For the field grazer, the lowest hind hoof moves through y 22, 24 and 25 on those three poses. Coordinates are measured down from the top edge of the attacker's original 32-pixel canvas, including the press displacement.

The four [release drawings](Release.png) cover north, south, northwest and southwest for each of the three bodies. Mirror the last two for eastward diagonals. On a damaging hit, use this pose at 106–160 ms. On an armor stop, release at 60 ms and hold to 160 ms. The drawing uses the original pivot. Horizontal impacts, misses, timing, stance and the first 25 cels of each body remain intact.

## How to read the comparisons

- [Motion.mp4](Motion.mp4) is a silent projection sampled at 60 Hz. The upper row shows AR3, the lower row the candidate. Read northwest, southeast, north and south across the frame. Field day, common and field night each show one hit with clear flanks and one armor stop with the tighter reach. The first six seconds use native pixels. The second six use 2× nearest-neighbor detail. The projected traveler bends only on a hit. The timing of the in-game reaction can differ.
- [Native color](Clear.png) and [2× detail](Clear-2.png) show the press, former release, new release and gather. The rows repeat the four directions above for each body in film order. [Shape](Shape.png) and [2× shape](Shape-2.png) remove the traveler and repeat those columns in color, solid silhouette and grayscale.
- [Clearance.csv](Clearance.csv) gives the minimum Manhattan distance in pixels between opaque shapes. Zero would indicate overlap and one would indicate a shared edge. Across the 18 placements, the smallest distances were three to any tested traveler, two to another standing body and four to the lower diagonal number box. A straight downward blow has no separate number box in the occupied cell. This check excludes interaction outlines, floating effects, shadows, moving neighbors and weather. A one-pixel gap can close visually under a rim.

## Check the pilot

With Python 3 and Pillow installed, run the following from this folder, supplying the path to the pilot checkout.

~~~sh
python3 -B Check.py "$COO_MAIN"
~~~

The [checker](Check.py) reads the source generator and attack atlas. [Ink.csv](Ink.csv) records the RGBA digests of the 75 earlier cels and the 12 new ones. It checks eight traveler masks across two costumes, standing and hurt poses and both directions. The seven surrounding cells use the union of 31 standing images and their mirrors. Every release stays connected and clears the canvas border.

**Informed source review.** The field lip remains distinct in the downward and upward views. The common animal's brown neck still has less contrast against the shoulder in grayscale. Retest the open and crowded returns in the player before making a gameplay judgment. This study records no user approval.
