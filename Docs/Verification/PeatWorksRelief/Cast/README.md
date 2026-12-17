# The people at Cutbank Crossing and Sella’s shelter

On December 17, 2026 I replayed the path through the same two areas in the Unity 6000.3.4f1 Mac player. The first column of captures comes from the district pass at 0c4c6d314. All images are original 1440 × 900 frames at matching zoom within each pair. Separate exchanges can roll different damage and effects.

| Where to look | Before | After |
| --- | --- | --- |
| The watcher beside the pennant, player at (34,3) | [Gray figure](toll-before.png) | [Helmet and scarf](watch-after.png) |
| Reactions at the post, player at (36,3) | [Bleeding over the flag](fight-before.png) | [Shank, bleeding and the return hit](bleeding-after.png) |
| Two blows in one turn at the same spot | [Earlier exchange](fight-before.png) | [Dagger and fist](hits-after.png) |
| Beside the dressing bench after dark, player at (34,7) | [Sella](work-before.png) | [Linen wrap and apron](sella-after.png) |
| Eastern shore, player at (62,12), merchant to the northeast | [Merchant](east-before.png) | [Cap and pack](merchant-after.png) |
| Approach to the clinic at dawn, player at (34,12) | [Doorway](doors-before.png) | [Doorway](entrance-after.png) |

## Play and Continue

I started with a copy of the world 2 version 8 save at tick 3240, walked the southern shore to the dressing room, visited the garden and bunks, saved, then walked back to the northern crossing. The warning and attack occurred during ordinary movement. In one exchange the dagger dealt 12 and the fist 3. In a fresh process, Continue loaded the crossing autosave from tick 5630. I walked back to the same post, confirmed Shank and saw 8 damage, Bleeding, 2 bleed damage and a 1 point return hit. The change leaves damage rules, AI, map layout and save data alone.

[At walking zoom](walk-fight.png) the watcher moved to the top edge after the next hit. The pointers track the recipient. Near a boundary a tag may end up below a fighter, close to the other fighter. If a whole message cannot be placed without crossing a visible actor or hiding the sign, the combat log is the fallback. Other regions and dense group fights still need live review.

## Scope and checks

The three new bodies are local to the Sodden district. They share idle, stepping, striking and hit poses between the walking and stationary renderers, with matching portraits. A merchant needs a real travel origin to get a pack. Explicit appearance changes and loss of sight take precedence. Compact floating feedback applies across the flat pixel view. The legacy mode retains its old glyphs.

The rendering regression run finished with 1,106 passes and zero failures out of 1,110 cases. Three memory checks were inconclusive and one was skipped because the runtime missed a known allocation. Tests include appearance overrides, fog, cleanup, movement, the map corners, overlapping hits and the longest label. The private Mac build succeeded with four warnings. An Apple M5 sample of 80 full and six incremental environment redraws averaged 10.33 ms and peaked at 18.86 ms. This measures environment drawing only. No other hardware was measured.
