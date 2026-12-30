# W02 and W05 · Open diagonal bites

[Watch the 60 Hz source study](Motion.mp4) · [Compare the drawings with AR2](Compare.png) · [See the two failed positions and retests](Retest.png) · [Inspect contact and release](Return-2.png)

At gameplay size the pale wedge beneath the Furrowstalker's ear should catch the boot or hood. The gecko should bite beneath two spines, with the pink hinge closing above a bright amber throat. The heads, shoulders and hips turn together when both flanking cells are clear.

**Artist's source study.** The first column for each animal in the comparison is AR2 gameplay. The other columns show stationary Peat Works projections with a sample rim. The lower study places the captured single-digit marker in the same column as the traveler. The film shows NW, NE, SW and SE at speed and then at quarter speed. Each pair of small views shows the AR2 drawing above the candidate. Larger panels add an illustrative rim. The first traveler is Peat Works and the second is Opening. No new play session or performance result is represented by the film.

## What changed

The [AR2 drawings](Current.png) fit between two standing neighbors. In open ground the fine diagonal jaw could read as a tether between the boot and the animal. In [the wider cels](Drawing.png) the hunter tucks its forepaw and draws its ear forward as the mouth clamps shut. The gecko follows the brow with the shoulder and keeps its angular elbow and pale tail tip apart. At [6×](Drawing-6.png) the first row is the hunter and the second is the gecko. Each row shows upper impact and pressure, then lower impact and pressure.

The first broader lower jaw stopped short of the hurt Opening traveler. The revised tip shares three pixels in that shot, including one colored pixel. The next problem was behind the animal. The gecko's rear foot missed the Scorpion, yet its one-pixel rim covered three Scorpion pixels. Tucking the foot two columns and bringing the upper turn's tail tip in one cleared the margins on all five remaining neighboring cells. [The retest](Retest.png) marks shared pixels in pink.

The open version can overlap a bystander on either flank. Keep the original tight version for occupied corners. When both are free, keep the existing centered 32×32 pivot and translate two pixels across and five up or down. Reflect horizontally for the eastern pair. The initial pose begins on the event, pressure at 60 ms, release at 106 ms, gather at 160 ms, settle or pivot at 222 ms and the original stance at 300 ms.

| Direction | Tight study cel | Open atlas cel | Shared traveler pixels |
| --- | --- | --- | --- |
| NW / NE impact | 10 | 21 | 3–11 |
| NW / NE pressure | 20 | 23 | 3–11 |
| SW / SE impact | 11 | 22 | 3–13 |
| SW / SE pressure | 19 | 24 | 3–14 |

## Recheck

[Placement counts](Checks.csv) · [Clearances](Clearance.csv) · [Native poses](Pairs.png) · [Illustrative rim](Outline-3.png) · [Grayscale and silhouettes](Values-4.png)

Both ledgers use the study cel numbers. Each of 16 positions was tested against the Peat Works and Opening travelers, both orientations and both body states. The eight travel masks all retained at least one colored jaw pixel inside the traveler. Every eye, open pink hinge and amber throat highlight survived the foreground mask. At least four cream pixels remained visible on the hunter. Distances count the shortest horizontal, vertical or diagonal pixel steps. A distance of three leaves two empty pixels between body masks. The measured 11×17 number box kept a distance of at least two, leaving room for one outline.

The columns in each [hurt](StandardHurt.png), [reversed hurt](ReversedHurt.png), [standing](StandardStanding.png) and [reversed standing](ReversedStanding.png) sheet compare two AR2 poses with the two wider poses, first beside Peat Works and then beside Opening. Read NW, NE, SW and SE down each creature's rows. The same direction order in [the return](Return.png) pairs AR2 above the wider bite.

Run the [read-only verifier](Check.py) with Python 3.12 and Pillow.

```sh
python3 -B Check.py "$COO_MAIN" "$COO_MAIN/Tools/Live16x24/Wildlife/Profiles/pounce.py"
```

The 25-column atlas matched the candidate in all eight added cels. Both rows' first 21 drawings matched AR2 byte for byte. The verifier reads the two native strips, the packed atlas and the 31 standing silhouettes in both orientations. It also checks all three source performances when a generator is supplied.

**Limits.** This is informed self-review. The second lower spine remains close to the gecko's shoulder. Check it under moving dust, especially on release. The controlled AR2 NW and SE samples used seed 65, tick 3610 at 1280×800 in Overworld.11.3.0 and Overworld.2.3.0. The projected cases omit target motion between poses, spores, live lighting, weather and dynamic neighbor movement. The new selector, visibility, performance and player playback require a separate gameplay review. No user approval is implied.
