# First integrated review · Volume A

The player needs to locate a stationary animal and understand what it touches. The priority is the Riverwarden in shallow water. Protect the grazer’s reed ridge and the physical cues that already work. The branch is open for revisions. No candidate has user approval.

[Original Unity recording](Before.mp4) · [Source and scene baseline](../Baseline/README.md)

The first integrated pass at `8e430ef86` played 1,800 consecutive submitted poses in the five matched scenes at tick 3610. All 50 gestures returned to their source drawing. A fresh viewer saw game crops before the intended actions were disclosed. Three separate, informed agents reviewed the integrated recordings from a pixel, animation and art direction perspective. These are observations from frame sequences, not audience statistics.

![Unlabeled first read at native zoom](Studies/FirstLook.png)
![The same five subjects in motion and three additional actions](Studies/FirstMotion.png)

| Row | Unaided read, abridged | Informed inspection and next change |
| --- | --- | --- |
| 1 · W05 | Gray squirrel at rest, bounding run. Enlargement clarified the curled tail flick. | The tail now hooks and stays attached. The tall rear mass and vertical spines still suggest a mammal. Try a lower posture, articulate the elbows and trace kicked leaves to the foot. |
| 2 · W03 | Frontal frog puffing its throat several times. | Keep the new low sac. The gnat reverses from free flight onto the lip then out again on frames 14–16. Fix the order of contact and hold the supporting toes in the shuffle. Compare the common frog separately from both Marsh versions. |
| 3 · W01 | A rabbit nibbles a bright green tidbit. At larger size the sprig goes into its mouth. | Preserve the Field ridge and mouth contact. Support the seed shake on steady hooves and give the tiny calf its own silhouette. |
| 4 · W04 | A fin at rest. A little crocodile opens a pink mouth and holds a slow gape. | The pale lower edge reads. Remove one frame of jaw chatter at 13 and a transparent pinhole at the brow. Check Silver Catch, where the fish crosses the head above the mouth. |
| 5 · W02 | Mouse, then a bounding quadruped. The extended feet suggested a leaping frog on enlargement. | Keep the front paw landing at 20, rear at 21. Test a clearer hunting profile and expose the sleeping chin. |
| 6 · W04 | Sinks out of sight with a wake, then a visible back at larger size. | The informed reviewers could track the eye and back in rain. Compare a connected brow, nostril and shorter wake for faster discovery. The pale belly shows three pairs of legs on the roll. |
| 7 · W01 | Flying speck. At larger size a blue visitor lands and takes off again. | Keep the approach and fold above the reeds. |
| 8 · W04 | Biting or breathing. Enlargement showed a small thing approaching the snout. | The hatchling merges into the upper lip at 15–26. Show it turning, resting on the jaw and leaving alive. |

## Evidence that changed the plan

Seed 65 also produced unforced full idles for the grazer, stalking hunter, both versions of the frog and a dry-bank caiman. A paid step onto the nest brought out 16 defenders with targets and zero idle poses. Seed 64 yielded a real wet caiman and a save/load check with the spider’s identity, tick and position intact. In a separate, deliberate test all ten subjects retained the frame under an uninterrupted repaint, dropped it on a visibility change and restarted at the beginning of the chosen action when rediscovered one body step later.

The larger rendering suite recorded 1,252 passes, zero failures, one skip and three inconclusive results. Four allocation counters missed their positive controls. Two initial 1080p pairs put 79 of 80 candidate wading and walking steps over 16.67 ms compared with 61 of 80 originally. These spikes involve simulation, sight and material selection. Retest in reverse order before attributing a cost to wildlife. Keep the unrecorded field timings separate.

The user authorized full redesigns for sprites that fail the review. Preserve the protected source images, try separate bodies in the native renderer and check all ten actions against any changed silhouette. Continue without waiting for sign-off.

## Second integrated review

Player build `1e4f5254c` placed four new 16×16 drawings beside the unchanged player. The original shared textures remain available. The camera, subject, seed and 12 Hz schedule match the first trial. A fresh agent saw these two unlabeled captures in order. The rest images came first.

![Second native first read](Studies/SecondLook.png)
![Second native action sequences](Studies/SecondMotion.png)
![Source profiles for this intermediate build](Studies/SecondProfiles.png)

| Row | Unprompted first read, abridged | Decision after the three separate informed critiques |
| --- | --- | --- |
| 1 · W05 | Possible spider or crab. A rat-like animal raises and flicks a tail, possibly a scorpion. | Open up the limbs and tail. In the crouch, both rows of amber go missing on frames 4–29. The hook drops five pixels at 30–31. During Polish an Eye only the first pass reaches the eye for one frame. |
| 2 · W03 | Frog facing the viewer. Round throat inflates, holds and deflates. | Preserve the throat, planted eyes and the revised tongue contact. Follow the lateral shuffle with the Marsh shadow. Pick out the near-invisible leech on 17–20. |
| 3 · W01 | Long-eared animal sniffs or nibbles a green speck. | Keep the tug and new planted feet. Test whether the Field reeds read more clearly as a separate mass. Separate rubbing foot from dark belly. |
| 4 · W04 | A swimming shape licks to the left. Enlargement resolves the yawning crocodile. | At full size only two columns precede the eye. All three specialists could identify the open jaws. Push the brow back and separate the tooth row from the dark water. |
| 5 · W02 | Small mouse or rabbit crouches and leaps. Enlargement reveals a fox-like hunter and an insect. | Keep the forepaw-first landing. Separate ear, shoulder and masked face from the pasture. Track the insect clear of each paw. |
| 6 · W04 | Eyes or pale ripples stay up through the dive. | Keep an occupied position throughout. Test the closed and submerged faces together against wet reeds. |
| 7 · W01 | A blue butterfly passes overhead and, at larger size, lands briefly. | The arrival and departure read correctly. The species of the passenger is hard to resolve. |
| 8 · W04 | Hardest to name. A yellow shape moves toward the jaw and then away. Possibly a bite. | The animator tracked the turn at 11–13 and exit at 29–33. The young still overlaps the lip on the way up. Give the rider a separate ledge. |

The three informed agents used native strips, screen crops and adjacent frames. They knew the briefs. A separate concept test on simulated backgrounds still elicited frog and scorpion readings for the caiman and gecko. Continue with different proportions before finishing the batch.

**Checks on this build.** All 1,800 primary poses and 1,440 common and night variant poses arrived in order at fixed tick. Two complete unforced performances played per animal. A separate 45-second dry bank observation selected Tail Sweep, Little Passenger, Basking Gape and Lily Blind. All six allowed bank actions were also staged for two cycles. All nine sheets returned to rest under four facing inputs. The stationary tile keeps its authored profile. All five interrupted idles dropped on loss of sight, then restarted at pose 72 for study 3. The farm route included CropRow at (13,4) and RipeCropRow at (68,5) in 11.3.0. An additional test at tick 6010 exposed a small color change on entry to the regional Field idle, where the resting renderer blends its palette.

The original branch and this build both failed a pre-existing frog assertion. It expected a healthy world sprite at one hit point. The expanded test at `e13f22cd8` checks the healthy regional body, wounded world pose, stable Examine portrait and recovery. All 222 focused cases passed. At `02bdfcbc9`, 17 targeted cases also passed, including both new shadow checks. The revised leech affects 38 pixels per sheet. Only partial-alpha shadow pixels changed in the Side Shuffle rows.

## Third integrated review

Build `fdd825551` put a swept reed fan on the Field grazer, a rust brush on the hunter, a longer tooth row on the caiman and four splayed legs under an indigo gecko. The frog gained a moving Marsh shadow during its sideways step. All 1,800 poses played in order, with 1,440 more on the four alternate sheets. The three informed reviewers worked separately from a fresh observer. All four were agents. The informed critiques covered native frame sequences, selected movie frames and enlarged details.

![Five unlabeled crops before the brief](Studies/ThirdLook.png)
![Third native gameplay sequences](Studies/ThirdMotion.png)

| Row | Unprompted read at native size | What enlargement resolved |
| --- | --- | --- |
| 1 · W05 | A purple monkey-like creature hunches, curls its tail left, then straightens. | A long-tailed lizard, with a gold dot moving toward the tail. |
| 2 · W03 | A round frog inflates and deflates its pale throat. | Repeated pulses and closing eyes. |
| 3 · W01 | A pointy-eared dragon or dog eats a speck. | Pulling a green sprig and chewing. |
| 4 · W04 | A crocodile head opens its pink mouth left, holds, then closes. | A gape with no target. |
| 5 · W02 | A brown bug or spider springs up and right at a smaller bug. | An orange fox with a bushy tail. The green thing pops up after the pounce. |
| 6 · W04 | Eyes sink away, leaving a thin horizontal mark. | A head riding low, then a splash on the way back. |
| 7 · W01 | A tiny blue insect arcs over the grazer. | A perch on the crest before departure. |
| 8 · W04 | A small swimmer disappears as the adult opens its jaws. | The swimmer reappears. It looks like a missed snap. |

The blink tests first failed on three one-row masks. The joint sampler intentionally rejects a drawing with no vertical extent. At `611194f1c` the tests read the actual overlay, compared its full alpha mask and checked that the source eye was brighter. All 13 selected lid and shuffle cases passed. The original square drawings retain their own registrations.

### What the reviewers changed

- **Roll.** All three informed reviewers named the same two cuts. The top of the caiman fell seven pixels on 7→8, then rose six on 27→28. In the rain the pale underside could pass for a carcass. A foreleg now leads both turns. Keep a hooked tooth row, distinct paddling feet and the eye until the brow passes underneath. The revised native outline moves at most two rows per frame.
- **Care.** The eye of the young was visible on the lip in the enlarged shot, yet the first read was still predation. Reverse the approach. Climb along the tail, ride behind the brow, leave over a closed snout. Keep Silver Catch as the quick, forceful bite.
- **Supporting poses.** Hold the frog’s dewdrop at the point of capture, connect the legs in the leap, and stagger three small sleeping faces above the closed adult eyes. Lower the sleeping gecko onto its curled tail. Restore the hunter’s ear above its shoulder, a bent wrist in the stretch and a warm elbow under the gnat.
- **Preserve.** All five primary gestures read in the informed view. Protect the clover release at 20, the cricket’s escape at 19 before front contact at 20, the steady eye line over three throat beats, the left-opening jaw and the low pale tail on the opposite side from the throat.

[Third native profiles](Studies/ThirdProfiles.png) · [Alternatives and design decisions](Studies/README.md)

No drawing has been accepted by the user. See the batch report for the later gameplay retest.

## Fourth integrated review

[First look](Studies/FourthLook.png) · [Eight sequences](Studies/FourthMotion.png) · [Contact studies](Studies/README.md#when-two-animals-touch)

At `4905ecf4b` the first question was whether the young animal could ride past the teeth without looking like a meal. Three other concerns remained. Does the roll still cut between poses? Do five different heads survive the background? Whose paw, tail or prey is moving when silhouettes meet?

### First impressions

A fresh agent saw the two neutral plates separately, then the enlargement, then the brief. At rest from left to right it guessed a long-tailed peach-faced monkey, a frog, a pointy-eared green animal with a long muzzle, a low spiky shape that could be a crab or plants, and a little orange quadruped. These are paraphrases of visual guesses. No player survey was conducted.

| Row | At 1× | With more room |
| --- | --- | --- |
| 1 · W05 | Right-facing gecko, tail unrolls to the left and recoils. | The hooked tip and lizard shape hold. |
| 2 · W03 | A frog inflates its throat. | Separate beats and eye squeeze. |
| 3 · W01 | Green animal sniffs or pecks. A line could be a tongue. | The stem and grazing become clear. |
| 4 · W04 | A triangular mouth opens to the left amid the plants. | Crocodile. |
| 5 · W02 | A brown pounce read leftward, with trailing flecks. | Direction reversed on inspection. A fox springs right at a yellow insect. |
| 6 · W04 | Pale marks vanish into ripples. | Eyes and muzzle. |
| 7 · W01 | A small insect passes over the animal. | The insect lands briefly. |
| 8 · W04 | Something green rises and shifts to the left. | A small frog or lizard arrives from the upper right, rides the adult and jumps left. |

The reviewer asked for a stronger eye, more jaw against open water and clearer travel on the pounce. Keep the distinction between seeing a movement and identifying its subject. The two weakest stills became identifiable in motion.

### Informed review and replay

An animator, pixel artist and art director separately inspected ordered gameplay samples, including all fifty performances. Review included native strips, enlargements and timed video samples. It did not establish uninterrupted viewing by a human. The new closed-jaw ride separated care from hunting. The roll passed through bent legs, eye, flank and belly without the former cut. All three reviewers kept the solo performances. The hunter's rightward miss depends on the insect rising at 19 and the front feet arriving at 20. Keep that interval.

Their crowded shots changed the decision. In a row of three hunters the advancing wrist overlaps the next tail around 15–21. In a gecko group the lure's pale point contacts a neighbor for 15 poses and the beetle vanishes against the right animal around 16–20. A compact strip can protect each of these actions while leaving the full reach available in open space. The departing hatchling also crossed the next back near 26–29. Give it height. In contrast, the grazer's clover brushes a foot and the frog's palms touch on ascent, yet the muzzle and crouching parent remain legible. Keep both.

- **Player evidence.** The main run contained 1,800 ordered poses. Four additional regional sheets contributed 1,440. Seventeen special and seven crowded setups ran for two loops apiece. Six bank actions played twice. The four stationary orientations retained the authored side. The ordinary scheduler completed two gestures per subject, with only the first two frames of a third W03 gesture in that window. The forced reel includes its full performance.
- **Seams.** On the step-10 grazer and frog the former color jump now stays below a ten-level channel threshold across the resting animal at both joins. Peak changes were 3 on the grazer and 1 on the frog. Rain and surface ripples can still change the background. Full and incremental loss of sight returned to rest.
- **Tests.** Of 1,642 selected Edit Mode cases, 1,638 passed, none failed, one was skipped and three allocation controls were inconclusive. The later technical review found that a repaint could upload the same dusk texture ten times even though an ordinary timed step uploaded it once. A separate short disable preserved a stale pose. Both warranted direct regression tests.

No user decision was made during this review.

## Fifth integrated review

[Native stills](Studies/FifthLook.png) · [Eight short sequences](Studies/FifthMotion.png) · [Alternatives from this review](Studies/README.md#reading-the-back-of-the-animal)

At `4cfe73fec` the lead question was whether five different bodies and three shorter hunts could hold their identity with another animal a single tile away. The sharper test was a player spending a turn to enter that tile partway through a gesture.

### First impressions

A fresh agent saw neutral images before getting the brief. The stills suggested a blue bird with orange beak and lifted wings, a green frog facing forward, a tan rabbit or dog, a dark duck with a pale bill and a reddish crustacean or insect. The frog read quickest. The last figure was the least certain. These are agent observations, paraphrased.

| Sequence | Native first read | Second look at twice the size |
| --- | --- | --- |
| 1 · W05 | A blue bird with a long curled tail sweeps it left then tucks it in. | A long-tailed mouse or lizard. |
| 2 · W03 | Frog with a round pale throat. | Throat pulses. |
| 3 · W01 | Nibbling grass to the right. | A sprig pulls free and the animal chews. |
| 4 · W04 | A red mouth or tongue moves down and left in water. | A toothy crocodile opens its mouth. |
| 5 · W02 | A russet animal jumps up to the left with dirt behind. | A fox jumps right and the small green thing escapes. |
| 6 · W04 | Sinks to eyes and bubbles and returns. | Crocodile. |
| 7 · W01 | Insect overhead, turns toward the viewer. | Lands on an ear then flies right. |
| 8 · W04 | A yellow-green shape rises and moves left. Fish or spit. | A smaller animal arrives from the right, rides the adult and leaps off. Possibly a fish or frog. |

The direction reversal in row 5 recurred. The rider remained hard to identify. These led to experiments with negative space between brush and ankle and a child that shares the adult's eye, muzzle and rhythm. The gecko elicited three more front-foot studies.

### Informed inspection and play

An art director, animator and pixel artist independently inspected ordered gameplay images covering the 50 main gestures and sampled the running films. They kept all five bodies and all five lead actions. The common frog's toes, a dark rectangular tile below a natural swimmer and an untested strike toward a west neighbor warranted additional work.

- The main film covered 1,800 body steps. Four regional sets covered another 1,440. Seventeen special cases and seven groups of three ran twice each. The three short hunts were checked again with a single actor on either side. The gecko's backward tail during the stalk needs room on both sides. Each W02 and W05 player step at pose 18 reached its neighbor on tick 3620 without moving the subject, setting a target or repeating a beat.
- A surprise placement between samples 17 and 18 cut off the W05 swallow. The game could redraw within the pose that had just shown contact. A test reproduced a return to 179 when 171 was expected. Track the last open pose that actually appeared. Let an interrupted catch resolve only if the prey had reached the mouth. The next capture also records repaints between samples.
- The second crowd sweep added 13 cases and 936 recorded poses. A further independent critic confirmed a false bite in Silver Catch. All 41 orange fork pixels across frames 10–19 covered opaque parts of the animal to the west in the source overlay. Shorten this one. The calf touched the next rump, a palm brushed the adjacent frog and reeds obscured the end of a tail. These remained social or incidental. The source studies explain the tradeoffs.
- In natural play a hunter followed a target for four moves and defenders occupied the nest. No field idle covered those actions. A swimmer in the gorge completed an ordinary 36-frame gesture. Covering, uncovering and restoring this cell in a separate player run identified a defect present at baseline. See the [day and night replay](Studies/Basin.png).
- The wider run passed 1,668 of 1,672 selected cases with zero failures, one skip and three inconclusive controls. Two gorge cases subsequently failed on the uncovered bed. The terrain correction passed 251 rendering cases and 36 focused follow-ups. Two loops of the corrected sleeping brood, the solo ride and the crowded ride held in the player at `3a399065c`. The expanded wildlife checks failed 10 cases before the short catch and contact correction. All 103 then passed.

No user verdict was inferred from these reviews.

## Sixth integrated review

[First look](Studies/SixthLook.png) · [Ordered samples](Studies/SixthMotion.png) · [Further trials](Studies/README.md#room-for-the-visitor)

The player at `cde23d908` used a higher brush, a clearer hatchling, a fourth short action and a record of the last open pose. One new reviewer received unlabelled images in order, then a 2× view and finally the brief. Three informed specialists separately reviewed the five ten-action runs. Recognition here means identification from captured images. These are individual observations.

### First impressions

In the stills the guesses were a curled-tail mouse with a pink nose, a green frog, an upright-eared deer or hare, a splashing grey fish with a yellow glint and an orange spiky insect.

| Row | At 1× | With more pixels on screen |
| --- | --- | --- |
| 1 · W05 | A purple rat sniffs the ground. The tail unrolls to the left. No target seen. | An upright rodent with orange in its hands. |
| 2 · W03 | The front-facing frog puffs up and deflates. | The throat is distinct. |
| 3 · W01 | A sprig is grazed on the right, then the head lifts. | The chew is visible. |
| 4 · W04 | A crocodile opens a pink mouth on the left. It holds and shuts without prey. | Same reading. |
| 5 · W02 | A fox jumps right onto a yellow-green speck. | The speck escapes up and right. |
| 6 · W04 | Sinks, eyes and rings, resurfaces. | Same sequence. |
| 7 · W01 | A small blue thing overhead, no clear touch. | Lands on the spike and flies right. |
| 8 · W04 | A frog-like leap to the left. Unclear whether a yellow speck or a head is striking. | A small olive passenger enters from the right and leaves to the left. No prey. |

The pounce read in the right direction at 1× for the first time in three rounds. The animal under the rider remained harder to parse in a still than during a gape. The moving hook and the head of the gecko separated, but the insect needed a stronger silhouette.

### Informed inspection and play

- The three specialists kept the five principal gestures. In the moving comparison the red hunter’s brush left the ankle clear. The second frog now settled on the first. On the short strike the little fork went under the jaw. The young animal rode a closed mouth. The common criticisms were a nearly upright gecko, the end of the caiman’s tail breaking into reeds and a calf vanishing into the next adult's belly. No new apparent attack or lasting pickup emerged.
- Each filmed subject submitted its full 360-pose sequence. Four additional regional sets covered 1,440 poses. Seventeen habitat or lighting cases, seven principal groups of three, thirteen more groups and eight one-sided groups each ran for two cycles. The fish stayed on its high course with an actor to the east. It turned up under the chin with an actor to the west. Contact with another frog’s outline on a shuffle left both faces clear.
- Four insertions per hunt at samples 8, 18, 20 and 24 and one paid step at 18 gave twenty two-cycle replays. The real step reached the expected cell at tick 3620. A repaint between samples 17 and 18 could choose the short row on the same body step that drew the long catch. The stalk resumed its swallow after the hold. A surprise arrival before a catch never generated a second strike.
- At the gorge, all 206 visible and explored spray beds out of 290 in the captured zone recorded the basin material, including three occupied cells. A swimmer had the same underlying surface as the four exposed stock-40 pools around it. The wider selection passed 1,928 of 1,932 cases with no failures. One skipped and three inconclusive checks missed known allocations in their controls.

The seventh candidate addresses the social overlap, tail continuity and flight path. Neither the retention advice nor the proposed changes constitute creative approval.

## Seventh integrated review

[First look](Studies/SeventhLook.png) · [Ordered samples](Studies/SeventhMotion.png) · [Correction studies](Studies/README.md#the-seventh-pass-in-company)

The build at `bf94ca347` kept the adult on screen in a crowded visit, carried a cool band along the Riverwarden’s tail and gave the insect two wings above a moving lure. A fresh agent saw the stills, the sequence of native crops and a 2× view in that order, then learned the brief. These are paraphrases of its guesses. The first stills suggested a blue bird with an orange bill, a green frog, an alert dog or fox, a grey fish or duck and a many-legged crab or spider.

| Row | First impression at 1× | Closer inspection |
| --- | --- | --- |
| 1 · W05 | Small dragon. Tail rises below a dark object. No contact. | A fly brushes the purple tip. |
| 2 · W03 | A frog pulses its throat. | Same reading. |
| 3 · W01 | A dog sniffs a green morsel. | Crops the stem. A bit hangs from its mouth. |
| 4 · W04 | Left-facing water animal opens and closes its mouth without a target. | Crocodile with teeth. |
| 5 · W02 | A crab leans left, jumps and lands. A dot to the right. | An orange cat pounces right. A yellow-green insect clears the feet. |
| 6 · W04 | A water animal submerges, leaves eyes or ripples and resurfaces. | The low waterline holds. |
| 7 · W01 | Looks up at a blue bug. | Butterfly perches on the crest and departs. |
| 8 · W04 | The animal rises under an amber object. Catch or rider uncertain. | A frog rides a crocodile and hops off to the upper left. |

### Informed inspection

Three separate agents reviewed each of the 50 gestures. The animator traced contacts and neighboring feet, the pixel artist inspected silhouette, values and source separation, and the art director compared the creatures with their habitats. They inspected submitted frames and sequences. There was no human viewing study.

- **Grazer.** In `crowd/01h`, pose 08 covered 14 opaque pixels of the right neighbor, eleven in the plant. A covered shin could be mistaken for the base of the stem. Keep the open bite and draw a second close bite. The adult-only nod passed from both sides in Field, twilight, night and the reversed Common profile.
- **Hunter.** The sixth viewer recognized the jump right. This viewer first reversed it. All three informed readers could follow the crouch, strike and escape. The lead toes measured 163 and 165 in the two crops against outline values of 23 and 24, from weighted 8-bit RGB. A clear pixel separates cricket and hunter in both jumps through poses 03–26. [Additional profiles](Studies/README.md#which-end-is-the-hunter) did not improve the landing.
- **Frog.** The cream throat and boundary at 17 measured 132/20 in day, 138/24 at twilight and 153/23 at night. The low pulse and second opening hold. Keep the little hook that flicks off the foot. It remains less obvious than the larger body action.
- **Riverwarden.** The tail reads across the dark reeds. The pale rim and inner mouth at 19 measure 131/34 in night rain. The little bird loses its wing and breast behind upright rushes on the dry bank during 07–18. Adjust only the bird.
- **Gecko.** Through poses 02–32 the open gnat is a separate 11- or 13-pixel cluster. A narrow gap also holds under the compact tail, where it occupies only three pixels. All three leaf tosses in the dust can blend into the tufts.

The probes used 0.2126 R + 0.7152 G + 0.0722 B on the rendered values. They help explain local separation. They cannot identify an animal for a viewer. The drawn profile is fixed on the four supported compass headings. In the ordinary chase the hunter can move west with its muzzle pointing east.

### Changing neighbors

The staged neighbor began in view on one side in 16 recordings of 72 samples. In four more sets it entered mid-action at sample 8, 18, 20 or 24. Each set covered four hunts or lures and four versions of the visit. Five paid player approaches reached the intended cell at tick 3620. The player’s arrival from two cells away was anticipated. In an artificial insertion at 08, the cricket and gnat changed position by about eleven and ten pixels as the drawings shortened. The next animal remained clear. This is an abrupt interruption. There is no measured everyday frequency for it.

The five full runs and four alternate sheets recorded 3,240 ordered poses. The broad suite passed 1,935 of 1,939 with zero failures, one skip and three inconclusive allocation checks. The next pass tests late arrivals in the clover, the planted nod, the bird’s perch and all three kicks. User review remains open.

## Eighth integrated review

[First look](Studies/EighthLook.png) · [First motion](Studies/EighthMotion.png) · [Trials after review](Studies/README.md#keeping-the-animal-in-view)

The player at `7fa1d1d32` carried the compact clover and stationary nod, the revised bird and the early straw toss. A new viewer read the unlabeled images before the three informed reviewers' advice was considered. The table paraphrases the answer in display order. These are readings by agents. No human verdict is implied.

| Row | At native size | With enlargement |
| --- | --- | --- |
| 1 · W05 | Blue bird with an orange beak. A long tail rises and curls left, with a pale speck. | Long-snouted lizard or small dragon. A winged speck stays by the tip. |
| 2 · W03 | Green frog with an expanding throat. | Several pulses. |
| 3 · W01 | Fawn or dog touches or eats a green thing. | Stem returns in the mouth. |
| 4 · W04 | Grey water bird in the still. A large pink triangle opens to the left and closes without contact. | Left-facing crocodile, teeth and eye. |
| 5 · W02 | Rusty rabbit or rodent. A short spring to the left, with a green shape on the right. | Pointed-eared cat or fox jumps right. A bug escapes above the head. |
| 6 · W04 | Disappears underwater, leaving bubbles and a ripple. | Returns to the surface. |
| 7 · W01 | Blue speck with wings crosses above the nose. | Butterfly perches on a high point of the back. |
| 8 · W04 | A yellow form lifts and settles near the head. | Winged rider perches and leaves to the left. Species unclear. |

### What to keep

The reviewers separately inspected the 50 main performances, variants and field scenes. The shoot covered 1,800 main and 1,440 alternate poses. All 50 main clips start and end on their own rest drawing. The W01 clover now bends visibly beneath the middle lip in company at 07–19, then snaps upward at 20. Both adult hooves stay still in the crowded visit. The pale breast stays distinct at the dry perch. A passenger on the long jaw briefly suggests two heads at 10–19, but the approach and separate departure at 26–30 resolve it. The gecko now throws straw with its rear toes. Keep those four corrections and the compact pounce. In the wet natural encounter, all 206 visible spray pools mapped to the saved basin material.

### What still failed

1. **W01.** The moving flank could disappear under the foreleg. Lower it and preserve two touching pale pixels.
2. **W02.** The bright sweep leftward still fooled a viewer into reversing the open jump. At the other extreme, the sleeper held a dark vertical wedge for about 1.7 seconds. The near-black leg stayed outside the curl. Give the jump a leading muzzle and the sleeper a folded flank and broad russet brush.
3. **W03.** The gnat strike ran between the eyes at full reach. Keep the intercept and gulp, move the strike to the left. The mouth still reaches right for dew.
4. **W04.** The surface eye joined the nose stripe. A second bright band from the descending brow remained on the last wet row. Preserve the back plates and remove that lower reflection.
5. **W05.** The bright spot immediately beneath the nose suggested a beak. Remove only the top point of the folded bib. One reviewer read a low braced rub. Another saw a shiver, with no clear reaction against the ground. Compare the cheek slide, flank and roll with sleep and the rear kick.

The broad suite passed 1,948 of 1,952 cases. One was skipped, three allocation checks were inconclusive and none failed. All 95 checks in the separate warmed run passed. A door elsewhere in the world caused an extra full repaint on two paid turns. Test a renderer guard separately against a fresh draw on the same frame. Do not change those turns.

## Ninth review and approach trials

**Scope.** The ninth player, `9302ffc25`, was an engineering checkpoint. The 50-action films on either side of this pass give the continuous visual record. The recognition panels here are design studies over captured ground. No user verdict was requested or inferred.

[Approaches in actual play](Studies/ApproachTrial.png) · [Side by side](Studies/README.md#the-reachable-square) · [Reeds and sand](Studies/README.md#above-the-reeds) · [The redesign](Studies/README.md#a-fox-in-the-furrows)

### Movement and contact

- An animator checked the eighth player's arrival sequences. An open gesture could put the cricket, beetle or gnat about ten pixels away from its previous position as soon as the player stepped in. A hunter's brush and a warden's plates also overlapped an animal *behind* the hunt. Reproduce with the player above the landing at sample 14 and a paid move down. Keep the clock running from 3610 to 3620.
- Nine approach cases failed on the earlier selection rule. A trial on the ninth build passed all 76 checks. It also passed 38 paid steps from above and below, including the four diagonals on the keypad. The six approaches for each of six reaches and two for the calf supplied 2,736 ordered frames. The direct approach from behind the gecko still switched strips on the step. A new test caught that case. The correction at `07cf4c3ff` passed all 317 selected tests. Recheck those approaches in the final player.
- A sudden arrival at a previously empty square still takes priority. On an already visible lure, end the performance. On a jump, preserve the descent. The most difficult interruption, a new and unexpected occupant on pose 19, can move the hunter's eye eight pixels sideways. Moving to the landing pose early made the drop more abrupt.
- In a control route the player stepped into bog mire at (31,6) beside the warden. Mire damage continued after the map change. Reversing the order kept the dry player at 40 HP and both grazers at 10 HP. The red 1 in the wet sequence belongs to the traveler. No animal acquired a target.

### First looks

![A source study at gameplay size](Studies/NinthLine.png)

A fresh viewer called the center drawing a small fox facing right and saw the ear, pale muzzle, raised tail and dark feet. The large tail still suggested a squirrel. In the [unlabeled six](Studies/NinthOrder.png) the viewer chose the third silhouette, then the fourth. The order was B2, D, F11, A, C2, E. The viewer could not tell if the insect escaped and lost the chin at the crouch. Keep the brush, separate the chin on both jumps and preserve the insect gap at 20. The revised F12 drawing and movements are at `6a76579f7`. A fresh export matched all 23 textures across 5,400 regular and 360 compact poses.

### Drawing and timing

Two unrelated gate closures prompted additional full paints during dagger thrusts. One gate was in 7.8.0 and one in 10.10.0, with the fight in 6.5.0. The local door state had not changed. Both order tests failed before `96624c177`. All 98 focused checks passed after it. Ten direct combat comparisons covered 380,000 tilemap cells. Two more checked 72,000 cells plus visibility and color. All matched their full paints. The 68 standard checks on `9302ffc25` matched across 2,476,000 tilemap cells. These comparisons include forced repaint work and are excluded from pacing.

The wider run passed 2,063 of 2,067 cases with zero failures, one skip and three inconclusive allocation checks. All 95 warmed checks passed. The first cross-version save comparison revealed fresh identities on five animals' natural weapons. The original loader generates those when it reads an empty ID. Compare the missing fields against the original bytes on **both** loads, then demand identical bytes across the next save and reload.

## Tenth player preparation

[Reed line and teeth](Studies/README.md#reading-a-bite-in-the-reeds) · [Wrist trial](Studies/README.md#a-hand-at-the-throat)

### A meal interrupted by a dagger

During a short hit the game holds the precise drawing that received the blow. A repaint before the next sample could replace its observer with a drawing that carried no idle information. Six samples later, on release, the animal recovered its **old** observer. Both a one-cell refresh and a full repaint resumed pose 19 after a strike on 13. Both [recovery cases](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.WildlifeContact.cs) failed before the correction.

At `a0047fe74` the renderer ends the old observation when it confirms the hit. Preserve the struck image through contact and withdrawal, restore the full standing animal on the next paint, wait its normal interval and start a fresh gesture at 0. The two cases passed along with 145 nearby Edit Mode checks. Dagger timing, injury and enemy behavior stay in their existing owners.

### Opening an older save

[See the original and pilot at all three moments](Studies/Saved.png)

Use a throwaway game from `c2bdd13ec`, seed 65, map 11.3.0, tick 3610. The traveler at (23,14) has all ten subjects in view, including the field grazer. Do not point a test at a personal save. With no study property, open in the original and in `69187e17a`, observe the first eligible idle, save while it is running and use QuickLoad to replace the zone and entities. At step 38 both builds saved the hunter during pose 09 of its fifth idle. All ten appeared at rest immediately on reload. All ten completed a normal idle and returned within 106 body steps. The tick stayed fixed.

Five of the ten serialized animal records were identical from the first load. The frog and moth each have two empty natural fist IDs in the source. The hound has two glass fangs slots, the bat two bite slots and the spider two fangs slots. The original loader and candidate both give each slot a new identity. After checking each original empty field, its exact slot and weapon name, those ten new IDs were the only differences. All ten records matched exactly on the subsequent reload. An independent comparison of the recorded bytes agreed. No saved wildlife study value was present. The test excludes user data and covers this save version and roster.

### Recognition in the tenth player

[First three seconds, repeated at 12 Hz](Studies/TenthPreview.mp4) · [Static lineup](Studies/TenthLook.png) · [Fourteen poses](Studies/TenthMotion.png) · [Five comparisons](Studies/TenthPair.png)

One fresh agent saw the five stills without names, followed by samples of all 36 native frames of the first loop. These are the viewer's impressions in screen order. The last column comes from the subsequent twofold enlargement.

| Subject revealed | First read | Native action | Detail revealed |
| --- | --- | --- | --- |
| W05 | Right-facing mouse or rat with pink ears | Tail unfurls left under a white flutter, recoils | Raised points, yellow eye and a possible lizard or horned dragon. Visitor seems to perch. |
| W03 | Front-facing frog | Throat puffs twice | Blinks and a large round sac |
| W01 | Pronged dragon or lizard looking right | Bends toward a yellow speck, noses it and lifts | Four legs, striped hump, pulls a green shoot to the mouth |
| W04 | Swimmer with pale jaw, possibly frog or crocodile | Left-facing crocodile opens pink mouth, pauses and shuts | Toothed yawn |
| W02 | Rabbit, hesitant on direction | Fox or squirrel springs right for a yellow flutter, lands low | White-tipped tail, white muzzle and bug that escapes upwards |
| W04 | Second action | Dips under bubbles and ripples, returns | Eye and nose remain above water |
| W01 | Second action | Fly arcs above, head seems to follow | Blue visitor perches on the high back |
| W04 | Third action | Winged visitor descends then leaves left | Appears to settle just above the eye |

The pounce now reads to the right in this viewing. The jaw opens toward the water and keeps its tooth line. Follow up the upright animal on the sand, the grazer's four legs and the origin of the shoot. A fresh reader's guess is evidence about recognition. It confers no approval.

### Verification at this checkpoint

The `69187e17a` player submitted five complete runs of 360 consecutive 32×32 drawings. The population, placement, camera, tick and lighting matched the baseline scene records. All study keys cleared. The 150-second original, candidate and comparison films decoded without errors. These are captures at normal playback speed. Frame costs come from separate launches.

The wider clone suite recorded 2,078 passes of 2,082, no failures, one skip and three inconclusive results. A thread byte counter missed its positive control. A separate Unity profiler event counter detected the controls and reported zero managed allocation events in 100 warmed moving-body readouts and in 1,024 warmed regional checks per map in 15.7.0, 16.7.0 and 17.7.0. All 108 cases in that overlapping run passed. These measurements concern warmed loops only.

## Low gecko and field fly in play

[Matched gameplay](Studies/Eleven/Comparison.mp4) · [Original world](Before.mp4) · [Revised world](Studies/Eleven/After.mp4) · [Five scenes](Studies/Eleven/Comparison.png) · [Unlabelled native forms](Studies/Eleven/Unlabelled.png) · [Profiles](Studies/Eleven/Profiles.png)

Build `b475fdee7` carries the [low gecko](Studies/README.md#the-low-gecko) throughout the ten gestures and both crowded actions. In the [offline motion test](Studies/LowPoses.mp4) the prior shape is above the new one. In the [layer check](Studies/LowContacts.png) the open tail follows its prior path. Every hold across 432 poses matches the previous timing. Both compact strips have at least one clear pixel between the two animals across all 5,184 pairings of their poses. Some open actions can brush another animal's outline. In the source test against a resting copy, Nest Salute shared up to four body pixels on the left and two on the right. Display and Scratch shared up to two on the left. These are artificial maximum-contact tests.

[Swat a Fly in three habitats](Studies/Fly.mp4) · [Eight pose pairs at native size](Studies/FlyLive.png) · [Path alternatives](Studies/README.md#fly-and-calf)

Both sides of the fly movie are live captures at 12 poses a second with 4× enlargement. Left shows `69187e17a`, right shows `b475fdee7`. The top two rows are field day and night. The common grazer is below. Read the still pairs at poses 6, 8, 12, 17, 18, 21, 24 and 29. I located the two wings and three dark pixels using the source fly mask in each of 29 active frames per recording. The dimmer wing exceeded the lightest body pixel by at least 160, 169 and 159 luma levels respectively, using Rec. 709 weights on the 8-bit RGB captures. The fly now clears the back, meets the moving tail and leaves the frame intact. Its size still asks for attention.

### Recognition before labels

A new reviewer saw five native gameplay stills. They then read 72 consecutive frames of the short comparison on grids, followed by key poses and a double-size inspection. These were sampled readings. Only the first impression is isolated from the sequence. No reviewer is credited with a human playtest or creative approval.

| ID | First glance in the still | Action read | Limit |
| --- | --- | --- | --- |
| W05 | Purple crawling insect or spider facing right | Tail curls toward a hovering bug. More lizard-like in motion. | Resting species remains ambiguous. |
| W03 | Front-facing green frog | Puffs the pale throat twice | The smaller finishing pulse draws less attention. |
| W01 | Pointed ears and a long muzzle facing right | Lowers its head and chews a green shoot. A blue visitor lands and leaves. | The visitor read as a butterfly. |
| W04 | Dark frog or fish, facing unclear | Crocodile opens its jaws left. Sinks until only the eyes show, then surfaces. A yellow bird perches. | Enlargement made the jaws and bird clearest. |
| W02 | Russet quadruped, possibly facing left | Fox crouches, springs right at a yellow speck, prey jumps away. | Direction clearer in the action and enlargement. |

### Player and clone checkpoint

Before and after, all five maps matched for seed 65, clock 3610, camera, body cell, lighting, weather and population at the shot. At 1280×800 each animal submitted its 360 consecutive poses. Original film receipts stop at pose 359. Use separate post-reset samples to check release. After three further body steps in this build all five study keys read zero and the resting sprites returned. The full-size films and paired edit each decoded to 1,800 frames in 150 seconds. The expanded clone suite matched 2,082 tests with 2,078 passes, no failures, one skip and three inconclusive allocation-counter checks. A separate overlapping set passed all 108 tests with the positive controls working and no recorded managed allocations in the warmed moving-body and three regional loops.

An extra crowded view jumped from step 69 to 73 while capturing the field grazer. Keep this failed recording out of any claim about uninterrupted playback. Repeat the whole crowd route. The full film and all four 360-pose regional recordings were continuous. Record the remaining checks separately before closing A.

## Back in the field after B and C

[A13 gameplay](Studies/Thirteen/After.mp4) · [Before and A13](Studies/Thirteen/Comparison.mp4) · [A13 field study](Studies/Thirteen/Field/FieldTrials.mp4) · [All fifty readings](Studies/Thirteen/Motion/Critique.md)

The previous camera missed three samples of a crowded grazer. On returning, we repeated all seven crowd takes, including two complete 36-pose loops of that animal. All 504 selections matched. The 17 focused takes and the main film also passed on the shared renderer. A13 covered the same A drawings as A11. The [new checks](Studies/Thirteen/Checks.md) reflect what the moth, spider and Reedfrog taught us about the nearby interaction rim and what happens when the animal or meal moves.

The first wheat test was misleading. The harvest logic worked, but the ripe row stood over tilled soil that already contained a row. A14 restaged the same comparison one cell west. The [matched retest](Studies/Fourteen/Crop/Setup.png) shows the difference before staging, during the idle and after harvesting. Keep this as a camera setup lesson. There is no basis here for recoloring the normal crop.

## Fourteen in play

[Eight short comparisons](Studies/Fourteen/Changes.mp4) · [Paired poses](Studies/Fourteen/Changes.png) · [Review without a key](Studies/Fourteen/Read/Review.md) · [Source and contact tests](Studies/Fourteen/Contract/Technical.md)

In the first A13 still, a viewer could read the gecko as a cluster of legs. In a four-way test a fresh viewer preferred the longer, sloping back. The [choice](Studies/Thirteen/Body/FirstLook.md) transferred to the field. The later reader saw a low violet lizard, with an insect still a possible second guess. On the compact tail, a gap above the tip now separates it from the heel. Both peaks hold in play. A new problem came with the longer foot. In three poses the foot fills the opening that had made the bent arm easy to track. Carry both the first reaction and the comparison into any revision.

In Dig and Wash the far foot now carries the animal through every stroke. The earlier [wrist studies](Studies/Thirteen/Digit/README.md) show why reach alone was inconclusive. In play the new elbow clearly reaches the cheek. A viewer liked the old digging bow, even though it could read as an extended jaw. The new paw hides the first dirt at 08. Separate the little trail of soil from the color of the wrist before trying to lengthen it again.

Use the [current assessment](README.md) and [player record](Checks.md) for remaining limitations. All versions are candidates.
