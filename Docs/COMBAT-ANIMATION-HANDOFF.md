# Combat animation handoff for live 16×24 play

**Approved and final for all eight adjacent directions** — hatchet, dagger, spear and mace. Preserve the dagger and two-handed spear thrusts, the 3× hatchet windup and its 1.2× seated pause, and the mace’s rising hook with its six-frame impact wave. Keep the geometry, timing, grip, reaction and audio together. The other weapons still have their own motion profiles.

**Also approved** — the four knife animations and eleven one-handed sword animations, including the diagonal draw and level withdrawal. Preserve these movements while reviewing the new blood effects. The dagger and the heavy two-handed blades are outside this effects pass.

The [eight-direction gameplay reel](Verification/WorldVisualPass/Melee/Eight-Directions.mp4) lines up each attack on frame 20. Read left to right for hatchet, dagger and spear. The reel is silent so the three contacts do not play over each other. Use the individual clips below for sound. To reproduce, use the capture instructions below with `directions-session.txt` in a fresh session, then run `python3 "$combat/encode_directions.py" "$session" "$COO_RESULTS/$name-media"` in place of the two hatchet scripts. Each 90-frame take uses a keyboard direction. Check the 24 damage events in the editor log. `ApprovedWeaponsMeetAndReleaseTheTargetInEveryDirection` exercises all 24 cases in the live renderer with independent checks on impact, grip, depth, facing and recovery.

Start with the [approved hatchet](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-3x.mp4) and [uncropped gameplay with audio](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-3x-Gameplay.mp4). The [timing comparison](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-2x-vs-3x.mp4) has the accepted version on the right. Preserve its windup, hold and recovery when tuning other weapons. The [side](Verification/WorldVisualPass/Melee/Overhead/All-Side.mp4) and [north](Verification/WorldVisualPass/Melee/Overhead/All-North.mp4) reels show the earlier nine-style pass and **predate the final hatchet timing**. See the [dagger study](Verification/WorldVisualPass/Melee/Dagger/Dagger-Both.mp4), [material reactions](Verification/WorldVisualPass/Melee/Dagger/Dagger-Materials.mp4), [side spear](Verification/WorldVisualPass/Melee/Thrust/Spear-Side.mp4) and [north spear](Verification/WorldVisualPass/Melee/Thrust/Spear-North.mp4) for how the point, grip, target and sound agree.

## Bestiary deaths

[Compare thirty movements](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Variations.mp4) · [See the stills](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Variations.png) · [Watch with the HUD](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Gameplay.mp4) · [Compare one heartbeat on three bodies](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Transfer.mp4)

Ten creatures now have three signature movements apiece. [The bestiary guide](BESTIARY-DEATHS.md) lists the gestures and timestamps. To borrow a set on another creature, add `DeathAnimation` to its `Props`. The optional `DeathAnimationTake` in `IntProps` pins a particular column from 1 to 3. Elemental deaths and active Bloom remain first in line. The chosen animation uses the wearer's own pixels and the existing corpse rules.

## Lore deaths

[Watch the nine variations](Verification/WorldVisualPass/Melee/Deaths/Lore-Variations.mp4) · [Compare stills](Verification/WorldVisualPass/Melee/Deaths/Lore-Variations.png) · [Watch the full game view](Verification/WorldVisualPass/Melee/Deaths/Lore-Gameplay.mp4)

The last knot, Bloomed Warden and Bloomed Hound each have three movements in the live renderer. The left column shows the approved movement for each family. Elemental deaths take priority. An active Bloom selects the host's movements by anatomy. An occasional physical death of a flesh humanoid reveals the last knot. See [The last movement](DEATH-LORE-STUDY.md) for timings, selection, spore behavior and reproduction steps.

## Melee critical hits

[Review ten impacts](Verification/WorldVisualPass/Atmosphere/Melee-Criticals.mp4) · [Compare an ordinary and a critical swing](Verification/WorldVisualPass/Atmosphere/Melee-Criticals-In-Combat.mp4) · [See the timing guide](Verification/WorldVisualPass/Atmosphere/README.md#ten-melee-criticals)

`CombatSystem` reports a critical weapon hit after a positive HP loss carrying both `Melee` and `Critical`. The renderer filters for visible, armed strikes and waits for the corresponding contact, including the individual strike of a multi-hit skill. `CriticalStrikeArt` uses world pixels at the sampled impact point, the target’s material and blood color. `MeleeTargetBody` adds a small shoulder reaction. Keep the weapon path and original contact timing intact when revising these.

To review a specific motion, set the target’s `CriticalAnimationTake` to 1–10 in a test or capture and land a real critical. This property selects the artwork only. It is independent of `DeathAnimationTake`. Leave both unset during ordinary play. Reduced effects thin the particles and Off suppresses the critical layer. See `MeleeWeaponSwingAnimationTests.Critical.cs` for the contact, visibility, material, lethal and Flurry checks.

## Acid deaths

The [current acid reel](Verification/WorldVisualPass/Atmosphere/Acid-Deaths.mp4) shows all ten takes. The [timing guide](Verification/WorldVisualPass/Atmosphere/README.md#ten-acid-deaths) gives the corresponding `DeathAnimationTake` numbers. The older three-column comparison below documents the original acid motions.

## Three variations per death

[Watch all 33 weapon and elemental deaths](Verification/WorldVisualPass/Melee/Deaths/Variations.mp4) at real time and half speed, [compare still frames](Verification/WorldVisualPass/Melee/Deaths/Variations.png), or [watch the full game view](Verification/WorldVisualPass/Melee/Deaths/Variations-Gameplay.mp4) with the HUD and combat log. In the comparison, the first column supplies the game audio and the replay is silent. The stills show a characteristic moment in each take. The video lines up the attacks on frame 20.

| Start | Cause | I | II | III |
| --- | --- | --- | --- | --- |
| 0:00.0 | Dagger | Fold into the knife wound | Gasp and fall rigidly backward | Double over and try to rise |
| 0:06.8 | Spear | Lift and stumble back | Pitch toward the withdrawing point | Leave the ground heels first |
| 0:13.6 | Longsword | Shoulders slide across the hips | Waist tears open in strands | Brief pause, then topple headfirst |
| 0:20.4 | Hatchet | Pitch down and forward | Fold the head under the chest | Wrench sideways at the shoulder |
| 0:27.2 | Mace | Bounce off the feet | Arch onto the neck | Heels slide out past the head |
| 0:34.0 | Warhammer | Knees buckle | Skull sinks into the shoulders | Heels kick up after impact |
| 0:40.8 | Unarmed | Stagger, then fall | Try twice to stay upright | Chin snaps up and the body goes stiff |
| 0:47.6 | Freezing | Fracture into flying shards | Split down the middle as the tissue stretches and snaps | Collapse in layers onto a bed of ice spines |
| 0:54.4 | Burning | Topple in flames | Kneel as heat opens glowing seams across the ribs | Peel away into windblown ash |
| 1:01.2 | Acid | Run down in strands | Hollow out at the waist, then drop into the pool | Wash sideways into a slick |
| 1:08.0 | Electrocution | Lock, fall and twitch | Arch as the spine lights up | Feet lock to the ground, then the body folds |

### Selection and aftermath

`DeathVariants.cs` shuffles each death type independently. Each set uses every version once. Acid and poison each have a set of ten. The next set cannot open with the previous version. The sequence lives on the renderer and starts fresh when the renderer is recreated. It never consumes gameplay rolls. Hidden deaths and rejected sprites do not use up a version. The numbers identify the columns for review, so “hatchet II” always refers to the same animation.

`DeathArt.Physical.cs` sets the timing and angles for the legs, chest and head. The feet can lift when the neck or hips touch down first. Blood follows the creature's palette and each spray leaves from the wound at the instant it opens. `DeathArt.Elements.cs` handles freezing, ordinary burns and electric reactions. The `DeathArt.Acid` files handle corrosion and the ten acid deaths. The more graphic tissue details require a flesh target. The cuts produce no extra severed items. Actual dismemberment still belongs to the anatomy system.

The chosen version stays with the fall through playback and supplies the resting pixels for the corpse. Each version follows the [sprite replacement instructions](#replacing-an-npc-or-enemy-sprite) below. The earlier two-column reel remains available for the wounded walk comparison and the original deaths.

### Reproduce the comparison

Follow the [pending review steps](#reproduce-the-pending-review) at 1920×1080 with [review_death_variations.py](../Tools/Live16x24/Combat/review_death_variations.py) in both Python commands and `options=()`. Record in one session. The recorder stages a one-HP guard for each of 21 keyboard attacks and 12 controlled elemental damage events. The game picks every version. The verifier checks the cause and version displayed on every fall frame, checks that each group contains all three, and sorts the takes into columns for review. The full gameplay reel uses the same order.

The first lore review passed 922 targeted Unity EditMode tests, including 347 melee animation tests. Coverage includes shuffle boundaries, independent death types, a missing sprite, motion and remains at two pixel densities, cured hosts, elemental priority, spore hazards and save/load of all nine lore poses.

## Deaths and wounded movement under review

[Compare the animations](Verification/WorldVisualPass/Melee/Deaths/Deaths.mp4) at real time and half speed. The left panel supplies the audio and the replay is silent. [Watch the full game view](Verification/WorldVisualPass/Melee/Deaths/Gameplay.mp4) for all 14 takes with the HUD, combat log and game audio.

| Start | Left | Right |
| --- | --- | --- |
| 0:00.0 | A dagger victim folds toward the wound. | A spear carries the victim up and away. |
| 0:06.8 | The longsword shifts the shoulders across the hips before the knees give out. | The hatchet pulls the upper body forward and down. |
| 0:13.6 | The mace knocks the victim off their feet. | The warhammer buckles the knees and drives the body into the ground. |
| 0:20.4 | Frost cracks upward and the body breaks along those cracks. | Flames fold with the torso, leaving embers and smoke over a charred body. |
| 0:27.2 | Acid eats away the outline in uneven strands. | The victim stiffens, collapses and gives one last twitch. |
| 0:34.0 | A frozen maw toad breaks apart. | A furrowstalker takes an electric hit. |
| 0:40.8 | The healthy player walks four cells. | At 4 of 40 HP, the same player favors one leg and clutches the ribs. |

The damage system sends the actual killing weapon and damage to the renderer before death removes status effects. `DeathArt.Choose` checks acid, heat, cold or an existing freeze, electricity, then active burning. Ordinary physical deaths follow the striking hand's weapon motion, including a separate stagger for fists. The approved weapon strokes retain their timing. During an ordinary strike, the defender stays on the weapon through withdrawal. Sweeps and knockback use each victim's own impact time.

The renderer records a resting pose on the actual corpse under `FallenBody.v1`. Loot can sit above it. Taking the corpse removes that pose from the ground and dropping it restores the pose at the new location. The floor stain stays behind. This preserves the game's corpse drop rules and existing saves. A creature that drops no corpse gets no extra pickup. Hidden kills, unsupported artwork and ghosts keep their existing presentation.

### Replacing an NPC or enemy sprite

1. Register the replacement in the usual actor or terrain art catalog. Keep transparent margins, a stable foot line and the existing pivot. Keep the shadow on a separate layer or under 50% opacity. `BodySample.cs` finds the bounds from the opaque body and reads only that frame, including atlas regions and sheets with Read/Write disabled on a graphics device.
2. Match the intended world size. A 16×24 frame at 16 pixels per unit and a 32×48 frame at 32 pixels per unit both occupy the same 16×24 game grid. Keep the actor's bottom-center pivot or the tile's centered pivot for the existing melee contact poses. The death and wound poses also support other proportions. Check oversized art for clipping on the 64×64 fall canvas and the 48×20 resting frame.
3. The default hips and shoulders are 36% and 64% up the painted body. For unusual anatomy, register each affected sprite once when creating its frames, before the first pose is cached. For example, use `BodySample.SetLandmarks(frame, .25f, .52f);` for a low chest. The values are fractions measured from the feet and must satisfy `0 < hip < shoulder < 1`. No per-enemy death sheet is required.
4. Keep the creature's `Body` anatomy accurate. `WoundedPose.cs` uses a 25% HP threshold, hobbling and missing limbs. A creature needs a usable arm and an upright silhouette for the clutch. The limp fits the current step duration. Healing clears the low-health pose, while hobbling or a missing limb can still affect movement. Active attacks and afflictions take priority.
5. Compare a full-health walk with a wounded walk, then heal in place. Check both facings, a missing limb, a physical kill and a frozen kill. For automated coverage, run the `BodySample`, `Wounded`, `FatalBlow`, `DeathPoses`, `ElementalDeath`, `FrozenDeath` and `FallenBody` cases in `MeleeWeaponSwingAnimationTests`.

Follow the [pending review steps](#reproduce-the-pending-review) at 1920×1080 with [review_deaths.py](../Tools/Live16x24/Combat/review_deaths.py) in both Python commands and `options=()`. The first six takes use keyboard attacks against a one-HP guard. The next six isolate a single typed `CombatSystem.ApplyDamage` event on frame 20. Gameplay handles death and drops. The final two takes use the same four walking inputs. The checker validates the inputs, damage receipts, visible fall frames, gait, timing and audio before encoding.

All 836 targeted Unity EditMode tests passed, including all 307 melee animation tests. The 38 new cases cover the cause of death, timing, cancellation, corpse pickup and replacement, living injuries, healing and replacement artwork.

## Slam and Ground Pound under review

[Watch both skills](Verification/WorldVisualPass/Melee/Abilities/Slam-GroundPound.mp4) at real time and half speed. The left panel supplies the audio and the replay is silent. The [full gameplay recording](Verification/WorldVisualPass/Melee/Abilities/Slam-GroundPound-Gameplay.mp4) shows six hotbar activations with the HUD and combat log. The [two lethal takes](Verification/WorldVisualPass/Melee/Abilities/Slam-GroundPound-Lethal.mp4) show a wall collision and a guard killed by the ground strike.

| Start | Skill | What to watch |
| --- | --- | --- |
| 0:00.0 | [Slam](Verification/WorldVisualPass/Melee/Abilities/Slam.mp4) | The player loads the club low, strikes through the ribs and carries the head upward. The mace throws a guard three tiles without dealing damage. The warhammer drives one into the wall. The cudgel sends one into a second guard, damaging both. |
| 0:04.4 | [Ground Pound](Verification/WorldVisualPass/Melee/Abilities/GroundPound.mp4) | The player crouches, heaves the weapon overhead and holds it against the floor as cracks, grit and a broken ring spread outward. In the middle panel the guard against the north wall absorbs the hit in place while the other two move. |

`MeleeBeat.cs` sets the two clocks. Slam connects at 0.362 seconds. The landing follows at 0.441 seconds plus 0.086 seconds per tile traveled. Ground Pound strikes at 0.470 seconds and the survivors settle at 0.671 seconds. `ToolFieldGuide.Knockback.cs` draws both strokes and their effects. `AnimatedEntityRenderer.Knockback.cs` follows the forced moves the game committed. Combat resolves immediately. The renderer times damage numbers, reactions and remains to the visible impact.

These two complete animation coverage for the 16 active skills in Short Blades, Long Blades, Axe and Cudgel. Passive effects keep their existing behavior.

To reproduce, follow the [pending review steps](#reproduce-the-pending-review) at 1920×1080 with [review_knockback.py](../Tools/Live16x24/Combat/review_knockback.py) in both Python commands and leave `options=()`. The checker verifies the equipped weapon, hotbar input, every guard’s start and end cells, collision, stun, damage and recovery at 60 fps. The last two takes give the primary guard one hit point. The guard in the wall take carries dried meat so the recording also checks how a dropped item appears over the corpse. Blood appears at impact. New drops become visible 0.13 seconds later as the guard falls.

All 616 targeted EditMode tests passed, including all 269 melee animation cases. The 23 new cases cover three weapon grips, eight bearings, throws of zero through three tiles, blocked movement, secondary impacts, lethal hits, fog, interruptions and rejected commands.

## Ten more active melee skills under review

[Watch all ten skills](Verification/WorldVisualPass/Melee/Abilities/Ten-Skills.mp4) at full speed and half speed. The first panel supplies the game audio. The replay is silent. The [uncropped recording](Verification/WorldVisualPass/Melee/Abilities/Ten-Skills-Gameplay.mp4) shows all 30 hotbar activations with the player, HUD, combat log and game audio at 60 fps.

| Start | Skill | What to watch |
| --- | --- | --- |
| 0:00.0 | [En Garde](Verification/WorldVisualPass/Melee/Abilities/EnGarde.mp4) | The sword rises in salute, then settles into guard as a glint runs to the point. |
| 0:04.4 | [Follow Through](Verification/WorldVisualPass/Melee/Abilities/FollowThrough.mp4) | A level cut stops in the guard. Only the east take kills and carries the player into the vacated tile. |
| 0:08.9 | [Disengage](Verification/WorldVisualPass/Melee/Abilities/Disengage.mp4) | The player springs back three tiles with the knife covering the retreat. |
| 0:13.3 | [Hook and Drag](Verification/WorldVisualPass/Melee/Abilities/HookAndDrag.mp4) | The axe hooks the shoulder and the player leans back on the pull. The skill applies Hooked. |
| 0:17.7 | [Rend Armor](Verification/WorldVisualPass/Melee/Abilities/RendArmor.mp4) | The long overhead windup ends in two bursts of armor chips. The guard loses armor without taking HP damage. |
| 0:22.2 | [Whirlwind](Verification/WorldVisualPass/Melee/Abilities/Whirlwind.mp4) | The player pivots through three guards. Each takes a separate impact as the axe passes. |
| 0:26.6 | [Berserk](Verification/WorldVisualPass/Melee/Abilities/Berserk.mp4) | The axe comes up from the chest in a two-footed stamp. Sparks rise behind the hood. |
| 0:31.0 | [Conk](Verification/WorldVisualPass/Melee/Abilities/Conk.mp4) | A short rising windup lands on the crown. Stars circle the helmet when the stun takes effect. |
| 0:35.5 | [Disarm](Verification/WorldVisualPass/Melee/Abilities/Disarm.mp4) | The upward blow sends the guard’s sword or hatchet spinning into a bounce at the drop tile. |
| 0:39.9 | [Charging Strike](Verification/WorldVisualPass/Melee/Abilities/ChargingStrike.mp4) | The player runs into reach, plants the front foot and drives the club up. Both damage receipts follow the impact. |

The first two panels face east and north. The third faces northeast for directed moves and west for the two stances. For Whirlwind the captions identify the three occupied cells. The east Follow Through uses a guard with one hit point. When the player steps onto the guard’s tile, the normal readout rule keeps the lethal number off the player. The combat log retains the hit.

`MeleeBeat.cs` sets the timing. `PeatWorksFigures.Melee.cs` supplies the body poses. `ToolFieldGuide.WeaponSkills.cs` places the hands and weapon, and `ToolFieldGuide.SkillEffects.cs` draws the contact effects. `AnimatedEntityRenderer.SkillMotion.cs` follows the move the game actually committed. For Whirlwind, the renderer schedules each visible guard by angle while the simulation resolves the attacks in its usual order.

To reproduce, follow the [pending review steps](#reproduce-the-pending-review) at 1920×1080 with [review_weapon_skills.py](../Tools/Live16x24/Combat/review_weapon_skills.py) in both Python commands and leave `options=()`. The capture helper resets the player to a clear section of the hall, lends equipment and binds each skill to slot 1. Each recorded action starts with the hotbar key. The checker verifies the command, input frames, equipped weapon, damage receipts, movement, recovery and audio before exporting.

All 246 melee animation tests passed, including 28 new cases for skill commands, reach in all eight directions and interruption. The broader run passed 1,042 of 1,044 tests. The tool-sleeve test failed at `SaltMeat` on both the original files and this revision. The runtime skipped one allocation check because its counter missed a known allocation.

## Backstab and Lunge under review

Watch [Backstab](Verification/WorldVisualPass/Melee/Abilities/Backstab.mp4) and [Lunge](Verification/WorldVisualPass/Melee/Abilities/Lunge.mp4) from the east, north and northeast at full speed and half speed. The [gameplay recording](Verification/WorldVisualPass/Melee/Abilities/Backstab-Lunge-Gameplay.mp4) shows the six hotbar casts with game audio, floating numbers and combat log.

Backstab raises the point behind the hood and drives it down over the shoulder at 0.326 seconds. In the east take, the dog beyond the guard enables the flank bonus. Watch for the second number and a twist at 0.496 while the blade is still buried. Only actual bonus damage triggers this beat. The knife pulls free starting at 0.607 and returns to guard by 0.947.

Lunge leads with the point and drops onto a bent knee. The longsword reaches two cells east and north. The claymore takes the nearer target one cell northeast. The pose follows the first contact selected by combat. The player stays on the original tile. Contact comes at 0.312 seconds and recovery ends at 0.882.

`ToolFieldGuide.BackstabLunge.cs` positions both grips and the weapon. `PeatWorksFigures.Melee.cs` supplies the body poses and `MeleeBeat.cs` sets the timing. To reproduce, use the [Shank and Flurry capture instructions](#shank-and-flurry-under-review) with `options=(--backstab-lunge)` for both `plan` and `encode`.

## Shank and Flurry under review

Watch [Shank](Verification/WorldVisualPass/Melee/Abilities/Shank.mp4) and [Flurry](Verification/WorldVisualPass/Melee/Abilities/Flurry.mp4) at full speed and half speed. Each clip shows a dagger facing east and north, then a glassblown stiletto facing northeast in the third panel. Full speed uses the east take's sound. The replay is silent. The [full gameplay recording](Verification/WorldVisualPass/Melee/Abilities/Gameplay.mp4) shows each hotbar activation, all damage numbers, and the combat log with the original game sound.

Shank drops low, drives upward, twists and pulls free. Contact comes at 0.275 seconds and recovery ends at 0.840. Flurry keeps the lead foot planted for a low jab, a high return and a deeper finish. Contacts come at 0.142, 0.359 and 0.620 seconds. Recovery ends at 0.418, 0.636 or 0.984 seconds for one, two or three rolls. These times use the presentation clock directly. Keep the ordinary weapon timings independent.

The skills pass the selected weapon and cell to `EntityVisualHooks.BeginMeleeSequence`. Each direct roll supplies its own outcome. `MeleeBeat.cs` sets the timing and response. `PeatWorksFigures.Melee.cs` contains the body poses and `ToolFieldGuide.ShortBlades.cs` positions the arms and weapon. `AnimatedEntityRenderer.MeleeSkills.cs` coordinates the receiver and audio. Match floating numbers and miss markers by strike ID so equal damage rolls appear separately.

To reproduce, follow the [pending review steps](#reproduce-the-pending-review) with [review_short_blades.py](../Tools/Live16x24/Combat/review_short_blades.py) in both Python commands and leave `options=()`. The six takes use `film` with a 2389×1186 game view at 60 Hz. Check the crop offsets in `encode` if the viewport changes. The recorder stages the selected skill in slot 1 between takes. Only the hotbar and direction keys fire during the recording. For additional checks, use seed 14 for a miss and set the rehearsal guard's health to 1 for a first-hit kill.

## Approved mace

Watch the [east and north comparison](Verification/WorldVisualPass/Melee/Mace/Mace-Comparison.mp4) at full speed and then at quarter speed. The revision is on the right. The [gameplay reel](Verification/WorldVisualPass/Melee/Mace/Mace-Directions.mp4) shows all eight directions and an eastward miss with game audio.

`ToolFieldGuide.Mace.cs` gives the mace and forged mace heads a low backswing and a rising hook. The flanges meet the ribs, or the nearer helmet on the row below. They follow the defender through compression and rebound without lodging. Steel checks the swing earlier. From the north-facing view the haft passes behind the hood and the flanges stay visible over the target. The cudgel, pipe and salt rake each have a separate path in `ToolFieldGuide.MeleeMotion.cs`.

On a mace hit, a faint one-pixel arc expands from the first contact point toward the defender and fades over six frames at 60 Hz. Keep the steel visible in front of the arc. Misses and hits with only the free hand should show no ripple.

For another recording use [mace-session.txt](../Tools/Live16x24/Combat/mace-session.txt) in the capture loop below. Each take has 90 frames at 60 Hz. On takes 4–18 the key goes down on frame 20, the swing cue starts on 31 and the mace lands on 36. The defender yields through 38, the head rebounds on 40 and the player returns to idle on 54. Check `meleeEdge` against the moving target and keep the grip 11 pixels from the striking face. Takes 20, 24 and 26 are clean misses east, north and west. On take 22 the mace misses but the fist lands. Expect the natural impact cue and an uninterrupted mace follow-through.

## Blood effects under review

Watch the [knife comparison](Verification/WorldVisualPass/Melee/Review/Knife-Blood.mp4) and [sword comparison](Verification/WorldVisualPass/Melee/Review/Sword-Blood.mp4) in real time and at quarter speed. The new effects are on the right. The [eight-direction view](Verification/WorldVisualPass/Melee/Review/Blade-Blood-Directions.mp4) shows the four knives, shortsword, longsword and cutlass at game speed.

`ToolFieldGuide.BladeBlood.cs` draws on the existing action plane. Knife pressure raises a bead under the guard. A short thread breaks as the point comes free and three drops follow it. A sword opens a narrow cut and casts four drops along the swing. The cut follows the body, while detached drops fall independently. Both use the target's blood color and leave a temporary stain on the withdrawing steel. Keep metal, bone, bloodless targets and misses free of these effects. The work plane clears on recovery or interruption. The death effects run separately.

## Persistent remains

The [aftermath reel](Verification/WorldVisualPass/Melee/Review/Aftermath.mp4) shows the new landing and hold for all seven parts. At 0:09 the player walks across the head and steps away. The earlier comparison below predates this change and still shows the old fade.

An adjacent attacker can knock a limb one square sideways. A blocked landing or a loss without a nearby attacker leaves the pickup on the victim's square. The flight shortens to meet that square. The existing severed item stores the last pose, including the victim's headgear. Picking it up removes the limb. Dropping it elsewhere restores its pose at the new location.

`AnimatedEntityRenderer.Remains.cs` draws settled parts and blood beneath the actors on visible tiles. Each pool belongs to its cell and floor. Repeated cuts enlarge it up to a fixed size. Knife and sword wounds leave smaller spatters. The marks are cosmetic and do not contribute liquid or hazards. `Zone.Bloodstains.cs` stores them in the existing world save properties. The pose and pool survive a zone change, save and reload.

The aftermath run passed 1,158 tests across combat, presentation, anatomy and save handling, with one allocation-counter skip. `RestingLimbAndPoolSurviveZoneReentryAndSessionSave` compares the actual pixels before and after reload. `RemainsShareThePickupCellAndLeaveThePoolWhenCollected` covers blocked throws, fog, pickup and dropping a limb elsewhere.

## Dismemberment under review

The [21-take comparison](Verification/WorldVisualPass/Melee/Review/Dismemberment.mp4) shows the three variations for each body part together. Each row plays once in real time with the first take's audio and again at half speed. The numbers match the columns in the reel.

| Start | Part | 1 | 2 | 3 |
| --- | --- | --- | --- | --- |
| 0:00.0 | Head | Cheek-first roll | Hanging tear | High tumble |
| 0:03.7 | Arm | Elbow snap | Slow tear | Cartwheel |
| 0:07.3 | Hand | Last grasp | Palm slide | Spinning twitch |
| 0:11.0 | Feet | Low bounce | Split tumble | Long skid |
| 0:14.7 | Tail | Whiplash | Tight curl | High flick |
| 0:18.3 | Wing | Folding glide | Pinwheel | Final flutter |
| 0:22.0 | Tendril | Lash | Airborne coil | Dragging spasm |

`Body.Dismember` reports a successful physical detachment before a mortal cut removes the defender. `AnimatedEntityRenderer.Dismemberment.cs` waits for visible melee contact, then lets each detached part finish moving independently. A side-on sword cut adjusts its height to the severed joint. The renderer cycles through three variations per part type without consuming combat random numbers. Multiple losses can overlap. Fog, zone changes and interrupted windups clear the corresponding effects.

`SeveredPartArt.cs` controls the catch, arc, spin, landing and blood pulses. The head keeps the victim's painted face and headgear where a readable silhouette is available. Other parts use articulated pixel shapes. `LimbSilhouette.cs` masks the missing regions on native sprites until regeneration. The masks approximate anatomy on the 16-pixel grid. A humanoid's Feet slot means both feet, while animals can lose an individual fore, middle or hind foot. An arm includes the attached hand. Abstract equipment slots never produce their own animation.

To reproduce, use [review_dismemberment.py](../Tools/Live16x24/Combat/review_dismemberment.py) for both commands in the pending review loop below with `options=()` and a fresh session. The recorder accepts `:health:part:laterality:sever` after the seed. It focuses the hit location and gives percentile rolls a favorable result during these takes. For the tendril it attaches the registered Tendril part to a ChoirTendril for rehearsal. The actual attack still checks damage, vetoes and detachment. These setup changes exist only in the disposable recorder. The encoder verifies the location and side in each severance event, the frame-20 input, 43 swing frames, 100 captured frames at 60 Hz and the audio.

## Approved knife and sword motion

See the approved [sword recovery](Verification/WorldVisualPass/Melee/Review/Sword-Guard.mp4) and [knife diagonals](Verification/WorldVisualPass/Melee/Review/Knife-Diagonals.mp4). Each comparison shows the earlier version on the left and the approved motion on the right, first in real time and then at quarter speed. The other pending groups are on hold.

The [51-second full-speed reel](Verification/WorldVisualPass/Melee/Review/Full-Speed.mp4) covers all groups. Swords start at 0:00, knives at 0:16.5, heavy weapons at 0:22.5, the glaive, clubs and fists at 0:34.5 and variants at 0:42.

The paired capture plan covers 37 concrete melee weapons and bare hands. Of these, 19 have approved motion. Heavy weapons, the glaive, clubs, fists and dagger and spear variants still await review. The paired reels show actual east and north attacks at 60 Hz with the east game mix, then a silent half-speed replay. These reels predate the new blood effects.

| Reel | Review notes |
| --- | --- |
| [One-handed swords](Verification/WorldVisualPass/Melee/Review/Swords.mp4) | ShortSword rises out of a crouch, LongSword falls from the rear shoulder and FrozenCutlassPerch rolls over its curved edge. The reel includes the other long blades and the default forged sword. |
| [Earlier sword recoil comparison](Verification/WorldVisualPass/Melee/Review/Sword-Recoil.mp4) | This comparison predates the level withdrawal. The ribs give once and the shoulders follow. On a northward strike the legs and hips stay put while the torso bends. Check both views at full and quarter speed. |
| [Knives](Verification/WorldVisualPass/Melee/Review/Knives.mp4) | EchoKnife, ChoirSpine, GlassblownStiletto and TemporalShard pull farther back and sink to the guard on flesh. Steel glances. Bone admits only part of the point. |
| [Heavy weapons](Verification/WorldVisualPass/Melee/Review/Heavy.mp4) | The greatsword and claymore pull through low. The battleaxe and breacher wrench up. The hammers and mauls drive the knees down and rebound. ThunderHammer uses one hand. |
| [Glaive, clubs and fists](Verification/WorldVisualPass/Melee/Review/Reach.mp4) | A two-handed sweep, a falling cudgel, a rising pipe, a dragging rake and a rear cross. |
| [Dagger and spear variants](Verification/WorldVisualPass/Melee/Review/Variants.mp4) | The loaners retain their base weapon moves. Acid and venom trail the withdrawing point. Embers rise and ice splinters across the struck row. |
| [Eight directions](Verification/WorldVisualPass/Melee/Review/Directions.mp4) | 18 representative loadouts, each shown simultaneously against eight adjacent guards. East supplies the audio. |

On diagonal attacks the four knives draw outside the rear shoulder. An extra 2.5 pixels of projected blade stay visible against the floor before contact. Include those pixels in the insertion depth so the steel still disappears and the hand stops two pixels outside the wound. Keep the cardinal poses and approved dagger separate.

The knife playback rate is 70% of its previous rate, on top of the common melee playback rate. Its full stroke is 0.300 / 0.70 / 0.70 seconds. First contact is at 0.395 of the stroke. The last part of the thrust starts at 69% of the time to contact, or 65% for ChoirSpine. The plunge advances at 80% of that phase rate, so it takes 1.25 times as long. `MeleeImpact` controls depth and the moving entry. `StampMeleeHead` clips both the steel and outline as they cross that entry.

`ToolFieldGuide.Sword.cs` handles the one-handed cuts. The descending cut stops horizontally in the side view. On other rows the point follows the line to the defender. Pull back along that line and lift into guard. Key 9 keeps the elbow below the folding wrist. The shortsword retains its rising finish. On flesh, stop the edge 0.046 of a stroke after contact and hold for 0.077 before applying wrist pressure. Play the material hit at contact and the matched release at the start of the pull-through. Misses keep moving. The defender uses `MeleeImpact.Shift` at the wound and `SwordShoulders` above it. Keep the attacker's pull distinct from the defender's single recoil. The approved weapons use their original reactions.

## What the player should see

The attacker loads the legs, turns the torso, moves the shoulder, then leads with the hand or the haft. Give the head and off-hand their own timing. At contact the defender yields under the blow. Keep the edge in the same wound while tension builds. Free it with a visible pull, then regain balance. A pitch applied to the whole sprite loses the change of silhouette. Inspect the apex of the lift, one frame before impact, the seated pose, first pull, clearance and recovery. For a defender exactly one cell north, show the back of the attacker. Check that the hood, hands, weapon and target overlap in the right order. A westward stroke mirrors the actor around the feet. The scenery stays in place.

## Where to edit

Paths below are relative to [the renderer](../Assets/Scripts/Presentation/Rendering). Search by symbol as partial classes move.

| Responsibility | Files and invariants |
| --- | --- |
| Resolve the actual weapon | `AnimatedEntityRenderer.Melee.cs` resolves the primary melee item when a visible player attacks. `ToolFieldGuide.Melee.cs` maps blueprints, forged variants and bare hands to motion, geometry, element, length, color and contact. Change a single geometry when tuning a single weapon. AxeChop also includes the battleaxe and cleaver. |
| Pose and body | `ToolFieldGuide.MeleeMotion.cs`, `MeleeNorth.cs`, `MeleeSteel.cs` under the same prefix own limb paths, rear poses, grip and weapon pixels. `PeatWorksFigures.Melee.cs` and `PeatWorksFigures.Hatchet.cs` cache the corresponding opening and peat body frames. Reuse the live actor, its shadow, and the two work planes. Reset offsets, sorting, tint and facing on interruption. |
| Specific strokes | `ToolFieldGuide.Hatchet.cs` and `ToolFieldGuide.Overhead.cs` handle chops, heavy cleaves and hammer smashes. `DaggerFrame` leads with a short point. `SpearFrame` keeps both hands on a common shaft and slides the rear hand forward. Check blade arcs, polearm sweeps, blunt swings and unarmed strikes separately when editing shared artwork. |
| Target | `MeleeTargetBody.Prepare` samples the actual sprite and finds an entry pixel. `LocateMeleeEntry` converts it back to guide coordinates. Use `Covers` to hide buried steel. `BendMeleeReceiver` handles an actor view and `EnvironmentSpriteRenderer.Melee.cs` handles a tile. The latter holds the struck sprite through lethal removal. Keep the foot shadow attached and lamp glow stationary. Release the held tile on clear, new occupant, lost visibility or interruption. |
| Feedback | `MeleeImpact.cs` shares landmarks, depth, compression, tug, flash and recoil between the participants. `WorldAudioEventRouter`, `WorldAudioRuntime` and `WorldAudioPlayer` queue and play the actual combat receipt. `ZoneRenderer` binds contact and miss predicates to `AsciiFxRenderer`. `DamageFlashPart`, `AsciiFxBus` and `DeathSplatterFx` preserve the victim and original cell, even for particles landing elsewhere. Delay just the matching feedback. Never delay damage, rolls, inventory effects or turns. |

## Timing contract

`MeleePlaybackRate` is 0.70. The authored duration already includes the overhead extension of 0.16 seconds and is divided by that rate once. `Contact` is a fraction of the authored stroke. `AdvanceViews` passes `SwingDelta` to both the attacking view and `AdvanceMeleeContact`. A frame spanning contact gets accelerated only for the fraction before contact. The receiver, walkers and other weapons keep independent clocks. `MeleeImpact.Elapsed` continues through a lodged hold while `Progress` holds the pose at the brace key. Use the former for free particles and the latter for the hands, blade and victim.

For the hatchet, duration D = 0.600 / 0.70, contact C = 0.45, windup rate R = 3. Actual time to first contact is D × C / R = 0.12857 s. Fully seated comes 0.055 × D later. The seat-to-wrench interval is 1.2 × the actual windup, or 0.15429 s. The existing animation already contributes (0.14 − 0.055) × D to that interval. `HoldExtension` adds only the difference, 0.095 × D. `OnDamage` extends the attack state only for a qualifying hit. Misses and steel have no extra hold. Keep the original extraction and recovery tempo. If the hold is ever shortened below the built-in interval, re-author the seat and wrench keys first.

The nine motion families use different contact fractions. Dagger contact is 0.115 / 0.350, other quick jabs 0.395, blade arc 0.445, heavy cleave 0.515, axe chop 0.50 except hatchet, spear thrust 0.425, polearm sweep 0.485, blunt swing 0.465, hammer smash 0.535 and unarmed strike 0.405. Keep the two 4.5-pixel arm segments bent. Move the stance or rotate the grip to achieve reach. Do not lengthen the forearm to compensate for north or diagonal placement. Verify both palms and shoulder continuity across frames.

## Reproduce the accepted gameplay

Use an idle disposable clone, the graphical Unity 6000.3.4f1 editor and a 1920×1080 game view. The recorder uses seed 64, an isolated save, virtual keyboard input and the actual game scene. It exits the private editor. Use the [clone setup](TOOL-ANIMATION-HANDOFF.md#5-record-real-input-in-a-disposable-unity-project) through `coo_sync "$live"` only. Then run the following from the repository root in Bash. Keep just one `CellWalkCapture.cs` in the clone.

```bash
combat="$PWD/Tools/Live16x24/Combat"
queue="$PWD/Tools/Live16x24/ToolActions/capture.py"
cp "$combat/CellWalkCapture.cs.template" "$live/Assets/Editor/CellWalkCapture.cs"
log="$COO_RESULTS/$name.log"
"$COO_UNITY" -projectPath "$live" -executeMethod CavesOfOoo.Editor.CellWalkCapture.Launch -logFile "$log" &
pid=$!
```

Wait for the first `[Walk] Ready` line. Check for compilation errors if it never arrives. Use a fresh session with no previous commands. The input file prepares a Sodden Passage Guard east and then north of the player. It stages equipment, location and RNG between takes. Arrow-key attacks inside the recordings use normal game input. A seed, map or AI change can invalidate the setup. Read the setup, attack and damage log before trusting a clip.

```bash
session="$live/$(awk '/^\[Walk\] Ready /{p=$3} END{print p}' "$log")"
test -f "$session/scene.txt" || exit 1
while IFS= read -r cmd; do
  python3 "$queue" send "$session" "$cmd" || exit 1
done < "$combat/hatchet-session.txt"
wait "$pid" || exit 1
python3 "$combat/check_hatchet.py" "$session"
python3 "$combat/encode_hatchet.py" "$session" "$COO_RESULTS/$name-media"
```

The [check](../Tools/Live16x24/Combat/check_hatchet.py) expects 150 frames per take at 60 Hz, the arrow on frame 27, strike 35, full seat 38, first pull 47, clear 53 and idle 68. It checks the edge coordinates, grip clock, stationary stance and sound cues on takes 4 and 6. The [encoder](../Tools/Live16x24/Combat/encode_hatchet.py) needs FFmpeg with drawtext, libx264, a 48 kHz stereo capture and Verdana Bold at the macOS path in the script. It flips the raw readback vertically, keeps the original timing, writes a split-screen preview and a separate full gameplay video with both audio takes. Captions use the approved frame numbers. For a new timing, first inspect `keys.tsv`, `swing.tsv`, `time.tsv`, `trace.tsv` and the pictures, then change the baseline and captions together. Archive the session outside the clone before cleanup.

To capture another weapon, edit a copy of the command list. The prep token takes the blueprint, defender, relative X, relative Y and combat seed separated by `:`. Use `Unarmed` for fists. Use the matching arrow and verify visibility, equipped weapon, living target and damage. Profile the other direction and a miss too. The current trace reads the overhead depth and edge fields. For thrusts log `thrustDepth` and both hands, and change the expected audio and landmarks. Keep staging out of the recorded input.

## Reproduce the pending review

Use [review_melee.py](../Tools/Live16x24/Combat/review_melee.py) in place of the hatchet command list and encoding steps. Start a fresh capture as above for each plan. Use `options=()` for the paired clips or `options=(--compass)` for the eight-direction reel. To produce the full-speed reel from the paired session, add `--overview` to the encode command. The scripts expect Bash, Python 3 and the FFmpeg setup above.

```bash
session="$live/$(awk '/^\[Walk\] Ready /{p=$3} END{print p}' "$log")"
test -f "$session/scene.txt" || exit 1
options=()
python3 "$combat/review_melee.py" plan "${options[@]}" > "$COO_RESULTS/$name-plan.txt" || exit 1
while IFS= read -r cmd; do
  python3 "$queue" send "$session" "$cmd" || exit 1
done < "$COO_RESULTS/$name-plan.txt"
wait "$pid" || exit 1
python3 "$combat/review_melee.py" encode "$session" "$log" "$COO_RESULTS/$name-media" "${options[@]}"
```

The optional sixth prep field sets the rehearsal guard's health to 80 so a lethal result does not hide the recovery. The recorder removes the equipment it loaned for the preceding take. `closeup` saves a 480×520 area from the 1920×1080 game view. The encoder checks the visible guard, attack and damage receipt, key on frame 20, 90 frames at 60 Hz, active weapon, recovery and captured audio. The paired plan has 76 takes and the compass plan has 144. Check misses separately with seed 14, including attacks where only the off-hand lands.

## Verification before handoff

Run in the idle clone after the recorder exits. Keep the XML and log outside the clone.

```bash
"$COO_UNITY" -batchmode -projectPath "$live" -runTests -testPlatform EditMode \
  -testFilter 'CavesOfOoo.Tests.(Presentation.Rendering.)?(MeleeWeaponSwingAnimationTests|FlatPixelActorMotionTests|AsciiFxRendererTests|CombatDamageIntegrationTests|GroupedDamageReadoutTests|WorldAudioCombatTests|WorldAudioPlayerTests|WorldAudioEventTests)' \
  -testResults "$COO_RESULTS/$name.xml" -logFile "$COO_RESULTS/$name-tests.log"
```

Check all weapon mappings and authored durations, clean misses, metal, flesh, bloodless and lethal targets, a defender moving mid-hold, a player taking damage, input interruption and repeated attacks. Check the north hood silhouette and off-hand with the game moving at full speed. The allocation-counter test may self-skip when its calibration cannot see a known allocation. Report that separately. The expanded run covering melee, anatomy, actors, effects, wildlife and audio passed 1,095 tests. The allocation check skipped. One wildlife test failed before rendering because the seed-64 zone `Overworld.0.0.0` contained no Rotling. The failure reproduced with the wildlife rendering change removed. All 35 new blood and dismemberment cases passed. It covered hits and misses for all 38 loadouts in eight directions, including the sword recoil and knife depth checks. `BladeBloodFollowsTheHitAndClearsOnRecovery` checks the timing, color and cleanup of blood against five hit and miss conditions. The combat audio sources and regeneration scripts are in [Tools/Audio](../Tools/Audio). The field-guide tool clock and the [non-combat handoff](TOOL-ANIMATION-HANDOFF.md) are independent of this attack clock.
