# Gin Frog and Riverwarden • A return

**Candidate for review.** The player should see a squat frontal frog reaching with a webbed hand and a long, low caiman closing toothed jaws. Both remain recognizable at rest. The frog has a natural unarmed strike. The existing grapple owns any held bite.

## What the player showed

[Marsh Gin Frog](Rain03.png) and [Riverwarden](Rain04.png) compare matched AR0 and AR1 Unity player encounters. The left pair are native crops. The enlarged columns follow actual animation changes, so the spacing does not indicate elapsed time. In the rain, the old frog and caiman remain seated through the hit. The new frog pushes its cheek toward a raised web. The caiman’s wide dark gape closes against the traveler. The nearby contour and rain can obscure individual fingers, teeth and the low diagonal wrist. The return through a bent elbow or jaw carries that downward gesture into the original pose.

[Observed player samples](Observed.csv) cover both residents attacking W, E, N, S, NW and SE plus a west miss. All fourteen AR1 clips showed the first drawing at event sample 18, read the expected return and regained the original tile. The hit cases showed traveler hurt on contact. The two misses kept the traveler idle and unharmed throughout all 92 samples. All 70 measured attack poses fit their expected registration at least as well as shifts of one pixel in the eight neighboring directions. The diagnostic uses mean RGB error summed over channels against a sampled rest palette, excluding traveler ink. Weather changes the residual. The original label and sample number identify each source frame. [Native crops](Native.png) show the frog above the caiman. For each, read W, E, N, S, NW, SE, then a west miss. Columns show initial stance, event, press, release, gather, settle and the restored map tile.

The player captures use AR1 c1654a6 and AR0 5e65468. The newer [recommended source](pool.py) still needs a matching player build. This study does not establish frame rate, saves, grappling transitions or user approval.

## Design decisions and mistakes

- [Three gestures for each animal](Takes.png). Take 1 preserves the web beyond the cheek. The elbow alternative hides the palm. The high swat looks like a wave. The level caiman drive keeps the heel low and the split mouth open. Scooping made a continuous bright stripe. Twisting closed the jaw too early.
- [Look behind the eye](Iris.png). The common frog’s near iris lost six of eight sampled pixels even though the larger marsh eye looked intact. Draw the raised hand behind the brow and check both eye patches together across all forms. [63 paired samples](StudyEyes.csv) match the original colors exactly.
- [Bend the recovery](Bend-2.png). Each pair shows the earlier draft above the study, first NW then SW. The lead flagged a tether-like wrist and forceps-like jaws. Advancing the torso, folding the hind thigh, breaking bright rows with dark gum, and returning through c15 or c17 made the weight easier to follow. The tightest corners still read less clearly than a horizontal reach.
- [Leave room for D](Neighbors.png). A–C masks missed a taller Glasspane Frog foot above, plus Glasspane and reflected Marsh Maw-Toad toes at the side. The study moves the upper cheek or brow and folds the lower wrist or hinge. Only c10, c11, c19 and c20 differ from AR1. Keep the other 68 selected drawings.

## How to inspect the recommended study

[Motion loop](StudyMotion.png) and [still grid](Study.png) use source projections in W, E, N, S, NW, NE, SW, SE order. The bodies are common, marsh and dusk Gin Frog, then Riverwarden. Each group in the grid shows contact, press and miss. The loop plays a hit and a miss with extra time at rest. It uses a reflected traveler in the left column and both left diagonals. The dark [projection](Estimate.png), [forms](Forms.png) and [neutral grid](Contact.png) document the earlier AR1 source.

Native 32 × 32 strike cells preserve the 16 × 24 world pitch. No colors were added. All palette entries come from opaque original stance pixels, including the web underside, pale scutes, amber eye and wine gums. The 252 drawings across three takes have binary alpha, clear margins, a single eight-connected silhouette and an untouched rest. Marsh day and dusk alpha masks agree.

| Phase | Time in ms | Cel selection |
| --- | --- | --- |
| Event and press | 0–60 and 60–106 | W 0/1, N 7/9, S 8/18, NW 10/20, SW 11/19 |
| Release | 106–160 | 2 horizontal, 15 high or 17 low. A stopped strike releases at 60 ms |
| Miss and withdrawal | 0–160 | 5/6 horizontal, 14/15 high or 16/17 low, then 13 |
| Gather and settle | 160–222 and 222–300 | 3 then original 4. Eastward caiman returns through 12 |
| Original body | 300 onward | Unmodified stance and existing idle |

Only a contacting hand or bite receives a four-pixel vertical translation toward the traveler. Horizontal movement stays in the drawing. Mirror eastward reaches around x = 15.5. Return the frog to its unmirrored stance. All four c4 drawings match the original opaque first-frame ink byte for byte.

[Checks by pose](StudyPaths.csv) use the independently authored verifier’s position table for 4 forms × 8 views × 3 outcomes × 5 phases. Every consecutive pair shares at least 14 ink pixels. All 208,320 comparisons against 31 A–D standing silhouettes in seven adjacent cells and both orientations avoid solid overlap. This geometric test assumes those bodies could stand together. The nearby shader’s translucent four-neighbor contour can still touch a bystander in 11,709 comparisons, up to nine pixels. Keep this caveat when assessing crowding.

[Contact detail](StudyContact.csv) covers 512 hit or pressure comparisons against Peat and Opening travelers in idle and hurt, both orientations. [Visibility](StudySight.csv) includes 256 more stopped contacts. All contact belongs to the web or jaws. Every comparison leaves at least three accent pixels visible and keeps the sampled eye ink clear. The two miss poses and withdrawal stay at least three Manhattan pixels from both idle masks and the center bar. Their outline also stays clear. A close gather or original stance can put up to three translucent contour pixels over a traveler, while solid ink stays separate.

Recommended generator SHA-256
`4b51ef1bc053ebe8659a1c6be222d1ca222bb7c4e49ede155ff70934c6b11c72`
