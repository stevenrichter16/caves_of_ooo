# Tool animations in live 16×24 gameplay

This handoff follows one action from the six-second field-guide lesson to a verified gameplay recording. Use the code on the current working tree. A fresh checkout of an earlier commit can be missing partial classes, their Unity metadata, and the recordings. Check `git status --short` before moving between machines. Keep other work in progress intact.

**Start here.** [The side-by-side sleeve comparison](Verification/WorldVisualPass/ToolActions/Sleeves/Tool-Arms.mp4) shows ten work poses before and after the arm redesign. [The full gameplay reel](Verification/WorldVisualPass/ToolActions/Sleeves/Ten-Tools.mp4) includes the interaction or pack menu and the results. Earlier recordings below show the original arms.

[The five liquid actions](Verification/WorldVisualPass/ToolActions/Flow/Five-Tools-2x.mp4) show the approved pace and level of integration. Follow [the liquid flask](Verification/WorldVisualPass/ToolActions/Flow/Liquid-Flask.mp4) for a one-cell action, [the pump](Verification/WorldVisualPass/ToolActions/Flow/Hand-Pump.mp4) for a route and [the cup](Verification/WorldVisualPass/ToolActions/Flow/Greybladder-Cup.mp4) for a submenu followed by a persistent result. The [capture kit](../Tools/Live16x24/ToolActions/) preserves the recorder and instructions for running it outside the open project.

## The visual contract

The player must be able to perform the action with ordinary controls. Start the shot before the menu opens. Let the viewer see the direction, selected row, cost or quantity and final confirmation. Hold through recovery and the resulting state. A late arrival at a station, a rejected row or a canceled menu should never play the success pose.

Use the actor and world drawn by `WorldPresentationMode.Flat16x24` in a generated chunk. Keep lighting, overhangs, terrain, nearby characters, equipment, shadows, the message log and the player's actual facing. A tool in a hand, loose material, a short liquid stream, impact fragments and ripples can be transient. The station, harvested object, newly installed kit and lasting wet patch belong to the world. When another entity steps onto that tile, or when the camera returns, the world must still give the right answer.

The clips use **2×** for work and **1.5×** for movement. Each operation advances the normal game rules immediately. Presentation does not insert a turn, wait for an animation event, change the player's cell or hold an inventory transaction open. Movement and incoming damage can interrupt a pose. Record again from a safe position if an interruption obscures it.

## 1. Establish the lesson and the real action

1. Read `Assets/Scripts/Presentation/Rendering/ToolFieldGuide.Lessons.cs` in order and compare it with the completed examples below. Identify the prerequisite, implement, source, contact surface, amount and result. Two lessons can illustrate the same command. Check the actual work provider selected by the game before deciding how many distinct interactions to build.
2. Inspect the tool in `Assets/Resources/Content/Blueprints/Objects.json`, including inherited parts. Check `Assets/Resources/Content/Data/MaterialProcesses.json` for the recipe ID, work kind, ingredients, result and counts. Search the gameplay tests for a real successful setup, a rejection and a rollback. A display string alone cannot identify the command.
3. Find the row producer for both the world menu and the pack, the receipt or transaction that pays for it, and the success publisher. Trace the chosen entity through to its cell **before** removal. Use the selected contact edge for a multi-cell source. Preserve separate coordinates for a source, a mounted fixture and a discharge tile when they differ.
4. Run the existing guide to inspect the motion. In Unity use **Caves Of Ooo → Scenes → Open Tool Field Guide**, then **Record Tool Field Guide** for the complete reference volume. The scene is `Assets/Scenes/Studies/ToolFieldGuide.unity`. `Assets/Editor/FellingCapture.cs` writes `Library/ToolFieldGuide/<timestamp>/guide.tsv`, rendered frames and the mix. The guide uses a point-filtered 192×108 image, 30 frames per second and six seconds per chapter. Its companion spell volume uses **Record Spell Field Guide**. For the guide only, run the existing encoder from the repo root.

```sh
python3 Tools/Live16x24/encode_field_guide.py "$TAKE" Docs/Verification/WorldVisualPass/ToolFieldGuide --volume Tools
python3 Tools/Live16x24/verify_field_guide.py
```

To study the source, start in `ToolFieldGuide.Gathering.cs` and follow the selected tool into the corresponding partial class. Inspect `ToolFieldGuide.Sound.cs` for cues. Separate the held implement, the arm and body motion, the contact effect, and the end product from the guide's illustrative scenery and captions. Share drawing routines in `ToolFieldGuide.WorkArt`. Adapt guide coordinates into a pose relative to the live target. Never copy the guide framebuffer into a world cell.

## 2. Publish only paid work

All rendering paths below are relative to `Assets/Scripts/Presentation/Rendering/`. The event surface in `EntityVisualHooks.cs` is in the core namespace so gameplay can publish a resolved action without depending on Unity objects.

| Live example | Where gameplay resolves the action | What to preserve |
| --- | --- | --- |
| Cast net | `Gameplay/Items/CastNetPart.cs` | Actual fishable edge and contact with water |
| Hatchet, hoe, scraper, waterskin | `HarvestablePart`, the till action, `ScraperPart`, `WaterVesselService` | Pre-work tree, exposed soil, visible deposit or waterline |
| Dagger, short sword, hand sieve, public seed frame | `Gameplay/Preparation/MaterialProcessService.cs` | Resolved blade, carried tool versus public fixture, actual product |
| Settling tray, camp and woven fish traps | `Gameplay/Installations/HeldFixtureActions.cs`, `SettlingTrayPart`, `FishTrapPart` | Installed owner, occupied or ready state, collection contact |
| Drawgourd, raingourd and sunbladder | `WaterVesselService.cs` | Which vessel was used and whether this is a fill or drink |
| Liquid, clay and tonic flasks, greybladder cup | `LiquidVesselPart.cs`, `LiquidVesselService.cs` | Exact source edge or destination, live liquid ID and positive residual |
| Hand pump | `DirectLiquidPumpPart.cs` | Actual intake and outlet, including the last stroke that exhausts a source |

Use `rg -n 'EmitTool|EmitPump' Assets/Scripts/Gameplay` to find the current publishers. Add a `ToolGesture` value and map it to the correct field-guide tool in `AnimatedEntityRenderer.Tools.cs`. A typical one-cell publisher looks like this inside the service, after validation and staging.

```csharp
var site = zone.GetEntityCell(plan.Station);
tx.AfterCommit(() => EntityVisualHooks.EmitTool(actor, zone, site, action, material));
```

Use the operation's established success callback when it already has one. A receipt's publish method runs after payment. Registering both paths would play twice. Keep the target and material as locals captured from the validated plan. Do not choose the nearest object again on the render thread. For a carried process the worksite can be the actor cell. For an anvil it is the station cell even when the clicked item was the blank in inventory.

**Worked example.** The world menu names a brine pool's west edge. `WorldToolCell` travels through `LiquidVesselPart` to `LiquidVesselService.TryAct`. `VisibleFillContacts` and `FillEdge` keep the menu and command aligned. The pool draw validates and debits the stock, credits the flask, then publishes `FillFlask` with that cell and `brine`. The renderer can still locate the hand if the last draw removed the source. The flask capacity and actual stock determine the units. No animation code grants items, changes volume or writes an extra log message.

## 3. Bind the existing player to the target

- `AnimatedEntityRenderer.cs` subscribes and unsubscribes the hooks. Match both lifecycle operations and clear any new callback in the shared reset path. Validate player identity, current zone, reach, floor, explored and visible cells. Reject a stale actor, a different zone or a hidden endpoint. Recheck all anchors during the pose.
- `StartWork` resolves the current flat entity view, ends a previous gesture, anchors the body at the committed cell and reuses the two sprite planes **Tool worksite** and **Tool action**. Use the body's material and render layer. The back plane sorts one order behind the actor, the front plane two above. Keep the original body, foot shadow and world camera. `EndWork` releases the temporary terrain hold, disables the planes and restores facing. `DisposeWork` releases owned sheets and renderers.
- A pack command can commit while the fullscreen canvas owns the view. `_packWork` keeps the actor, original cell, target, gesture and route for that frame. `AnimatedEntityRenderer.FlatPixel.cs` calls `ResumePackWork` after world presentation returns. Confirm the actor still occupies the original cell. Do not replay a stale command several frames later.
- The guide's local foot pivot is **(76, 44)**. Compute the target delta with `CellAnchor` for both actor and target. When the zone has an upper layout, account for `ArchwayArt.FootHeight` on the destination. Convert at 16 pixels per world unit and round at the drawing boundary. A column is 16 pixels and a row is 24. Map coordinates increase downward and the local sheet increases upward. Let the anchor conversion handle the sign.
- Mirror the two work planes and the player's pose together. Keep the terrain orientation unchanged. For a horizontal facing sign (f = ±1), use `localX = 76 + f * (round(delta.x * 16) + offset.x)`, `localY = 44 + round(delta.y * 16) + offset.y`. Obtain each endpoint independently. For vertical work keep a stable facing and use `ReachFixture` to move the drawn feet closer without moving the logical actor. Check the underfoot adjustment separately.
- `EnvironmentSpriteRenderer.Tools.cs` supplies `ContactPoint`. For a regular rim use the same height constant as the painter. For an irregular readable sprite, `ObjectContact` finds an occupied pixel near the ink centroid. A hammer needs the top working surface and a vent needs its mouth. Check the submitted sprite, since the center of a tile can be empty. Use a semantic fallback for packed or unreadable textures.

## 4. Animate contact, follow-through and recovery

`ToolFieldGuide.Contact.cs` dispatches `WorldFrame`. It clears the two reusable sheets, selects the operation, then flushes the new pixels. `Reach` determines the lean, crouch, feet and shoulder. `Grip` solves the arm from the current handle. The body renderer draws the sleeve and the foreground sheet draws the fingers. `Stroke`, `Rotate`, `Bump`, `S`, `Burst` and `Ripple` provide the small primitives. Use the hand and tool from the same transformation. Rotate a flask about its lip. For a hammer, solve from the face at impact back along the handle to the grip. Let particles leave the contact point. Avoid drawing an extra player or duplicating the station.

| Timing | Value | How to use it |
| --- | --- | --- |
| Work clock | `t = 0.70 + seconds * 2.0 * 2.6` | Trim the guide's lead and hold. Finish at 4.98, about 0.823 real seconds or 49–50 frames at 60 Hz. |
| First and second axe impacts | 2.08 and 3.28 | Around frames 16 and 30 after confirmation. Recoil, then show the committed result. |
| Stream reaches ground | `FlowContact = 2.14` | Around frame 17. The leading edge travels before the pool appears. |
| Fixture lands | `FixtureContact = 2.42` | Around frame 20. Return the translated fixture to its exact tile transform. |
| Body release | 4.98 | Ensure a short stable result hold in the recording after work stops. |

For a timestamp in guide units, estimate the frame with `round((t - 0.70) * 60 / 5.2)`. Inspect adjacent frames because the first tick and paint can differ by one frame. Play one-shot cues in `PlayWorkCues` by crossing the threshold between the previous and current times. Respect existing gameplay audio, including water-fill and work receipts. Never accelerate the output video to set the in-game speed.

### Drawing a working arm

Use `PeatWorksFigures.Work.cs` and `ToolFieldGuide.WorkPose.cs` together. Both the live renderer and the guide own one reusable, point-filtered work sprite. Its 32×32 texture has a (16, 2) pixel foot pivot and the same scale as the 16×24 traveler. The extra space lets a raised elbow extend past the cell. Choose the detailed traveler from the current asset in the same way as melee. The opening traveler has a smaller hood, a lighter sleeve and no dark outline.

1. Start each picture with `BeginPose`. Place the implement using the contact surface, then provide its grip and optional support point. `RollShoulder` draws the socket back within the coat as the hand comes in. `WorkGrip` takes a step for the remaining distance. `WorkBend` solves the bend with two five-pixel segments. Keep the square root bounded when the vertical displacement alone exceeds the arm's reach.
2. `SleeveAt` stores joints relative to the soles. `WorkBody.Paint` draws the supporting sleeve, coat, hood and leading sleeve in order. The knees and hem fold under the belt while the face stays at native size. Only the bedroll turns the whole figure. Do not put the stock attack pose under a working arm, since it has its own extended hand.
3. Draw `Fingers` after the handle. The cuff and thumb turn with the forearm. A bare placement may leave just a few opaque pixels on the front sheet. Check the elbow and wrist on the body texture, then the grip on the foreground. For pumps, the socket occupies the lower part of the barrel. Test both banks and make sure the feet stay down while the piston travels.
4. Run `EveryToolUsesTheTravelersSleevesOnBothSidesOfTheGrip`, `MountedPumpCompressesWithoutLiftingTheTraveler` and `ToolUseReusesOneBodyAndRestoresItAtRest` in Edit Mode. The first checks the 49 action frames of each gesture and material variant against the guide roster. The smith's anvil and warhammer share one live stroke. Check the dedicated still, wick and field-tool tests as well.

### Keeping the object and the moment of contact aligned

1. **The target changes or disappears.** The gameplay transaction may already have removed a tree or emptied a tray. Capture the last submitted ground, foreground, decoration and tints in `WorkContact`. Repaint them only for the same visible cell until the strike, then call `RevealWorkResult` to dirty that cell. The renderer reads the new world state. Avoid restoring a deleted entity to the zone.
2. **The player places a kit.** Use the new installed owner. `InitialFixtureOffset` gives its first in-hand offset. `LowerFixture` translates only that owner's overlay tile. Reapply the offset on a repaint. At contact clear the transform, including on interruption. Keep the ground and any decoration fixed.
3. **Liquid flows.** `ToolFieldGuide.Flow.cs` builds the bottle, stream, hoses and handle from the actual endpoints. `ZoneRenderer.Spills.cs` distinguishes transient film from stocked poured liquid. `PouredAt` must also find the pool under a visible actor. Keep the old patch until contact if topping it up. The cached small or deep patch comes from remaining volume. Do not suppress a competing hazard or a missing-art fallback. A spray pool in the gorge can qualify for two renderers.
4. **A material becomes a product.** Move the input from the hand to the work surface, compress or shape it at impact, then lift the new item toward the pack. Only the inventory transaction creates the real product. Watch for an object that remains on the station after the player has packed it.

### Movement remains independent

`CellStride.cs` uses presentation offsets from a committed destination. Isolated human steps take about 120 ms and small-animal bounds about 160 ms at the selected 1.5× speed. The code ramps launch velocity, carries compatible motion between steps, eases braking, then settles the pose over 72 ms. The small-fauna list is explicit. Changing the general creature tag would also affect humanoids. Exercise tap, hold, turn, collision and forced movement when touching this code. Work poses use the same live body and cannot leave a residual stride or extra shadow.

## 5. Record real input in a disposable Unity project

The gameplay recorder is a template in [Tools/Live16x24/ToolActions](../Tools/Live16x24/ToolActions). It exits the editor on completion. Install it only in a disposable copy. The project already provides `NativeSaveIsolation` and a clone-verification environment. The commands below use the project's macOS paths, Unity 6000.3.4f1, Python 3 and FFmpeg with libx264 and drawtext. Use a fresh name and an idle source clone. `coo_sync` mirrors the working tree with deletion inside its destination, so verify the destination before running it. Never sync into the main project or a running editor. The recorder must be copied **after** the sync.

```bash
source Tools/CloneVerification/env.sh
kit="$PWD/Tools/Live16x24/ToolActions"
name="tool-replay-$(date +%s)"
bash Tools/CloneVerification/new_clone.sh "$name" clone3
live=$(coo_need_clone "$name") || exit 1
coo_sync "$live"
cp "$kit/CellWalkCapture.cs.template" "$live/Assets/Editor/CellWalkCapture.cs"
log="$COO_RESULTS/$name.log"
"$COO_UNITY" -projectPath "$live" -executeMethod CavesOfOoo.Editor.CellWalkCapture.Launch -logFile "$log" &
```

Use the graphical editor. The recorder boots `Assets/Scenes/Main/SampleScene.unity`, sets seed 64 and the flat presentation inside the audit save, starts a new game, attaches a virtual keyboard and waits for commands. Wait for `[Walk] Ready Library/WalkCapture/<token> in ...` in the log. Check `screen.png` is 1920×1080 before using the supplied crops. A compilation error or a modal dialog can prevent the ready line. Check the log before waiting. The drive loop times out after 2300 real seconds.

```bash
session="$live/$(awk '/^\[Walk\] Ready /{path=$3} END{print path}' "$log")"
test -f "$session/scene.txt" || exit 1
python3 "$kit/capture.py" send "$session" "approach Overworld.9.9.0 54 3"
python3 "$kit/capture.py" send "$session" "PageUp/2 None/8 PageUp/2 None/10 PrepGlass/18 PrepRows/14"
```

Read the next ready line, `scene.txt`, `objects.tsv`, `screen.png` and the most recent `[Work]` rows. The reference position is east of a 90-unit brine pool at (53,3). The expected rows in order are examine, skim, fill. The two Page Ups set the zoom once per new session. The first operation chooses an arrival cell in an already generated zone. The second prepares the test inventory between takes. These steps shorten the recording setup. They are not evidence that the player earned an item or walked there. When a map changes, send `chart Overworld.9.9.0` and inspect the replaced layout and object files before the next command. Use another zone as a waypoint when repositioning within one zone.

```bash
python3 "$kit/capture.py" film "$session" Liquid-Flask
python3 "$kit/capture.py" send "$session" "PrepRows/12"
```

In a fresh session with only these four commands, the film is `take-3`. Each `run-N.txt` increments the command index, even a map query or a failed arrival. The sender prints the expected take number. The film holds 49 frames, presses C, Left, Down twice and Enter. The first frame of confirmation is 209. Expect exactly one `[Work] committed FillFlask brine ... at 53,3 frame 209`, then a full 12/12 flask and 78 left in the source. A successful encoder run cannot establish that the game accepted the action. Verify the log and end state before keeping the clip.

```bash
python3 "$kit/capture.py" encode "$session/take-3" Liquid-Flask --out "$COO_RESULTS/$name-media"
python3 "$kit/capture.py" send "$session" quit
```

The recorder restores the previous input settings, keyboard, background mode, capture delta, scene and seed, then finishes save isolation. Wait for this private process to exit before reusing or removing the copy. Leave the developer's running editor alone. The raw frames live under the disposable copy. Keep the exported media outside it.

### Build another take

- `send` writes one command atomically. A plain input sequence runs without recording. Use a probe like `C/2 None/12 LeftArrow/2 None/12` to inspect a target. Escape out of all menu levels before filming. `PrepRows` logs current choices and stock. Check for disabled rows, weather, equipment, hostile actors and menu grouping. For the pack, probe I → Tab → the input item → Enter → the action. Confirm that closing the pack restores the actor and station immediately.
- [flow.json](../Tools/Live16x24/ToolActions/flow.json) gives five reproducible timing recipes. A beat contains a Unity Input System key name and the **total** frames before the next press. Two frames hold the key. The rest release it. `lead` precedes all presses and `end` follows the last beat. Include enough frames to inspect the final state. Use a new recipe key and pass the same `--recipes path.json` to film and encode.
- `captions` holds the short title, initial setup, one instruction per repeated key group with a separate instruction for each Enter confirmation, and a result verified against the current take. `crop` gives x and y for the 640×360 close view. Optional `menus` entries are pairs of start frame and FFmpeg crop expression for intermediate views. These are capture-specific. Recheck the actual position after moving the camera. An actor near the north boundary may be hundreds of pixels above the usual center.
- A `film` command accepts only input beats. The recorder dispatches them through `InputSystem.QueueStateEvent`. It calls `ScreenCapture.CaptureScreenshotAsTexture` at end of frame with `Time.captureFramerate=60` and records the stereo float mix through `AudioRenderer`. It observes committed gestures. It never calls a gesture to make a recording. `keys.tsv` contains the zero-based frame and key for each press. Compare these with the action log. Each `take-N` starts a fresh frame counter.
- The encoder checks the key file and frame count, reads the sample rate from `mix-<rate>.f32`, pads or trims the stereo mix to `round(frameCount × sampleRate / 60)` samples per channel, preserves the full picture above a 120-pixel input strip and writes 60 fps H.264 with AAC. Set `TOOL_FONT` if Verdana Bold is elsewhere. The looping GIF uses a 25 fps palette, a readable menu view and a nearest-neighbor close view with the same timing. Keep the MP4 for audio and fine motion. For multi-step demonstrations join completed clips in order, trimming each audio stream to its actual video duration before concatenating. Preserve every menu confirmation.
- For a native verification montage, inspect the unscaled PNGs around the logged trigger frame. In the reference take, use frames 210, 217, 223, 226, 230, 236, 243, 248 and 261. Inspect the entire frame as well as the cropped view. Watch the feet, grip, impact point, occlusion, sound and final tile. Repeat from the opposite side and a vertical neighbor. A screenshot of a finished result alone misses most timing defects.

## 6. Verify, diagnose and deliver

Use the same source files in both isolated projects. A second warm clone keeps the recorder out of the EditMode tests. The scripts below run from the same Bash shell after sourcing the environment.

```bash
tests="tool-check-$(date +%s)"
bash Tools/CloneVerification/new_clone.sh "$tests" clone3
check=$(coo_need_clone "$tests") || exit 1
coo_sync "$check"
coo_ensure_mcp
filter='CavesOfOoo.Tests.(FlatPixelActorMotionTests|ToolProcessingGestureTests|DirectLiquidPumpTests|FieldWorkToolsTests|DensityPouredLiquidRenderingTests|FlatPixelStumpMaterialsTests|FlatPixelWorldProjectionTests|FullscreenUiCanvasOwnershipTests|InventoryActionTimeTests)'
coo_unity_run "$check" "$filter" "$tests"
```

Inspect both `$COO_RESULTS/$tests.log` and `$COO_RESULTS/$tests.xml`. Check that compile errors are zero and the expected test names actually ran. A runtime allocation counter that fails its own calibration can skip one test. Report skips separately. Compare a failing fallback test against a copy with the suspected change removed before assigning a cause. If the open editor is also in use, check its compilation state separately. Match the Unity instance to its project path. Avoid changing scenes or entering Play there.

| Observed failure | First checks |
| --- | --- |
| Menu works but animation is missing | Confirm the post-commit event, then actor admission, visibility, same-frame pack restoration and whether a damage or movement event took over the pose. |
| Wrong side of a pool or the wrong anvil | Inspect the chosen receipt, the clicked cell versus the object's origin, facing sign and upper-floor offset. Print both world coordinates. |
| Tool floats above an object | Compare the submitted front tile and its opaque pixels with the computed contact. Recheck the vertical step and local hand pivot. |
| Result appears before the hit or flickers | Inspect the first repaint after commit. Defer only the changed visual until contact. Reapply placement translation after a full repaint. |
| Old pose survives an interruption | Check release, death, change of zone, visibility, disabled body, new action, terrain cleanup and original flip. |
| Audio doubles | Inspect the simulation's utility or work receipt before adding an impact cue. Use a crossing test for frame skips. |
| GIF looks correct but game does not | Compare the raw PNG, MP4 and live editor. Check that the recorder and tests used the current partial classes. |
| Log says success but no stock changed | Recheck the exact item, source count, output count, consumed ingredients, retained implement and action cost. Discard the take. |

For each operation, add gameplay tests that observe the post-commit callback, cover a stale or rejected command and check the cost and final owner. Add presentation tests for one body, real tile identity, start and recovery, mirrored and vertical positions, interruption and pack restoration where applicable. Preserve static callbacks in teardown. Run `git diff --check` on the touched files, check new files and Unity metadata, and make sure the temporary editor recorder has not entered `Assets` on main.

Save the final set under `Docs/Verification/WorldVisualPass/ToolActions/<batch>/`. Include one individual MP4 and inline GIF per operation plus the joined MP4. Decode each with `ffmpeg -v error -xerror -i "$file" -f null -`. Check sample rate, channels, duration, frame rate and audio level. Show each preview in chat, link the full captures, and state the test result, any setup done between takes and the branch status. Preserve previous batches so the user can compare speed and contact.

## Worked continuation through Cinderhold

Watch [the full five-action recording](Verification/WorldVisualPass/ToolActions/Smith/Five-Tools-2x.mp4) with the input strip and game audio. The [workshop recipes](../Tools/Live16x24/ToolActions/smith.json) and [ordered input list](../Tools/Live16x24/ToolActions/smith-session.txt) start in a **fresh** seed 64 session. The input list uses the two CLI verbs. It deliberately stops before quitting so state can be inspected. Compare the current menu to the intended action before reusing fixed row offsets on another revision. In Bash the following queues the full set in order.

```bash
while read -r mode action; do
    python3 "$kit/capture.py" "$mode" "$session" "$action" --recipes "$kit/smith.json" || break
done < "$kit/smith-session.txt"
```

| Take | Where to stand | Trigger and proof |
| --- | --- | --- |
| 3, Set-Intake | Overworld.19.7.0 at (37,16) | C, west, Set down. The bank at (36,16) now owns the installed kit. |
| 5, Pump-Mire | Same spot | C, west, Pump liquid, south. The three cells are the pool at (35,16), fitting at (36,16) and outlet at (36,17). Verify 20 measures of bog mire. |
| 9, Steam-Condenser | Overworld.10.13.0 at (50,6) | C, east, Condense. One spent vent catch and one water in the selected flask. |
| 13, Warhammer | Overworld.6.6.0 at (59,5) | C, east, Dress iron point. Check the blank is spent, spike received and hammer retained. |
| 18, Peat-Mallet | Same workshop at (61,5) | C, west, Dress iron point. Setup assembles the mallet with the real forging service. Check the opposite facing, same anvil and another spike. |
| 23, Tinkers-Forge | Same workshop at (54,5) | I, Tab, select the iron spike and choose Make hearth nozzle. Verify the spike count falls by one, two fire clay are consumed and one nozzle appears. |

After the final ready line, encode each named row. For example, run `python3 "$kit/capture.py" encode "$session/take-9" Steam-Condenser --recipes "$kit/smith.json" --out "$COO_RESULTS/$name-media"`. Send `quit` when finished. The joined intake demonstration preserves both confirmations.

After encoding all six takes, run these commands. The join step checks each MP4's reported frame count against the recipe, offsets the close views by the cumulative frame count and verifies both outputs with a full decode. Use the individual intake takes only once in the reel.

```bash
media="$COO_RESULTS/$name-media"
python3 "$kit/capture.py" join "$media" Braced-Intake --recipes "$kit/smith.json" --clips Set-Intake Pump-Mire
python3 "$kit/capture.py" join "$media" Five-Tools-2x --recipes "$kit/smith.json" --clips Set-Intake Pump-Mire Steam-Condenser Warhammer Peat-Mallet Tinkers-Forge
```

Expect 669 frames for [the two-part intake](Verification/WorldVisualPass/ToolActions/Smith/Braced-Intake.mp4) and 2,115 frames for the full reel at 60 fps. The original captures logged the six commits at frames 204, 277, 207, 208, 206 and 411 of their respective takes. Use these as a baseline when investigating timing changes. Check the actual game state for each row even if all frame counts match.

The intake extends the pump callback with a nullable fitting. For a normal pump, validate reach from the actor. For the mounted route, first validate the fitting from the actor, then both endpoints from the fitting. Check all three for visibility on every frame. `FlatPixelFallbackCatalog.Fixtures.cs` draws the socket and stakes. `FlatPixelGreyboxCatalog.cs` keeps its native palette. `ToolFieldGuide.Smithing.cs` uses the hammer head and impact schedule from the lesson, the vent mouth from the submitted sprite and the anvil and furnace heights from `PeatWorksPalette.Cinderhold.cs`. An anvil is the station for both hammer recipes. The forge menu is reached from the spike in the pack. This distinction is why the six lesson names here produce five gameplay demonstrations.

## Workshop and stills

[Watch all five actions](Verification/WorldVisualPass/ToolActions/Workshop/Five-Tools-2x.mp4). Start another fresh seed 64 session. Use the loop above with the [workshop recipes](../Tools/Live16x24/ToolActions/workshop.json) and [input order](../Tools/Live16x24/ToolActions/workshop-session.txt) in place of the two smith files. Each `send` and `film` advances the take number. Encode the following takes with `--recipes "$kit/workshop.json"` and the exact clip names below.

| Takes | Clips | What to check after the last confirmation |
| --- | --- | --- |
| 3, 5 | Place-Bench, Wind-Rod | Select the spike in the inventory beside the bench. One cord and the spike become an empty discharge rod. |
| 9 | Field-Rig | The second press closes the split on the rig. Two fire clay are spent. |
| 13 | Alchemy-Still | Lamp oil, fire-moss and pale salt yield ward oil in the same container. |
| 17, 19 | Place-Still, Settle-Mire | Place the still by the coals. Confirm Water on the second menu. Four measures of mire yield one water and fuel falls from 25 to 20. |
| 23, 25 | Place-Trough, Proof-Leather | The player lifts the armor from the trough. Wearing it grants +25 heat resistance. |

```bash
python3 "$kit/capture.py" join "$media" Camp-Bench --recipes "$kit/workshop.json" --clips Place-Bench Wind-Rod
python3 "$kit/capture.py" join "$media" Camp-Still --recipes "$kit/workshop.json" --clips Place-Still Settle-Mire
python3 "$kit/capture.py" join "$media" Proofing-Trough --recipes "$kit/workshop.json" --clips Place-Trough Proof-Leather
python3 "$kit/capture.py" join "$media" Five-Tools-2x --recipes "$kit/workshop.json" --clips Place-Bench Wind-Rod Field-Rig Alchemy-Still Place-Still Settle-Mire Place-Trough Proof-Leather
```

In `ToolFieldGuide.CampWork.cs`, both stills use `DistillAt`. Calculate the grip from the inlet and outlet on the fixture. When the hand would reach farther than 8.4 sprite pixels, `FitStillArm` shifts the rendered stance toward the grip, rounding the step to whole pixels. It solves the bent elbow with two five-pixel segments. The simulation cell stays fixed. Run `StillReachKeepsBentElbowAndFixedBonesThroughPourAndCollection` to check 49 frames across eight cases, including mirrored, vertical and diagonal targets. Also watch the transfer at full speed to check the grip on the glass and the return to idle.

## Ink and fire

Use the [session order](../Tools/Live16x24/ToolActions/ink-fire-session.txt) in a fresh seed 64 session. Pass `--recipes "$kit/ink-fire.json"` to each `film` and `encode` command. The [recipes](../Tools/Live16x24/ToolActions/ink-fire.json) specify the keys, timing, menu framing and captions. Setup moves the player between generated locations and prepares the inventory, oil film and campfire between takes. The coals are part of the generated farm. The recordings use the normal inventory and directional interaction menus. The [full recording](Verification/WorldVisualPass/ToolActions/InkAndFire/Five-Tools-2x.mp4) runs for 1,419 frames at 60 fps with live audio and input captions.

| Take and recipe | Player position | Check the confirmation and the before/after rows in `state.tsv` |
| --- | --- | --- |
| 3 · Ink-Vial | Overworld.17.7.0 (57,7) | In the pack choose Bottle 25 blots as writing ink. The sealed vial becomes 25/25 iron-gall ink. Rental ink stays at 50. |
| 5 · Writing-Ink | Same spot | Choose Re-ink on Rite of the Storm Anvil. Charges rise from 9 to 10. Check the same writing vial ID now has 20 blots. |
| 9 · Flint-Striker | Overworld.10.13.0 (37,12) | Interact east and light the surface. Two measures of oil disappear at (38,12), embers remain and the striker falls from 20 to 19 strikes. |
| 13 · Torch | Overworld.5.11.0 (50,15) | Interact east and light the torch at the cooking coals. The equipped torch stays lit with 49.7 fuel. |
| 17 · Wickrush-Candle | Overworld.10.13.0 (33,12) | Interact east and choose Light wickrush candle at nearby fire. The equipped candle stays lit with 23.5 fuel. |

`ToolFieldGuide.InkWork.cs` draws the glass, book and quill relative to the actor's hands. For the two pack actions, confirm the pack closes and `ResumePackWork` restores the visible player in the same frame. The ink transfer and charge increase each publish one gesture after the transaction succeeds.

`ToolFieldGuide.FireWork.cs` solves the wrist against the selected fire's contact point. At 2×, guide time advances from 0.70 at 5.2 units per second. At 2.10 the wick starts to catch or sparks light the oil. The simulation has already committed. During the approach, the tile renderer retains the slick and repaints the cell on contact or interruption. A lit, equipped torch or candle continues to use the front plane while idle and walking. Verify the arm and wick in `WickMeetsTheSelectedFireWithoutStraighteningTheArm`, then check `EquippedLightFollowsTheMovingBodyAndGoesOutWhenExtinguished` and `OilRemainsOnTheTargetUntilSparkOrInterruption`.

```bash
media="$COO_RESULTS/$name-media"
for pair in 3:Ink-Vial 5:Writing-Ink 9:Flint-Striker 13:Torch 17:Wickrush-Candle
do
  python3 "$kit/capture.py" encode "$session/take-${pair%%:*}" "${pair#*:}" --recipes "$kit/ink-fire.json" --out "$media"
done
python3 "$kit/capture.py" join "$media" Five-Tools-2x --recipes "$kit/ink-fire.json" --clips Ink-Vial Writing-Ink Flint-Striker Torch Wickrush-Candle
```

## Field tools and equipment

[Five gameplay reels and staging notes](Verification/WorldVisualPass/ToolActions/Field/README.md) cover chapters 37–60. The [capture recipes](../Tools/Live16x24/ToolActions/field.json) include the expected gesture, keyboard timing and first visible frame. The combat work has its own [handoff](COMBAT-ANIMATION-HANDOFF.md).

* Follow a successful command into `EntityVisualHooks.EmitTool`. The source cell is the selected site. A discharge may reach two cells. Bellows carry the exact gas ID so a different cloud cannot inherit the displacement. The same box, door, fixture or gas tile seen by the player is the one the renderer moves or retains.
* `AnimatedEntityRenderer.Tools` captures the action and restores the view after an inventory transfer. `EnvironmentSpriteRenderer.Tools` owns the transient map transform. Check cancellation before contact, a normal dirty repaint and the final identity transform. `FlatPixelFallbackCatalog.Fixtures` supplies the native silhouettes where a site has no more specific art.
* Begin in `ToolFieldGuide.FieldWork` for placement, posture and contact. Follow the dispatch to `RouteWork` for storage, surveying and doors, or `EquipmentWork` for mechanisms, gas and equipment. Keep world positions in the actor's mirrored pixel coordinates. The selected terrain stays in world coordinates.
* `Present` moves the feet and tilts the shoulder under the requested grip. `WorkGrip` corrects the pixel rounding and uses a two-segment solve with five pixels per bone. The second palm is limited from its own shoulder. Keep the elbow on the same side through the stroke. For two-handed tools, set the support point before drawing the working grip.
* Run `FieldToolsKeepBentElbowsAndPlantTheirFeetAgain` in Edit Mode. It samples 49 frames per case at 60 Hz, checks both bone lengths and the elbow direction, then verifies that scale and translation return to rest. Recheck the still and ignition tests when changing shared math. For map changes run `FlatPixelShallowCavesTests` and `FlatPixelFallbackCatalogTests` as well.
