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

**Credit.** B had two contrasting Verdigris Bloom kills. The [new regression]([35c808858](https://github.com/stevenrichter16/caves_of_ooo/commit/35c808858fd529f00727d41135c05ad0b774b8f8)) uses a wet target at 9 and 12 HP and a second dry target. The direct hit and the delayed lethal dose now each give exactly one kill and one award. This is a deliberate change to an earlier test expectation. The first source stays attached to corrosion through a second dose and save/load, as with shock. An environmental application that starts without a source stays unattributed. Source credit and disclosing a hidden attacker are separate. The unrelated rule for mixed liquid films is unchanged.

**Which spider?** A [preview]([1757b423e](https://github.com/stevenrichter16/caves_of_ooo/commit/1757b423e8933fb6e0cffa2e711861dafda38c80)) now includes bearing and coordinates for names that are repeated among the already visible candidates. Concealed, unexplored and out-of-range targets cannot cause the suffix to appear. This remains a reading of the current scene. It consumes no effect.

**How close?** An [empty campfire]([1dc48880f](https://github.com/stevenrichter16/caves_of_ooo/commit/1dc48880f4709d922075fd5f1b0e12751d3a76a7)) can be burning and heating its neighbors after the useful fuel runs out. The test measures heat rather than assuming smoldering promises ignition. A [roadside meal]([6ccaff529](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a)) is for an injured worker already passing beside the box. The tests follow an assigned porter's route beside the meal, two cells away and past a price the worker will decline. The hint changes. The actual routes, prices and clientele do not.

**Test record.** Before those changes, 23 of 327 cases failed with the proposed checks, including variants of the same condition. In the expanded run 994 of 996 passed. Two [zone tests](https://github.com/stevenrichter16/caves_of_ooo/blob/6f9349af2e30b5e4bfd5bb985a7e82c533dc0fc8/Assets/Tests/EditMode/Gameplay/Turns/PlayerTurnZoneContextTests.cs#L18-L36) failed on the assumption that a solo traveler still points to the previous zone. Both produced identical failures on the unmodified original game, 9 of 11 passing there. The [earlier change for followers](https://github.com/stevenrichter16/caves_of_ooo/blob/825d53e202e320fa7482747df8972dc66fa40db8/Assets/Scripts/Gameplay/World/ZoneTransitionSystem.cs#L211-L220) updates the brain on arrival. Those cases stop before assessing poison damage. They stay listed as failures.

The first filter also missed a namespaced description fixture. A focused run including that fixture, separate from the above travel fixture, passed **989 distinct cases in 24 fixtures** with no skips, exit 0. Every one of the 63 changed files under Assets at [6ccaff529](https://github.com/stevenrichter16/caves_of_ooo/commit/6ccaff529eeace03e6b56210526cff11b72a038a) matched its test input. XML SHA-256 `0fb770c560878212ab5fa9a4f97a9fd598669a3c8b483a8718edb99e668bdde9`. The runs overlap. Do not add them to estimate coverage.
