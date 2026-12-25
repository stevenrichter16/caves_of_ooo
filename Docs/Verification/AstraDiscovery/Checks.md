# Game checks and evidence register

## First revision · 24 December 2026 UTC

The original play and the controlled checks took place in separate applications. See the [game pins](README.md#games). The operator used ordinary keys and inspected the game's implementation. The explorers chose their own actions in their own saves.

**Soil and splash.** [734970e37](https://github.com/stevenrichter16/caves_of_ooo/commit/734970e37492f849930b7fe4b3a2b6c9f1f6734d). Repeat the first 60 taps with a Bombardier in each version. Plant two grass plots in the same row at x40 and x35. Stand at x34. Look east to the first plot, then fire east along a clear line. The ground was unprepared grass and no creature intercepted the shot. Both runs had rain in the HUD and a dry destination before firing. This is a controlled input comparison across two worlds, without a claim that every other variable was identical.

| View | Original | Revised |
| --- | --- | --- |
| 38, Examine at x40 | Dry | Dry |
| 42, lob | No turn advanced | Visible burst six cells away, tick 70 to 80, cooldown started |
| 51, x40 | Dry | 9 growing rounds of water, 39 until maturity |
| 59, x35 | Dry | Dry, 40 until maturity |

One of ten supplied rounds had already passed. A separate cold launch continued from the saved game. All 14 recorded checkpoint state fields agreed. At 11 the soil still had 9 rounds left. After ten waits it was dry with 30 remaining at 32. From x37, cast Conjure Rain at 46. Both crops now reported enough moisture, with 29 and 39 rounds to harvest at 52 and 60. At 96 and 109, each pile offered two gladroots. This supports a time-limited effect and an independent longer-lasting option. It does not show that B understood the trajectory.

**Cargo.** [1dc008491](https://github.com/stevenrichter16/caves_of_ooo/commit/1dc00849158552a9afaa6a89358032512e1f9a5a). Recover the cellar's fire clay, put both units in the small box and hire the porter on the standard route. At 127 the quote was 8 from a purse of 60. At 132 the porter held the box. X opened Examine at 133 without advancing past tick 910 or cancelling. Close, reopen and choose R at 139. By 156 the log confirmed the same box's return and the purse held 59. The carrier retained the earned pickup fee.

**Fire.** [9bcd48563](https://github.com/stevenrichter16/caves_of_ooo/commit/9bcd48563b042677e6f7131478a821fce69890f8). In the cargo game, reclaim a beam, build a campfire, add timber. At 156, 10 fuel, no flame, rest unavailable, 25/40 HP. A direct Kindle hit changed the log and the menu. At 161, 9.5 fuel, about 19 turns of flame, rest available, tick 990 to 1000, cooldown 5. Rest restored 15 HP. At 164 the player was at 40/40 and the empty fire no longer allowed rest. This checks a use for the flame beyond the ignition text.

### Verification

Unity 6000.3.4f1 EditMode, isolated project, game changes matched against the base. Initial failures and fixture corrections are in [Reviews](Reviews.md). The combined run passed all 857 distinct cases from 26 fixtures with a successful process exit. The coverage included targeting, obscured contact, crop time, ordinary watering, rain, lighting and cooling, finite fuel, placement, porter orders and existing menu controls. This was a selected regression run. The full project suite is much larger.

Each game revision first passed an A–B–A–B–A isolation exercise in two disposable products with 25 verified receipts and five clean exits. These letters refer to products in a technical check. All closed keyboard sessions below passed full [offline verification](Protocol.md#rechecking-a-recording). The counts include startup and shutdown receipts. The revised water session also saved once more at 62. Each new session restarts frame numbering at 1.

| Private artifact | Count | SHA-256 of receipt stream or named artifact |
| --- | ---: | --- |
| Base isolation, recorded proof digest | 25 | `a15af582ef1a566423ba1d515feec98d43e026fdc9a51ecbb50c532f0620487c` |
| Revised isolation, recorded proof digest | 25 | `e51bf9356e39e81388f5f6549ae5fcee17693b22e7d8f173014640dbb6162bca` |
| Combined EditMode XML | 857 | `1fde043d7077460eaa0b857f6952d7794893c557301298eb2c708369d6c22959` |
| Operator smoke | 8 | `bf4c1eba6e4f5600dc6fae2f35a1ebcef36561ec030a7aefb954ad19caf6ba91` |
| Water, original | 62 | `c78cf130ec41b55048ce64c65f839c37054c8095e11bf9174676490c419d8557` |
| Water, revised | 63 | `21cbcf06d4caa895073b0a202f44ea4a5f30fa642fa57d22f3872be1c2155970` |
| Water, cold continuation | 112 | `83c06e263a2957058a022cb1c644eb113299d0d60f70377ea9838a4e6c379bf4` |
| Cargo and campfire | 167 | `b651815258d579d5f0ee00e73a7889607f2e94e423cc4dcaaf5a0bbecc3163c4` |

The hashes are locators for the operator. External readers can check the code and EditMode fixtures. The private recordings, screenshots, responses and saves are omitted.

## Second revision · 24 December 2026 UTC

Game [61a1cab74](https://github.com/stevenrichter16/caves_of_ooo/commit/61a1cab74b42a7bf363fd0d0606d20e1b6600b15) includes the first revision. Each line below has a separate commit so that control, feedback, art and mechanical changes can be reviewed independently.

| Observation | Change and test |
| --- | --- |
| A's marked copy was hard to recognize after selling it | [Trade captions and details](https://github.com/stevenrichter16/caves_of_ooo/commit/e75e8844f2594161c243c1b67712ca025775d316). Sell and buy back a particular item. Distinguish otherwise identical blades. Keep the actual price and name as the key for previous transactions. |
| A direct fire bolt hit the tar seep for zero, yet a handheld flame could light a fire here | [Kindle contact](https://github.com/stevenrichter16/caves_of_ooo/commit/0cedf97490a6da8d3b63acd42d4c3387c93dd0d7). Exercise a direct strike on fixed material with and without moisture. Keep the underlying film distinct. |
| An earlier player had trouble using a wet and burning target for Rendered Steam | [Rite preview and resolution](https://github.com/stevenrichter16/caves_of_ooo/commit/b6ebc0151563d701075075c811d2562b35eb1aaf). Brew the flask from blastcap spore, ember fruit and bog sap. Use the throwing command, the real turn scheduler and the rite. Check a third competing mark separately. |
| B pressed the printed K for the spear and went up one row | [Pack shortcuts](https://github.com/stevenrichter16/caves_of_ooo/commit/683d676faa1eb948aba7b02601c85a18e035590d). Draw and dispatch the same letters. J and K still move. Make a real deposit with the chosen row and use Enter after the last shortcut. |
| Inventory icon coverage failed on three items in the base game | [Reuse existing art](https://github.com/stevenrichter16/caves_of_ooo/commit/dfe8894617182742e7577fc8b38c43f09004e9ed). Use a closed door, a wall and a storage box for their corresponding items. Existing atlas pixels are unchanged. The source generator's check verified 382 portable types, 36 storage owners and a fallback. |
| B could climb to the map while too frozen to move | [Interrupted climbs](https://github.com/stevenrichter16/caves_of_ooo/commit/61a1cab74b42a7bf363fd0d0606d20e1b6600b15). A manual attempt resolves one blocked opportunity. An automatic trip stops. Require a fresh input to leave after thawing. Check map, shortcut, local action and automatic travel. |

### Timing and evidence

The same thrown mixture could yield a normal hit or a pair bonus, depending on which actor moved next. In four constructed schedules the snake could act first with a head start, while a tie or the traveler's Well Rested speed advantage could let the caster act first. A normal hit took 5 HP. The stronger cast took the remaining 14 HP. Reading cost no ink, casting cost one. A separate case had both Wet and Burning present, but a third condition occupied a slot. The rite now explains what it spends. These tests do not estimate how often a player gets the window. No spell power, reaction order or action costs changed.

On the original game the operator drank a frost tonic on the same tile at which a separate crop check had ended. A step attempt did not move the traveler. The climb reached the map with 58% ice still present. Another step failed on the map. A descent returned to the field with 26% ice. Each vertical trip advanced 20 ticks compared with 10 for a step attempt. Full verification passed for the 17 receipts, stream `106a1e8ce74488773980b92ec1107f071738ceae90eac3326f25f00b4e544390`.

### Regression boundary

The broad Unity EditMode run passed 1,293 of 1,297 unique cases across 26 fixtures. There were no skips. Process exit 2. All 28 changed files under Assets matched the inputs. The same four failures also occurred on an isolated copy of [the original game](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) with no overlays. The case names and assertion messages matched exactly.

- `ComposableMovementPaymentTests.AttackingInPlaceDoesNotAttemptToEscapeAGrip` failed for both values of `rootedToo`. The grip was broken. The preceding check for an escape roll passed.
- `FlatPixelPropIconsTests.EveryIndexedPropIsARealFixedPropInsideTheAtlas` failed on WovenBasket. `PropsWithApprovedArtOrAnItemIconAreNeverIndexed` found the same nine entries on each game. The separate check for missing inventory art failed on the original and passed on this revision.

The original five-case XML has SHA-256 `10eb9f46e5cee6311350d3c4a5aa17d0042e5e80d25a0c5f014c002bbfd5facf`. The broad run has `25a28078ebfada02137f0aa0fde5c0b98f75bef8fd052406a08fc1600b4d1aaf`. These results cover selected fixtures.

A second, focused selection passed all 292 distinct cases in 11 fixtures with exit 0 and identical asset digests. It includes the four new climbing cases, four long-list input cases, trade, the hearth, inventory art, the rite and actual throwing tests. This selection overlaps the broad run. Its XML hash is `52b572f0807ef647c29559d8fac111ed0abcd08a0e5f111efbd79886afa961c2`. Five more verified isolation launches across two separate saves passed at the new pin, recorded proof `dd6bbb5eb9f7651183a0849617fd354b1c07be78876e86c17d75bd55aeb6fb7f`.

### Native follow-ups on this revision

**Climbing.** An independent Bombardier repeated the first 60 inputs of the crop control, saved and exited. After a cold continuation all 14 saved identity fields matched. An extra C put the operator into direction selection. Eleven untimed taps later, frames 2 and 13 matched on tick 80, position, normal mode, HP, inventory and the other recorded gameplay fields. The rendered pixels differed. This check compares travel outcomes. Drinking the tonic left 90% ice at 100. A step and ascent attempt ended at tick 120 with 68%. A step and descent attempt ended at tick 140 with 47%. Five more climb attempts each cost 10 ticks. At 180 there was 5% ice. At 190 the traveler thawed. The traveler remained on the original field tile throughout, with HP down from 40 to 16 after strikes and bleeding. A new ascent at 200 reached the map. The 63 and 34 receipts passed verification, with respective stream hashes `6904e9a7e0ffeee47377524109424d95b4569c62debcaea3d2f2d43c658aa528` and `cd83335d7f54352c22374d26eb6280d5f5d77749361496a9686577daf810f95b`.

**Trade.** A fresh Stormcaller marked a watering grimoire “Rain on oak” and sold it to a well-keeper. The narrow list abbreviated the mark. The sell question (69), the buyer's copy in trade details (79), the blocked purchase (81) and the funded purchase (91) showed the full mark and the underlying book. The book left the pack for 13 drams. The vendor asked 68. The 5 dram shortfall cleared after selling two dried meats for 6. The marked book was back in the pack at 95 with 1 dram left. Pack rows retained the mark. Pack F1 still uses the ordinary title and description. The transaction log uses the ordinary name. This says nothing about the trader reading or remembering the inscription.

An attempt to follow A underground found ordinary floor at the earlier staircase coordinates on this different seed. Keep the direct tar test in EditMode separate from an in-game sighting. The trade trip passed verification with 157 receipts, stream `e126314573e39cabc0cc69db7f9b4d05029a88364e43377f6ebdd7f21dd5073e`.

## Third revision · 24 December 2026 UTC

### Questions the explorers tried to answer

**Does water on a surface reach the roots?** [d51e50bca](https://github.com/stevenrichter16/caves_of_ooo/commit/d51e50bca1183e5b6a1d65e351dca19166a2ff4c) describes runoff on disclosed, exposed, plantable grass during rain. It stays quiet for a pool, damaged ground and existing beds. [2c9e57806](https://github.com/stevenrichter16/caves_of_ooo/commit/2c9e578069b4326c5fb21fd5f10d4812b902b8b2) lets Jet Blast wet exposed roots in its actual fan, using the same top-up to ten rounds as Drench Lob. A wall still blocks the jet. Contact with a private fire uses the existing cooling calculation for one evaporating measure. In paired tests an initial 160 degrees dropped to 120 and put out the flame. At 450 it dropped to 410 and the fire remained lit. Neither test spent fuel on cooling. No bottle, harvestable liquid or continuing series of doses appears. Public fires stay under their own rules. A lob's burst has different geometry. Extending hearth cooling to it still needs a wall and contact review.

**Where did 15 HP go?** [7c2cc2998](https://github.com/stevenrichter16/caves_of_ooo/commit/7c2cc299881e4ff7a53e37af733f90da300f633e). In a constructed case the actor threw a lightning tonic at a wet, brine-coated marlback scrabbler on a single brine pool. The original game's two passes could repeat a reaction on the same cell and exceed the budget of 32 reactions. A separate crowded example fired 47. In the single-pool case the first two identical 5 HP losses arrived before the first 4 HP status tick. The following world step killed the survivor. Removing the pool or covering all nine squares changed the result. This shows a route to the unexplained death at B 1844. The fixture does not reproduce the exact map or every surrounding actor.

The two passes now have one budget and one set of fired reactions. A new world step or nested cast has its own. The otherwise identical single-pool path is now **15 → 10 → 6 → 1**. The control with no pool is **15 → 15 → 11 → 11**. Each observed ground loss uses actual HP lost. Tests cover unseen actors, two visible creatures with the same name, a hidden fire source and a lethal hit. The first shock still has the thrower's identity. An ambient ground reaction on a later turn has no new claim to player credit.

**What can I do with a ceasefire?** [5db51c6c6](https://github.com/stevenrichter16/caves_of_ooo/commit/5db51c6c683a9fb795c35d563d90c11942022e19) gives the limit in the affected creature's turns, explains HP loss and shows the remaining time on inspection. Casting again cannot extend it. An ordinary peaceful conversation does not acquire a magical countdown. [3da0a29d0](https://github.com/stevenrichter16/caves_of_ooo/commit/3da0a29d064dc889265949e076f86c1c66c69597) allows a newly generated wayfaring merchant to accept the existing forms of first aid from a willing player. The merchant must also be willing, present and in need. A nearby active pursuer blocks it. A calmed attacker can provide an opening.

With the original merchant, the selected dose never appeared even in the safe case. With the change its presence follows the encounter. A real inventory action spent the player's dose and returned one empty flask. The world menu test charged one action. A new threat between listing and selection cost no medicine and no time. Other checks cover a healthy or distant patient, an active attacker, the merchant targeting an enemy, stock, purse, no duplicates on reentry and a saved world. Merchants receive no automatic treatment, extra HP or special protection. Existing travelers keep their saved abilities. Whether the first trader in C's game would have accepted help at that moment remains open.

**Did I actually return the token?** [1820ccb5c](https://github.com/stevenrichter16/caves_of_ooo/commit/1820ccb5c783588697d56e941fbd3513c736efe1) ties Belis's description, the physical name-token, handover, reward and later greeting together. Tests cover finding it first, accepting first, storage, loss before confirmation, releasing a promise and prior completion. Ordinary rewards still apply once. No item is taken from an already completed save.

**Why won't a sale fix the shortage?** [c36e0cc5f](https://github.com/stevenrichter16/caves_of_ooo/commit/c36e0cc5f151e897c30e79d76a4f991c24c317ee) gives Corvin a reply about thread and fish, followed by the option to change the subject. The dialogue test follows the same question the player asked and checks that it discloses no evidence of wrongdoing. Independent preservation tests consume an actual selected dose of pale salt on either species of perch. No trade price or house outcome changed.

### Combined check

At [c36e0cc5f](https://github.com/stevenrichter16/caves_of_ooo/commit/c36e0cc5f151e897c30e79d76a4f991c24c317ee), Unity 6000.3.4f1 EditMode passed **1,930 distinct cases in 51 fixtures**, exit 0, no skips. All 54 changed asset files relative to the original game matched the test inputs. Local XML SHA-256 `9477bf4c1c409a63fe28747429733a8bce4e3f82a435072ba6b26cb5d0695489`. Scope included menus, carrying, village conversations, first aid, travel, combat, spells, crops and terrain. This selection does not revisit the four unrelated failures described under the second revision.

Two early assertions about care inspected the wrong fields. The generic command handler returned success without setting the special commitment flag used for throws. The action's time field delegated to the usual command handler. After inspecting both paths, the tests check the normal result, the actual HP and inventory changes, the visible turn hint, the clock and the player's energy through the world menu.

### Following a consequence through the next turn

**Credit.** B had two contrasting Verdigris Bloom kills. The [new regression](https://github.com/stevenrichter16/caves_of_ooo/commit/35c808858fd529f00727d41135c05ad0b774b8f8) uses a wet target at 9 and 12 HP and a second dry target. The direct hit and the delayed lethal dose now each give exactly one kill and one award. This is a deliberate change to an earlier test expectation. The first source stays attached to corrosion through a second dose and save/load, as with shock. An environmental application that starts without a source stays unattributed. Source credit and disclosing a hidden attacker are separate. The unrelated rule for mixed liquid films is unchanged.

**Which spider?** A [preview](https://github.com/stevenrichter16/caves_of_ooo/commit/1757b423e8933fb6e0cffa2e711861dafda38c80) now includes bearing and coordinates for names that are repeated among the already visible candidates. Concealed, unexplored and out-of-range targets cannot cause the suffix to appear. This remains a reading of the current scene. It consumes no effect.

**How close?** An [empty campfire](https://github.com/stevenrichter16/caves_of_ooo/commit/1dc48880f4709d922075fd5f1b0e12751d3a76a7) can be burning and heating its neighbors after the useful fuel runs out. The test measures heat rather than assuming smoldering promises ignition. A [roadside meal](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a) is for an injured worker already passing beside the box. The tests follow an assigned porter's route beside the meal, two cells away and past a price the worker will decline. The hint changes. The actual routes, prices and clientele do not.

**Test record.** Before those changes, 23 of 327 cases failed with the proposed checks, including variants of the same condition. In the expanded run 994 of 996 passed. Two [zone tests](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Tests/EditMode/Gameplay/Turns/PlayerTurnZoneContextTests.cs#L18-L36) failed on the assumption that a solo traveler still points to the previous zone. Both produced identical failures on the unmodified original game, 9 of 11 passing there. The [earlier change for followers](https://github.com/stevenrichter16/caves_of_ooo/blob/825d53e202e320fa7482747df8972dc66fa40db8/Assets/Scripts/Gameplay/World/ZoneTransitionSystem.cs#L211-L220) updates the brain on arrival. Those cases stop before assessing poison damage. They stay listed as failures.

The first filter also missed a namespaced description fixture. A focused run including that fixture, separate from the above travel fixture, passed **989 distinct cases in 24 fixtures** with no skips, exit 0. Every one of the 63 changed files under Assets at [6ccaff529](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a) matched its test input. XML SHA-256 `0fb770c560878212ab5fa9a4f97a9fd598669a3c8b483a8718edb99e668bdde9`. The runs overlap. Do not add them to estimate coverage.

### What happened in a new game on the third revision

These are my own targeted visits on the [full third revision](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a). I knew what to look for. A fresh player finding something on their own is a separate observation.

**The name-token.** In Tine I accepted the errand at 266–268. At 324 Examine showed the nick and the name Belis on the item. Being beside it was insufficient for an ordinary pickup (327). Taking it through C, direction, G marked the first objective (332). At 373 the response distinguished returning it from abandoning the errand, although the small action label still read “Take”. At 374–375 the token left the pack, money went from 50 to 105 drams, the log awarded 130 XP and the speaker recognized both the name and the nick. An announcement intervened. When I spoke to her again (383–384) she acknowledged the return, the 105 drams remained unchanged and the journal showed a single completed quest at 386. The first letter after the level change alone would have been a poor check of her second conversation.

**Similar books, different actions.** I read four books found in a chest (34–58). Conjure Rain appeared with the five starting abilities at 62. Mending explained where the knowledge could help. The two other utility books announced knowledge of a rite without specifying a use. I could inspect an oven (230–231), but knowing the rite gave me no action on this one. This is a useful distinction between an ordinary oven, a damaged civic oven, a spell on the ability bar and a favor one can offer in conversation.

**A conversation made a difference.** On the same trip, Sill's disabled well named the person to ask (401). That person offered a purification rite in conversation (408). After I used it (413) the game described the limited duration. Drink was available at 416. The nearby still also offered to process brine, but I lacked the supplies (420). These routes have different conditions. A spell that turns any bottle into water would remove a useful distinction.

**Can the player see how long they have?** With a dog at 440–446 and a sari-snake at 475–477, casting Calm produced a truce. The view at 446 and the later Look showed 49 turns left. The log included a duration on Examine. The full panel at 443 and 477 did not. A check of just the text sent to the log had missed the discrepancy.

**A hot fire and a wet surface.** I carried timber out of Sumphold, built a field campfire in the next region and supplied it with 10 units (510–529). It was still cold. After Kindle, the display at 534 said 9.5 fuel and 19 turns. After Jet Blast at 539 there was water on the ground, a message about burning lower and a lit fire with 9 fuel and 18 turns. At 545 it still had 8.5 and 17. Wet ground alone is poor evidence of an extinguished fire. The running display did not measure the exact thermal drop. Compare the controlled 450 and 160 degree cases in the cooling tests.

**One jet, two plants and a change of weather.** I planted two gladroots at (59,22) and (61,22) and stood at (58,22). Both had dry roots and 40 turns of growth to go at 591 and 598. After a jet to the east (602), one displayed 9 turns of moisture and 39 of growth remaining at 605. The farther plant remained dry at 40 (612). I saved at 615 and quit. On cold continuation all 14 recorded state fields agreed, including tick 4190, position and zone. The closer plant still showed 9 and 39 (continuation 5).

After six waits, a passing shower and the disappearance of the water coating, the closer plant still had 3 turns of moisture and 33 of growth remaining (15). The farther one still showed 0 and 40 (22). Three turns later the closer plant was dry at 30 (30). Both were on ordinary grass. I cast Conjure Rain as it rained (32). Both now showed sufficient moisture, with 29 and 39 turns to go (35, 42). The report of rain running off made sense for the weather and sounded contradictory beside a report of rain falling on the same newly watered plants. This test did not include a tilled plot.

Both private recordings passed the full offline audit with a matching checkpoint. First segment, 614 taps, 406 advances, six zones, receipts SHA-256 `7df8357a4483e45092eea76e217a0b633fef56bd72ec01b6623d516ecea93bc3`. Continuation, 46 taps, ten advances, one zone, `8c0b7ffba59f2d284ffd067898ed4e416c940c11accc592bad35165a221a168d`. These are operator checks. Their time is excluded from the adventures.

**Follow the prediction to harvest.** A second cold continuation matched the 14 fields at tick 4290. After 28 turns the adjacent plant said one growing round remained (33). At tick 4580 the next menu contained two gladroots and the log reported the harvest (37). Nine turns later the far plant said the same thing (50). It produced two gladroots at tick 4680 (54). The jet bought exactly ten turns here. That is a reason to keep the difference between a short splash and a longer watering spell. The 55 taps, 39 advances, one zone, checkpoint and 57 batches including shutdown passed the full audit. Receipts SHA-256 `3c200e7188f7f901f2031a465a947ea23e3c453637ccd4215c313a96ce427bc4`. This is also the first end-to-end check of copy-on-write publication. A local display helper stopped after the first eight waits because of an argument type error. The recorded frame and the tick delta were checked before issuing the next, different request. No input was replayed.

## Fourth revision · who was there, what survived, and what the player could tell

**The two Holts.** I reproduced the duplicate casts at generation. The new policy gives the Threskers one home at Tine or Wellmeet and the Vex household one at Marrowstye or Sumphold. World seed chooses between the two homes. For seeds 42 and 4, visiting the towns in reverse left all eight residents' homes unchanged. A separate detached map did not take the running world's residents. A family that has already appeared stays placed, including after a resident dies. Saved towns are not repopulated. Existing duplicates in an old save remain. Restricting the two families to four towns changes where their stories can be encountered. Steven should review that choice.

The first version left a household absent if the chosen town was already built without it. Two save formats and a missing town reproduced this. An unplaced family now [considers the other village](https://github.com/stevenrichter16/caves_of_ooo/commit/352940e2f4dbc12772bdb7b3ff85968518501629). If both were already built neither is rewritten. A separate concern did not reproduce. After a well rite lapsed in Wellmeet, even explicitly requesting an unload left the other residents, a death and an unrelated item intact.

**People sharing a square.** In the investigator's Tine, Kess and Ostrel occupied (11,19) and the menu gave Examine and Everything (87). Removing loot tables from an initial reproduction separated the two people. Loading the normal stock before village generation with world seed 508292926 produced the overlap again before any game turns. The test deliberately uses the earlier cast assignment, since a fresh world would now place Vex in a different town. [New household arrivals](https://github.com/stevenrichter16/caves_of_ooo/commit/a169bb7d84e3bbf78665aad46078521ddc140f7c) avoid occupied and obstructed squares. This changes generation only. It leaves movement during play, full towns and existing overlaps as separate questions.

**Talking and reading.** A [visible response letter](https://github.com/stevenrichter16/caves_of_ooo/commit/06142c29671924724556059c84ed80adcb8672cd) during reveal now finishes the text and focuses that response. Accept still takes a separate input. [Utility grimoires](https://github.com/stevenrichter16/caves_of_ooo/commit/b54e351e200e74cc5a4c5adb73337da68d5a7114) identify a use on learning and rereading. [Examine itself](https://github.com/stevenrichter16/caves_of_ooo/commit/5c8cf09cda4b1e533a4545c59fcb1ae8c492ffa8) now gives the observed Calm duration. A [passing shower and a spell](https://github.com/stevenrichter16/caves_of_ooo/commit/fd08e068d367d5f502685854d5a5a89b6f15f83d) are identified separately even when both are happening on one square.

**Test record.** On the original game the 19 door and renderer tests stopped at setup. Isolating [the actual session](https://github.com/stevenrichter16/caves_of_ooo/commit/f622e4f3f565515f1a712689291719e3f75d35f4) unblocked all 15 door tests. One 3D content census still failed on both the baseline with the same test edits and the changed game. GleanersWellSteward and GleanersSaleBox were missing. That separate failure is outside the 2D run below.

Six of 34 initial checks failed on duplicate households or letter selection. In a separate test of the third release with proposed tests, nine of 18 failed on shared squares, book directions or the modal truce time. The first version of the relapse fixture selected a different family in the earlier build. I corrected the fixture before counting those nine. The three saved or missing village failures were in another run of 25. The simultaneous shower test first saw the old wording. All four diagnoses have passing cases in the expanded run. In a new two-turn check a fresh fire lost 0.5 fuel on each turn and took exactly one cooling dose on contact. Its light and cooking heat both survived.

At [5c51efbcd](https://github.com/stevenrichter16/caves_of_ooo/commit/5c51efbcd2939f51346232e62f1629c827828915), **1,205 distinct cases passed in 40 fixtures**, no skips, exit 0. All 80 changed Assets files matched the pinned inputs. XML SHA-256 `67396092fc2d206ffc7748c03a76c7ce01ed344e0b959ede680158a2f80ed527`. This includes the 15 door checks. The intermediate reading run passed 486 cases in 12 fixtures at [5c8cf09cd](https://github.com/stevenrichter16/caves_of_ooo/commit/5c8cf09cda4b1e533a4545c59fcb1ae8c492ffa8), all 79 files matched. The checks overlap. These results do not measure how often a new player will find the revised interactions.

### Friendly fire after a mistaken dismissal

An explicit targeted melee skill already asked about a non-hostile target. Consuming rites went straight to dispatch. On 12 of 171 initial tests the handler was already waiting for effects to resolve when a confirmation was expected. The [rite change](https://github.com/stevenrichter16/caves_of_ooo/commit/d2058819f12fe6e3f218bad9f930accebcdb0b97) consults the same visible candidates as the optional preview, then rechecks the people and their cells on confirmation and inside the command. Invisible contacts can still be hit. The question offers no advance information about them and does not predict damage. No question is needed about a book with no ink. The preview, the rites and nearby movement skills have distinct code paths.

All **171** cases passed with the change, including cone, line and radius, hotbar and ability manager, clear shot, several exposed neighbors, no ink, an unseen occupant, free cancellation, actual consumption on confirmation, and replacement during dispatch. The two fixtures at `d2058819f` matched all 84 files. Exit 0, XML SHA-256 `3b73dbca903fd0557fad3efa597915c80be349b37b48faf9b235d7662c1318f5`. The existing agent games still run on their initial releases. A never saw this new question.

### Walking into a person under Calm

Eight of 198 checks failed before the [change to contact and directed attacks](https://github.com/stevenrichter16/caves_of_ooo/commit/05520dae3dbb1be430da2156e931c33fc939b0b8). Movement could land a blow on a visible, personally hostile target under an active truce. Flurry and Vault had a related problem. The question is about breaking a **current, visible** truce. It leaves ordinary combat, the duration of peace, and the cost and consequences of an intentional strike in place. Enter confirms a bump attack. Y would conflict with northwest movement. Pressing or holding the same movement key must not count as consent.

All 198 passed at [05520dae3](https://github.com/stevenrichter16/caves_of_ooo/commit/05520dae3dbb1be430da2156e931c33fc939b0b8), 88 matching files. A separate controller test caught another case. Automatic defense chose the peaceful target in the presence of an active threat. With [the targeting change](https://github.com/stevenrichter16/caves_of_ooo/commit/cc712f00b6f1741a03efc2a8d86623f03ac316a4) the active one takes priority and intentional directed attacks still work. All **620** cases passed across 17 fixtures, all 89 files matched. Both runs exited 0. XML SHA-256 `bc5a63f2abdc35e5fb03c99779c3a01bb8b96497ade1cb8c082ec12106748ae5` and `be72f86d3fb6abb9ca3757728f97f1fdda0d8c3ab62f7bd29ea3278738d3ad18`, respectively. The suites overlap. A played the original game throughout this episode.

### A second lesson for sale

In five of six new cases the shop failed to distinguish a known lesson from an unfamiliar one. The [change to the buyer's view](https://github.com/stevenrichter16/caves_of_ooo/commit/c6e03a17e564a9edce67d3e7901f7e635781a614) uses the same property or skill as Read. The selected goods, their details and the individual purchase question can flag a familiar lesson. Blank pages, unfamiliar books and a skill known only to the seller do not count. A copy with a lesson does. This is advice, so a buyer may still pay for a duplicate.

At `c6e03a17e`, all **311** cases passed across nine fixtures. All 91 changed files matched, exit 0. XML SHA-256 `50a1b0276667d0a7c159c4e03951c75f8bda94e1fe0becdb2ffc6dd7a44d1fa8`. The reading and pricing rules are unchanged.

### A small find and a different count

- At [d4e57e032](https://github.com/stevenrichter16/caves_of_ooo/commit/d4e57e0323e784102ac61576b8c4b4be5b42080e) Quillhold's shrine can be examined. A worn stone offers a detail about the person who used it. In both generated towns (seeds 64 and 1729), a visitor stepping onto the stone earned no credit. The player's own steps counted either before or after starting the search. The next quest check moved to the report stage in all four cases, even before the description was added. My first fixture had inherited an empty quest registry. I isolated the real quest file before drawing this conclusion. Reporting to the pilgrim is still necessary. We do not know whether A will find the pilgrim.
- At [f86b336d6](https://github.com/stevenrichter16/caves_of_ooo/commit/f86b336d68a64bfd31df9be02ea797ee04bae55b) the journal explains why a lesson on the page does not enter the closure count. Four tests compare active and completed lessons in both displays against an ordinary closed promise. There is no scoring change. The count also includes some business begun outside a formal quest.

### A misleading rejection and a shortcut worth protecting

- In three cases two carried marlback bodies reproduced D's incorrect missing-item message. The test checked the selected body was still in the pack. Preparation rejects it because it lacks the relevant item tag. At [2f81aff9e](https://github.com/stevenrichter16/caves_of_ooo/commit/2f81aff9eed3fc45b74fadbf480c071ca1810f2c) unsuitable deposits explain what the sale box, freight box or receiving shelf accepts. A removed item still fails ownership. The same material and capacity checks apply.
- At [88ee10dc8](https://github.com/stevenrichter16/caves_of_ooo/commit/88ee10dc841633fd05e8673f0b316081236d378e) a test of the existing steward replays the **question** D asked in an independently generated district. It starts with a cleared glade, seed 64, a measure of prepared lining and a seller standing either at the stairs or on the marker. The test damages the wall immediately east of the post through the destruction system. Each time the proposed route changed from 24 steps each way via the northwest to 21 via the east. The stale quote failed, the fresh quote worked and the steward actually moved 21 times each way. A single 16-dram payment became available at pickup. The well still needed repair. No route code was changed.
- D's initial 30 steps each way differ from these 24. The live scene used fire clay, different occupants and a series of impacts. The controlled result supports the mechanism. It does not reconstruct each position in D's game or establish that spending the time to breach a wall is economical. Even without a net time saving, discovering that another actor uses the opening can be valuable.

The combined run at `88ee10dc8` passed **863 distinct cases in 16 fixtures**, exit 0. All 98 changed Assets files matched. XML SHA-256 `364955488cd172bd4fed5552d7638960275ff23beae3cce5c7ced6f83bf6fea9`. A preliminary filter used a file name where a partial class had a different name. This run used the class and verified every fixture.

### Where there is a second chair

A returned to Corvin at 6585–6591 with Maren's offer. In the running game, his decision had effectively been made when **she** spoke. We reproduced it in the conversation choices and found a second entrance that still invited the same testimony after a decision. Three initial checks failed. At [ad809c0c7](https://github.com/stevenrichter16/caves_of_ooo/commit/ad809c0c7862455cb897c8016a3b08d56af61e5e) her proposal makes an answer possible. Telling Corvin what Holt saw, entering negotiations, asking for time, delivering the answer and asking again have different replies. Walking away from the question leaves it open. The checks include both sides of a save and a fresh runtime. **83 cases in three fixtures** passed with all 98 changed Assets matching and exit 0. XML SHA-256 `3b052c4a32aa6e36cf62079d723e5507eded01c06f1fb631ea852fee78bcc91e`.

This is an agreement to meet. It does not stage a meeting or cause a shipment. The player can still report what happened without arranging a deal.

### A witness or a book

A looked for the key. C was concerned about naming Holt. The original story described the key and accounts, with no objects to pursue in these villages. At [b0f904244](https://github.com/stevenrichter16/caves_of_ooo/commit/b0f90424434b78a923d7e596a864b93a6aeed22d) Senna's satchel and Maren's account box use ordinary containers, a matching key, a lock and a readable book. The objects can be found without asking Holt. The line about a spare key requires the seeded pair. Corvin can hear evidence from the book after a real reading. Simply unlocking, taking it away or opening a conversation does not commit the player.

- Two map seeds put one pair in the selected home, none in the alternative, off reserved cells and without a new movement block. The functional checks use a controlled village, remove Holt and exercise the wrong and right key, the Read action in storage or from the pack, returning from a save, backing out and citing the figures. They cover approaching Holt before losing him and working entirely without his help.
- Six initial failures. The first attempt to exercise the new route used a minimal actor that couldn't do the relevant inventory work. Repeated with a real player blueprint. **181 cases in six fixtures** passed with all 101 changed Assets matching and exit 0. XML SHA-256 `505d02db5c4848f88aa67194d497f941b4dc99a8a8e87178cc9f6424fc90e6d8`. The inventory index reuses the existing codex frame.
- **Design decision to review.** Citing the book before receiving testimony uses the authored BypassHolt outcome. That adds two to the house's internal corruption score, including when Holt is gone. After hearing him, the book can substantiate the report without naming him, with no bypass cost. There is no evidence that a player could discern this numeric difference. A promise of discretion and the cost of neglecting a witness need separate consideration. We have no spontaneous play through this new route yet.

### A whole area or a whole stack

- At [c29eff2e4](https://github.com/stevenrichter16/caves_of_ooo/commit/c29eff2e43f6702ffff939f1960f831d20c86c77) the disabled Set down line now says the whole area is protected and suggests trying open country. In the old version the same misleadingly local reason appeared both by the cellar and farther away. We changed only that reason. Local obstructions, owned places, settlement exceptions and biome rules retain their own checks.
- At [1d0355438](https://github.com/stevenrichter16/caves_of_ooo/commit/1d03554382f0de374dd45c5f5e20038897e52ae9) cooking from a carried stack says how many will cook **in all**. On a stack that can actually be separated the hint names the existing Separate one action. In the tests, splitting one off and choosing that piece over a campfire or burning barrel produced one toast and left three raw. The grouped menu distinguished three carried fish from one of two stored fish and preserved personal marks and the correct box. A single item still cooks in one step. These are presentation and choice tests. We did not put four sheaves back into D's pack or establish that D would have acted differently.

The first two pairs of cases failed on the wording in the older menus. In the revised game, **989 distinct checks in 24 fixtures** passed, exit 0. All 107 changed Assets matched. XML SHA-256 `b490ece488750676ee285e8b6a8be3b032076e76141d02a5ee3f3df6184daa1d`.

### The missing cards

A [legacy check](https://github.com/stevenrichter16/caves_of_ooo/commit/8c111e0e5ee74abf69c21a8212aac72b36cdee17) also covers a village with neither of the newly placed containers. After a legacy save and load, Holt can testify. His directions to the satchel and the option to cite an unread written account stay unavailable. Repeated conversation cannot obtain the testimony twice.

C [read a pamphlet](Histories.md#a-pamphlet-on-the-floor) and checked the journal without advancing time. In two earlier failing cases, the same work line still asked for the reading, from either the ground or the pack. Waiting a turn with the pamphlet left on the floor suffices. At [a0c4fa83b](https://github.com/stevenrichter16/caves_of_ooo/commit/a0c4fa83bf7331a501fee65458b07207d42a5b7e) a free read that already meets the work condition shows **Already read. Journal updates next turn.** The line stays open if a delivery is still competing or the document needs additional endorsement. Viewing the journal grants nothing.

Four further comparisons with the old journal exposed a separate problem. After the report became available C was still looking for the cards. At [44807e535](https://github.com/stevenrichter16/caves_of_ooo/commit/44807e53522bae34aedd9d01a109ce5f94b28692) the journal says one approach is enough. The alternative now distinguishes asking for the cards from delivering cards in hand. The finished work row identifies the reading when that was the route actually credited. We checked both sequences with the issuer, including keeping the delivery route open. No cards appear automatically and neither option pays twice.

**Verification.** At the latter revision all **817 cases in 30 fixtures** passed, 109 changed Assets matched, exit 0. XML SHA-256 `756ec413c7c889638737e845692f88acc33dae8db9ad3467ac740a8fb4181321`.

The earlier, overlapping 850-case selection had six failures. One was a missing source directory in the isolated test copy. With all 14 original Codex files supplied, all 14 document-source cases passed. Five W2 content cases also failed identically against the original game. Four assume expiry at 910 instead of the configured 9010. One expects older wording about Harl's family and day three. We left these unrelated differences open and excluded that fixture from the 817 above. The initial and original-game comparison XML hashes are `196957fe0eb6ca78c593f580e949c25643f002a18f476df66a1c66fd8b3ac674` and `c0cf41fd9dde0509fbbb15ebbd9e887bcf0b3c11d5a753a63a7684af60fb164e`. The comparison also carried two test-only overlays to check the journal and copper line.

### Which part of a conductor was still live?

[B's line of pipes](Histories.md#an-electrical-puzzle) led to a reproducible defect. We threw a cold electrical mixture by a run of one, two or six copper pipes. On the original game the single fixture stopped. Two and six were still relaying the same pulse at the 24th update. In a separate wet four-piece circuit, one unit repeatedly doubled, reaching 8192 in one insertion order and 4096 in the reverse order. A raised piece could also relay to the path under the next section. The play record alone couldn't tell us that. Five original checks failed on duration, amplification or level.

At [a35770683](https://github.com/stevenrichter16/caves_of_ooo/commit/a357706832e9195a4b36fd07dceace072cb84f43) the object effect retains its progress, previous conductor and any moisture amplification. It can cross four contacts on the same level, the existing metal propagation distance. A pulse cannot immediately feed back up a wire or collect a fresh doubling at every wet junction. New input can power it again. The original damage attribution remains. We checked both insertion orders and a real save and load on the way to the fourth and fifth contacts. The visible object description distinguishes the separate charge on the ground below.

**A mistaken prediction in the test.** I expected no damage to a bystander five squares beyond the first pipe after the immediate shock. On the revised game that bystander lost 4 HP on the next world step. With no object updates at all, the same nine charged squares were still enough to produce the delayed hit. Removing one connecting pipe stopped it. Twelve more world steps caused no further loss. The earlier guard against two reactions on one tile in one resolution lets residual charge survive into a new resolution. This is a reason to preserve the delayed hit. The two fixes address separate things. The original history is still on the earlier game.

### An interrupted commission

In three first checks the payment and salvage matched the ledger. The examination failed to say why. Adding like pulp merged the two portions and both went back to the ground with the wheat. Unrelated pulp stayed in the tray and the original supplies went to the ground. In either case the extra ingredient invalidated the paid order. The cook kept two drams.

At [06d8dc889](https://github.com/stevenrichter16/caves_of_ooo/commit/06d8dc889ef3bf00d78c1a1b0bf085156a0ca690) the tied tray mentions adding ingredients. On interruption the pan keeps an explanation until a new commission. A nearby customer who can see it also gets one log message. We checked a distant customer, a fresh job through completion, current and saved standard prose, alternate text and both ingredient cases. No change to who owns the stock, the delivery time or price.

**Verification.** All 436 cases in an intermediate electrical run passed. The subsequent combined run covered 38 fixtures and 790 distinct cases, with 785 passes, no failures and five ignored memory-allocation measurements. This Unity runtime did not detect the test's retained 4096-byte allocation. There is no allocation performance claim. Unity exited 0. The stricter local wrapper reported nonpasses for those five skips, all in FlatPixelKitchenServiceTests. We checked their exact names and reasons and matched all 114 changed Assets against [06d8dc889](https://github.com/stevenrichter16/caves_of_ooo/commit/06d8dc889ef3bf00d78c1a1b0bf085156a0ca690). XML SHA-256 `388b33fa5aee6f0e1afd11aee69618ee29e8a54bf81683d3fcb40ca27e0369c9`. Separately, nine collection checks and the inventory art index check passed.

### Reading the book first in play

I used a new character on [06d8dc889](https://github.com/stevenrichter16/caves_of_ooo/commit/06d8dc889ef3bf00d78c1a1b0bf085156a0ca690). I knew what to look for. At Tine the locked box resisted my attempt without a key (56–57). Examine gave me the blue thread (60). I greeted Holt without taking his account. Senna's satchel held the matching key (73–75). I unlocked the box (83) and used 1 to read its book without taking it (86–88). The key and the stationary book were different pieces of evidence.

Maren offered no way to discuss what I had read (156). Corvin did (200–201). I cited the figures without naming Holt. Corvin said he would speak to Maren (203), then had an answer about what would happen next (205). The game did not stage that meeting. After saving at 207, closing the game and continuing on the same product, all 14 checkpoint fields matched at tick 1270. Corvin still offered the aftermath and no second settlement (5–7 of the new segment).

I reproduced a separate Look problem. After starting a conversation through Look, I could walk well away with the white cursor and sidebar still pointing to the former position (164–207). I tried again with Corvin after the restart. At the same person and location, direct Chat returned cleanly to play. Chat through Look left the cursor behind on both Escape and Farewell (8–27). Opening Look again and cancelling cleared it.

### Same box, two pieces of ground

I harvested three sheaves and cut two trees for six timbers. The pickup list and Focus agreed immediately when I took a hatchet from a pile (118–119). I made a box from four timbers. On grass in the starting area, C toward open ground offered no placement (282). In the pack, the disabled Set down row explained the **whole area** was protected (289). At (40,12) on map 10,9 the same box had a set-down action to the east (344). Setting down took one turn. Three eastward movement attempts took no further time and left the box at 14/14 with instructions to use C (350). There is still a difference in discoverability between the ground and the pack.

**Two servings cooked separately.** I used the other two timbers to stoke a campfire. At 309–312 I saw that the cook action would use all three sheaves and how to separate one. Separate one was available in the pack (322–323). When I went back to the fire I had two choices, x1 and all 2 (328). I selected x1. The pack showed one toast and two raw sheaves (331). This took the clock from 3090 to 3100. I stowed the two raw ones in the box farther north (354), traveled away for timber and returned. I fed a second fire one timber, then cast Kindle at it. The box offered to cook one of two at the fire to the north and return the toast to the box to the east (411). I checked the contents (415). One raw, one toasted, clock 3790 to 3800.

Both recording checks passed, including the last saves. The first had 206 inputs, 123 advancing time and 208 captures. The second had 416 inputs, 224 advancing time and 418 captures. These are informed checks. The explorers received no information about these routes.

## Fifth revision · the difference between something nearby and the chosen target

### Could the meal light the coals?

**Yes, in a reconstruction.** In [6adfbb687](https://github.com/stevenrichter16/caves_of_ooo/commit/6adfbb6879621b8bf3e81f5f4f5cb1d035a1f15b) the test uses a real torch charge, a cooked meal, pickup, 14 material and tile turns in the pack, a drop and a turn next to the fire. It omits enemies, player navigation and world travel. Both on grass and at a steam vent, a cold meal and no meal left the campfire at 25 °C. A burning meal ignited it in either location. Fuel was still necessary for cooking. A flash on the unfueled fixture was insufficient. This supports the mechanism D proposed. It cannot identify every contribution to the original ignition.

My first setup omitted the organic reaction data. It produced a useful warm station at 212.5 °C without the visible blaze. The extra comparison with the real rules raised the intensity and reached the flame threshold. The carried item retained its two turns, spent one on the ground, kept its remaining turn through another pickup and spent it after a second drop. A separate save test started with two turns of burning already applied and recovered both. These ten checks leave open the balance question of how long an ember should last in a pack. I kept the interaction.

### When personal safety depends on the target

- [d18e19533](https://github.com/stevenrichter16/caves_of_ooo/commit/d18e195339316727533fddbc412392a9d304d25f) gives C then period a self-target while burning, for one water or clay. Pour still targets the ground. A stale rescue cannot spend the dose or select a second burning thing. The pack route stays available.
- [0182f8343](https://github.com/stevenrichter16/caves_of_ooo/commit/0182f8343e5d32c11afc162d5be6ed239cab5a87) distinguishes a tree that is too hot to chop from one still burning. The temperature limit and the yield are unchanged.
- [0971e18a6](https://github.com/stevenrichter16/caves_of_ooo/commit/0971e18a6cd77a48ba490a16f6faf9a441ccbf4b) uses the same eight-cell limit for a fire and a repaired resting place. The warning names a visible threat and mentions a temporary Calm when applicable. Unseen hostiles give only a general warning. No new locations, counts or names are disclosed.

Two cases initially failed in a ten-case check. The later run through [6adfbb687](https://github.com/stevenrichter16/caves_of_ooo/commit/6adfbb6879621b8bf3e81f5f4f5cb1d035a1f15b) passed 1,046 of 1,050 distinct cases in 23 fixtures, **exit 2**. All four failures in GantryGuestClothTests also failed with the same messages on the original game. They concern older greeting expectations. All 123 changed Assets matched. XML SHA-256 `ca87ad8228b2edd42e9e9f56c3be99cc626083393135eb0df09cfdfb01b32805`.

### Returning from a conversation

The four new comparisons reproduced both Look failures and passed both direct routes. [fd1b63ae6](https://github.com/stevenrichter16/caves_of_ooo/commit/fd1b63ae62d39e3c63f22cb6fa88dbfb96408d78) releases the cursor when Chat takes over. Cancelling a menu before entering Chat still returns to the same Look cell. All four passed. Ten other tests could not begin the throw preview on either revision. Their reflection call was missing a sixth argument. I supplied the absent launcher as null without changing the assertions. The expanded run, including dousing and throw previews, passed **409 distinct cases in ten fixtures**, exit 0. All 125 changed Assets matched. XML SHA-256 `51ce451375884c7940957ec313dd7e47046414640c0a543906c1bf25a64e35e3`.

### A living giver could be renounced

D could see a living warden two tiles east while the journal counted his job as lost. The same check guarded R, which renounces every lost act and removes the quest. Three new tests reproduced the false loss. The older test with a genuinely absent giver correctly allowed renunciation.

At [a554b29ee](https://github.com/stevenrichter16/caves_of_ooo/commit/a554b29ee6a0849250d796d8af2e719a01dcc107) a loaded issuing place remains a prerequisite for declaring a loss. Check the same living ID there, with the traveler or elsewhere in the same world's cache. A name, occupation or old party membership cannot stand in for the person. No new zone is opened and the journal keeps the original hand-in place. A mixed ledger kept the traveler's job and renounced only the genuine orphan after a serialization round trip. A local warden traveling with the character could still take the repair back at Sill and the player could report it. Away from Sill the transaction was unavailable and the oil stayed in the pack.

**Scope.** That last check uses a real Sill job and a local warden. D recruited a guard outside town. Ownership of the offer is a separate question. D did not need to press R to demonstrate the incorrect message. The destructive consequence was tested in isolation.

All **259 distinct cases in nine fixtures** passed, exit 0. All 127 changed Assets matched. XML SHA-256 `e952f6e4655830608a95d2183047271462ed3690a2eb9ecbc26b05c2a5419bae`. Test runs here overlap earlier runs and must not be summed as independent cases.

### Two offices · [9b2ee4162](https://github.com/stevenrichter16/caves_of_ooo/commit/9b2ee4162fdf6f65f989e2a490ccd719476e7417)

A merchant camp generates a warden with trade goods and no posting in Sill or Slip. Three added cases failed before the change. In both towns this guard acquired the marker for the resident's work. In a reconstruction of an accepted job the visitor also handled its status. Separately, a resident recruited in Sill could offer the oil repair away from town. The two negative checks for completed stages let a missing site qualify. A fourth test reproduced that invitation with both items in the traveler's pack.

Only *The Watch Lantern* and *East of the Well* now require a local posting. We checked the marker, Chat, accepting, refusing, payment and reporting. Trade remains available to the visitor. The oil choice needs an active local lantern in one of its two repairable states. Take a real local warden away and bring them home and the job still works. We gave older work the visitor's ID and brought both items to the resident. One ward oil spent, recipe retained, one payout. D later did this in actual play on the earlier build, including finding the second person without direction.

All **448 distinct cases in 17 fixtures** passed, exit 0. All 132 changed Assets matched. XML SHA-256 `94383ed250c1c113e6d8baf4b10b98972c5c84bbacdecced0937aff226e73c10`. Four existing tests now give their simulated local wardens a town. The check of all four stages supplies a real active site. The original assertions still apply.

### When only one warden survives · [b346b798e](https://github.com/stevenrichter16/caves_of_ooo/commit/b346b798e47108d5c14e531108958b9b7853ffc2)

We removed the original visiting guard while leaving an eligible resident in town. Before this change R could discard both the Sill and Slip jobs as lost. The earlier check protected work for a particular living person. These two jobs can be handed to someone else holding the post. The ledger now asks if an eligible living warden can return to that office, with the same loaded-home prerequisite. It retains who offered the work. A living visitor and another village's warden cannot keep an otherwise impossible job open. A local recruit on the road can come home. A successor can take over. With nobody left, the journal describes a vacant post and R works once. This is a controlled test. Both guards were alive in D's encounter.

All **472 distinct cases in 19 fixtures** passed, exit 0. All 132 changed Assets matched. XML SHA-256 `e5af393904300a0690bcb6cc3746595f53171859e992875947d7998b7b1bbac6`.

### Approaching Maren first · [7960fb038](https://github.com/stevenrichter16/caves_of_ooo/commit/7960fb038b131819e132c7c4ca739e86758a749a)

At 156 in the fourth build I could not ask Maren about the book I had read. All eight new versions of that conversation failed at the same missing opening. The new line mentions the blue thread. It requires the game's Read action, an open decision and a ledger that can still be used. Opening the lid or carrying the book is insufficient. Read means the game opened the document. It cannot tell whether the player read every line.

The traveler can leave rather than make an offer. After a proposal the game preserves Maren's question over Continue. Corvin alone can agree. With both sources a traveler can use Holt's testimony while leaving the written figures unreported, or cite the book. Going to Corvin with a direct report can still resolve the dispute without committing him to an appointment. The player can take his answer back once. There is no new buyer NPC or delivery.

**Decision for review.** Holt's admission and acknowledging him are distinct in the authored dialogue. The acknowledgment is what actually records HoltConfides. To preserve that choice, an exit during the confession leaves BypassHolt available on the written route. Citing the figures then has the same two-point cost as never talking to him or losing him beforehand. Hear him out and thank him before the decision, even after making the proposal, and there is no such cost. No new penalty is assessed merely for reading or for proposing the meeting.

All **187 distinct cases in nine fixtures** passed, exit 0. All 132 changed Assets matched. XML SHA-256 `54ecff870224d8dea869b90b8172971bf23dd9a8976ce94221f20c8aab279d88`.

### A shattering blow · [4cb842b27](https://github.com/stevenrichter16/caves_of_ooo/commit/4cb842b27fad633b738d08cac1537d814253dc0e)

At D 5658 a creature with four HP died after a hit for three. At 5663 the dead creature was still selectable. The original material handler sent neither a killer nor a location to ordinary combat. The zone is required even when there is no attacker.

I fixed a Kindle roll at three against an ice wight, once with one HP and once with four. A first roll of four killed outright and missed the interesting case. In the corrected comparison the original game passed the direct kill. Six fracture checks failed on missing source or zone, including Ice Lance against a glass scorpion. A seventh failed on the missing explanation of the damage to a survivor.

The revised direct hit and the fatal secondary hit each finish the encounter once. In separate checks the same cast leaves a healthy wight with 14 of 24 HP, and at four HP shows just one point lost to thermal shock before death. The one-hit death and two-hit death drop the carried key at the impact point and award the same level-adjusted XP once. An unnamed heat source and an NPC both remove the target without paying the player. Hidden heat damage stays hidden. Freezing passes the caster only at onset and leaves no status on a dead target. No change to brittleness, damage or the ownership of a spreading fire.

Removal exposed two dependencies on the old location. A neighboring heat probe stayed at 20 degrees instead of 27.5 after Kindle. The second of two contacts in one cell missed its heat when the first died. Remember the impact square and each cell's original contacts, excluding new drops. For Ice Lance the first water test omitted the tile reaction catalog. With the catalog loaded, restoring just the old Ice Lance code again left the water liquid under the removed scorpion. The revised lance left ice. These are tests using the game's spell events and world rules. D's own history stays on its earlier build.

All **501 distinct cases in 21 fixtures** passed, exit 0. All 136 changed Assets matched. XML SHA-256 `059ba39f80114a3422b231fdd9d2276f0169a0d177bb2c107d51aa2c96d6917e`.

### Books in the walking lane · [999cf672e](https://github.com/stevenrichter16/caves_of_ooo/commit/999cf672ef1fd3c83754b9b81c443acaa15ece16)

C 10359 called the spill an accident. Investigator 33 also hit a chest while traveling. C could see the end of a burst but could not see the intermediate hits in time to change the remaining taps. Even the first individual step at the stocked village chest took it from 14 HP to 13 in the original input tests. That happened in the starting village, a different village and the dark.

**Decision for review.** Walking into ordinary chests to strike them is an existing control. A newly generated village book chest now carries its own marker and a visible name. Walking into that fixture keeps the turn, the contents and the chest. A visible blocker explains C once. An unseen one stays unnamed. The real C and Look menus each default to Open and retain deliberate Break. An ordinary chest given exactly that name and those books still takes damage. No changed permissions for a chest in a previously generated village, no retroactive identification by contents and no new immunity to spells or fire.

All **249 distinct cases in 13 fixtures** passed, exit 0. All 138 changed Assets matched. XML SHA-256 `ad425905a2af149123263ad47ddafc7fb60fff28902de8ab39c605cad6ba14bb`.

### One slot, three coins · [b36cf4e09](https://github.com/stevenrichter16/caves_of_ooo/commit/b36cf4e097753ac0085f9045a2cdbba67b272327)

Investigator 57–86 encountered “the Maren’s account box” and “the Senna’s satchel”. The messages were combining a fixed article with a complete name. A box with three coins in one stack and a second closed box reported “2 item(s)”. Both observations were reproducible. The ordinary single apple also produced “1 item(s)”.

Opening, locking, unlocking, deposit and taking now follow the article convention in Look. On opening, count the stack of three as three things and the closed box as one. No count from inside that box is included. The picker still shows the number of occupied places, now labeled as slots. A refusal remains a refusal, unseen NPCs stay quiet, and a deposit that fills a slot still fits the same number of things.

All **428 distinct cases in 20 fixtures** passed, exit 0. All 144 changed Assets matched. XML SHA-256 `e051246e42fa815d74d88aa8619eb56777aaeed251dd8b6739576653cc1e00a6`. The tests check the actual lock, inventory events and log. The picker label still needs a visual check.

### The stone golem · [6e0d5366d](https://github.com/stevenrichter16/caves_of_ooo/commit/6e0d5366d7570806c4d3ab18bb079558ece941fa)

A's second session, 3249–3263. The armor penalty had already turned the golem into a dark letter. A second splash then changed the floor under the letter to a dark backing. Across the two views, 100 of the 112 dark letter pixels were still present and 12 lay under the wave. In the later view the most frequent remaining letter color and the background gave a relative luminance contrast of about 1.15 to 1. A saw enough to keep fighting and used Look. This is a readability concern. We did not measure a perceptual threshold.

The production renderer reproduced the change from limestone art to backing, with the same armor tint. Plain temporary water now preserves ordinary limestone, sandstone or shale. Flat actors with a visible front layer keep the wave below them. The normal full mark returns when the actor moves. This doesn't change concealment, reveal hidden occupants, clear charge, change a permanent pool or change the underlying liquid.

The original renderer failed 11 of 15 focused cases. The revised renderer passed all 15. **297 of 299** distinct cases passed across seven fixtures with all 148 changed Assets matched. The two failed transitions from cave to surface were reproducible with the original game scripts. Both exceeded the texture limit described below. XML SHA-256 `c95ba81be6abbb96991052ac65ff43dae64811ffe67e65bb1413db50cbd97726`. These checks observe the tiles, tints and transforms submitted for drawing. They do not establish how visible a golem will feel in another live fight.

### The barrel on the shutter · [ddd3f4b1a](https://github.com/stevenrichter16/caves_of_ooo/commit/ddd3f4b1a1eb2d4a01a9f681540b11edf6424ab2)

Unity's headless renderer reported a maximum dimension of 8,192. The original surface texture was 512 × 10,176. That accounts for two transition failures on the original scripts. The earlier 299-case XML contained only 80 executed cases from a travel fixture declaring 802. This is why the later, larger check is important. There is no report of the Mac players hitting the texture limit.

An offline check drew both complete palettes into memory and compared every frame in slot order by RGBA, including blank ones. The first repack to 1,024 × 5,088 fixed the size and moved a drawing error from one place to another. A 1 × 2 barrel used the mathematics for a single sprite. Its bottom was being drawn one texture row backwards, over an open shutter on the original sheet and a corner of the kitchen on the wider sheet.

The corrected painter gives identical bytes with either width. The SHA-256 of 20,840,448 bytes is `8522eea4a58d561de6ff39bc1eed7aacebd97f13d5a4160392563f85f925b5be`. Among 6,784 logical slots per light level exactly two changed from the original in each. Frame 4420 regained its opening and 4453 regained the 280 missing pixels of the barrel. The other 13,564 day and night frames match. Total area, tile size and logical indices are unchanged. The comparison used a disposable test probe. The committed regression checks the real painted pixels, the seam and both possible spill sites.

### Choosing a patient on a crowded tile · [fc8e080fa](https://github.com/stevenrichter16/caves_of_ooo/commit/fc8e080fa0bfdaba587248868f9261b3cfd37856)

At D 7074–7085 the player chose the bear, reached a meal picker without a recipient and spent a toast on Nerrel. No recipient changed during the transaction. The cell-wide collection offered a different person's paid actions on the selected creature. The submenu then replaced the recipient with the item's name. Repeating on the original game scripts failed the single-food and multiple-food controls, showed six meal rows instead of three for one of two companions, and described the two toasts remaining as if both were shared.

Specific target menus now filter first aid and meals **before** counting and grouping, and again when reading the choices. The list names each patient. The generic pile and the pack can still show all their available recipients. A ground pour still works under a creature. The log names the unit spent. Controls exercise C and Look through the native input handler, moving the intended recipient, a hidden patient, two companions with the same name, unavailable medicine and the actual action and serving paid. This does not make feeding a wild creature possible.

**Wider check.** All 156 changed Assets matched [fc8e080fa](https://github.com/stevenrichter16/caves_of_ooo/commit/fc8e080fa0bfdaba587248868f9261b3cfd37856). Twenty fixtures executed **1,652 distinct cases**. 1,648 passed, three allocation controls were inconclusive and one earlier Lampwell expectation failed. All 804 travel cases ran. The three current-thread counters could not detect an intentional allocation, so they cannot establish an allocation budget here. XML SHA-256 `6a61d9b9a241f6a11c6e32a6ee11b10415d4a4c6399ae306ee97f2c60837ab44`. With the palette fix alone on the original game, all four exceptions recurred. The Lampwell test was [written on 17 December](https://github.com/stevenrichter16/caves_of_ooo/commit/74b50fdab05c58983f797c20ae0b70fe42a53eb6). [Three days later](https://github.com/stevenrichter16/caves_of_ooo/commit/5c2b78b845150fcce5b826540e550efb8d7dfd0e) Lampwell gained a separate grass treatment on the same texture. The name of the sheet alone can no longer establish which site is in view.

At [7f133254f](https://github.com/stevenrichter16/caves_of_ooo/commit/7f133254f3b1e5867f0ace21637dea5ad5e4caba) the same Lampwell case verifies the specific field grass frames, excludes wild reeds, then changes the site's profile and rejects both layers. The other depth stays excluded. **41 of 41** focused cases passed, including those controls, the actual input routes for the bear case, the cave and the barrel. All production files and selected tests matched. One unselected campfire test source was from the base game during separate brine work. No new allocation conclusion. XML SHA-256 `63a74fdd92b5c326298ca5cbc8c975b13e2df1bf0f6eac11762fbd1ed8c3a482`.

### Heating a spill and cooling a fire · [8caeb1859](https://github.com/stevenrichter16/caves_of_ooo/commit/8caeb1859ce063795ad2bd1d95f557dd157d317a)

[C 9415–9425](Histories.md#a-salt-pan-of-ones-own) put 12 measures of brine beside the player and used Flaming Hands. The log reported empty space. The surface produced steam and all 12 measures remained. The controlled pour and cast reproduced this. The surface coating reacts separately from the liquid in the pool. Converting the steam to salt for free would leave the original 12 available for the same process again.

[D 5320–5341](Histories.md#a-flash-across-the-brine) fired past a single poured measure. Reproducing the line of fire with the real targeting query and Kindle selected the natural pool three squares away, left its temperature unchanged and preserved both the near unit and its coating. Later D used four measures to cool a fire. The temperature fell, and all four were spent. The game called them water. None of those trials was the separate distillation recipe.

Nine of twelve new cases failed on the previous scripts. Three cooling messages named the wrong liquid. Six cases hit a misleading empty-space line or the wrong verb. The revised message names the actual cooling liquid and keeps the distinction between lowering and extinguishing. A cast without a damageable body now describes the ground. It mentions new steam or embers only for a player with the square in sight before and after the cast. Checks include an existing cloud, an unseen reaction, oil, a creature, empty ground, a changed flask, surplus liquid and fuel. No change to the two spells' costs, salt production, line of fire or recoverable amounts.

All **471** cases passed across 14 fixtures, including distillation and the earlier 41 controls. All 159 changed Assets matched. Exit 0, XML SHA-256 `3e735112faceb8544120c385ef3b327a4e96bb65233465664673464e775d52c4`.

### How many times can I quench this? · [061f7f562](https://github.com/stevenrichter16/caves_of_ooo/commit/061f7f562e6413f1eaf478e100a753652367559d)

[A's second coating](Histories.md#the-last-coating-and-an-old-name) was allowed. A third was already blocked. The forge guide had the limit. What was missing was a record on the actual weapon. Combat now shows the number used out of two and any real loss of maximum durability. The ready action labels the last quench, preserving the cost beside it and the on-hit information in the highlight. This can help the player who looks before committing. A chose the weapon and confirmed in one request.

The old name doubled its leading “frost-quenched” and cut off the end of the blade's name. Both old and new weapons can now read “twice frost-quenched” when the first two descriptors match. The stored string remains byte-for-byte the same. The distinction matters because [stacking](../../../Assets/Scripts/Gameplay/Items/StackerPart.cs) compares it directly. A repeated word on its own doesn't qualify. The wearer keeps the label and each separate on-hit roll.

Twelve of fourteen checks failed before the change. Afterward a saved dagger test correctly produced acid, where my test expected storm. A second failure caught a probe that waited for “You quenches” to throw an exception on publication. It now waits for “You quench” and retains the exception and rollback requirements. **631 of 631** distinct cases in 21 fixtures passed, including the dagger, controlled reforge, two sets of effects, refusal of a third brew, low or absent durability, mixed adjectives, pack and examine checks. All 167 changed Assets matched. Exit 0, XML SHA-256 `695ee799f092d8a442f8f2f28f0f0848c18b56abc6d7e9bdc8f02c406fa428cf`. The exact fit of all possible names and hints on a live display is unmeasured.

### What did the second measure buy?

[89806539c](https://github.com/stevenrichter16/caves_of_ooo/commit/89806539c9d92fd4791c84fa5fd6f34e3c2d3a29) uses the same benefit calculation as the preview, bounded by the growing time left until harvest. After a successful payment a disclosed plant now reports what that measure added and how much water remains. If existing moisture already covered harvest it says so. No new watering rule, time cost or yield bonus. Unseen progress stays private. The log still cannot show someone what a payment will do before they press a shortcut.

Five of eight new cases failed before the change. The 287 crop and related cases passed across 12 fixtures. A weather file name selected no fixture. The five concrete weather, collection and seasonal fixtures passed another 128 cases. Both runs matched all 168 changed Assets and exited 0. XML SHA-256 values were `e4d6ab32eea1917f2cf90cfa47f3b069f0df16b5f893ab8f20d4289818445411` and `325abd9aa9efc020c19cdfb251ced47aec898180253462dd4fe20f434614e319`.

### A title instead of pack order · [f101afd37](https://github.com/stevenrichter16/caves_of_ooo/commit/f101afd3772f01299e24e3a2c2894e8d952ffb9f)

[D dropped two books](Histories.md#the-book-on-the-bottom) to name a third. The scribe now offers only carried, available originals by title, including personal marks. The free study copy teaches the same lesson to a reader, has no casting supply and stays out of trade. The original, mark and charges stay with the lender. Standalone calls without a named selection keep choosing the first available original.

The menu binds the original object and its lesson to the displayed choice. There is no new save data. An unavailable, replaced, ambiguous, renamed or changed original cannot silently substitute the first book. A stale offer refreshes the list. Reordering the other books is harmless.

The old dialogue failed ten new cases, including offering just one choice with four originals. The first ten and four existing checks passed after the change. The final run included two more tests of fourteen originals in the scrolling dialogue. Both the last marked book and the way back were reachable from the keyboard, with the last book under the correct pointer position. One extra test used a book ID requiring escaping. **480 of 480** passed in 21 fixtures, all 173 changed Assets matched and the editor exited 0. XML SHA-256 `5fde492e76e94d81dc946b480786becc30cadc661ce269cc409be05b42e2d3ee`.

These checks used the real authored conversation in EditMode. D encountered the earlier wording. A study copy doesn't grant a companion a new move just because it was lent. A separate concern is that the baker and lantern keeper can each accept any eligible grimoire copy at the appropriate stage, while the well keeper checks for a particular lesson. No change to those transactions here.

### What the warden last thought · [c0449babe](https://github.com/stevenrichter16/caves_of_ooo/commit/c0449babe4c9611f21eaa8f27cf1e4222f64aa1d)

D used T while a cook fled a fight. The cook looked peaceful but still appeared shaken (7490–7497). This needn't be a contradiction. A more telling line was a warden still “closing on” a viper after its death. A focused reproduction removed the chase, checked the cleared target and rendered the real sidebar. Both the out-of-view warden's name and the old chase text still appeared. The test failed on the heading.

The [brain](../../../Assets/Scripts/Gameplay/AI/BrainPart.cs) keeps the last thing it said. The [chase](../../../Assets/Scripts/Gameplay/AI/Goals/KillGoal.cs) can end without replacing it. The same thought can remain through several later activities. The heading now says “LAST THOUGHTS” and T's guide says it covers the area. No change to the characters, AI, roster, order, visibility or dismissal of goals. In a crowd, the number of further entries can still appear without the names.

**229 of 229** distinct sidebar, controls, glyph, inspector and HUD cases passed in 12 fixtures. All 176 changed Assets matched. Exit 0. XML SHA-256 `dd4ead9384d3b95a1cfce5251ad07cb0c280b73d839cbd3bf252dd47c910b867`.

### A promise and a watch cord · [A's two visits](Histories.md#two-visits-to-edden)

**The cord.** Before [d35aeb58e](https://github.com/stevenrichter16/caves_of_ooo/commit/d35aeb58e322c6ed31f42b24668027fe43c655a1), three new checks failed. A search through all 71 scene objects flagged 26 descriptions by wording. Reading them identified three more to change. The 29 replacements keep the evidence a traveler could use and remove directions to the builder. The stored descriptions remain available to recognize an unchanged older object. The component IDs, placement and art stayed the same. Checked the cord's action, actual Examine text, a personalized description, a missing table, an open door, prices and an older world loaded from a save.

**The promise.** Before [03eab1a10](https://github.com/stevenrichter16/caves_of_ooo/commit/03eab1a10df533cbf2d8e8ccb05bfbbbacc33524), seven of fourteen targeted cases failed at the missing option. Now all fourteen pass. Reading Edden’s question commits you to nothing. Agreeing to speak for him starts the errand in either order. Hesta is the journal contact because she receives the answer. Both the consent and the destination survived saving. The ordinary refusal, revocation, checks on the two people and one report remain in force. This doesn't rewrite either character’s opening line. All 182 changed Assets matched. Exit 0. XML SHA-256 `5a812e5d1f1230b658142ac67cf8b754278b065d916fdf122b675f3be6a35576`.

**Wider check.** The updated rest test still forbids naming an unseen threat and checks the exact eight-cell rule. **389 of 393** distinct cases in 23 fixtures passed at [03eab1a10](https://github.com/stevenrichter16/caves_of_ooo/commit/03eab1a10df533cbf2d8e8ccb05bfbbbacc33524). Four Gantry greeting failures exactly matched those in the 25-case test on the original game. Both exited 2. XML SHA-256 `4610066fd2c24ba3c4b953cdd4011e4367c2a3950562691518390a07af34a56b` and `df23956444cb6c97e1e6db08c1f24aa4324974d1256a0f8e22a830a6f05c5b75` respectively.

### The load on landing · [5f7748ab3](https://github.com/stevenrichter16/caves_of_ooo/commit/5f7748ab3c23aa1ad25cc65b51ec8a1e8df82f74)

I kept the [move and follow](../../../Assets/Scripts/Gameplay/World/DragSystem.cs) behavior D [predicted](Histories.md#a-beam-on-the-other-side). Five new checks use a real fallen beam. The offset leap works, including the two-cell pull on the next step. Ordinary walls already permit Vault and the next step can bring the beam across too. The sealed archive blocks the leap. Release or a blocked destination for the load leaves it behind, restoring speed. No second beam appears. A level change wasn't part of this test.

The rerun includes [the host's current offer and refusal](https://github.com/stevenrichter16/caves_of_ooo/commit/5effd3e1778e47d051c50842d565467bf64b217b), the guest right, the two Morrowfast content fixtures, hauling and archive access. **182 of 182** distinct checks in eight fixtures passed with all 183 changed Assets matching. Exit 0. XML SHA-256 `5b1d7100cb5bda6f269001c8b4f78fc558490ac6e7c3618d40d77bfe5e625f66`.

### Which did Kindle hit? · [a568b324f](https://github.com/stevenrichter16/caves_of_ooo/commit/a568b324f4d98164d17230988a5fe5c4bd929151)

Before the change, [the fire on sheet ice](Histories.md#a-cooking-fire-on-sheet-ice) failed in either order of placement in an isolated reconstruction. The ordinary single-cell [drawing order](../../../Assets/Scripts/Gameplay/World/Map/Cell.cs) put ice at layer 1 before the campfire at 4. First contact followed that order after checking creatures. Aiming named the ice. The game command hit the ice. The existing code for lighting coals never ran. D sent the direction with the cast, so the intermediate forecast wasn't an offered view.

I first checked the final log line and found magic practice there. Checking the contact across the action's log along with the real temperature showed six failures in nine cases. All nine passed after the change. Kindle can now reach a finite campfire immediately above otherwise inert ground. The first cell still wins. On a square by itself the same sheet of ice still takes the bolt. This change does not implement ice melting.

**560 distinct checks in 14 fixtures passed.** Included zero and full fuel, both orders, the formatted aim, a hidden fire, a new creature after aiming, a wall, exposed brine, flammable tar, peat, Arc Bolt and upper-level and multi-cell coverage. Exit 0. All 185 changed Assets matched. XML SHA-256 `e04c00718cf40861a2f0563428f56620a46fc34b9b6f48ed3694fb7b95a4932e`.

### Leaving a campsite · [fde4507b6](https://github.com/stevenrichter16/caves_of_ooo/commit/fde4507b656eed2b42a10f8a7deb00f28c581e3d)

[A wanted to take back a fire](Histories.md#what-to-give-freely). Free to build meant no materials. It still cost time. The field fire had no corresponding action for removing it. Ten of thirteen initial cases failed on the missing option. One early iteration also omitted the menu row. Later I fixed the test for burning by using the entity's effect entry point. A charge test failed on the material rule. I checked that the real wooden fire refuses charge, then used a conductive variant to exercise the refusal to clear an electrified fire.

The player can clear an empty field fire when it has come to ambient temperature. No fuel, no light and no burning, freezing or live charge. Public cooking sources and portable hearths don't qualify. Nothing is refunded. Selecting clear through Interact advanced the clock by the same interval as building. Using that same offer on another fire cost nothing and left it standing. Other cases cover an item saved and restored, a change of position, refusal by the surrounding action, fuel added in a callback and the original ice left below the player. This is an input-handler check in Unity. The explorer kept the original game.

**1,090 distinct cases in 11 fixtures passed.** All 187 changed Assets matched. Exit 0. XML SHA-256 `99c20ca9936c33991b6943483f822450eeccb830e2926ea94f8aa19956c4e28e`.

### Marks in two different hands · [1399cb85d](https://github.com/stevenrichter16/caves_of_ooo/commit/1399cb85d40384777cd374dcd362467f2ed4c9c9) and [7d19705f2](https://github.com/stevenrichter16/caves_of_ooo/commit/7d19705f2b9bb14a4c370ec2e2d55f00253d8b98)

[A's gift](Histories.md#what-to-give-freely) and [D's sword](Histories.md#what-became-of-the-bear) still had their marks. Two readers left them off. All nine initial cases failed on those omissions. For the two-club control I had to mark the first club before supplying a second one, or they stacked.

- In the game input test A's route through the label editor, Drop, Interact and Examine now reads the inscription beside the compost row. A color on its own also survives. The short glance stays short. Neither a hidden occupant nor a filled vial's contents are made public by adding a mark. Controls include a replacement, a move and an invalid label.
- The companion report uses the mark on a transferable item, including when equipped. We can tell apart the two clubs through loan, equipment and return. A last-second change to a name cancels an out-of-date report. Other shop stock stays private. No item or combat properties change.

**457 distinct cases in 17 fixtures passed.** All 190 changed Assets matched. Exit 0. XML SHA-256 `761480c355bf6711c9c222950e33c575bdb76f1f0ef606f2e5653ed8c4d57877`.

### Which hit spends the bonus? · [eab4098af](https://github.com/stevenrichter16/caves_of_ooo/commit/eab4098af36c59c0ab309fd1cc89c27a1dd8359d)

[D asked the question twice](Histories.md#a-circuit-in-the-bog). The first attempt is a good control for the later bear fight. The player spent 7 HP. In the command check the +14 survived Ground Surge across a real copper pipe. The next Arc Bolt hurt the peat bog and spent the bonus. There was no case for a balance change.

Seven of eight initial tests failed. A pipe and a surviving destructible both produced the diagnostic that all targets had died. The log counted a hidden target. Even a completely immune creature got the same “leaving 1 crackling” as the susceptible one. Those two casts used the same successful random roll. On the resistant creature the damage was zero and the effect was refused.

The revised log distinguishes passing over terrain from a direct hit using the same condition that spends Ley Tap. A fully resisted direct hit still counts. The summary only reports observed contacts and accepted charges. The mixed case crosses a pipe and two bodies. The visible body and the unseen one both receive charge. Only one appears in the count. Hiding the caster also suppresses the summary. The diagnostic for a line of dead creatures no longer describes intact scenery. Other attacks and their own messages are outside this check.

**378 distinct cases in 15 fixtures passed.** All 195 changed Assets matched. Exit 0. XML SHA-256 `3498dba36d42a9dfce8ff56d10fc12ecf204515b0ac2e2a068e0f1ae666a8c38`.

### A sign for the catch · [b4dfa9097](https://github.com/stevenrichter16/caves_of_ooo/commit/b4dfa90977a6b8417192c5e4dafd7de0293015bf)

[A's trap and separate box](Histories.md#a-free-meal-at-the-water) turned up two more places a name went missing. The item saved correctly. Placing the trap made it non-takeable. The menu only knew how to read a placed **store**. The two Examine views both left off the mark. Conversely, the box was takeable and visible in the menu. The open heading expected an installed container.

Seven of eighteen initial controls failed. The label survived setting down, picking up and putting the very same trap back down. Separately I saved the placed item through its token graph and checked the restored item's identity, held state and label. The revised menu, announcement and text description read a visible mark, including a color alone. Handing over the trap removes the player's claim. The reader omits the sign for that fixture, for a foreign marker and for an ambiguous duplicate label. The open box still needs its own access, visibility and location checks. The mark grants no access or food. No traveler has been made to read it.

The fishing checks used the actual carried and woven kits and let time advance. Reading a projected catch leaves it available to collect once. A separate input check reconstructed a visible, player-held trap with the mended name and used the real Examine reader. The same reader kept inscriptions on a body, ink and an empty flask without changing their ordinary names. Orrit's stock and the existing long pack shortcut tests ran too.

**1,359 distinct cases in 24 fixtures passed.** All 198 changed Assets matched. Exit 0. XML SHA-256 `f77b3e89b17d6f3beace655a9fa295bff91847bd8aaeffe62f9cd6fe07c59c1b`.

### Standing next to Nell · [dcb9275c4](https://github.com/stevenrichter16/caves_of_ooo/commit/dcb9275c4e56e45e4b72f58a3ec03994b231bd7c)

[The second job](Histories.md#the-courier-standing-beside-the-counter) made a useful comparison possible. I used the real field order, staged the loaded courier and traveler at the edge, waited for her ordinary turn, crossed with the game transition and let the runner work. I moved the seller to (22,14) and checked that Nell had arrived at (21,14), that the counter received the **same** bulb and that payment brought the seller to 58 drams. I then followed the input handler from the two menus through the same order. I corrected one test that had opened the Look selection without activating its cursor before running the comparison.

| Action after the crossing | Original game scripts | After change |
| --- | --- | --- |
| Interact, no reload | Out of reach | Job accepted |
| Look, no reload | Out of reach | Job accepted |
| Interact, save and load | Job accepted | Job accepted |
| Look, save and load | Job accepted | Job accepted |

The [offer](../../../Assets/Scripts/Gameplay/World/WestBankProduceOrderPart.cs) checked the person and distance. [The reach check](../../../Assets/Scripts/Gameplay/World/MorrowfastSceneRuntime.cs) also checked the town's index of owners. The town knew its local courier but had indexed the residents while Nell was still in another zone. Loading rebuilt the index. In the changed game a successful crossing invalidates that one transient index. The next lookup uses the usual town rules. This also works when Nell goes ahead alone. A blocked trip leaves her in the allotment. Acting across two tiles is still out of reach. Each accepted second order advanced time and left the purse at 58.

**Six cases with identical test code.** Original [6f9349af2](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) plus just the test file passed two. The same setup with only the crossing fix passed six. The wider research branch had the same four failures before the change. The revised **220 cases in 13 fixtures** all passed, including checks on both blocked landings. All 200 changed Assets matched. Exit 0. XML SHA-256 `ddf9395654f79bdc541cdcde5d8c46fefe5a388f27901451b71014baf072c4bf`.

### Making room for the road watch · [c461955a3](https://github.com/stevenrichter16/caves_of_ooo/commit/c461955a3a5aef7c34b0371b90ab2211c3cf6726)

A [kept coming back to this post](Histories.md#a-box-across-the-boundary). A test from a **carried** camp box failed to find a single installation at the real post at (43,1). The fixture that had already proved a signed shift could survive closure had supplied an installed marker. It bypassed the problem. In eight fresh test worlds seven had a post. A temporary probe found one to three candidate squares apiece after setting aside the town prohibition while checking the other constraints. One world had no post to check.

I made a read-only duplicate of A's first checkpoint to look at the actual layout. Loading the copy let a test character try stances with a supplied kit. There were six candidate squares around the post at (45,9). The copy and original still matched after the tests. No explorer acted in these checks.

The revised rule permits one installed box within two steps of the working post at Sill. Both have to be visible. This excludes interiors, the patrol, the withdrawal lane and both directions of recorded roads. The other placement checks still run. A box elsewhere in town can still be dropped. The notice describes a common stance in reach of both.

**A second constraint mattered.** In the copied layout the desk was licensed, the worker free, the pledge valid and the money available. At the same clock reading, (45,9) gave no route or offer. At (44,8) both succeeded and I could book a shift. Personal relief uses the post. For hired work the character can be in the way. The new notice and the signing and closure hints on the post say to keep it clear.

The permanent [tests](https://github.com/stevenrichter16/caves_of_ooo/blob/c461955a3a5aef7c34b0371b90ab2211c3cf6726/Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Relief.cs#L92-L261) install a kit, license the watch, bid once, reject a repeated bid, leave, reload and advance two days. The named guard earned two drams and returned. Tests also cover loss of sight, a changed or hidden post, an occupied site, revocation during installation, moving a box and trying to add a second. These prove a possible route through the systems. How obvious it is and how many layouts afford it remain open.


**Verification.** All 20 focused cases passed. The 204 changed asset files matched this revision. The first wider pass hit a 1,400-second runner timeout before a report. No cases from the interrupted pass count toward the result.

### Looking on the table myself

A took a job at the Drowned Ledger, checked the reading table and eventually found the page on the grass. I tried it independently in a continued game on [06d8dc889](https://github.com/stevenrichter16/caves_of_ooo/commit/06d8dc889ef3bf00d78c1a1b0bf085156a0ca690). All fourteen saved fields matched on the first returned game view. I knew the NPC, the clue and where else to look. The experience came from the game.

A sari-snake struck me on the way in. I cast Calm east. The message at 34 put a limit on the truce and warned that lost HP could break it. I got past. At 51 the sorter explicitly placed the tenth recension's survey sheet on the reading table. At 59 the acceptance was visible. Beside the table at (18,5) I selected the table and then *everything here* (71–72). Just the table and a stone floor. At (36,14) I tried Interact southeast, on (37,15). The survey offered Read (104).

The two readings remained distinct on the page. The tenth wrote that the child faced the tree line. The next hand suggested a turn toward stake nine. At tick 4540 I had the open text at 105 and the [pending journal entry](#the-missing-cards) at 107. At tick 4550 the journal marked the reading done and directed me to the sorter (110). On the way back I overheard that the line now followed the tenth's numbers, even the blank at ten (118). For stake eleven the sorter used only the second hand's reading (126). The character collected 25 drams and 1500 XP without using repair materials or fighting the maw-toads. The three level announcements correspond to the jump from level 1 to 4. A separate test should protect this reading route alongside the physical solutions. There is room for a partial or opinionated witness.

**Recording check.** Tested [incoming capture staging](https://github.com/stevenrichter16/caves_of_ooo/blob/1ba9ee17e3d233a94a74ac9349877af4e3a29457/Tools/Discovery/incoming.py) in this separate run. All 133 inputs, their independent pre-input screenshots, all 135 captures including start and shutdown, the 32 published views and the save passed offline verification. Thirteen pre-input captures matched the immediately preceding screen exactly. The other 120 retained their independent bytes. All native files retained separate identities. I saved at frame 134 and shutdown matched that state. This run stays outside [the explorer totals](Records.md).

### Who used the hut?

**No one claimed either of the two offers at the indoor box.** For [C’s shelter](Histories.md#peat-edge) I compared a read-only copy of the last save with the sealed source before and after inspection. Two separate inspections loaded the same save at tick 58660 with C's [9bcd48563](https://github.com/stevenrichter16/caves_of_ooo/commit/9bcd48563b042677e6f7131478a821fce69890f8) game code. I checked all eleven changed assets against that revision. Each run added one private inspection method to an existing test file. Neither advanced the clock.

* At (35,12) the box held eight stacks, including the inscribed contract, the marked trail hut plan, three dried meat, a healing tonic, a flask, boots, a torch and cooked meat. Eleven panels, the open east door at (36,11), the unoccupied bedroll at (34,11) and the awning at (34,12) survived.
* The free meal ran from tick 11200 to 35200. The bed ran from 15000 to 39000. Both original grants remained with no visit recorded. A [successful visit](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/RoadsideOfferPart.cs#L195-L202) removes the grant and leaves the latest worker, day, service and fee on the box. This latest service can be replaced by a later visit. A meal can also leave a separate food note. The continued presence of these particular expired grants is stronger evidence than the absence of a name. An ordinary creature could still enter the hut.
* At the farm I found the same outdoor box at (36,11) and the same assigned frame at (36,13). I compared their identities with the inventory receipts for departure, recovery and second placement. The new free meal still referenced dried meat. Issued at 27520, expired at 51520, still present at 58660. This says nothing certain about the earlier paid offer after C moved its box.
* There was a stone wall on **each** of the three squares immediately north, northeast and northwest of the farm box. C had predicted that. East, west and the three southern neighbors had grass. The [longer spar](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/FieldSitePart.cs#L230-L252) could reach these five at the checked position. Eight is the number of directions assessed at that site. The [survey](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/FieldSiteCoverage.cs#L177-L196) includes changeable obstacles. None of this is a probability. No recorded attack tested that arrangement. The [specific snake encounter](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/FieldSiteEncounters.cs#L6-L55) belongs in Stump Basin.

**Who could eat?** The [visitor](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/RoadsideVisitorPart.cs#L38-L94) needs an active journey, access, a suitable duty, need and funds. The meal also requires an injury. An asking price of four drams exceeds the one-dram limit for that service. The [bed](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Installations/RoadsideHospitality.cs#L106-L131) needs a worker on the roll itself at night. Neither offer sends anyone down a different road. We cannot tell which condition prevented a visit here.

**Was there a road?** I checked the same copy twice more, again at tick 58660 on the same game revision. For each [published walk](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/World/Travel/EstablishedRoadPart.cs#L8-L29) I counted all recorded steps on both legs inside each of the two local maps, then those within one square of either box. Across the six walks the first count was already zero. The single journey still present at the checkpoint also had no steps in either map. The four people with roadside buying behavior were elsewhere. All four had zero purchases. The six [trade connections](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/Economy/TradeFounding.Network.cs#L21-L29) don't include a promise to serve every settlement.

**What could a player notice?** At that tick I found 149 cells with some remaining [traffic wear](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/World/Travel/RoadWearPart.cs#L13-L24) in 5 of 53 cached maps, including Quillhold and Tally. Neither camp map had any. This measures the saved traces before the [visibility and ground checks](https://github.com/stevenrichter16/caves_of_ooo/blob/9bcd48563b042677e6f7131478a821fce69890f8/Assets/Scripts/Gameplay/World/Travel/RoadWearPart.cs#L170-L192). A footfall on grass can leave no qualifying mark. Some marks fade. Some travelers are in no position to eat. The site choice is a strong possible explanation for the unused offers. The last save cannot rule out an earlier walk, diversion, missed opportunity or unmet need. The two further reads also preserved the tick, map count and source bytes.

### Where the page and the spare stakes belong

**Two layouts of the same camp.** In two new Drowned Ledger visits, an assertion that the page should be on the table failed. The tables were at (16,5) and (17,5). The page appeared at (42,9) in both. In [1b765d4a5](https://github.com/stevenrichter16/caves_of_ooo/commit/1b765d4a5bb6ed136d7df14c4253a7bf2a6446d2) both visits passed. The check retains the body, reaches the survey by ordinary interaction, reads it and tests the resulting choices. It also exercises fallback for a missing, hidden, crowded, blocked, unrelated or ambiguous table. Existing loose papers do not move.

**A comparison with the original game.** Among the same seventeen groups, 725 of 730 original tests and 747 of 752 revised tests passed. Five failures matched by case and message. Four expected a price to expire after 900 ticks. Three quarters of a [day](https://github.com/stevenrichter16/caves_of_ooo/commit/0c8340ae282ad3169562c6828f83cf736f100c11) is 9,000 ticks. The keeper now speaks about Harl's family and the third day. I [updated those checks separately](https://github.com/stevenrichter16/caves_of_ooo/commit/0cf259bfc077f01638bab52bfa08c6e2845c6294) to verify the last active moment, the actual expiry and the current dialogue. No change to the deal or the oath.

**A returned to the stakes after taking payment.** Three of six new checks found misleading advice after repairs. In [39bb0e60f](https://github.com/stevenrichter16/caves_of_ooo/commit/39bb0e60f7458456c430ecff105a03a34965536d) the advice follows what is left at the installation. All 120 cases in the three affected groups passed, including a lasting repair, a temporary patch, expiry, salvage and another fixture that has a use after repair. The two readings on the survey are still in disagreement.

### The route to the forty-third choice

[Willow’s stick](Histories.md#willows-stick) was the forty-third choice before a back row. All six new list checks failed before [c53ce4b2a](https://github.com/stevenrichter16/caves_of_ooo/commit/c53ce4b2a0b25293a8526c6282428e056e5f4026). Page Up and Page Down now move by a screenful. Home and End reach the first and last scrolling choices. A forge's finish stays in its own row. The controller's existing right-stick direction does the same paging. No wrap at the ends. Moving between options costs nothing.

A first test with 44 items all called “supplies” predicted a particular place for the forty-third item added. That fixture was wrong. Equal sort keys don't preserve insertion order here. I used distinguishable items, checked the actual offered command, paged with the right stick, switched to the keyboard and used End, Up, Up, Enter. The marked stack reached the companion in one paid action. A stale quantity left it with the original owner and cost nothing. **434 of 434** checks passed. They include mouse selection after paging, a disabled choice, small menus and preservation of a subchoice at a boundary. The [earlier mark correction](#marks-in-two-different-hands--1399cb85d-and-7d19705f2) concerns how the gift looks in the companion report.

### Three Hills on One Leg

[“Where can I get supper out on the road?”](https://github.com/stevenrichter16/caves_of_ooo/blob/b52039a95a694ecd41a757d6f50810a01c75c0a2/Assets/Resources/Content/Conversations/Shopkeepers.json#L97-L189) is a choice with Sill's provisioner. A former porter recalls walking on an injured leg and buying dried meat miles from a shop. Ask about snakes and the provisioner remembers the blind side of a guard frame at Stump Basin. Hear either story without a job. Or offer to feed the next hurt porter for free.

Two checks first got as far as posting the meal and stopped. In [b52039a95](https://github.com/stevenrichter16/caves_of_ooo/commit/b52039a95a694ecd41a757d6f50810a01c75c0a2) the [commit of that offer](https://github.com/stevenrichter16/caves_of_ooo/blob/b52039a95a694ecd41a757d6f50810a01c75c0a2/Assets/Scripts/Gameplay/Installations/RoadsideOfferPart.cs#L189-L208) completes the favor. Carrying meat, putting it away, charging a dram, offering water, playing as someone else or submitting a stale order could not do so. An earlier offer did not count retroactively. The trade and lamp oil questions remained. Withdrawing from the favor worked. A player could return to the giver after completion. **437 of 437** checks passed across 24 groups including the two original cases.

A player can keep the promise with a box nobody ever visits. The advice to watch the roads is advice. The game still needs the right passerby. In the [arranged case](https://github.com/stevenrichter16/caves_of_ooo/blob/b52039a95a694ecd41a757d6f50810a01c75c0a2/Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.cs#L115-L172), the offer completed with two portions and no visitor. Later a hurt worker on duty ate one serving. We haven't tested whether a newcomer will find the question or go on to try a different site.

### The last roadside visit

In the [selected box's menu](https://github.com/stevenrichter16/caves_of_ooo/blob/2b5d2a7eadaffb2c53263780bba8eb194db620da/Assets/Tests/EditMode/Gameplay/World/Travel/RoadsideTests.cs#L203-L283), a free meal and a one-dram meal each produced two records. The food note identifies who took what. The most recent service also gives the price. A four-dram offer showed “price declined” and used no meat. I checked the menu on return and on loading again.

My first check expected only one line naming the worker. That assumption accounted for two failures. A third exposed a real omission. After a meal and a paid drink, a working box with six current offers no longer showed the drink in the short view. [2b5d2a7ea](https://github.com/stevenrichter16/caves_of_ooo/commit/2b5d2a7eadaffb2c53263780bba8eb194db620da) labels the latest visit and puts it ahead of pending offers. The latest service can replace an earlier one while the meal note survives. The full reader still includes the other services. All four focused cases and **598 of 598** checks in eight related groups passed. This checks the text supplied to the menu. It doesn't establish what a player noticed.

### A plan of the spar's reach

An assignment and a switch previously gave a count of “observed contacts”. At C’s farm, three of the eight were occupied by changeable walls. The report called such directions exposed. There was also a counting problem. A visible square can depend on a midpoint hidden from the player. The assignment preview included that square in the denominator even when the survey didn't know whether the frame could reach it.

In [d64c3a10a](https://github.com/stevenrichter16/caves_of_ooo/commit/d64c3a10ac4019fc7a79c03ef8e8914f40c82d17) the survey supplies the [choice and hint](https://github.com/stevenrichter16/caves_of_ooo/blob/d64c3a10ac4019fc7a79c03ef8e8914f40c82d17/Assets/Scripts/Gameplay/Installations/FieldSiteAssignments.cs#L28-L83) and a north-up plan for the highlighted frame. The box is in the middle. Plus means in reach for the ground strike, minus means out of reach and a question mark means unchecked. An unchecked direction can be outside the survey altogether. This is the frame's reach, independent of whether anyone is coming. Switching, assigning and releasing don't change a defense until the player commits.

**What I checked.** The six expectations for the new readout failed against the previous presentation. Then all 55 focused cases and all 760 cases across 15 groups passed. The [real box and extended frame](https://github.com/stevenrichter16/caves_of_ooo/blob/d64c3a10ac4019fc7a79c03ef8e8914f40c82d17/Assets/Tests/EditMode/Gameplay/Combat/FieldSiteAssignmentTests.cs#L42-L72) showed five of eight squares in reach. Hiding one neighbor and thus the route to another changed that to three of six. The original choice kept its own reading. No turn passed until I selected an action. I checked the plan's positions with three supplied surveys in the [menu](https://github.com/stevenrichter16/caves_of_ooo/blob/d64c3a10ac4019fc7a79c03ef8e8914f40c82d17/Assets/Tests/EditMode/Presentation/UI/WorldActionMenuPointerTests.cs#L129-L165). No change to the actual swing, attackers, intake or payments.

### A lesson and a piece of paper

A had deliberately passed up the chance to learn everything in the God Recipe Book. A later saw “Missing lantern oil recipe” on ward oil and checked the list of recipes. In [the repair](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Scripts/Gameplay/Settlements/SettlementManager.cs#L454-L463) it is the sheet in the pack that matters. The book can teach you how to make oil and still be needed in hand. [8e1737566](https://github.com/stevenrichter16/caves_of_ooo/commit/8e173756694609b2066fbc422022b42611eb59aa) adds *sheet* to this description.

Three new cases first reproduced the missing distinction. With the change, a character who carried the page unread, one who knew the oil recipe and one who knew the entire catalogue each needed it for the warden. The repair spent one ward oil, left the sheet in the pack and taught no lesson by itself. **339 of 339** checks passed. A real trip to a trader can still be necessary.

### Under the last letter

A went straight back to the oldest plaque after the wall-tender said where the stone had gone. The original text survived to the letter. In the [same interaction](https://github.com/stevenrichter16/caves_of_ooo/blob/5d205e023665fdce1a77d429f26fbc5df6791edf/Assets/Tests/EditMode/Gameplay/World/FoundingVillageAdversarialTests.cs#L131-L206) with a fresh world I verified that giving the tender a real chip improved the relationship but left the reader with no sign of the repair. The description of an unreadable row makes sense. The same type of plaque appears at other settlements.

[5d205e023](https://github.com/stevenrichter16/caves_of_ooo/commit/5d205e023665fdce1a77d429f26fbc5df6791edf) adds one sentence about the pale stone under the last letter. Both the log and the Examine document get it from the existing successful gift at this particular row on the active Olderdeep floor. The earlier language stays intact. The test includes a failed payment, a stack of two chips, a second attempt, another plaque, an unseen cell, the saved result, the old game left in memory and a change of site. There was no name to translate. A’s own [two marks](Histories.md#a-hand-to-hold-a-name) were independent of this revision.

**Two failing tests.** In the nine groups, the original game gave 301 passes in 303 cases and the revised game gave 302 in 304. Every original case matched by name, result and failure message. Both failures expected the scent of patch-bloom to expire at the old boundary of 16,800 ticks. [A day is now ten times as long](https://github.com/stevenrichter16/caves_of_ooo/commit/0c8340ae282ad3169562c6828f83cf736f100c11). In [1f16611c2](https://github.com/stevenrichter16/caves_of_ooo/commit/1f16611c2af72fdadadfeb04a93fc52beb38b896) the check requires recognition at the old limit, at 167,999 ticks and then loss at both 168,000 and 168,001. All 305 checks passed with the current game rules. This last change is confined to tests.

### A second camp and the Sill favor in play

I was looking for each of these interactions on [1f16611c2](https://github.com/stevenrichter16/caves_of_ooo/commit/1f16611c2af72fdadadfeb04a93fc52beb38b896). This was an investigator visit after the isolation check. Neither C nor A played this build.

* **No obligation to hear the story.** I walked to Sill, used Look to identify Nerrel Sedgefold as the provisioner and chose chat (35–37). I could ask about supper, the injured porter and the guard's swing before promising anything (39–43). I accepted at 46–47. My journal at 51 contained exactly one open favor. The same counter still offered trade and the watch arrangements at 54–57.
* **An experiment the player can repeat.** The budget was 50 drams. The box for sale was 91. The weaponsmith sold me a hatchet for 28. North of Sill I chopped four trees, collected twelve timber (124), made two boxes for four each and a frame for three. On the same ground with the frame two squares south, the preview covered SE, S and SW (166). I assigned it and fitted a longer spar for my last timber (175–176). The status, release and new assignment preview now all covered five (183, 191). East and west were added. I put the guard back on duty.
* **The promise, then the wait.** Back at Sill I could set the spare box west at (43,9) while Rowan was on duty. I put two dried meat in it. The box offered a meal for Rowan and a separate public offer at three prices (222). I chose the free roadside meal (229–230). The journal counted one closed, zero open (231). At that same tick the box still offered withdrawal and recorded no customer (234). After I returned to Nerrel I could report the offer and hear the provisioner's thanks without claiming anyone had eaten (323–325).

**The box in the way.** While I was setting up, a sari-snake started biting Perret Wethand, the well-keeper. My first healing throw preview intersected my new box. The tonic would have broken at my own feet next to Rowan (251). I canceled, got around the obstacle and aimed at an empty square one step northeast of Perret. The preview named Perret alone. The splash reached one target for 13 HP. A fresh critical hit followed (281–282).

From (39,8), the line southwest led to the snake and southeast to the elder. I cast Arc Bolt southwest. The snake was stunned. The keeper took another two bleed damage and stopped bleeding (287–288). I threw the second tonic one step south. It healed Perret for 15 and me for 9, with two recipients named (299). After Kindle the snake moved away. Look showed 2/14 on the snake and 19/20 on Perret (305–307). The combat log later said it lost sight of Perret and kept retreating (323). The nearby ground and changing positions made the difference between one and two beneficiaries. I haven't established what would have happened without intervention.

### From a book to a decision

I used Tine's southwest and southeast rooms in the same visit. I found Senna's satchel (402), took the blue-threaded key (404), unlocked Maren's account box and read Senna’s salt book inside it (501–506). I had not asked Holt to explain it. At 513 I could raise Maren's handwriting with her. The meeting she offered depended on Corvin agreeing (519).

At the other end of the village Corvin allowed two different openings, the question about a meeting and the evidence in the book (603). I asked about the meeting. He wanted proof. I asked for time, saved and loaded in place at tick 3110. He still asked. I cited Maren's figures and he agreed to sit down with the buyer (616–618). Back at the box I could deliver the answer (696–698). This establishes the agreement in dialogue. I did not see a buyer arrive.

### Two readings on one sheet

At the Drowned Ledger I used Look to talk to the moving sorter. I accepted the job and walked through the tent entrance beside the scribe. At (17,6) I chose northwest. At 771 the menu named the reading table **and** the survey sheet at (16,5). Examine repeated the names. I had to use “everything here”, then choose the survey sheet, then Read (776–778). On the page the two hands still disagree. At 780 the journal acknowledged the reading before any time passed. After one step the objective had advanced from reading to reporting (4170 to 4180). I collected 25 drams and 1500 XP from the sorter (807–808). Both the survey and the Sill favor were closed at 814.

My [fifth build](https://github.com/stevenrichter16/caves_of_ooo/commit/1f16611c2af72fdadadfeb04a93fc52beb38b896) session passed the offline check across 815 taps and 817 captures, including the last save at 816. All of these visits were informed. This clock is separate from the four adventures.

### A wider check on the same release

The [1f16611c2](https://github.com/stevenrichter16/caves_of_ooo/commit/1f16611c2af72fdadadfeb04a93fc52beb38b896) build's 225 asset differences from [the opening game](https://github.com/stevenrichter16/caves_of_ooo/commit/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8) matched the pinned files byte for byte in the test project. All 944 distinct cases passed in 22 EditMode fixtures with exit 0, including all 205 TradeFounding cases at this pin. The rest exercise road watch, packing, placement, guard coverage and contact, villages, held fixtures and the calendar. A previous attempt ran out of test time. This run with more time completed in 3,817 seconds of test execution plus editor overhead. XML SHA-256 `3016364c6c562806f0dce35b34b3584adb935c27053c15e9bfe91f6759fb7bde`.

These runs predate the personal errands in the [road study](Roads.md). The totals include checks that overlap earlier selections.

### A blind spot, handover, charge and reading

[25a357550](https://github.com/stevenrichter16/caves_of_ooo/commit/25a3575506e2a97a35ea48872df125e42fc8150d) passed all 729 cases in the selected 27 fixtures, including the offer and conversation case from TradeFounding. Checked all 230 changed assets against the release. Exit 0. XML SHA-256 `177996501ef90f9c73ecf57dc7b5ba777bb54210e15783afdbdd1b8d71781c81`.

* [A’s alternative placement](Histories.md#where-the-spar-can-swing) reproduced all four covered bearings. An adjacent frame with a spar explains that the swing can't start on its own square or pass through the box. The two-south setup retains the shorter explanation. The favor offers a follow-up on finding traffic and checking the last visit.
* Releasing a fixture now describes leaving it unclaimed. The inventory stays and the player gives up the ability to take it up. The tests also cover ending roadside offers. This still does not transfer the contents to a named villager.
* The rite and its field notes distinguish needing a charge-bearing book from running out of charges. Writing ink, a grimoire of a different kind and a teaching copy don't meet that cost. A failed attempt still spends no charge.
* The reading table exposes a Read action for one disclosed, reachable document at the surface. The actual survey sheet, more than one sheet, changed targets and a concealed sheet help distinguish this from automatic credit. The normal picker remains available.

These are checks on consequences and access. There is no comparison of first discoveries on the two releases.

### Visits, errands and the working roads

[e50067a42](https://github.com/stevenrichter16/caves_of_ooo/commit/e50067a42c03a2eabd0b8c5a0a616741a42b3e25) passed 249 of 249 cases. This selection covers new journeys, booking, bartering, detours, saving, time, restocking and roadside meals. The three final timing checks also passed in isolation. These overlap the 249. Verified every one of the 252 asset differences against the commit, results and exit codes. The six-world comparison added only the [measurement probe](../../../Tools/Discovery/TrafficStudy.cs.txt) to a separate test assembly in each copy. Both controls passed, and the three offline checks of the counter passed too. See [Roads](Roads.md) for the 76,320 paired observations and the timing defects found during development.

| Selection | XML SHA-256 |
| --- | --- |
| 249 cases | `223204358c285d68d1ac91e26fed4267be053c21b781aa6b6f5438c1012d6bbe` |
| Three timing cases | `5bdccb35bcaba9970a081a37eed4de55e4da4b655dea4f3c936e01c8e7af4b23` |
| Freight only | `6b53c2ba089d76a475276c042efd79e42a593944510a44d003a727e4cf162763` |
| Freight and visits | `983e93b93907d41c87b0fee08df5553d651788711af6eb2d6e57fff48de91c31` |

A wider draft run included a failed late visit. A shorter return from the shop still put a pedestrian across the freight route at departure. The final timing tests check that the pedestrian defers an outing that won't fit, as well as walking, buying and leaving successfully when there is time. The game does not guarantee a clear road after departure.

Seventy-seven overlapping cases from that earlier draft and a clean copy of the original game returned identical outcomes and messages. Two smith consignment tests failed in both (`AllOriginalOptionalIdentitiesRemainAvailableAsStandardsOrSpecials`, `ViewAndTradeReservationsProtectTheExistingLot`). So did `EveryPartAddedSinceTheGoldenPassesHygiene` on `RoadsideOfferPart.ZoneID`. The explicit contract generator did not run. XML SHA-256 for the original game was `22671948a32c08db8505c041f54092ab14af7ecba81378b44f6bc92ae0e2654c`, for the draft run `3f0deae3ef3c02ac4cec040efadaab7e736cc4ded39312b4ca23c26fcfa2ae69`. The visit tests exercise the two additional persisted parts separately. No change to the reference save contract.

### Footsteps on the map

The direct check takes a real map step north from Sill in world 64 after 190 ticks. The porter moves at 200. An ordinary step produces one line. With felt under the same foot the line is absent. At 210 the next step is audible. The test also checks where the player lands and that the zone cache didn't grow.

The first wider map run returned 579 passes of 586. A repeat on the unmodified game of the two fixtures with nonpasses matched **all 230** shared cases and their messages. In both copies the Sodden art coverage test reported missing models for `AbandonedFieldWorkRig` and `PeatWorksStillCase` in Overworld.17.7.0. The allocation counter couldn't detect its positive control in six flat map cases, so those remain inconclusive. No change to art or allocation tests. XML SHA-256 `b9e0a3e98254adcef3ebad749ade77c88e8faf11422b25284b9356dafad2ccb3` and `0b6593ed9443f02281f512dc43c4db7673adbaaa0b39bbe756372e57adc2a12f` (original).

All 356 cases passed in the final selection, which includes the obstruction check. At 220 the last sound is still recent, but there has been no new step. The player hears nothing new. The two art fixtures compared separately above are outside this selection. XML SHA-256 `f8fe3642ca6725301834dd044137495f2e91db8c7ef8682d62228863de187ed3`.

### At the smith's counter

[14712d962](https://github.com/stevenrichter16/caves_of_ooo/commit/14712d96254a53a97c7ab4e5ba73c4ac9852ba00) · 387/387, 257 changed assets checked against the isolated build inputs. XML SHA-256 `00c7a06972cbf592e792b9f526603522482b25b0f494e6cffe8540e6146024a2`.

* In [A’s fourth outing](Histories.md#the-smith-goes-to-the-camp), the buyer was mobile. An installation one area south and a box dropped at the smith's feet both failed. A sale at the counter worked.
* On the old condition I generated Cinderhold with seeds 65 and 499089555, the latter matching A’s world seed. With the original shop positions, in both cases the carried and dropped boxes elicited the same message. With a loaded box installed at the actual landmark the porter **could** collect and deliver. The local walk limit alone does not explain A's earlier refusals. The probe injected the tester's position and goods and advanced the porter directly. Its XML SHA-256 is `cf8cf19fce751192d3e38094d8f382ac9fd20d0b3e64206d26641246c4fb9ecb`. This does not recreate A's later town or test discovery.
* Asking for the landmark in both layouts or trying a buyer with no funds failed the new expectations under the original rules (three of three, XML SHA-256 `005af649bb8167a395cce58a83f2115974a346df785e4ddeda760eb81e2f43fe`). The reason for a valid lot above a buyer's budget had been missing. One other apparent contradiction was two true quantities, the carrying limit and remaining room.
* [The revised checks](../../../Assets/Tests/EditMode/Gameplay/Economy/WorkshopQuenchIntakeTests.cs) cover both locations, the greeting and request, a changed ground tile, an absent porter, an installed box across the boundary, an empty or locked box, missing funds and a falling allowance. For successful pickup the command comes from the real placement row. The same fire-moss must reach the shop and the seller must be paid only once.

### What moved under the hatchet?

[The plate and the quiet crossing](Histories.md#what-counts-as-stepping-on-something) both test what the game counts as a step. They did so on A’s original build.

* A synthetic thrower initially had too little Strength to throw a hatchet. Correcting the fixture exposed the intended missing notice in all three cases on the earlier game. The plate was still armed or wedged as expected. On the revision, throwing a six-pound tool gives a visible response. The tool stays there. Two actual entries then cost eight HP each on a free plate and nothing on a wedged one. The test also covers the wrong square, an item already moved and concealed or invisible occupants. The response is tied to [the item landing](../../../Assets/Scripts/Gameplay/Entities/TrapJammingPart.cs), independent of how much damage its impact did. There is no new weight simulator.
* Posy’s spoken choice and objective now describe a pose for a charcoal outline. Both the outline and resin paths have distinct place memories. A brief exchange no longer advertises an evening of standing. There is no offscreen time charge or new artwork object.
* When the hunter’s finite search actually ends, its last thought is now in ordinary words. The diagnostic reason, pursuit behavior and notices about loss of contact are unchanged. The five focused cases passed. Earlier XML SHA-256 `faedbec08610710a80eb5146131d15aa0889e142e1929e00f787cc7b76f082be` after fixing the fixture, new `982b9c43dfc9325d46e015efc2ff04de0586af6615dbeeae1e3123ba034f649a`.

The broader check ran 961 cases from 33 fixtures and passed 959. The isolated copy lacked `ArtSource/SpreadScenery3D/kit.json`. I supplied the original unchanged file, SHA-256 `f65fb3b0297415125818e69fd3981746a9e2e602f3c1060db126549f70c28786`. The art case passed in both the original and revised copies. It was the sole changed result across the 894 cases repeated, with 893 passing. The other 67 had passed on the same asset inputs. The remaining failure in all three runs was `A3InactiveThrowingPurchaseCannotChangeSameSeedMeleeAndFiniteHealing`. It stopped at the assertion that a paid drink must have taken place. Do not count these as three clean runs or add up the overlapping cases.

| Check | XML SHA-256 |
| --- | --- |
| 961 before supplying the art input | `34b3621fda56485a74d5e2f92e51b0d4129187a4ecc3a4f00805f2f22e316c7d` |
| Two cases on original game with art | `67ca8b8deb1c2406b039ed58f52034e9c340f4c67d6c62470de1dcbe057fc2b4` |
| 894 on the revision with art | `5d1f2d7dfcdb3e64639f519baf18d0bd97bf3801110c47ec575c9c4d0755da0a` |

The five-case, 961-case and 894-case runs above are pinned to [b828b8682](https://github.com/stevenrichter16/caves_of_ooo/commit/b828b8682a4e027d1e255e46ab98a21c1b6fdbf6) (all 263 changed assets). The two-case check on the original game used zero overlay files. The last hearing check at six squares was [ba59f466c](https://github.com/stevenrichter16/caves_of_ooo/commit/ba59f466c4ee069dfbd41b123f71625de787c4d2).

**Why the control stopped.** In a separate disposable copy I traced the minimum HP at the start of each decision, the number of times the finite heal branch was entered and the paid uses in both conditions of [the control](../../../Assets/Tests/EditMode/Gameplay/Skills/ThrowingOpportunityComparisonTests.cs). Only the per-seed coverage assertion in a diagnostic duplicate was replaced by reporting. All original paired comparisons stayed active. This diagnostic completed on seeds 101–120. Three pairs never entered the heal branch. The minima were 25, 24 and 32 respectively for 108, 114 and 118. The test requires HP strictly below 24. In each condition, 14 seeds spent two drinks, three spent one and three spent none. All 31 attempts per condition were paid. This explains the coverage failure without comparing treatments on unexposed seeds. The original test still fails. It would be useful to separate a planned low-HP control from a check for matching behavior over the wider sample.

The same diagnostic XML includes the expected failure of a new ten-square hearing assertion before increasing its range. SHA-256 `64797adbab007a5aa214c0899e141ea80a2e4c19204d425760dd2ebe420bdaf0`. No diagnostic test was added to the shipped project.

### Ten squares

The [map position comparison](Roads.md#how-often-would-the-old-paths-cross-the-new-traffic) prompted a second check of the distance. All 356 selected cases passed again, now with the saved surface position moved to ten and eleven squares from a known step and the quiet and obstructed controls intact. XML SHA-256 `75cc90c5e85a89363558340eb6ed22fc1e0562401c56ffeaead0a23cd07df246`. The earlier measurements used the same positions on the same schedules. The five counter tests passed.
