# A burning neighbor in Sill

Kesset was on fire. The interaction menu offered food, a tonic and a way to pour water onto the ground. Direct help was buried in the pack. A new traveler could easily spend the right resource on the wrong target.

Choose **Put out fire** on a visible neighbor. With one suitable supply you can act immediately. With several you can choose which to spend. Each choice costs one action. One measure of water cools the recipient and leaves them wet, increasing their vulnerability to electricity. One fire clay smothers the flames without adding water. Neither promises protection against new ignition.

![A neighboring scribe has a turn of fire left. With only water the direct rescue sits beside the ground pour.](1-rescue-menu.png)
![The list offers fire clay, a flask and a waterskin. Fire clay adds no water.](2-supplies.png)
![Highlighting the flask shows the cost and the risk of greater electrical damage.](3-water-highlight.png)
![Kesset is no longer burning. The log records one measure of water and the wetness warning.](4-after.png)
![Waiting out the last turn caused another fire hit and charring.](5-after.png)

## What changed and why

The pack and the adjacent menu use the same payment and effect. A large creature can expose more than one reachable tile. The command remembers the one you selected. Hidden, moved or depleted choices fail. If the fire goes out, the original rescue cannot soak even a friendly recipient by mistake. You can still choose deliberate drenching from the pack. Ground pouring and self-drenching keep their own controls.

The first playthrough exposed two issues with the wording. The menu said a temporary burn lasted until doused. It also cut off the wetness warning. Timed fires now report the remaining duration and possible charring. A fuel fire and a preview without a recipient make no fixed-duration promise. In a crowded list the wide column distinguishes recipients and different fills. The narrow one carries the price and wetness.

## Matched comparisons

The private Mac build loaded an existing Sill checkpoint. Reading the carried watering grimoire taught Conjure Rain through the inventory. At tick 2260 the traveler stood at (37,9) with 40 HP. Kesset Lowbank, scribe, was immediately north with 13 of 20 HP near an ongoing fight. The earned traveler already had the book, the empty flask and a full brine flask.

For repeatability the private driver put three measures of water in the empty flask unless testing no clean water. It supplied the fire, a bed of emberwheat, a short wait for Kesset and, where specified, a party link, a second carrier, clay or a puddle. The party link tests friendly aid. It does not establish recruitment. The comparison with the town resident omitted the party link. These were controlled situations in GameBootstrap with ordinary menu and movement inputs after setup.

| Choice at 2260 | What happened |
|---|---|
| C, direct water | At 2270 Kesset still had 13 HP. The flame was gone and wetness was 0.99. The flask went from three measures to two. The brine stayed at twelve. |
| C, fire clay | At 2270 Kesset had 13 HP with no flame or added wetness. The clay was gone and the water remained at three. |
| C, waterskin | The selected skin went from two to one. Both flasks and the clay were untouched. |
| Back out twice | Tick 2260, both HP values, positions, supplies and active flame stayed the same. |
| Cast Conjure Rain | At 2270 crop moisture was 39 and the cooldown read four. Kesset had 12 HP and was still burning. |
| Wait | At 2270 Kesset likewise had 12 HP and a turn of fire left. The crop remained dry. |
| Pour one measure onto the ground beneath Kesset | At 2280 the puddle held one water. Kesset had 11 HP and was charred. In both direct aid branches Kesset still had 13 HP at that same tick. |
| Step into a puddle while personally burning | At 2270 the traveler had 39 HP in both the step and wait branches. The step supplied wetness and a water coating. The logged fire intensity was -0.35 on the wet tile versus 1.15 after waiting. This is no guarantee of immediate safety. |

The ground result alone cannot tell us why a fire stopped. A second wait from the restored one-turn state also let the flame expire. The different landing times do not establish a two-turn cost for every ground pour. The spell is crop irrigation. Keeping the receivers distinct preserves the choice between spending clean water, spending clay, or letting the burn run its course.

## Verification

- The first run produced 15 expected failures among 118 cases, including an expired rescue that could still spend water on a friend. All 1,046 focused cases passed after the first change. The first Mac playthrough showed the clipped choice and incorrect timer. Four more cases failed before those reader fixes.
- After moving names, one existing case failed because two identically named objects repeated the same unhelpful name. The final version adds different recipient names only when informative and keeps the existing tie numbering. All 506 focused cases passed on that revision. The two suites overlap.
- The carrier test walks inherited vessel definitions. All four waterskin types and five measured vessels offered the same paid action for clean water. Tests cover fire clay, marked supplies, different water levels, a shared tile, a large body with an obscured contact, stale fire, self, ordinary provocation, fog, brine, empty carriers, rollback and fuel fires. The tests distinguish inactive fire from absence of a deliberately aimed pack action.
- Real inputs in a private GameBootstrap player included keyboard shortcuts, a pointer click on the unaffiliated resident, controller confirmation and two controller cancellations. These were virtual devices. The final build confirmed a controller-selected flask after restoring the cancelled menu’s world state. It preserved the spare skin, fire clay and brine. A fresh Continue kept the paid dose, exact HP and wetness. No second rescue appeared.
- The restored one-turn fire naturally expired and left charring after another wait. An initial comparison wrongly assumed the last roll must be one damage. It rolled two and left 10 HP. The follow-up verified HP against the actual new damage in the log. That run rolled one and left 11 HP. The countdown predicted the time left. Future damage rolls can differ.
- The isolated traveler copy continued and resaved at tick 24337 with 11/43 HP, the same zone, position, money, 32 inventory entries and the tracked three effects on item 2075. The four production file hashes matched. No production launch or save migration.
- Apple M5, Unity 6000.3.4f1. The private Mac build completed with four warnings and no errors. These are functional comparisons with controlled conditions. No hardware controller test, performance benchmark, Intel execution or full regression. The public app remains at d77ca9942. Source and recorded play were independently reviewed.

**Separate finding.** On reloading the wading branch the traveler retained wetness and a burn at -0.35 intensity. The next wait caused one fire damage and left a positive 0.15. A subsequent wait ended the fire with charring. The dry comparison also took further damage. Investigate the reaction threshold and treatment eligibility together before assuming wetness means safety. The same playthrough exposed “You thaws.” This change leaves those two issues open.

**Lesson.** A visible condition should bring its direct remedy to the affected person. A nearby ground action can have a very different outcome. The test would have failed as a design if players still had to try the tile first or guess which flask would be used.

**Records.** The private run folder `~/coo-verification/runs/CombatDouse20261216` holds the design notes, comparison inputs, state logs, XML reports and isolated saves. The normal save and its copies are excluded from the repository.
