# Artistic decision library

Use these decisions alongside the [sprite and animation standards](SPRITE-AND-ANIMATION-STANDARDS.md). Before editing, identify what the player should recognize and what the earlier feedback asks you to preserve. Start from the last accepted version of that feature. The user's latest direction for the current task takes precedence.

**Approved** records an explicit acceptance of a particular design or movement. **Direction** records a preference or constraint, including a correction to an earlier attempt. **Study** records an experiment. A successful test, a merged change or a positive comment about one detail cannot approve an entire family of assets.

## What to preserve

| Scope | Decision | How to check it |
| --- | --- | --- |
| Hatchet, dagger, spear and mace | **Approved.** Keep all eight adjacent directions, the hatchet's deliberate windup and pause, the dagger and two-handed spear thrusts, and the mace's rising hook and short impact wave. | Check the [approved motions and timing](COMBAT-ANIMATION-HANDOFF.md) at full speed. The mace head must still read through the wave. Keep grip, impact, recoil and audio together. |
| Four knives | **Approved.** Preserve the deeper backswing and the difference between a quick approach and the slower plunge. The blade clears the hand on diagonals and disappears progressively as it enters flesh. | Look at the last approach frame, first entry and deepest hold. A viewer should see a knife before the fist overlaps the target. Check a miss and steel separately. |
| Eleven one-handed swords | **Approved.** A forceful chop ends level in the defender. Preserve the level withdrawal, a single restrained side recoil and the north-facing torso reaction over steady hips and feet. | Freeze the lowest frame to inspect the wrist. Watch once at speed for whole-body wobble. The [sword and knife handoff](COMBAT-ANIMATION-HANDOFF.md#approved-knife-and-sword-motion) identifies the variants. Heavy blades and new effects have separate review decisions. |
| First lore deaths and spore treatment | **Approved.** The last knot and the Bloomed warden and hound reveal their lore through a final movement. Lilac motes show the active Bloom hazard while the floor stays visible. | Compare [the first performances and the gas rules](DEATH-LORE-STUDY.md). Let the burst end. Check occupied and empty gas cells, a clear neighboring cell and a corpse after gas disperses. A full purple cell obscures the distinction. |

## How to use the feedback

| When this happens | Direction | Check in the game |
| --- | --- | --- |
| A creature dissolves into the scenery | Give it one defining mass, one characteristic gesture and a gap between overlapping parts. Spend pixels here before adding texture. | Compare against its nearest lookalike at normal zoom, in grayscale and in the busiest relevant habitat. Try again without the nameplate. |
| A redesign feels like a palette swap | Change anatomy, support, construction or rhythm. For grotesque pastoral environments, let the creature's body explain the landform. A shell can support a shelf and a spine can carry a crossing. | Remove the palette. Can the player still distinguish the two designs and find the safe route? |
| A polished location looks detached from the game | Compose the whole place around what people do there. Keep the actual traveler, working objects, terrain, collision and one-block walkable rise. Let a hoist's rope follow its moving cargo. | Use the [boat landing and Honey Bank approach](ENVIRONMENT-SPRITE-POLISH.md). Trigger the real interaction, follow it through recovery, then traverse the same steps and underpass. |
| A death reads as slapstick | Make the cause legible through one specific involuntary response. A victim may shield their face with both hands. For the lateral scorch, start on impact, use brief irregular contractions and let ash fall from the consumed edge. | Silence the clip. Check first response, direction of tissue loss and final silhouette. Watch for the earlier full-body wave or an unexplained delay. |
| Variations feel interchangeable | Vary the initiating body part, path of force or final pose. Let the creature's lore, injury or weapon explain the difference. | Compare the key poses side by side at equal scale. A new tint, random delay or different particle seed alone leaves the same performance. |
| A fight leaves no trace | Hand severed parts, blood and other lasting results to the game's existing aftermath systems. Use reusable landmarks for replacement bodies. | Follow a [severed part](COMBAT-ANIMATION-HANDOFF.md#persistent-remains) through landing, an actor passing over it and pickup. Inspect a second body shape. |
| Dust looks detached or arrives late | Start near the contacting foot as the step begins, including in the desert. Keep the puff low and let ground and weather control its strength. | Compare the first moving frame to first dust on a side view. Check another creature and a wet surface. A plume emerging behind the hips reads as a bodily emission. |
| The world freezes between turns | Keep wind, weather, water and active airborne cues moving in presentation time. Ripples and parted vegetation should originate at the passing body and settle afterward. | Hold the tick still, then walk the player and an NPC through the same patch. Check quiet and rough weather and loss of sight. |
| Scale or light hides the action | Convey the Grovelands' size with occasional trunks continuing beyond the screen. Keep room around the player, preserve local lighting character and keep actor edges visible through weather. | Compare the same route at the ordinary camera setting. Include stairs, moving lights, canopy overlap and dark ground. Check [frame pacing](Verification/FrameStudy/Sodden/Walking.md) if rendering cost changes. |

## Experiments and limits

- **Study.** The 3× Reedback Grazer and Gin Frog were experiments. The live wildlife pilot uses the original native bodies and sheets. Keep the experimental files separate. The 3× hatchet windup refers to timing.
- **Study.** A 32×96 platform sheet can occupy the same space as a 16×48 sheet. Keep existing platform choices recoverable. A study does not change world height or the project's default resolution.
- **Direction.** For anatomy-dependent effects, design around visible bounds and body landmarks. Honor an existing exact-sprite check when the drawing belongs to a specific body. Provide a suitable fallback for other bodies.
- **Direction · 2026-12-29 wildlife pilot.** Preserve the native bodies and any performances that pass review. Prioritize silhouette, anatomical clarity and distinctive movement in the grotesque pastoral style at ordinary zoom. The [pilot backlog](ART-PRODUCTION-BACKLOG.md) tracks candidates and evidence. The user has given no new aesthetic verdict.
- **Direction · 2026-12-29, after the first Batch A review.** The user permits a full sprite redesign when a body fails the quality check. Compare silhouettes at native resolution and protect the existing artwork in a recoverable form. This expands the range of candidates. Approval of any result still belongs to the user.
- **Workflow direction · 2026-12-29.** The user limits iteration on one batch to two hours. At the limit, mark unfinished work **Still in progress**, preserve the evidence and move to the next batch. The [current run](ART-PRODUCTION-BACKLOG.md#current-run) records the handoff. A time limit confers no approval.
- **Study · 2026-12-29, wildlife visibility.** The [moth crossing and spider web](ArtReviews/Wildlife/B/Studies/B3/Playback/REPORT.md) showed two separate problems. An interaction outline may align with the previous pose. Even a synchronized outline can fill the gaps between narrow strands. Compare an unobstructed shot and an adjacent one at the same pose. Check the sprite at the first displayed frame and through the hold. In the [retest](ArtReviews/Wildlife/B/Iteration.md#web-beside-the-traveler), confining the rim to the solid parts of the wheel pose reopened 262 of 389 gaps in both rain and cave while keeping the interaction visible. This is production evidence, with no new user verdict.

- **Workflow direction · 2026-12-29, 23:16 UTC.** The user directed a move to Batch C. Give all batches a first pass before returning to any previous batch. Keep unfinished groups marked Still in progress. The C roster is the coordinator’s selection from recorded encounters. This is a sequencing instruction only.

- **Study · 2026-12-29, first C field test.** In the [C1 lineup](ArtReviews/Wildlife/C/Studies/README.md), the bird’s bill landed on the ground at the right times but the toes nearly vanished at night. Judge a small contact using the local ground value at the moment it happens. The scorpion’s hook became clear during extension. Test the returning silhouette too. These are review observations. User judgment remains open.

- **Study · 2026-12-30, Batch C.** A synchronized outline can still change the apparent anatomy. In [the close views](ArtReviews/Wildlife/C/Studies/C4/Adjacent.png) the first frog stroke joins two identical greens at (2,21) and (2,22). The second stroke retains a dark separator. Compare both contact and release before recoloring the animal. In [summit cloud](ArtReviews/Wildlife/C/Studies/C4/Stone/Summit.png) the Sari Snake needed a stronger standing profile before the first animation. The exposure mask follows a living visible owner. These are measured study findings. No user verdict is recorded.

- **Study · 2026-12-30, paired readings.** In [the seven C proposals](ArtReviews/Wildlife/C/Studies/Next/Pairs/README.md), a darker ankle reduced local color overlap yet joined the Magpie’s claw and bill. The Reedfrog’s first oil stroke regained a dark separator but lost reach. Compare working distance and the point of contact at the same time. These observations are source critique only. No proposal was approved.

## Lessons to carry into the next batch

**Workflow direction · 2026-12-30.** The user asked us to record what we learn and what led to mistakes across sprites and batches. Before drawing, check the [wildlife field notes](ArtReviews/Wildlife/Lessons.md). As cases arise, record what a player could misread, what caused it, the alternative that helped or failed, and how to recreate the check. Keep a possible explanation distinct from a measured cause. These are production observations. Reserve the decision table for explicit user feedback.

**Workflow direction · 2026-12-30, 01:31 UTC.** Give A a further hour and then move directly to D. Record progress and preserve open questions at the switch. Subsequent batches retain the two-hour limit until the user changes it.

**Study · 2026-12-30, A14.** An improved still can close a gap in motion. Compare the stance at the deepest brace and first landing as well as at rest. The [new contact notes](ArtReviews/Wildlife/Lessons.md#corrections-from-the-return-to-a) also separate a missing particle from a hidden one, and a crop staging error from a weak drawing. Preserve the failed frame or setup beside the retest. There is no new user verdict.

- **Direction · 2026-12-30, 02:16 UTC.** Limit new creature animation work to attacks. Preserve the existing non-attack work. The two-sided facing restriction from this message, relaxed at 02:35, was withdrawn at 03:05.

- **Direction · 2026-12-30, 03:05–03:06 UTC.** Choose the pose that reads best for each creature. A frontal view, an angle or a profile is valid. Mirror a drawing only where useful. Restore the [Batch A poses](ArtReviews/Wildlife/A/Profiles/Authored-4x.png) from before the horizontal facing experiment. Keep the Gin Frog looking at the camera and the Pricklebrow Gecko in its original stance. The user likes the earlier lizard. This is a preference and restoration request. No candidate received user approval.

- **Study · 2026-12-30, D5.** A front-facing [Glasspane Frog](ArtReviews/Wildlife/D/Comparison/Residents.png) read more clearly than the long-legged three-quarter view. The dark jaw on the [second Maw-Toad](ArtReviews/Wildlife/D/Comparison/Neighbors.png) survived in open water and disappeared into the bank. Test a second resident and the complete silhouette under weather before choosing the preferred pose. Compare the precise limb visible behind the target on each side in [the attack review](ArtReviews/Wildlife/D/Studies/Readback/README.md). These are production observations. No user approval.

- **Study · 2026-12-30, crowded attack recovery.** The [westward dodge and the neighboring snake](ArtReviews/Wildlife/D/Studies/Replay/README.md) show why the legible pose must survive the return as well as the impact. The brighter lower mouth in A4 read better at both Peat Works locations. A4 is a Maw-Toad alternative within D. These observations confer no approval.

- **Study · 2026-12-30, B attacks.** On [BR9](ArtReviews/Wildlife/B/Contacts/README.md) the lifted bat wrist and shorter miss mark helped separate a failed bite from a traveler swinging back. Check the gap under the jaw and an unobstructed hand in both directions. A [darker forepart](ArtReviews/Wildlife/B/Contacts/Studies/Chalk/README.md) improved the pale moth’s westward contact and remained ambiguous beside the pack. Keep that variant as a comparison. These are production observations. No user verdict.
- **Study · 2026-12-30, impact.** The [armor sequence](ArtReviews/Wildlife/B/Contacts/After/Armor.mp4) shows a genuine landing without an HP loss. Preserve the full reach, cut pressure short, and reserve wound feedback for the game’s actual outcome. Check the [player counter](ArtReviews/Wildlife/B/Contacts/Field/README.md) separately because an earlier fist and a new bill or wing can occupy the same pixels.

- **Study · 2026-12-30, soft contact.** The [low Reedfrog hit](ArtReviews/Wildlife/C/Contacts/Checks/Calibrate/Contact.png) fooled an estimate of the overlap. At gameplay size a mint rim can bridge the gap between a dark jaw and a dark hood. Judge the two solid edges before the outline and look again after the first frame. A fixed reach can bury a straighter target. Test the face against a moving hood through the entire hold.

- **Study · 2026-12-30, C attacks.** In the [first Reedfrog revision](ArtReviews/Wildlife/C/Contacts/Studies/Second/First.md) a light line in front of the jaw suggested a tongue or an arm. [Join it to the cheek](ArtReviews/Wildlife/C/Contacts/Studies/Chin/README.md) and turn the eyes with it. Keep a front-facing frog at rest when that gives the clearest read. The Reedfrog and Gin Frog have separate artwork. Only the user can approve a version.

- **Study · 2026-12-30, split results.** The [shorter bar](ArtReviews/Wildlife/C/Contacts/Mix/README.md) belongs to one missed roll, even if another roll in the same action landed. Check both orders with damage and with armor. A number above a downward attack could be mistaken for damage to the attacker. Check the reaction and right-hand log before interpreting an absent number as a miss.

## Record the next decision

After explicit feedback, append a short entry below. State which exact version the user saw and which detail changed. If it supersedes a decision, link the older entry and narrow its scope. Keep reviewer hypotheses, failed experiments and pending work in the [backlog](ART-PRODUCTION-BACKLOG.md). Promote a preference into the standards only when the user intends it to apply more broadly.

| Date and subject | Version or evidence | User verdict and scope | Preserve or change | Regression check |
| --- | --- | --- | --- | --- |

- **Study · 2026-12-30.** The [mirrored contact retest](ArtReviews/Wildlife/A/Profiles/README.md#outline-follow-up) found a mint outline on the old side even though the material property and matrix tests passed. Use a unique shader property for orientation. Check actual pixels away from the traveler on both sides.
