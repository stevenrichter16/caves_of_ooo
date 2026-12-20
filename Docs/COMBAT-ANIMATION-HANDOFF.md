# Combat animation handoff for live 16×24 play

**Approved and final for all eight adjacent directions** — hatchet, dagger and spear. The player approved the dagger and two-handed spear thrusts along with the 3× hatchet windup and its 1.2× seated pause. Preserve these as the reference when iterating on the other styles. Keep the geometry, timing, grip, reaction and audio together. The other weapons still have their own motion profiles.

The [eight-direction gameplay reel](Verification/WorldVisualPass/Melee/Eight-Directions.mp4) lines up each attack on frame 20. Read left to right for hatchet, dagger and spear. The reel is silent so the three contacts do not play over each other. Use the individual clips below for sound. To reproduce, use the capture instructions below with `directions-session.txt` in a fresh session, then run `python3 "$combat/encode_directions.py" "$session" "$COO_RESULTS/$name-media"` in place of the two hatchet scripts. Each 90-frame take uses a keyboard direction. Check the 24 damage events in the editor log. `ApprovedWeaponsMeetAndReleaseTheTargetInEveryDirection` exercises all 24 cases in the live renderer with independent checks on impact, grip, depth, facing and recovery.

Start with the [approved hatchet](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-3x.mp4) and [uncropped gameplay with audio](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-3x-Gameplay.mp4). The [timing comparison](Verification/WorldVisualPass/Melee/Overhead/Hatchet-Windup-2x-vs-3x.mp4) has the accepted version on the right. Preserve its windup, hold and recovery when tuning other weapons. The [side](Verification/WorldVisualPass/Melee/Overhead/All-Side.mp4) and [north](Verification/WorldVisualPass/Melee/Overhead/All-North.mp4) reels show the earlier nine-style pass and **predate the final hatchet timing**. See the [dagger study](Verification/WorldVisualPass/Melee/Dagger/Dagger-Both.mp4), [material reactions](Verification/WorldVisualPass/Melee/Dagger/Dagger-Materials.mp4), [side spear](Verification/WorldVisualPass/Melee/Thrust/Spear-Side.mp4) and [north spear](Verification/WorldVisualPass/Melee/Thrust/Spear-North.mp4) for how the point, grip, target and sound agree.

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

## Verification before handoff

Run in the idle clone after the recorder exits. Keep the XML and log outside the clone.

```bash
"$COO_UNITY" -batchmode -projectPath "$live" -runTests -testPlatform EditMode \
  -testFilter 'CavesOfOoo.Tests.(Presentation.Rendering.)?(MeleeWeaponSwingAnimationTests|FlatPixelActorMotionTests|AsciiFxRendererTests|CombatDamageIntegrationTests|GroupedDamageReadoutTests|WorldAudioCombatTests|WorldAudioPlayerTests|WorldAudioEventTests)' \
  -testResults "$COO_RESULTS/$name.xml" -logFile "$COO_RESULTS/$name-tests.log"
```

Check all weapon mappings and authored durations, clean misses, metal, flesh, bloodless and lethal targets, a defender moving mid-hold, a player taking damage, input interruption and repeated attacks. Check the north hood silhouette and off-hand with the game moving at full speed. The allocation-counter test may self-skip when its calibration cannot see a known allocation. Report that separately. The last hatchet run passed 615 tests with that single skip. The combat audio sources and regeneration scripts are in [Tools/Audio](../Tools/Audio). The field-guide tool clock and the [non-combat handoff](TOOL-ANIMATION-HANDOFF.md) are independent of this attack clock.
