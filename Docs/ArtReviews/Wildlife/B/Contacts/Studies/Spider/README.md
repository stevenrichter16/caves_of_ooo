# W10 · Orchard spider

At ordinary rainy Grove zoom the player should see a spider supported on bent legs around a ripe back and low red mask. Across the adjacent traveler, a pair of ivory fangs should distinguish a bite from a bush brushing the hood. Keep the existing eye anchors, creature scale, gameplay and ten field gestures.

## Informed source review

[Unlabeled 1× lineup](Native-Tucked.png) · [Six silhouettes](Silhouettes.png) · [Labeled comparison](Atlas-Tucked.png) · [Rest drawing](tucked.png) · [Attack projections](recoil-source.png) · [BR3 controls](control-contact.png)

The reviewer knew which animal to expect. The earlier anonymous read was a bush. Only the control and previously filmed BR3 rows are gameplay. The new drawings need a fresh reviewer and Unity capture. No approval is claimed.

### Rest

The six editable silhouettes are in `gesture.py`. A frames an orchard fruit, B reaches high on crossed limbs, C crouches beneath broad knees, D shifts the abdomen sideways, E tests a reach, and F hangs like a pear. The offset abdomen and probing leg crowded one side. F put the heaviest weight on the centerline and its feet doubled back together.

`The advanced three` test different load paths. A has the clearest rounded rear mass. B's high legs suggest pincers or a tick. C separates the feet but its short square back loses the animal's identity. `Pear` combines the raised abdomen with air between C's knees and one dipping forefoot.

1. Open the waist between two leg pairs. [Orbit](orbit.png) tests the body’s support and defines a horizontal interruption in the mint rim.
2. Concentrate the strongest light on two ivory fangs and keep green at the upper knees. [Trial colors](swatches.png) exposed the loss of pale amber against mint. `Pod` uses short orange knees and a broad, dark mask.
3. The coordinator folded the two outer toe tips inward. At (1,13), a diagonal join with (2,14) closed a loop. Move the latter to (3,14). `Tucked` matches the resulting candidate at the time of review. [The black drawings](tuck-panels-detail.png) show the old, Pod and Tucked shapes in order.

Every finalist occupies the original 16×16 square with opaque bounds (0, 1, 16, 15) in Pillow edge coordinates, a centered pivot and 16 pixels per unit. The blink covers (6,9) and (9,9). Each fang still begins at x6 or x9 on row 11. Two lit steps under each hook make them brighter during rain.

The nearby shader samples the four cardinal neighbors, requires coverage of at least .74 for this body and blends mint at .38. The separate .99 web rule does not apply. Count unoccupied samples after this contour in the side bands x1–4 and x11–14, y3–12, all endpoints inclusive. The prior leaves zero, A two, B four, C eight, Pear six, Pod and Tucked twelve. The twelve include six pixels forming the paired channels on row 8. This counts local negative space. It does not measure identification or imply twelve separate holes.

[Seam counts](seams.csv) show a remaining change at rest. BR3 frames 0, 1, 34 and 35 of each of the ten actions all equal the old body. Tucked changes 57 occupied samples against these endpoints and 60 against the last attack pose. The prior changed 0 and 7 respectively. The original upper highlights and legs will reappear with an idle, and the gold knee will return at rest. This could flicker. Keep the ten timed gestures unchanged and inspect real transitions before making a recommendation about the scope of a future correction.

The `read-only BR7 check` at 143423cd23a878668d5739d67398c843c42773c3 confirms the exact Tucked body and all ten expected attack plates. The wildlife builder supplies the new standing art at frame 0 and 35 in every action. All 20 endpoint cels differ from BR3 by 106 RGBA pixels each. All 340 internal cels match BR3. The visible handoff to review is consequently 0→1 and 34→35, one 12 Hz sample inside the strip.

### Attack

`Hook plates` use the exact existing placements for SPRING, CLOSE and SHORT in Profiles/fangs.py. They change 5, 3 and 2 ink pixels respectively. All ten alpha masks, contacts and offsets stay the same. Neither the target cell nor the timing changes.

The west and east 10W/10E controls use BR3 revision 937dd77003bb0acee704b94631eb593b20998412, world seed 65, tick 3610, zone Overworld.6.5.0, actor (27,17), west target (26,17), east target (28,17), combat seeds 2 for the hits and 14 for the short miss, light 0, rain, Flat16x24, 1280×800 and zoomSteps 0. The overlaid rim preview uses the four-neighbor geometry and BR3 colors. The previews use adjacent ground texture under the replaced drawing and estimate lighting of the two new amber inks.

[Recoil](recoil.csv) covers all 14 recorded samples of plates 0, 1 and 5 in BR3 bwest, beast and bmiss-west. For each before or after ivory location and every altered ink location, compare the recorded RGB with the median BR3 color of the original ink. The largest retained sum of absolute channel differences was 10. The nearest rejected sample was 23. The cutoff was 15. The traveler's own pale stitch occupies attack pixel (25,18) in 10E sample 18. An exact fit to Hurt at that instant confirms those pixels belong to the pack. A bright-pixel count alone would have reported a visible tooth. [Projected colors](recoil-source.png) place estimated replacement ink only at exposed locations, alternating captured and projected rows for 10W, 10E and 10MW.

| Direction | Prior visible ivory pixels | Projected pixels |
| --- | --- | --- |
| West hit and close | 5, 3, 5, 6, 6, 6 | 7, 5, 7, 8, 8, 8 |
| East hit and close | 0, 2, 2, 3, 3, 3 | 3, 4, 4, 5, 5, 5 |
| Short west miss | 4, 4 | 6, 6 |

[The separate player projections](jaw-cells.png) compare earlier 0/1/5 then proposed 0/1/5 for Peat and opening travelers, both directions and both pack orientations. All eight neutral miss masks remain clear. The large 18-pixel overlap against the forward pack remains. The shifted hook exposes only the near tooth there. Confirm it remains obvious while moving. Test both pack orientations, the recovery, vertical bites and nearby residents in an actual player.

### Reproduce

Use the configured Python 3.12.12 interpreter with -B from this directory. Run proof.py, advances.py, source_check.py, contact.py, retest.py, recoil.py and handoff.py in order. These use the archived BR3 footage and the adjacent template/check.py player controls. The BR3 drawing modules here freeze the reference. No project or build operation is needed to regenerate the source comparisons. The separate checkpoint.py check compares the committed art read-only. No timed gesture was authored in this study.

The script names in this review refer to private studies. The shipped candidate is reproducible from the wildlife generators in the pilot branch.
