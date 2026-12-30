# W01 · Defensive shove

[Silent source playback](Source.mp4) · [unlabeled contact study](Press.png) · [short attempts](Short.png) · [labeled guide](Guide.png)

The blunt muzzle should drive the shoulder into the traveler. The knees bend and the reed crest folds behind the eye. A bright spike leading this motion can look like a horn. The creature is a passive quadruped. This treatment represents a resolved unarmed attack. It grants no ability and adds no behavior.

**Source study only.** These are my drawings and my informed review. They carry no user approval. The traveler and actor come from their native assets on a plain background. The target is drawn last so it can obscure the attacker. The [turn study](Turn.png) adds a one-pixel proxy for the adjacent rim. The map, combat effects, status motion, actual depth order, timing, shader and shadow require separate checks in the player.

## Reading the sheets

[Detail of contact](Press-detail.png) · [Detail of short attempts](Short-detail.png) · [Turn detail](Turn-detail.png)

- Read the eight columns W, NW, N, NE, E, SE, S, SW. Each pair of rows shows contact and pressure, or the first and second short attempt. Common, Field and Field at night run top to bottom.
- In [the turn](Turn.png) every pair faces west then east. The seven columns show the original, first contact, pressure, release, recovery, last attack cel and original again. The first and last drawings use the authored facing. The small common resident looks left and the two local coats look right.
- [Three takes](Alternatives.png) and [detail](Alternatives-detail.png) use the daytime Field colors. Brace, lift and cheek turn each have two rows, west followed by east. [Complete source](Cells.png) and [the same pixels over gray green](Takes.png) use 21 columns in file order. Each coat has three rows in take order.
- [Color, gray and silhouette](Shape.png) and [detail](Shape-detail.png) show the west-normalized rest drawing, W, NW, N, SW and S, then the five pressure poses in the same order. Only solid body pixels are shown.
- [Source playback](Source.mp4) has 330 samples at 60 Hz, 448 × 180. Five 1.1 s panels compare brace, brace on a miss, an optional angled release, lift and cheek turn. Contact starts at local frame 20 in each. The third sequence substitutes cel 14 on high release and 16 on low release to reveal a possible reduction of the turn. The other landed shots use cel 2. This comparison holds the traveler's reaction through the release drawing. Actual presentation may recover sooner. Inspect the native PNGs when judging a single pixel.

## Why brace

**Take 0 · Brace.** The pale pad stays blunt against the far hip, the near eye sits farther back from the pack, and the two lighter reeds fold over the shoulder. On a horizontal attack to the left the small rear heel keeps x20–21 on y24. Both local coats keep x20–22 on y25. Those same pixels stay planted through the first three drawings. This is my proposed candidate.

**Take 1 · Lift.** Bringing the muzzle up and a forefoot off the ground gives a lighter jab. The first low lip had too little separation from the eye. A second dark step restored a readable cheek. The high strike still presses farther into the pack. Up to 22 pixels overlap on this take. The lifted foot suggests a step.

**Take 2 · Turn the cheek.** The two-eye push swings one cheek out and then tucks the muzzle. Moving the shoulder one pixel in kept it off an eastern neighbor on a northward shove. In the field coat the second eye and paired nostrils compete. The broad side catches up to 26 pixels. The narrower first treatment is easier to distinguish from a bite.

## Mistakes worth carrying forward

[Earlier drawings beside revisions](Iterations.png) · [3× inspection](Iterations-detail.png)

Read six pairs, earlier on the left. A dark side pad reached the pack but could bury the eye on the opposite side. Set the eye back behind the collar of the muzzle and keep the lip broad. The original straight northern view resembled a small rider. Turning one cheek over the nearer shoulder gives the head a direction. On the high diagonal a pointed tip and an overlong neck read as a bill. The revised shoulder and extra forehoof shorten the apparent neck. The tiny high silhouette still has a pointed contour. Check this in movement. A low diagonal used to lose every forefoot under the jaw. With the nearer leg showing, the lip, leg and rear heel make three landmarks. The previous release crept onto an occupant in the neighboring cell. Retracting the head into the source column clears both tested sides. The last pair shows the pack specifically.

The corn-colored ridge and bright underlip can still be mistaken for two working ends when the day coat is small. The small brown coat gives less value separation on brown ground. A straight ascent is a step onto the forefeet. Do not infer a planted hind heel throughout that motion from the side-view check.

## Registration

The source generator is `Tools/Live16x24/Wildlife/Profiles/graze.py`. The first 32 × 32 drawing of the corresponding resident supplies the solid colors. No resized source, extra palette, detached pixels or semitransparent ground shadow is used. The source SHA-256 for this study is `779966200ff98bedc4c108e53c0f9f75b5fc6c0a73d7eb75a2a4818f8ae0ce12`.

| Aim | Opening · 0 ms | Pressure · 60 ms | Offset right, down in screen pixels | Miss pair |
| --- | --- | --- | --- | --- |
| W | 0 | 1 | 0, 0 | 5, 6 |
| NW | 10 | 20 | −4, −4 | 14, 15 |
| N | 7 | 9 | 0, −7 | 14, 15 |
| SW | 11 | 19 | −4, 4 | 16, 17 |
| S | 8 | 18 | 0, 3 | 16, 17 |

Reflect x for E, NE and SE. A miss has zero offset. Release at 106 ms uses cel 2 on contact and 13 on a miss. Cel 3 starts at 160 ms. At 222 ms choose 12 when turning through the front or 4 when already aligned with the resting stance. The original returns at 300 ms.

## Geometry and limits

[Mask trace](Masks.csv) covers 720 source states across three coats, three takes, eight directions, two outcomes and five phases. A stationary 16 × 24 traveler is placed one cell away. The impact checks span Peat Works and Opening art, each resting or hurt, each reflected or unreflected. The proposed brace has 384 of 384 positive contact and pressure comparisons, with 1–17 shared pixels. A one-pixel result on a low diagonal deserves particular scrutiny. Each tested miss at onset, second drawing and withdrawal leaves a Manhattan distance of at least three from the combined still body and middle indicator. The release clears the solid traveler on both sides. Each state clears the solid ink of the other seven cells against all 25 A, B and C resting sheets and their reflections. A zero overlap permits touching contours and says nothing about a mint rim.

All 189 cells have binary alpha, use only the corresponding body's colors, have a clear outer margin and form one connected shape under eight-way adjacency. Each take has 21 distinct drawings. Reflection of the settle drawing restores the exact opaque colors and positions of its matching resident.

### Separate stress test

[Bent target](Bent.csv) projects the Peat Works hurt drawing around its foot pivot for four frozen poison postures, with both orientations and all three coats. It models the observed opening adjustment in an uncrowded corner and the unadjusted second pose. The healthy control matches the flat mask test. In a deep heave, south can still miss the hood. The closest occupied centers in the unreflected projection are four pixels apart at onset and eleven on pressure. These are Chebyshev distances. No such affliction is attributed to the grazer.

[Translation trial](ReachStudy.csv) scans extra shifts of −4 to 5 pixels right and −4 to 13 down. Each candidate must reach both poses, both orientations and the two distinct body shapes. A separate result rejects any overlap with surrounding solid rest masks. Blank cells mean no common shift passed in that range. An extra eleven pixels down can reach a deeply folded southern target but would move the animal's support. On the lower diagonals the shifted body also crosses neighboring silhouettes. These shifts have not been added. Retest a genuinely affected traveler before changing art or registration. This projection does not establish a defect in an observed game frame.
