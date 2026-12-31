# The Sodden player probe

Run from a dedicated worktree. Use the adjacent Beating FrameStudy procedure and a closed disposable clone containing its .frame-study marker. Replace the staging step with `python3 -B Tools/FrameStudy/Sodden/stage.py COMMIT CLONE`. The probe reuses the verified Beating recording, key, trace and timing infrastructure in the staged archive. Never install these overrides into a playing project. Use a fresh output folder per take, an absolute path to the table as COO_SODDEN, COO_DESIGN=1, COO_SYNC=1 and a unique build product. Set COO_GROVE_FILM to the output directory for images or movies, COO_STUDY instead for timing. Seed 65 is default. Use COO_SODDEN_SEED=314 for the second survey.

* COO_INVENTORY=1 records actual populated surface cells. Run survey.py on that directory with --out NEW_DIRECTORY to derive census and marks. Run the latter table with COO_ATLAS=1 to include a separate wide survey. Inventory excludes non-composed sites from the plan column.
* first.tsv contains default camera marks, block.tsv and block2.tsv use COO_BLOCK=1 at 1280×800, walk.tsv tests two structural approaches per formation. COO_STEPS=1 records a PNG on each input.
* Use trek0.tsv, trek-1.tsv and trek1.tsv in separate lives with COO_TREK=1 and COO_KIT=1. Set COO_TREK_LEVEL=6 for the two offset trials. Run seams.py CENTER NORTH SOUTH on the three output directories. The walk paths originated with survey.py --trail and include a detour around an actual wandering frog.
* Movie and timing use separate runs. Use COO_MOVIE=1 for offline, real-time output. Choose COO_RATE=60 and the local [export.sh](export.sh) for the review copies. Check camera, weather, facing, gear and action traces before pairing. For timing use timing.tsv, no movie flags and Beating/timings.py --table Tools/FrameStudy/Sodden/timing.tsv. COO_COMPARE=1 is a separate correctness run. Use COO_DESIGN=0 only for a separate ordinary sight regression.

The player boots with an empty, private save directory. An unconditional N can spend a turn because that key means southeast after the menu closes. Use a neutral keyboard at launch. Read `start.tsv` before comparing the first staged mark. Seed 65 requires the original south-facing traveler on ground (40,12) at tick 10. Record the natural position for other seeds.

All coordinates are x then y. Zone suffix .0 denotes the surface, separate from a walk level. A table contains tab-delimited name, address, x, y, initial tick and optionally key sequence, spacing and hold (units of 1/24 second). Never overwrite an earlier run.

## Render and turn probes

For a comparison, set `COO_COMPARE=1`, use the timed walk table and run `python3 -B Tools/FrameStudy/Sodden/validate.py PATH`. The end-of-frame reference checks each tile, sprite, color and transform, plus the 1280×600 Peat Works fog texture. The Sodden probe compares the last uploaded 80×25 RGBA wind and shore textures against the live masks and the masks produced by a second full render. These are texture readbacks of the CPU copy. Check actual Metal output separately. A normal Render event consumes a damage flash. The disposable comparison replays only the corresponding world event at its pre-submission counter and restores the real post-frame counter even if another system has read it in the interim. It checks consumption separately. This hook is absent from production.

Run `COO_DESIGN=0` for the isolated fog regression. Use `--ordinary --open` for the original ten walks. Every walk either changes the fog image or must show all 2,000 ground cells and every existing upper cell throughout. For the four unobstructed walks, repeat with `COO_OCCLUSION=1`, `COO_DESIGN=0`, `COO_COMPARE=1`, and `occlusion.tsv`. Validate with `--ordinary --table Tools/FrameStudy/Sodden/occlusion.tsv`. A two-block temporary wall outside the route throws a moving sight boundary across the same ground. Those isolated fixtures never supply timings or player-facing media. The two walks at the Causeway share a save and a wall.

For an independent full-paint capture, `COO_FULL=1` rejects step reuse before the world draw. Keep normal capture otherwise identical. For diagnostic builds only, set `COO_COSTS=1` **at staging** on a candidate that includes the water reuse hook. This adds nested, often per-cell timers. Set `COO_PROFILE=1` at run time for invalidation counts in the log. The matched builds omit all of these flags. Run the same three EditMode filters on the original and the candidate. Use `cases.py` on each pair of NUnit XML files. The turn filter covers material dispatch, door passages, footprint checks, hazard weights and action ordering. Include `SoddenRouteCost` in the candidate filter if running the turn suite alone.

## Standalone play checks

The [clock](SoddenClock.cs) starts only for offline recording. The six flat presenters use the same fixed capture interval as the stride. The existing combat pause still waits for each real-time slice, counted in film frames. The probe checks every emitted frame, skips no inputs and logs how many intervals had zero scaled delta. Timing continues to use normal Unity time. The two films and the three timing runs must have the same controls, seed, zoom and display. The real-time footage is a record of inputs, presentation and audio at playback speed. Encoding wall time is not an FPS benchmark.

Use one clean launch per row, with COO_ACTIONS=1, COO_SYNC=1, COO_DESIGN=1, COO_CONTACTS=1 and seed 65. Each line of a table stages a new camera mark while retaining the life. Steps between marks are genuine keyboard commands. A paper route or independent marks are not a continuous crossing. In these tables C opens the interaction prompt, E confirms, X cancels, G collects, T takes all from a container, K enters Look, square brackets save and load, underscore waits for animation without spending a turn. The number keys are keypad diagonals.

| Output directory | Table | Additional setup |
|---|---|---|
| work | work-actions.tsv | Opens the two upper work sites, breaks the neighboring ground plank, saves, steps west and loads. |
| old | old.tsv | Set COO_OLD_RUN to the absolute path of a completed original-revision work take. The probe copies only that isolated quick slot to the currently active disposable root. F6 loads the private copy. |
| retail | district.tsv | Takes the real hatchet before salvage. Moves between district sites in one life. |
| bypass | bypass.tsv | New life without permission, south of the passage. |
| drying | drying.tsv | Climb, empty the upper peat basket, save, move, load and leave by the lateral stair. |
| cutting | cutting.tsv | Equip the real hatchet, empty the loading basket, cut through the bank and save in the gap. Load, cross the flooded cut and return over the intact boards. |
| duel | duel.tsv | Set COO_SPARRING=1. The probe moves the existing Bandfrog to the upper deck before starting the real walk. No damage or hit is injected. |

Run `python3 -B Tools/FrameStudy/Sodden/check-play.py ROOT` on the parent directory. For a final GPU comparison use timing.tsv as the input to the film probe with COO_STEPS=1 and no movie flag. Repeat with COO_FULL=1. Run `python3 -B Tools/FrameStudy/Sodden/match.py --steps --pixels NORMAL FORCED` on those two fresh directories. The script needs ImageMagick only when file contents differ. Omit --pixels when comparing different revisions. For the old stair camera snap, --settled reports different in-motion camera frames and still checks every action, world state and settled camera. Never pair a changed camera mark as a matched screenshot.

## Paired runs

In the disposable player, `COO_SYNC=1` uses the address-based brain and combat seeds from the Beating harness. It also supplies reproducible seeds to the existing greatdew, caustic skin, corpse and death-loot RNG hooks and to the shuffle of fall animations. Actors still make choices and effects and drops still roll. The probe does not select a successful outcome or reseed enrolled travelers. These streams run in timing and film sessions. During paired action recordings F6 constructs fresh clock-seeded brains. The recorder applies the same address and position rule to those restored actors before play resumes. The saved choices and combat rolls stay intact. Disable sync for independent unscripted trials.

While filming, the light clock counts scaled game time from the start of capture. In paired films only, static light sources use their initial cell, level, zone and blueprint for the phase otherwise supplied by an assigned entity ID. IDs vary between launches. This keeps the light moving through the same portion of the same curve and respects pauses. For actors with a changing generated ID, the first filmed address sets only the starting idle, blink and wounded breathing phases. That phase key follows the actor through movement and reloading. The playback rates and poses are the existing ones. These light and idle changes are off in timings. The motion, lamp and seed hooks live in the staged build only.

For a positive control, run `python3 -B Tools/FrameStudy/Sodden/test_match.py` first. Recheck moving images with two independently launched players. The comparator records every differing pixel over the RGB union, including the panel. Identical PNG bytes are a fast path, never a requirement on the encoder.

## Plates and water alignment

Use portraits.tsv for 43 fixed openings, including alternate routes. Use neighbors.tsv for 36 controls. A weather suffix samples the same clock in each place. Check the recorded weather column before describing a storm. The climates can differ.

In a timing player with COO_COMPARE=1 add `--grid` to validate.py. On each step the probe requires a submitted tile on the actual receiving layer and a level transform at every disclosed water mark, before the forced redraw. This catches repeated errors invisible to frame equality, including a vacated pool keeping the last crouch of a moving animal. Continue to check the motion between commands in a film.

## Compare the same residents

For a published side-by-side comparison of inhabited controls, keep the **same residents**. PeatWorksFigures.Households uses their saved IDs for appearance. Two seed-65 worlds can legitimately differ on the people. Create two input tables with `bash Tools/FrameStudy/Sodden/hold-places.sh ABSOLUTE_FRESH_DIRECTORY`. Set COO_CONTACTS=1 and COO_ACTIONS=1 for the following recordings, along with the usual full visibility and sync. Use fresh isolated save roots.

1. Run settle.tsv in the original build. It visits the twelve places, then records a quick save in the Works. The last take has the standard name stave so it can use the existing isolated quick-slot importer. No plank is broken here.
2. Set COO_OLD_RUN to this completed recording directory and use return.tsv in the original build, then in the new build. Each player copies the old checkpoint to its own private directory. F6 loads it before the first neighbor. The recorder must capture the same arrival pose, the live inventory and the exact same sequence of places.
3. Run match.py --pixels on the latter two results. This includes the loading mark, all 36 views and the actual F6 trace. Keep the two fresh-world checks separately. Never copy from the user's saves.

## A single continuous film

Use [continuous.py](continuous.py) **in place of** stage.py for a separate film-only build. This launches the normal staging process and adds a second entry point to the staged trek. Keep the ordinary probe unchanged on every timed build. For the center route set COO_MOVIE=1, COO_RATE=60, COO_CROSSING=1, COO_KIT=1, COO_SYNC=1, COO_DESIGN=1 and set COO_SODDEN to the absolute path of trek0.tsv. Leave COO_TREK and COO_TREK_LEVEL unset. Set COO_GROVE_FILM to an empty disposable output location. The player records the journey outward and back with the HUD, sound, border transitions and any interruptions intact. It enters the start mark once. The camera and clock continue throughout. F5 writes the opening and closing checkpoints in the isolated product.

* The travel kit consists of the real plate, long sword and up to 68 healing tonics. When injured by 12 HP the probe attempts to apply a tonic via the inventory action and spends a turn. Retried bumps, notifications and waits are included in the movie. The initial marks.tsv describes the traveler **before** changing gear. The return-movie.tsv trace records the equipped traveler on every recorded frame.
* Run [validate-crossing.py](validate-crossing.py) with both 60 Hz movie directories for a strict comparison. It checks each step against the expected world coordinates, compares the commands including all retries, bumps and drinks, and requires identical return-movie.tsv records, including the camera on every frame.
* For a separate route check use --ordinary with one movie directory and a regular COO_TREK=1 recording directory using the same table, kit and probe version. The audit samples mid-stride cameras at 24 Hz. An input retried during a reaction can be ignored a different number of times. Report these counts and compare every input that changes the tick, health or position. This comparison cannot certify a movie pair.
* Export the return stem with the local [export.sh](export.sh). Check both the frame count and the SoddenClock lines before use. At 60 Hz, ten frames correspond to one four-unit interval in the original 24 Hz table.

## Reed spacing and contact

Run [reeds.py](reeds.py) on both unmodified inventory directories. It compares old and new foreground frame selection at each pair of same-form plants in Reed Maze and Peat Cuts. Dormant nurseries, untagged rushes and the surrounding dry mat are outside that count. Look at the actual group and the path in color and grayscale. Removing duplicates alone does not remove rows.

Use [reeds.tsv](reeds.tsv) in a fresh life with COO_MOVIE=1, COO_RATE=60 and COO_CONTACTS=1. Both paths thread the clumps and double back without stepping into mire. At seed 65 the second ends with a Maw Toad closing on the traveler in the rain. Compare the two take directories with match.py. The --steps option is for per-key stills only. The clock, traces and number of encoded frames must agree.

## Floating roots and weather

Use [rootway.tsv](rootway.tsv) and [sinking.tsv](sinking.tsv) in separate fresh lives at seed 65. Name the recording directories rootway and sinking. Set COO_ACTIONS=1, COO_STEPS=1, COO_SYNC=1 and COO_DESIGN=1. The recorder observes the four real owners at the district stop. A plus sign means the current walker has that owner's support. Keep travel kit and sparring off. Run `python3 check-play.py /path/to/build --roots-only` to check positions, liquid volumes, weather, active footing, coating and damage through departure and return.

When recording movies, add COO_MOVIE=1 and COO_RATE=60. Use the local [export.sh](export.sh) on each stem. Run `python3 film.py rootway.tsv /old/rootway /new/rootway`, then repeat for sinking. This also works on the other individual film tables, with --only NAME when examining one take. It checks the expected command on every frame, the real scene and camera, capture clock, game sound, frame count and decoding. The --follow diagnostic permits one cell or less of moving camera difference in the first 24 frames of a command. Report any such frames separately. Use validate-crossing.py for the continuous journey instead.

## Behind the timber

[Thicket](thicket.tsv) crosses the back of a lone standing snag at 16,2 in sun, then 19,1 by night, then 16,8 through deep mire in the rain. Use a single fresh launch. [Fell](fell.tsv) uses a different fresh life, fetches the hatchet and chops the standing timber at (44,14). Record as for cutting above. Use directory fell and check-play.py ROOT --fell-only. The saved step and restored step must both occupy the former root, with three timbers in inventory.

For 60 Hz movies with the 48 kHz game soundtrack, prefer [export.sh](export.sh) here on the file stem. The default MP4 clock can round a 425-frame take to 7.083008 seconds. Setting the movie and video clocks to 48,000 avoids ending a frame early. No change to playback speed. The packet check in film.py accepts reordered B frames but requires each successive screen time to differ by exactly 1/60 second. Keep the adjacent Beating exporter for other sample rates.

## A brine bed under the traveler

Use [brine.tsv](brine.tsv) for three independent marks across real brine stock. The first is a straight bank at dusk, the second turns a corner in the rain and the third crosses a short arm by a camp in the dark. A destination owner changes before the animated feet arrive. Watch the mineral rim both ahead of and behind the traveler. Compare the spent state separately.

Stage [flasks.py](flasks.py) in place of stage.py **only for a separate film player**. Record [flasks.tsv](flasks.tsv) into a fresh directory named flasks with COO_STEPS=1, COO_CONTACTS=1 and COO_ACTIONS=1. At seed 65 the traveler stands immediately south of 90 units of brine in Open Mire. The recorder supplies eight empty LiquidFlasks and issues each actual FillLiquid command directly from inventory actions, bypassing menu navigation. It never sets the amount. Check the log with `python3 check-play.py /path/to/parent --brine-only`. The avatar crosses once at six units and once after drawing the rest, saving, stepping east and loading again. This particular bed retains a coating at zero.

Use the same film build on both revisions and record its probe hash including flasks.py. Add COO_MOVIE=1 and COO_RATE=60 for a movie. Check draw.mp4 with `python3 film.py flasks.tsv /old/flasks /new/flasks`. For a separate redraw comparison use COO_FULL=1 in a new directory, keep the other options identical and run match.py with --steps and --pixels.

### High ground at night

Use the regular player with [crest.tsv](crest.tsv) in a fresh directory named crest, COO_MOVIE=1 COO_RATE=60 COO_STEPS=1 COO_CONTACTS=1 COO_ACTIONS=1. This repeats the daytime drying walk starting at 9690 in Overworld.17.2.0. Check the harvest, F5, move away, F6 and descent with `python3 check-play.py /path/to/parent --crest-only` on both runs, then export crest and run `python3 film.py crest.tsv /old/crest /new/crest`.

## First visits and revisits

Each standalone timing process owns one world for the entire [table](timing.tsv). The [shared recorder](../Beating/BeatingRun.cs) checks the zone cache immediately before entering each address. It verifies the returned instance and writes entries.tsv after the two entry frames. Keep this file with marks.tsv and system.txt.

* A **cold** sample is the first frame of the first request for an address with a confirmed cache miss. It includes the transition, generation and paint. The engine and shared art can already be warm.
* A first request that hits the cache is **cached**. A repeat hit is a **revisit**. A repeat miss is **reloaded**. In the standard table, twins and under use the same 18,2 address. Only twins can qualify as cold.
* The following update has a separate -next row for each class. Neither row contributes to the walk. A legacy recording without a cache trace distinguishes **unverified** and **unverified-revisit**. Neither counts as cold.

The [analyzer](../Beating/timings.py) rejects mixed cache histories, missing entries from a current player, invalid rows, changed starts, duplicate trials and [withdrawn takes](../excluded.tsv). An EXCLUDED.txt in a trial directory also blocks it. Keep one tab-separated row in the registry per archived first entry CSV, with the SHA-256 digest followed by a reason. The open38 set is withdrawn because the independent Unity review overlapped high37/open38-1. Rebuild both players from the same instrument sources before timing.

## Compare matched EditMode results

Run `python3 -B Tools/FrameStudy/Sodden/cases.py BASE.xml FIRST.xml SECOND.xml`. Every candidate is compared to the first file. Repairs, recovered coverage and additional passes are reported separately. New failures, lost cases, new skips, inconclusive transitions, malformed results, unexplained suite failures and ambiguous pairings fail the comparison. Unchanged baseline failures and inconclusives still appear in the report. A zero exit code describes the delta only. Check case counts and absolute failures too.

Exercise the comparison and cache rules with `python3 -B -m unittest discover -s Tools/FrameStudy/Sodden` and `python3 -B -m unittest discover -s Tools/FrameStudy/Beating`.
