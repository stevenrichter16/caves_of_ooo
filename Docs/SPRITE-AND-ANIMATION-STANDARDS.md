# Sprite and animation standards for Caves of Ooo

**What must the player recognize at a glance, and what might they mistake it for?** Answer before drawing. A marsh priest's crooked headdress should separate them from the reeds. A knife needs a visible blade on approach and a convincing point of entry, even when the blade disappears into the target.

The quoted passages double as reusable prompts. Apply the standards even when the request is just “polish this.” Start with a one-line brief and keep it out of any blind review.

**Brief** — At [zoom, facing and lighting], the player should recognize [subject, action or state] by [visible cue] and distinguish it from [likely misread]. Preserve [approved features]. Infer missing details from the task and existing game.

**Example** — At normal zoom in the Sodden at dusk, I should recognize a northeast knife thrust by the bright edge clearing the sleeve before contact. If it looks like a punch, separate the blade from the fist on approach. Preserve the approved plunge depth and timing.

## 1. Art direction

> Act as the lead pixel artist, animator and art director for Caves of Ooo. Study the lore, approved artwork, real gameplay and renderer for [subject]. Describe the first thing I should see, its closest lookalike and the cue that distinguishes them. Design for the actual camera and pixel budget. Use independent judgment, challenge weak choices and make the result unmistakably part of this world.

Our direction is **grotesque pastoral**. Let beauty, work, decay and occasional charm share the same landscape. A ribcage opening like a seed pod is unsettling because the ribs, the opening motion and the new growth are legible in that order. Give even familiar roles a specific shape, such as a butcher with enormous forearms and a cleaver that pulls one shoulder low. Avoid generic fantasy ornament.

Resolve competing demands in this order.

1. Immediate recognition of the subject, action or state.
2. A distinctive silhouette at gameplay size.
3. Strong shapes that explain material, personality and function.
4. Clear separation of anatomy, equipment and interactive parts.
5. Personality and storytelling grounded in local lore.
6. Cohesion with the existing player, biome and lighting.
7. Texture and fine detail where the pixel budget allows.

### Choose the scope

| Request | Work to do |
| --- | --- |
| New sprite or substantial redesign | Sketch six distinct concepts, develop the strongest three, then refine the winner through at least three passes. |
| New animation or substantial motion redesign | Block three different performances. Critique and refine each independently, then test every selected variation in play. |
| Focused edit to existing work | Capture the defect and change the smallest part that solves it. Compare the edited frame and its neighbors, replay at speed and check all directions and states sharing the change. Preserve approved timing. Reuse the verified scene. |
| Review or concept study only | Diagnose and compare within the requested scope. Label studies and leave production assets untouched. |

The counts above describe exploration. Deliver the number of finished subjects and variations requested. For a batch, compare the whole cast in an unlabeled lineup at game scale. Give each creature a distinct outline and characteristic gesture. Check similar pairs side by side.

Keep approved originals recoverable and author variants separately. Show proposed replacements in game before making them permanent unless the user has already authorized the replacement.

## 2. Sprite creation

> Design [subject] so I can distinguish [defining feature or state] from [closest alternative] in [location]. Sketch six different silhouettes, develop the best three and refine the winner through three passes. Judge them at native size and beside the existing player. Show why the winning design reads best and what changed after testing.

1. **Start with the real object.** Identify the blueprint or VisualID, footprint, facing, attachment points and actual states. Check approved examples in the [art reference library](ART-REFERENCE-LIBRARY.md). The live world uses 16×24 cells. Read the asset's frame size, pivot, baseline and pixels per unit before editing. A 16×48 platform and a 32×96 study can occupy the same world space.
2. **Explore structure.** Give each concept a dominant mass, a secondary feature and a focal point. Change the outline, construction or proportions between candidates. A palette swap counts as a color study. Use ImageGen for concept exploration where useful. For new areas follow the [playable greybox and ImageGen workflow](LIVE-16X24-ART-DIRECTION.md#required-production-pipeline-and-agent-handoff). Save the exact prompts, inputs, outputs and critique.
3. **Refine the winner.** First fix the silhouette and negative space. Then organize shadow, midtone and highlight into three clear value groups. Finally tune individual pixel clusters against the live background. Use a restrained palette, selective outlines and deliberate highlights. Separate a hand from a hilt, a jaw from a chest and a stair from its landing. Remove stray pixels, accidental touching edges and texture that competes with the defining cue. A pair of light pixels can suggest teeth more clearly than a fully outlined row.
4. **Author the actual frames.** Rebuild irregular concept details on the native pixel grid. Keep editable sources, consistent baselines, square pixels, clean alpha, correct slices and Point filtering for native pixel assets. Preserve existing attachment and shadow conventions. Check for clipping, fringes and neighboring atlas pixels.
5. **Compare in context.** Inspect the actual 1× source pixels and normal gameplay view first. For characters and objects, check a solid black silhouette without the cast shadow. Use grayscale to find merged shapes and nearest-neighbor enlargement to locate stray pixels. Judge the fix at normal zoom in both quiet and cluttered scenes, including the hardest relevant light or weather.

For terrain, judge the whole structure before slicing. Keep traversable interiors quiet and emphasize support, hazards, height and access. A decorative lip should never suggest a climbable stair. Preserve the one-block elevation limit for raised platforms. Walk the same route over and under a span before and after editing. Check repeated joins, corners, cutaways and occupied tiles. Use the [environment sprite guide](ENVIRONMENT-SPRITE-POLISH.md) and [upper-level handoff](WALKABLE-UPPER-LEVELS-HANDOFF.md).

## 3. Animation direction

> Animate [subject performing action]. Establish the emotion and physical intention first. Block three performances with different paths, balances or rhythms. Make it clear who acts, where the force goes and when the result happens. Preserve the simulation. Test each variant at game speed on the bodies and facings that will use it. Show the gameplay and the key poses.

- **Stage one dominant movement.** Pose anticipation, acceleration, contact, follow-through and recovery as the action requires. Place the center of gravity where the stance can support it. For a planted sword reaction, let the torso absorb the blow while the hips and feet stay steady. Vary spacing and holds to convey inertia. Secondary motion should support the main gesture. Avoid generic bouncing, rubbery limbs, sliding feet, wrist kinks and whole-body wobble.
- **Check the important frames.** Watch once at normal speed, then in slow motion. Step through the windup extreme, frame before contact, contact, hold, release and return. Verify feet, shoulders, both grips, leading edge, depth order and target response. Inspect every supported facing, especially north and the diagonals. Keep the approved sword level at its lowest contact and the knife visible until entry.
- **Respect the action.** Synchronize relevant sound, reaction and effects to the existing contact timing. Show the actual outcome once. Test hits, misses, blocks, interruptions, repeated input and removal where supported. A work action should show the selected tool, correct material and resulting state. Preserve turn costs, damage timing, random outcomes and input behavior. See the [combat](COMBAT-ANIMATION-HANDOFF.md) and [tool](TOOL-ANIMATION-HANDOFF.md) handoffs.
- **Protect replacement sprites.** Use the game's body landmarks, pivots and visible bounds for reusable motion. Try a differently proportioned body. Keep shadows and held objects attached correctly and verify that swapping art leaves no remnants.
- **Measure timing.** Align comparisons at input or the triggering event. Record first visible motion, contact and recovery in milliseconds or frames at the stated frame rate. Then align at contact to inspect the reaction. Aligning only at impact can conceal a late start.
- **Separate motion from decoration.** For physical actions, temporarily mute particles, flashes, shake and sound. The pose should carry the action. For magic and hazards, retain the essential signal and mute secondary flourishes. Restore the full presentation and watch again.
- **Show what persists.** Compare occupied, empty and adjacent safe cells at onset, peak and expiry, including in grayscale. A Bloom burst can end while drifting spores still mark the active cloud. Keep safe ground unambiguous. Check that lasting remains transfer to the correct world object, survive repaint and save/load where supported, and clear on pickup or removal.
- **Give loops a purpose.** Check the seam across two cycles. For continuous ambience, hold the world tick still and watch the wind, ripples or spores keep moving. Test weather changes, movement through the effect and a clean return to rest. Check pause, visibility and zone transitions for stale or doubled effects.

## 4. Readability audit

> Audit [subject] as if another artist made it. Identify the exact pixel cluster, overlap, frame or lighting condition that causes each misread. State what a player could mistake it for. Rank the findings by their effect on play. For a revision, fix the highest-impact problem first, compare the same shot and repeat until the intended meaning reads clearly. Preserve approved features and gameplay meaning.

Run two distinct reviews. Record the observed problem, correction and retest for each meaningful finding.

1. **Recognition.** Show an unlabeled normal-size view or one real-time playthrough first. Ask what it is, which way it faces, what happened and which space is affected. Compare against its nearest lookalike. Check silhouette, value separation, anatomy, equipment, noise and ambiguous state changes. For terrain, trace a safe route. For a UI icon, compare its neighbors and disabled or selected states at the displayed size.
2. **Gameplay.** Repeat the same seed, zone, position, camera, lighting, weather, equipment and action where possible. Keep the actual player, nearby actors, HUD, selection and effects visible. Test the hardest relevant background and overlapping objects. Confirm that fog, interaction, movement, combat and state changes still tell the truth. Recheck at full speed after every correction.

### When a sprite looks muddled

| Where the meaning disappears | First correction to try |
| --- | --- |
| In silhouette | Change the dominant mass or open a gap between overlapping forms. |
| In grayscale | Separate the values of the touching surfaces. Keep the strongest contrast near the defining feature. |
| At 1× but clear when enlarged | Merge scattered marks into a deliberate cluster. Spend the recovered pixels on the feature that identifies the subject. |
| Only against terrain | Check lighting, layer order and the background's busiest edges. Quiet the competing detail or add a selective rim. |
| Only in motion | Track the defining feature across adjacent frames. Fix a disappearing edge, shifting pivot or contact too brief to see. |

If players mistake danger for safe ground, miss contact or confuse an essential state, revise it even if the other scores are high. Repeat the failed shot. If the misread persists, try a structurally different solution within scope. Stop when the cue reads clearly and regression checks pass. Report unresolved issues. For a review-only request, describe the proposed correction and retest without editing.

## 5. Independent critique

> Have a pixel artist, an animator and an art director independently review [work]. Give them the actual images or clips before sharing anyone else's findings. Ask each for the most consequential misread, its cause and a concrete correction. Reconcile conflicting advice by testing competing fixes in the same scene.

For substantial or ambiguous work, use separate specialist agents when available. The pixel artist checks silhouettes and value grouping. The animator checks pose, timing and physical cause. The art director checks identity, lore and consistency with the surrounding world. Choose fixes by how well they resolve the observed confusion in play. Agreement alone cannot establish readability.

For a blind test, use a fresh reviewer who has not seen the brief. Withhold names, descriptive filenames, intended actions and captions. Ask “What did you see?” before asking about specific features. Record the actual answer. If the reviewer already knows the answer, label the check as informed critique. Label self-review honestly.

## 6. Quality rubric

| Criterion | Target | Evidence to look for |
| --- | ---: | --- |
| Silhouette recognition | 9/10 | The outline separates the subject from its nearest lookalike. |
| Native-resolution readability | 9/10 | The defining feature survives at 1× and at ordinary zoom. |
| Anatomical clarity | 9/10 | Limbs, facing, grips and intended overlaps are clear. |
| Animation readability | 9/10 | A single real-time viewing communicates the action and result. |
| Weight and physicality | 9/10 | Stance, acceleration, contact and recovery convey the intended force. |
| Distinctive visual identity | 9/10 | A specific shape or behavior identifies it even without its palette. |
| Environmental contrast | 9/10 | The cue survives clutter, relevant lighting and weather. |
| Lore and thematic cohesion | 9/10 | The form, material or behavior tells a specific local story. |
| Technical integration | 10/10 | Correct in-game triggers, assets, states, visibility, cleanup and rendering cost are verified. |

Scores are judgments. Pair every score with a specific observation or capture. A 9 means the cue reads immediately in the tested scenes with only minor polish left. A 10 means all applicable checks passed within the stated scope. Use **N/A** for irrelevant criteria and **unverified** for missing evidence. Never average away a failed gameplay check.

### Evidence to deliver

Use actual Unity gameplay at normal zoom. Keep the affected feature's capture preset, such as the 1280×800 world reference view or 1920×1080 combat recording. Share visible milestones with matched in-game screenshots. Label concepts, source sheets, slowed clips and gameplay distinctly.

- **New or redesigned sprite.** Show an unlabeled native-size lineup, a labeled comparison and the chosen sprite in its actual surroundings.
- **New or redesigned motion.** Lead with a downloadable real-time gameplay clip, then a keyframe sheet and any slow replay.
- **Focused fix.** Show a matched before/after crop with enough scene context to read it. For motion, include the short real-time comparison and adjacent frames. Expand coverage when the change affects shared behavior.

Record the seed, zone, camera, actor, facing, actions, source assets, integration path, tests and open issues with the asset group's handoff. Run the relevant regression checks. Profile rendering changes under comparable conditions against the 60 FPS goal. Report missed frames and tradeoffs. When the game or a tool is unavailable, state exactly which evidence is missing.

## 7. Everyday prompt

> Apply the Caves of Ooo sprite and animation standards to [subject]. Make [key cue] unmistakable beside [closest lookalike] at normal gameplay zoom. Keep [approved features] intact. Explore distinct alternatives where needed, critique the result independently, fix the most confusing detail and show me the in-game comparison.
