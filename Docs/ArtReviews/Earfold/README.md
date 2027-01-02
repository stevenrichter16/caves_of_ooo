# Earfold in play

This is the physical implementation of the [village brief](../../DesignLab/Earfold/HANDOFF.md) on `feature/earfold-village`. Intake was `origin/codex/earfold-design` at `1a0f43e671e3ec442062b8492e19268c4c58826e`, including the [second Grovelands pass](../Grovelands/README.md) at `72ca5acc4`. Candidate for player review.

## What to look for

Start a **new** world, seed 65. Visit `Overworld.7.5.0`. Keep the normal gold hood, Flat16x24, HUD, ordinary sight and default zoom. Existing worlds retain their own point of interest or ledges here, even on a first visit to this address.

- Take the long way in from the east. At the canvas bundles the great cap and the first pair of beds catch the same light. Walk northwest along the occupied wall, pass the hide hoops, turn south between the linen and the inner lip. At the teal figure turn north. The short way through the south cut meets this walk near the turn.
- Face the stage. The empty circle of straw on the west side sits against one warm gill. A bench faces the light and one seated figure faces back into the crowd. The ivory drum has a dark shell, zigzag lacing and three legs. The entire front step is open. The blue points sit below your feet.
- Go back out the south cut. Follow the outside wall left for the desk and spring, right for supper. At (8,20) use the ordinary water action to draw from (8,19). The water follows the source volume. The roots stay when the stream stops.
- Compare the same positions at height, in rain and at night. Keep the actor, the free approach and the actual collision edge legible in that order. Use the no-HUD view for recognition and the full game to test the route. A wide survey or unlit assembly cannot establish either one alone.

## Actual footprint

Coordinates count from the top left, with zero at both edges. This [placement map](Footprint.txt) includes starting occupants, floor pieces and seed 65 trees. The footprint and all eleven homes come from [one plan](../../../Assets/Scripts/Gameplay/World/Generation/EarfoldPlan.cs). All actors belong to Villagers. The ID in the table takes the prefix `Earfold`.

| Key | ID | Home | Recognition |
| --- | --- | --- | --- |
| D | Dema | 37,10 | Burgundy, grey hair and cream apron facing the seats |
| P | Pell | 26,17 | Teal hood, unrolling ticket paper beside the turn |
| O | Orrel | 26,13 | Seated in muted violet, facing the drum |
| I | Ilt | 49,4 | A stack of folded bedding over one arm |
| T | Tav | 60,8 | Olive hood, diagonal carrying sash beside the bundles |
| V | Vett | 10,10 | Rolled sleeves, loose hanging linen |
| M | DrumMaker | 22,5 | Hide apron and open hoop |
| C | Copyist | 12,21 | Ink-dark cuff at the blank sheets |
| A | Cook | 60,20 | Striped apron behind the dishes |
| W | Warden | 38,21 | Short blue mantle at the eastern jamb |
| X | Patron | 46,14 | Visitor from Posy, plum scarf turned toward the audience |

All eleven stay at home. They have persistent identities and bodies and can be examined. There is no conversation component, trade inventory, work offer, performance, story trigger or service. Existing geographic directions can identify the village. The check in RegionalGuidance excludes it from spoken offers without changing the dialogue of other villages.

### Adjustments to the proposed drawing

- Preserved every home, both openings, the mat at (20,13) and free ground at (40,12). Thickened the living wall at turns and over the furnishings. This closes a trapped single square and leaves room for deep pleats. The upper part of a cap uses the ground layer behind a passing body. The apricot lip ends on solid ground.
- Gave the drum a second cell at (41,10) so the shell and its supports show beside the skin. The front step stays walkable from (35,11) to (42,11). Added the ends of Orrel's bench, the cloth supports, recessed shelves, rugs, roots and awning. These are ordinary ground or individual solid props. There is one elevation.
- The authored village already lies in Cinderhold's exclusion area. Adding another exclusion radius moved other sites. Reserve this address but retain the original spacing decisions and Grovelands atlas draws. If the original field received a crop plot, place its replacement without reassigning the other plots.
- Unloading ordinarily regenerates a zone in this game. Earfold uses the same retention policy as Morrowfast. An explicit unload request must leave this zone in the cache. Verify a genuine cold restore by saving away from the village and reloading into a new world manager. Never rebuild a previously visited village to renew the cast.

## How the art was made

Start from the [original illustration](../../DesignLab/Earfold/The-Early-Laugh/images/01-earfold.png), the theatre and porter details and the actual playable floor. The [direction study](Direction.txt) used ImageGen over a game greybox to compare the silhouette to the drawing. The finished parts are [editable native pixel drawings](../../../Tools/Earfold/README.md). No concept image was used for a sprite, backdrop or collision surface.

The unlit studies compared different cap structures, value groups and actor poses. The play reviews followed the hood through the same foreground with light, rain, shadows and the interface enabled. Three other AI reviewers got anonymous first views before the brief. Their independent first reads and later informed feedback were separate from the implementer's self-review. These are observations from AI reviewers. No human approval is implied.

- The first reader found the hood and fluted caps immediately and walked to the red figure. It was hard to say what most people carried.
- From the eastern entrance the second reader chose the twin bundles and beds, then looked west for a way around the inner wall. They could see the stage before they could enter it.
- In rain the third reader identified a stage prepared for use and the open lower-left exit. The bright oval could have been a mirror. The seated observer and awning read correctly.

The main corrections were to separate hands and tools, turn the visitor toward the audience, show the depth of the drum, tuck beds under the folds, lower the light at the step and separate the two routes in the ground wear. The seep began as a dark blue mark under a root. Its narrow fall, spreading ring and empty stone basin now depend on the same live water source.

## Evidence from the standalone player

The [day](Evidence/theatre.png), [night](Evidence/theatreNight.png) and [rain](Evidence/shower.png) frames are actual 1280×800 Metal output from the same cell (40,12) with the regular HUD, default camera and sight. Ticks were 3010, 9010 and 10 respectively. The camera shows more of the village at this aspect ratio and pixel scale. The [native plan](Evidence/Plan.png) and [resident study](Evidence/Cast.png) are unlit references. The plan leaves the surrounding trees to generation.

The study build uses a separate player profile. It starts a new game here to check this village, omitting a general tutorial hint about jobs in villages just for the preview. The normal game start, quest log and tutorial are unchanged. The stills and travel checks used a private controller to choose marks or send ordinary inputs.

The [four input traces](Journeys.tsv) start independently with New Game. Replay the inputs in column order down each trace. Follow W, A, S, D as directions. After C, the next direction selects the target. The recorder queried actions from the standing cell and checked the original IDs and homes at each cast check. Only the row marked Prime edits the water supply.

| Seed 65 route | In-game observation at 1920×1080 |
| --- | --- |
| Step (37,11), F5, move away, F6 | Returned to the boards at tick 50. Walked onto the west mat at (20,13) and out through the south cut. |
| West and north | (0,7) to 6.5 (79,7) and back. (61,0) to 7.4 (61,24), F5, north, F6 restored tick 1430 at the edge. South returned to (61,0). |
| East and south | (79,18) to 8.5 (0,18) and back. (47,24) to 7.6 (47,0) and back. All four returns retained the eleven residents. |
| Around the audience, beds, hoops and stalls | Queried the action list in reach of every actor. Each returned only Examine. The empty mat stayed clear. |
| Spring from (8,20) | C, W, Enter reduced 40 to 39, saved and reloaded at 39. Primed a separate last draw at 1, used the same action to empty it, saved and reloaded at 0. The stream stopped. |
| Second world | Ran the same 39 daytime, rain and night marks with seed 42. Sight loss and missing owners are separately exercised in EditMode. |

The [input directory](Inputs/) contains plain tables for the [Grovelands harness](../../../Tools/FrameStudy/Grovelands/README.md). Use `trial.tsv` for eight timed walks, `lastsun.tsv` for wait and light boundaries. The other six tables are the separate east, frames, seat, rill, gill and market walking shots, in order. Each shot starts from its stated mark, with '_' denoting held frames. Capture at 60 fps separately from measurement. Never run two players at once.

See [verification](Checks.md) and [the complete path list](Changes.md).
