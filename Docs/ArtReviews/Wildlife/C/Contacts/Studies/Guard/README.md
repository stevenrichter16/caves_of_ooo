# W15 · A lip that moves with the head

[1× projected attack](Comparison.apng) · [4×](Comparison-4.apng) · [Contact at 1×](Sides.png) · [Detail](Sides-3.png) · [Without marks or recoil](Quiet.png)

**Source study.** In shots 4 and 9 I saw an upright gape and a possible tongue. The unarmed strike needs to read as a push from the hind legs through the whole face. The projected loop shows the original, Fold and Guard from top to bottom. Columns show the east hit, west hit and west miss. The stills show contact, pressure, withdrawal and the two missed poses on each side.

**Try Guard in play first.** A green upper lip carries the impact. The dark mouth seam curves down into a short cream chin behind the leading edge. Both eyes descend with the cheek on pressure. The lower jaw never shoots forward on its own. Fold has a pointed silhouette. Guard fills the two steps behind the tip and keeps the chin broad as the head drops. The grip of the webbed feet and the recovery drawings are unchanged. Both alternatives keep a compact, closed mouth on the miss. Its upward movement may still look like a startle.

[Native poses](Transitions.png) · [Enlargement](Transitions-4.png) · [Silhouette and grayscale](Value-4.png) · [Earlier profiles](SupportArt-6.png)

The pose rows repeat original, Fold and Guard for the marsh, common and night skins. The silhouettes and grayscale use marsh. The earlier profiles are original, Fold, Blunt, Square and Guard. Blunt covered too much of the pack. Square ended in a flat ledge. Another trial lost contact with the small Opening traveler on pressure.

## Source checks

| Drawing | Contact pixels | Pressure pixels | Chin pixels still visible, at least |
| --- | --- | --- | --- |
| Original | 1–10 | 1–9 | 9, then 9 |
| [Fold](Fold-Contact.csv) | 1–12 | 1–10 | 11, then 7 |
| [Guard](Guard-Contact.csv) | 2–16 | 1–13 | 11, then 9 |

Face overlap is measured against Peat Works and Opening travelers at rest and hurt, each reflected both ways. The chin count uses only the warm lower-face stamp. The large overlap in Guard occurs behind the pack. Inspect this side first. Three skins, two sides and both landed poses met all eight target masks. Neither missed pose overlapped a target or its cue. All four poses cleared the other seven neighboring positions. These are source masks.

## Reproduction

[Portable helper](fold.py) · [Guard cels](Guard-cels.png) · [Fold cels](Fold-cels.png) · [Sample map](Timeline.csv)

Use `fold.frames(waders, name, rest, take, cheeks=fold.GUARD)` with the original centered 32×32 body. The strips contain cels 0, 1, 5 and 6 across, common, marsh and night down. Only these twelve take-zero drawings changed among 240 compared Magpie and Reedfrog cells. Their bounds, lower foot rows and palette sources remain intact. The helper reproduced the same four drawings against both the private axis source and the matching waders module.

The projections place the source art over flat ground with estimated marsh colors sampled at CR1 frame 18. Timing follows the recorded tiles at 60 Hz. Both hits start on frame 20, press on 25 and withdraw on 27. The moss-colored rim is approximate. Replay in the actual rainy player at Overworld.16.8.0, world seed 65, tick 3610, scale 1, actor (34, 6), traveler (35, 6) and (33, 6), hit seed 2 and miss seed 14. Live overlap through reeds, actual reaction, player motion and timing cost remain unverified. This study changes no production assets.
