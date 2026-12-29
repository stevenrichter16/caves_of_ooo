from note import *
assert len(records('clear'))==392 and set(records('clear').values())=={'Passed'}
assert (p/'clear-save-compatibility.json').is_file()
record(['before','choices','ice','oil','wick'],'''# How do I clean up a slick?

A traveler with oil and prismreed pith saw “spread a material here” when trying to remove oil. On brine that same heading offered spark-root, frost lichen, glimmer-brine and pith. The pack correctly named the different actions. A broader heading would still leave a newcomer guessing which item removes the spill.

C now lists Wick, Freeze and Electrify separately when available. Wick names the selected liquid. In the carried-item list on a camp box or still, a short aside retains the operation and distinguishes two films on the same tile. The normal Spread group keeps additions such as oil, gel, brine, grease and grit. Lamp oil, frog oil, glimmer-brine and slipsedge gel show the resulting liquid’s traits before spending an item. The warnings distinguish freezing someone on the tile from slipping on ice later. No change to costs, reactions, ownership, persistence or eligibility.

## One earned slick, two controls

Both branches continued the [Stump pith and oil walk](../StumpPithGround20261128/README.md) at 9150. The traveler carried two pith gathered in Stump and two lamp oil. The west path had seven turns of slippery oil. Inspecting and backing out left the time and stacks unchanged. C and the carried pith each cleared the path at 9160. Both kept one pith from stack 69510 and both lamp oils from 7460. Fresh Continue on each path showed no slick. Walking west onto (30,19) reached 9170 at 34 HP. The previous acquisition and purchase were reused.

## Three choices on the same patch

A separate Workshop branch used [the earlier bank walk](../ScraperChoice20261215/README.md). The original scenario supplied materials, a large carry limit and high health. Spreading one glimmer-brine on the grass north of (50,16) left a seven-turn film at 2720. The revised first page held all four choices. Three separate continuations from that save each cost one action.

* Frost lichen 2175 went from seven to six. The reader changed to three turns of slippery ice.
* Pith 2207 went from eight to seven. The brine and its cleanup option disappeared.
* Spark-root 2199 went from eight to seven. The discharge message appeared. The brine remained with six turns. No persistent electrical hazard is claimed.

Fresh Continue retained those checked results. After the preview text pass, repeat controls verified oil and brine hazard text without spending either, then froze brine and cleared the oil again through Continue. No actual shock or freezing victim, slip or ignition was demonstrated. Other layers were tested natively.

## Coverage

Five initial native cases failed. The first change passed all 379 focused cases. Four follow-up cases reproduced missing film previews. All 383 passed. A gameplay reviewer then noticed that “carries a charge” made spreading brine sound like an attack. Three wording tests caught this in the shared liquid reader. After changing it to “conducts electricity”, all 392 focused cases passed. A final replay checked that preview, a separate spark-root discharge and its reload. The checks iterate all 30 shipped liquid definitions for ground and pack eligibility, including ice and lava exceptions, and cover two layers on grass, a pile, camp box and still. The pile check uses the underlying pile summary. Only the chosen oil was removed. Existing coverage retains pool, renewing and permanent exclusions, grit and ordinary spreading. The important distinction for future menus is what the player means to do to the tile. An ingredient list alone did not tell the player which choice would remove a hazard.

Independent design, source and recorded-play reviews completed. Unity 6000.3.4f1 on Apple M5, private GameBootstrap Mac player. A separate traveler-copy Continue retained position, tick 24337, health, currency, 32 inventory entries and the checked effects. Four production hashes matched. No whole-runtime, frame-time or public Mac claim. Local receipts are in ~/coo-verification/runs/GroundFilmChoices20261215.''',
'**December 15 — Clear a slick without looking under Spread.** C and the pack each spent one pith, kept the oil supply and let the traveler cross the cleared path after Continue. A brine patch offered cleanup, freezing, electrical discharge and fresh brine. All 392 final focused cases passed. Private player only.',
'**Ground work shares a target without sharing a verb.** Show removal, freezing and electrification directly. Group actual spreading choices and preview the liquid’s own traits. Compact camp menus distinguish the film to be removed. Physical and save rules unchanged.',
'**Environmental actions — clear, freeze or electrify a film.** Brine on grass exposes the different costs and consequences of four actions. A separate ordinary oil trial verified removing a slick and crossing the cleared square after Continue.',
'Check visible fishing water just after a cast and close to the next opportunity. Compare the exact bank, carried net and C. Does their advice let a player choose whether to check back soon, try a trap or move on?',
'Clean up a spill from the ground','C now names the action instead of filing removal under Spread. Oil cleanup through either menu and the other brine choices survived Continue. All 392 focused checks passed.')
