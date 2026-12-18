# The last loop in the fork

December 18, 2026 • Stillness • wild Grovelands • seed 65, 1,1 • starapple at 55,9

## Checks before implementation

| First thought | What I found |
|---|---|
| An old nest could be an annual source of material. | No seasonal nesting animal has taken ownership of these trees. Keep this an abandoned cup with one actual length of loose cord. No eggs, active nest, owner or spawning claim. Keep protected and named places out. |
| The tree needs new save data to stay picked. | The existing starapple survey can retain a claim on the anchor grass. The cord must use its own permanent claim independent of the yearly fruit. The normal tree and timber rules continue to apply. |
| This needs another recipe. | A length of ordinary knotflax cord already makes one bandage or one plain binding by hand. This choice is more useful than another single-use object. |
| The regular fog already covers these trees. | The old player displayed black steps over this grove. It did no fog uploads on eight moves. Compare the same route after adding the regular fog and report its cost separately. |

## The discovery

Stand just south of the fork. In Gathering a red starapple sits under the leaves. In Stillness some trees have a woven cup with a loose pale end. Press **C** toward the trunk and **untie knotflax cord**. The cup remains. No chopping or tools are needed. One actual pound of space is required. A bandage stops bleeding. A plain binding is an alternative if you are making a weapon.

![Gathering, bare branch with a loose end, empty cup](nest-stages.png)

[Short playback](nest-loose.mp4) · [Loop](nest-loose.gif) · [The actual action](nest-pick.png)

The ordinary fruiting selection uses a stable hash of the world seed, map coordinates and root coordinates. The subset with a nest uses a multiple of 27 instead of the existing multiple of 9. This keeps all prior starapple locations. The nest is old salvage. Rain, calendar years, travel and reload do not restock it. The tree's fruit still follows its own annual rule.

The existing fruiting Part revalidates disclosure, natural living tree, season, ownership, same root, reach, weight and current commands. The pack transfer and claim on the grass roll back together. A stale action or a full pack does not spend the find. The existing retention check now covers either harvest. No live bird, eggs, species attribution or nest-building simulation is implied.

## Art and sight

The same tree keeps its trunk and fork in every phase. Three frames show the cord moving. They are drawn into the same persistent atlas as the other crowns. Ordinary grove trees have eight silhouettes with taller, spreading forms where there is room. Their solid footprint stays one cell. The new brushes use the shared dusk and day palettes. Scope is the ordinary Grovelands presentation, excluding authored locations and saved lairs.

The grove now uses the same mist and surface reuse as the Peat Works. Only disclosed grass is recorded in the optional grove terrain memory. No branch state, nest, fruit, enemy or new object position is reconstructed from an unseen cell. Legacy absent memory starts unknown. The edge can still show the cell grid, particularly where a seen area touches an unexplored one.

![Earlier and current grove in rain](nest-fog.png)

## Foreground play

I used an isolated 1440 × 900 Unity player in clone4, with the older private orchard save. Test build only. I staged the clock, snake and hatchet as described below. No player's save or public build was used. The images are crops of actual game footage. Capture work consists of cutting footage, cropping the same region, nearest-neighbor scaling and arranging stills. The two clips are also in [the private guide](https://ooo-turning-year-7cf4.stevenaaaaaa.chatgpt.site/#nest) with posters and GIF alternatives. This is chapter eleven, site version `54056b2ef`. The local media check found 114 referenced assets, all present. Both new MP4s and GIFs decoded, at 6.0 and 5.4 seconds respectively. I did not test a physical phone.

The archive below uses the run directory `~/coo-verification/runs/SoddenShale20261217`. Each named player was brought to the foreground. A comparison is the sorted lines of an in-game zone survey, not equality of the whole save. Every reload used Continue in a fresh process.

* `nestBefore` and `nestWin` loaded the same seed 65 grove save at 55,10. Initial and first Stillness survey pairs matched all 1,519 rows each. The player walked four cells west and four back at night. I advanced to Gathering, then set the clock one wait before the change at tick 67,200. The next paid wait exposed the cord. I advanced to rain and walked five west and five back. The movie cuts from dry weather to that later rain. The first clock comparison and the second walk were separate tests. The second walk followed an extra paid wait, and two shamblers differed from the old build.
* `nestWin` untied the cord at tick 75,240. The menu also offered chopping but marked it unavailable. `nestLoaded` reopened the pre-pick save at 75,230 and still offered the cord. `nestAgain` reopened the post-pick save at 75,240 with the cord in the pack and only the empty cup. The two surveys matched 1,518 rows each.
* With the bandage made, I skipped ahead to the next Gathering at 98,520. I shook the tree once. A red apple dropped on 56,10. In Stillness at 110,880 the apple remained on the ground and the cup still had no cord.
* The test backpack had a 22 lb hard limit. In the first attempt to stage a 6 lb hatchet the private driver stopped when the pack refused it. I changed the driver to record refusals and repeated it with a lighter load. In the final walk I dropped two dried meat and two sheaves, then supplied one hatchet. I chopped the tree with the hatchet in the pack. One timber fit, two remained on the grass and the apple stayed put. `nestCutBack` matched 1,522 rows at 110,890. No trunk, nest or action returned.

![The next Gathering, the dropped apple and the next bare fork](nest-return.png)

![Taking timber removes the entire tree](nest-cut.png)

### Two uses of the same cord

* In the snare branch, I chose the normal inventory action to lay a cord snare east at 56,10. I staged a sari-snake on 57,10. It did not approach for the first three waits in that session. `nestSnake` reopened this setup at 75,280, matching 1,520 rows. On the next wait the snake moved west, used up the loop and was rooted. I stepped west, opening a one-cell gap while it stayed at 56,10. After the hold ended, the snake closed the gap. My dagger hit it for 5. Its bite and my bleeding cost me 5 HP. This was a staged actor approaching after Continue, not a claim about natural encounters.

![Snare in the gap, rooted snake, and backing away](nest-trap.png)

[See the snare tear and the snake follow](nest-snake.mp4) · [Loop](nest-snake.gif)

* In a separate branch, `nestFirstAid` reopened the same single cord, made a knotflax bandage and staged a snake one step away on 56,10. `nestUse` loaded the combat setup at 75,250, matching 1,519 rows. A 5-point bite and 3 points of bleeding took the traveler from 26 to 18. Applying the bandage removed bleeding and used the item. The snake missed on that action, the player's counter hit it, and the snake itself started bleeding. The player still had 18 HP. I did not gain a bandage and a snare in one run.

![The bite and the bandaged traveler](nest-bite.png)

![The actual bandage message](nest-log.png)

## Render measurements

All rows use the existing environment post-render counter. Writes are reported tile operations per pass, not screen pixels. The timing covers this CPU stage, excluding unrelated frame work. The fog column is total texture uploads. The old grove did not have this fog sheet.

| Exercise | Earlier writes / mean ms | Final writes / mean ms | Final fog uploads |
|---|---|---|---|
| Idle after Continue and after advancing to night | no passes | no passes over 91 and 119 frames | 0 |
| Eight steps at night | 5,570 / 24.18 | 337 / 3.98 | 8 |
| Close inventory once | 5,578 / 23.40 | 5,773 / 3.20 | 0 |
| Single rainy wait | 443 / 1.16 | 19 / 1.73 | 0 |
| Ten steps in rain | 5,576 / 23.34 | 330 / 3.78 | 10 |
| Cross season on a wait | no matching sample | 29 / 2.82 | 0 |
| Untie cord | 231 / 2.72 in the first spreading-canopy build | 18 / 1.83 | 0 |
| Shake apple | no matching sample | 25 / 1.67 | 0 |

The final cord action refreshed 74 cells instead of 2,000. The shake refreshed 92. Each marks its changed cells on commit. Movement still checks the full grid and the inventory return still rewrites it, with more writes than the original. The single rainy wait took longer in the new build. Short timings include variable actor work and lighting. Treat them as samples, not an FPS claim. The old player had no fog sheet, so a full sheet upload after a real visibility change is new work. The eight-step fog processing took 7.87 ms total, including 0.70 ms of uploads. No uploads occurred on stationary actions. An existing ComputeBuffer disposal warning at shutdown remains unresolved. No extended memory soak was performed. The two superseded private players were moved to Trash after the final build. The release remained unchanged.

![Same spot, same rain and zoom](nest-woods.png)

## Verification

The initial bare-fork and mist checks caught the missing behavior. Later red tests caught the absent overhang and the full redraw fallback. Final Unity EditMode run `nestFinal.xml` recorded 1,450 passes, no failures and three inconclusive warm regional lookup allocation controls. Areas include grove generation, art and actors, cross-season and interrupted actions, snare and preparation rules, weather, water and related rendering. This is a targeted suite. All 11 owned source, test and metadata files matched clone4. Six foreground Continue surveys matched, including the two extra encounter setups. The private player build reported zero errors and four warnings.
