# W02 and W05 · Diagonal bites

[Watch the six-second study](Diagonal.mp4) · [Compare at 1×](Pairs.png) · [Inspect at 3×](Pairs-3.png) · [Jaw drawings](Jaw.png) · [6× detail](Jaw-6.png)

At ordinary zoom the traveler should see an open jaw catch a boot or hood, then close without striking the animal in the next space. The pale wedge identifies the Furrowstalker. A pink hinge under the eye marks the Pricklebrow Gecko’s nip.

**Source projection, 60 Hz.** The film shows the original in the left pair and V5 in the right pair. Within each pair the first panel is clear and the second adds two standing neighbors. Pink marks a shared body pixel. The fox is above the gecko. Each direction plays once at native scale and again at 2×, in order NW, NE, SW, SE. The still sheet uses the same direction order for each animal. Its first half compares impact and closure before and after the edit. The second half repeats with neighbors.

## What changed

The upper lip and brow crossed a Scorpion or Glasspane Frog. In the lower view a reflected Scorpion below the attacker crossed the jaw, and a marsh Maw-Toad to the side touched the cheek. An early revision cleared these intersections but the lower bite looked like a pointed stick. The next drawings moved the hinge toward the target and opened the lower lip again. The final version keeps the two colors at the gecko’s hinge during contact and removes them at closure. The fox retains at least three uncovered cream pixels against each tested traveler.

Only cels 10 and 20 above, and 11 and 19 below, changed. Contact uses the first 60 ms, then closure continues to 106 ms. The original displacement of two pixels sideways and five vertically remains in effect. The body settles into the same authored stance.

| Across both sides and both poses | Original overlap with neighbors | V5 overlap | V5 contact with traveler |
| --- | ---: | ---: | ---: |
| Furrowstalker, upper | 26 | 0 | 2–10 |
| Furrowstalker, lower | 38 | 0 | 2–12 |
| Gecko, upper | 26 | 0 | 2–10 |
| Gecko, lower | 32 | 0 | 2–12 |

The two overlap columns sum source pixels shared with the union of possible neighbors in each pose. The right column gives the range per traveler. The drawings use the Peat Works hurt pose. The [measured cases](Contacts.csv) test upright and hurt Peat Works and Opening figures in both orientations, 128 placements altogether. The check covers 31 standing bodies, each facing both ways, in the seven other cells. The eight exported attack drawings pass. All other drawings remained byte-identical across all three takes.

**Limits.** At the thinnest contact only two dark pixels of the jaw overlap the traveler. A tail, paw or elbow can share an edge with another silhouette. The stronger interaction outline, dust, rain, moving neighbors and the traveler’s changing posture need a separate in-game check. In particular, look for a gust instead of a bite in the gecko’s southeast approach. This is the revision artist’s self-review. User approval remains open.

## Repeat

Run the [source check](Check.py) with Python 3 and Pillow. Supply the project root, and optionally the separate V5 generator as the second argument. The check reads the four diagonal poses per animal, their reflections and the expected traveler counts. It verifies the eye, cream muzzle or bright throat, and the timing of the pink hinge. It writes nothing.

```sh
python3 -B Check.py "$COO_MAIN"
```

The tested generator is `Tools/Live16x24/Wildlife/Profiles/pounce.py`. Its SHA-256 was `25e7e9a7b9839988593a8057c8e73fc817b6424d49750f249fd459971176da66` before and `8ac4d35b9a4241981ef9df60d4453812200323fda9c299c90390d3b3ffca722a` for V5.
