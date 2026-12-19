## December 17 · To do · Craftable mire boat

- [ ] **Build a mire boat and cross a pool.** A player or NPC aboard should reach the opposite bank without getting soaked or hurt by the mire beneath the hull. Leave wading available. A swimmer alongside the boat still makes contact.
- [ ] **Make it craftable in the first release.** Use the normal recipe discovery, ingredient counts and crafting actions. Start by trying salvaged timber, a binding and a suitable sealant. Check regional availability and alternatives before setting costs. Preview weight, carrying capacity, any workstation needed and where the hull will go. Cancel or block an invalid launch without losing materials or duplicating the boat.
- [ ] **Design shared vehicle Parts first.** Compose support for a terrain or liquid, propulsion, places for occupants, load limits and cargo access. One physical hull owns the trip. Board, steer, disembark and recover it through common actions available to both player and NPC controllers. A future raft or land vehicle should be able to replace the support and propulsion rules without rewriting travel, rider state or inventory.
- [ ] **Protect by actual contact.** Trace MovementSystem.FireCellEnteredEvents, LiquidPoolPart and the separate terrain coating from TileStateSourcePart. Use one contact decision for entry and ongoing exposure. The hull touches the mire and shields its occupants. Do not suppress unrelated events, cure existing conditions, grant general immunity or consume pool liquid for a protected passenger.
- [ ] **Prove the crossing in play.** Craft, launch, board, cross and land. Compare with wading through the same mire. Have an NPC plan a trip with a real available boat, then take the boat away and check that the NPC waits or finds another route. Check a full hull, blocked landing, a save midway, Continue, custody of cargo and recovery from shore. The same physical boat must remain at the bank where it was left.

Queued for vehicle work after the active graphics pass. These are proposed checks and design decisions. No boat or recipe has shipped yet.

## December 19 · Requested design · Merchant pickups paid in goods

- [ ] [Connect town projects, merchant stock and daily porters](MERCHANT-PICKUP-IN-KIND.md). The player should know which task will stock timber wall panels at a specific shop, complete that task, then receive those actual panels in a scheduled exchange for supplies from their camp box. Verify that a delivered panel can be placed. Keep existing cash pickups and ordinary panel suppliers working. This is a design entry, with implementation still open.

## December 17 · Supper or first aid

When the same ordinary poison reached the cutter at the rig it ended before pickup. At the threshold it lasted long enough for one dressing to help. A healthy buyer, a recovered buyer and one with low HP alone all kept the stock intact. [Comparison and instructions](Verification/MachineSystems/HousingDressing20261217/README.md).

## December 17 · One serving at Peat Works

Ressa can accept one offered meal during her clay pickup. Healthy visits take the original time. In a separate witnessed visit she gained 9 HP at the box. A private box, a cancelled job and a withdrawn offer kept the food. Other amenities remain open. [Trial and instructions](Verification/MachineSystems/HousingServing20261217/README.md).

## December 17 · A clay pickup behind a closed door

The same clay earned 16 drams from an open room or through one authorized door. The physical entrance changed the work by two actions. Ressa brought the lot back for a real rig repair. [Matched private trials](Verification/MachineSystems/HousingPeat20261217/README.md). This covers the first step inside a door for one buyer. General freight and guest care still need separate trials.

## December 17 · Sketch a workshop

An extra output box changed both the physical work and the buyer’s shopping list. The same workroom drawing could guide a one-box workshop or a two-box version and order either from a provisioner. After rebuilding by hand, the traveler sent a condenser from east-box materials into the west box. A visitor still needs a separate permission and a walkable approach. [Workshop trial and screenshots](Verification/MachineSystems/HousingSketch20261217/README.md).

## December 17 · Try plan here

A traveler can now try a hut or workshop at the site. Changing the entrance revealed a reusable panel at the proposed door. Recovered it by hand, finished the same room and walked out the new way. This is a materials and visibility check. Route permission, automatic placement and custom drawings are separate work. [Site trial and screenshots](Verification/MachineSystems/HousingSite20261217/README.md).

## December 17 · The workroom plan

Both workroom orientations were finished from the same ten-panel checkpoint. Each used the same eight remaining physical pieces. Site previews, drawing edits and automatic rotation remain open. [Matched entrance trials](Verification/MachineSystems/HousingBenchPlan20261217/README.md#choosing-the-entrance-after-ten-panels).

A second drawing now links real bench supply to workshop construction and processing. The 5 by 5 workroom leaves room for a second box. A 4 by 4 trail hut with a bench still made the same condenser. Old and new pieces worked together after a mid-build Continue. Drafting, adapted site guidance, permitted worker visits and commissions remain open. [Workroom plan and play evidence](Verification/MachineSystems/HousingBenchPlan20261217/README.md).

## December 17 · Workshop output

A workshop can keep working stock and outgoing tools separate. A player built a second box from four timber, made a steam condenser from the first and left through the door with it after return. A full-pack trial left it in the second box instead. This tests where goods go before a pickup. It does not authorize collection or qualify a courier route. [Workroom comparison and play evidence](Verification/MachineSystems/HousingWorkroom20261217/README.md).

## December 17 · Order parts from a drawing

The same physical parts can be brought along, bought individually or ordered from a drawing. The traveler can save cash and weight by deferring the box and awning, keep four panels as spares by buying a full set, or offer personal goods. The workbench itself was the most valuable item in the even exchange. This makes giving it up a consequential choice for a future workshop. No porter access or machine production follows from a purchase. [Trade screens and save checks](Verification/MachineSystems/HousingKitOffer20261217/README.md).

## December 17 · Buying the missing walls

The trail hut parts can come from different trips. At Sill the player kept four earlier panels, bought the other seven and a door, then took them back to camp. Buying an assembled list and saving custom layouts remain open. This work adds no new freight permissions. [Orders and return to camp](Verification/MachineSystems/HousingPanelsOrder20261217/README.md).

## December 17 · Buying shelter parts separately

A field builder can pay for an actual door and awning, supply their own box and keep their recovered walls. Sill trials used test money and matched stock. A complete kit, another design, visitor rights and paid room work remain open. [Two orders at Sill](Verification/MachineSystems/HousingOrders20261217/README.md).

## December 17 · The trail hut plan

One reusable drawing sold and read on an existing world. The pack list responded to two real recipes, and the same drawing survived Continue. Supplying loose parts remains a separate choice. Pending work includes real kit sales, progress at a particular site, a second layout and visiting workers. [Sill purchase and drawings](Verification/MachineSystems/HousingPlan20261217/README.md).

## December 17 · Room beside storage

Compact storage and working space can coexist in a four-by-four hut in either order. Eleven panels, one door, a camp box and a shade awning are sufficient on a clear patch. Two orientations passed manual placement. Still to prove are the purchase, local materials, plan tools, more layouts, worker access and actual jobs. [Trial hut](Verification/MachineSystems/HousingTrail20261217/README.md).

## December 17 · Which camp has supplies?

At the north edge of the clearing the traveler could choose between two named stops by reading the real stocks from one area away. Taking one seed changed only Workshop. Taking up that stop moved the remaining seed with the box and removed the stop from the next map note. The walk home still led to the same enclosed room. [Two stops in the clearing](Verification/MachineSystems/HousingVisits20261217/README.md).

## December 17 · Refit a corner

A removable panel can make room to fit a corner. A door beside the remaining gap can reveal a way around it. These are local options. Only the normal placement check can approve the next piece. [Corner repair](Verification/MachineSystems/HousingRefit20261217/README.md).

## December 17 · Build with panels

The first shelter corner can be built from inside using three actual boards in three turns. Repositioning the cursor, an occupied square and cancellation cost nothing. The same parts were still there after Continue. A recovered piece and an unused one can serve in the same run. The cursor never substitutes a door or an unselected label. [Three panels in the clearing](Verification/MachineSystems/HousingBuild20261217/README.md).

## December 17 · What is overhead?

An awning protected the nine floor squares of a small rock-backed workshop. Moving it east exposed the western row. A traveler could also block a marked dive with that kind of cloth in the open. No roof flag, upkeep or shelter requirement was added. Named sites and worker visits remain open. [Cover and a marked dive](Verification/MachineSystems/HousingCover20261217/README.md).

## December 17 · Check the walls from inside

The traveler can notice the opening in a wall, walk through and check the same workshop on return. Use the actual placed boundary and the viewer’s position. Unseen edges cannot certify enclosure. A door and a roof serve separate purposes. [Boundary check](Verification/MachineSystems/HousingBoundary20261217/README.md).

## December 17 · A workshop against stone

The player can save timber by using a suitable natural wall. Matched field workshops left the same bench, box and output. Opening a door and walking through a missing corner are distinct approaches. A shut door alone cannot certify a room, let alone a loaded route. [Workshop comparison](Verification/MachineSystems/HousingRoom20261217/README.md).

## December 17 · Recover the door brace directly

A visible field haft or iron spike can be removed from the first menu at a braced door. Recovery alone keeps the entrance closed. No visitor access is implied. [Controls and evidence](Verification/MachineSystems/HousingBrace20261217/README.md).

## December 17 · A hinged workshop door

I can close the workshop behind me with a full pack, brace the door with a carried haft and recover the same piece. Reopening is a separate turn. Verify enclosure and usable work space before testing guest access. [Private play and limits](Verification/MachineSystems/HousingDoor20261217/README.md).

## December 17 · A movable wall at the workshop

A portable wall now changes what is reachable and visible beside a workshop. The traveler could work from the adjacent box and leave a tool there. A porter still needs a legal path, authorization for specific supplies and a return route. This construction step changes no machine acceptance or freight terms. [Playtest in the clearing](Verification/MachineSystems/HousingPanel20261216/README.md).

## December 16 · Work from an open camp box

The traveler can discover bench work by selecting a particular ingredient in a placed camp box. This supports workshops with full packs. Direct work here remains limited to eligible bench tools. A porter using the same materials needs a separate permission and delivery test. See [both bench results](Verification/MachineSystems/PlacedCraftWith20261216/README.md).

## December 16 · Ingredients in carried storage

Travelers can explore work from supplies inside a carried container and decide which stack to unpack. The storage transfer and the work remain separate. This adds no station access or unlock. See [the camp box playtest](Verification/MachineSystems/StoredCraftWith20261216/README.md).

## December 16 · Craft with an ingredient

Give the player a way to discover work from a material already in hand. Fire clay leads to flasks, a nozzle, a hand pump and a condenser. Timber leads to portable hand work, shelter supplies and bench tools. Use the recipe provider's requirements and include secondary inputs. Avoid a separate unlock or a change to machine acceptance. See [the player comparison](Verification/MachineSystems/CraftWith20261216/README.md).

## December 16 · Finding nearby ingredients

A full pack did not force a gathering trip. At Sill the recipe sheet pointed to an actionable box with real supplies and a nearby bench. A partial supply only gives a location. Keep the difference visible as more ingredients and stations gain support. [Play record and screenshots](Verification/MachineSystems/CampRecipeHints20261216/README.md)

## December 16 · Where should the bench leave the tool?

A traveler leaving Sill can carry a tool immediately. Someone preparing for a return visit can leave it in the box beside the bench without a round trip through the pack. Both ways spend the same inputs and one turn. This works for seven tools across eight cold-work recipes. Other outputs and remote storage remain separate. [Play record and screenshots](Verification/MachineSystems/BenchBoxTools20261216/README.md)

## December 16 · Water from the camp box

Personal camp storage now supports leaving a water reserve while taking only what fits in a carried vessel. The same two vessels transfer directly when both are carried. The next comparison asks where tools made from stored supplies can end up. Regional collection and remote storage are separate. [Play record and five screenshots](Verification/MachineSystems/CampBoxWater20261216/README.md).

## December 16 · Supper from the camp box

Nearby supplies now cover one serving from a personal camp box. The same action works at either end, including at a full pack. Continuing the game preserved the raw remainder and, after a second cook, the combined meal stack. Next check the nearby water supply. Cooking and water access share a player expectation but have different payment rules. [Play record and five screenshots](Verification/MachineSystems/CampChestCooking20261216/README.md).

## December 16 · Which sari-snake took the hit?

At North Works two sari-snakes can occupy the same bearing and move before the next input. The log distinguishes who lost health in the collision. Next, compare cooking from the pack with using an owned camp chest. [Play record and screenshots](Verification/MachineSystems/CombatCrowd20261216/README.md).

## December 16 · Did the water wash the mire off?

At the peat bank the traveler can head for dry ground or wade through nearby water. With 23 mire, walking onto the bank cost one more HP. Water kept the traveler at 38. With a thicker coating, the same step left the mire active. The log makes that distinction with existing local resources. [Play record and screenshots](Verification/MachineSystems/CombatRinse20261216/README.md).

## December 16 · The guest’s gift at maximum standing

A host defending a guest south of the First Tent still receives 40 drams at maximum standing. A pursuer who fled alive kept the claim open. Each involved faction can move independently. [Play record and screenshots](Verification/MachineSystems/CombatStanding20261216/README.md).

## December 16 · How much armor actually changed?

At the frost trap, the northern sari-snake has no protection to lose. The player can inspect the live penalty, see why no armor fell and recover the same combat state after Continue. No new ability or machine dependency. [Play record and screenshots](Verification/MachineSystems/CombatSkillConsent20261216/README.md).

## December 16 · Stay clear until the dive ends

South of the First Tent the player can inspect the shadow underfoot, step off it and check when it clears. Stepping away and immediately returning can still be fatal. This is a combat cue change. All 45 acceptance states remain unchanged. [Play record and screenshots](Verification/MachineSystems/CombatShadow20261216/README.md).

## December 16 · Who is safe under the cloth?

At the southern edge of the First Tent, a pursuer turned from the guest to the host while a snake in the same position attacked the guest. The arrival notice and Look now support that decision. One resolved pursuit paid 40 drams once, including across Continue. The separate salt-carrier job and all 45 acceptance states are unchanged. [Play record and screenshots](Verification/MachineSystems/CombatGuest20261216/README.md).

## December 16 · The salt-carrier is here when you agree to help

A sworn host can resolve The Clan at the Poles without leaving the First Tent or paying the clan. The protected carrier persisted through reward collection. A second, unrelated wayfarer claimed protection through an ordinary crossing into Beating ground. Use that encounter to test pursuit. Existing machine dependencies and acceptance gates remain unchanged. [Play record and screenshots](Verification/MachineSystems/CombatTruce20261216/README.md).

## December 16 · Can I wait beside a friend while Berserk?

A traveler can choose to trade dodge for Strength beside a recruit without an automatic attack. A matched wait and a diagonal step preserved Kesset’s Stay order and 13 HP. A North Works breacher chose the same ability. Check whether accepted guest-right changes an active pursuit just as reliably. Machine and route gates are unchanged. [Play record and screenshots](Verification/MachineSystems/CombatFrenzy20261216/README.md).

## December 16 · Did one leaf cure me twice?

At North Works, walking out of vapor conserves absentmint. A leaf restores defenses sooner in the tested encounter. A later cloud can take them down again. A patchbearer can use a real dose while searching behind cover and keep the empty flask. Its treatment is visible only to an observer. [Play record and screenshots](Verification/MachineSystems/CombatCure20261216/README.md).

## December 16 · Can I walk out of confusion vapor?

A nearby murmurpod burst can catch the traveler. You can still direct each step out of the cloud. Spend an absentmint leaf to clear confusion sooner, or save it and travel with lower defenses until the effect ends. Staying in vapor can refresh the penalty. [Play record, screenshots and limits](Verification/MachineSystems/CombatConfusion20261216/README.md).

## December 16 · Where will Glacial Wall leave a gap?

At North Works a snake could pass between two sections of ice and spring a trap. Three sections broke sight and made the snake go around. Retreating without casting saved the cooldown and let the trap do the work. The preview describes where ice can form, without promising safety. [Play record, screenshots and limits](Verification/MachineSystems/CombatGlacialWall20261216/README.md).

## December 16 · Step aside as soon as the chase ends

A traveler can walk around a pursuing recruit or ask them to stay, inspect supplies and ask for one clear step. The order and inspection are free. Moving aside and walking through each cost an action. Clear ground can still leave the recruit in reach of an attacker. [Play record and limits](Verification/MachineSystems/CombatCompanionPassage20261216/README.md).

## December 16 · Can the glowmaw strike before it drops?

A solid divider now gives useful cover from a ceiling ambush. The same glowmaw can still reach a clear landing through a side opening. Looking across the cave reveals the floor without naming a concealed creature. [Play record and limits](Verification/MachineSystems/CombatAmbush20261216/README.md).

## December 16 · Which hand does the buckler protect?

In Gleaners’ yard a traveler deciding where to wear a buckler can see the exposed hand and torso while comparing gear. A covered hand took 3 damage in one matched exchange and the exposed hand took 4. Another pair dealt 8 either way. Armor affects the chance of penetration. [Play record and limits](Verification/MachineSystems/CombatProtection20261216/README.md).

## December 16 · Where did the dagger land?

After a real drop, the traveler can risk another turn to collect the single item. When a test reaction moved it underfoot, G collected it there after Continue. Both pickup paths merged into the existing stack. No machine or route gate changed. [Play record and limits](Verification/MachineSystems/CombatDrop20261216/README.md).

## December 16 · What did Disarm knock loose?

In Gleaners’ yard, a traveler could leave the opponent’s dropped dagger or spend a turn picking it up under attack. The skill now explains why taking one item away does not remove every threat. [Play record and limits](Verification/MachineSystems/CombatDisarm20261216/README.md).

## December 16 · Which hand attacks first?

In Gleaners’ dispatch yard, the player can keep the hatchet in the main hand and add a dagger, or use Choose a slot to make the dagger lead. Both choices show the hand’s role before committing. Attacking in place still costs one action. The same rule covers a traveler carrying only a torch or buckler. [Play record and limits](Verification/MachineSystems/CombatHands20261216/README.md).

## December 16 · Why am I still losing HP on dry ground?

Sodden gives a traveler a practical comparison. Stepping back onto the bank ends contact with a pool. Bog mire already on the traveler can still hurt them. The log now identifies that cause through drying and Continue. Adjacent ordinary water left the same traveler at 40 HP. [Play record and limits](Verification/MachineSystems/CombatCoating20261216/README.md).

## December 16 · Can a grip come back after a shove?

A close encounter now gives terrain a visible role. An open square behind the holder lets a shove break its grip. A blocked shove leaves it holding on. A traveler without a spell can try Strength once per tick or fight in place. Both Riverwardens use the same rules for contact and the route to water. [Play record and limits](Verification/MachineSystems/CombatGrip20261216/README.md).

## December 16 · Where did the other two HP go?

When deciding whether to wait, retreat or treat a condition, the traveler can now see what a shock, lingering gas dose or active infection actually cost. The cause and timing of each injury remain distinct from natural recovery, a missed action or a change in symptoms. [Play record and limits](Verification/MachineSystems/CombatAftershock20261216/README.md).

## December 16 · Can we retreat together after Calm?

A traveler can now calm a pursuer and leave with a recruited companion without first ordering Stay. A different attacker still matters, and an independent bystander can break the peace. No new route, service or machine gate. [Play record and limits](Verification/MachineSystems/CombatPeace20261216/README.md).

## December 16 · Did Ward Gleam help?

The standard and loan grimoires teach the same equipment cleanse as the Spellcraft tree. Its feedback now distinguishes personal treatment with finite water from removing a mark on gear. This does not change treatment strength or advance any machine or route gate. [Play evidence](Verification/MachineSystems/CombatGleam20261216/README.md).

## December 16 · Who is in the way?

The rental yard now offers a choice before Charging Strike would hit a bystander. Cancel and ask for space, or approve that particular contact. At North Works an unseen creature can block the same movement without giving the player a free attack or a name. This changes player combat only. Route, machine and delivery acceptance remain as recorded. [Play evidence](Verification/MachineSystems/CombatApproach20261216/README.md).

## December 16 · What took the last few HP?

A visible impact has a common reporting rule for skill and item damage. Material bonuses now recognize the visible edge of a creature and stay quiet for an undisclosed target. No machine, pickup, vendor or delivery status changed. [Play evidence](Verification/MachineSystems/CombatBonus20261216/README.md)

## December 16 · When a charge hits a frost trap

Terrain can interrupt movement without undoing what already happened. Charging Strike now honors the same full-action rule as Vault. The eligibility check still follows the equipped item's capability. No machine or trade route gate changed. [Play evidence](Verification/MachineSystems/CombatCharge20261216/README.md)

## December 16 · Vault, from aim to landing

A physical arrival is a commitment. A follow-up still depends on who is present and able to act after the terrain reacts. Vault now uses that rule for its attack and accuracy bonus. The preview can only anticipate what the traveler sees. This does not advance any machine acceptance gate. [Play evidence](Verification/MachineSystems/CombatVault20261216/README.md)

## December 16 · What answered the miss?

Show the result of each response while the attacker is still present. A second reply can be useful against a survivor even when the first one did no damage. Preserve independent resistance, normal costs and the order the player learned the skills. [Play evidence](Verification/MachineSystems/CombatRetort20261216/README.md)

## December 16 · One opportunity while frozen

Count the turn the player actually lost. The earlier freeze preview meant little when one more press aged the condition twice. Apply the same rule to waits and steps under all six full action blocks. Keep real paid actions distinct from the opportunity they lead into. [Play evidence](Verification/MachineSystems/CombatLock20261216/README.md)

## December 16 · What will Evasive Roll clear?

One action can clear corrosion while acid liquid remains, or clear hobbling while the traveler stays rooted. Show the effect that changes and keep any remaining obstacle visible. Tests retain the physical acid layer and the ordinary grip. Rinsing and breaking free still have distinct jobs. [Play evidence](Verification/MachineSystems/CombatRoll20261216/README.md)

## December 16 · Who just thawed?

An observed recovery is useful evidence when deciding whether to approach a neighbor. Losing sight removes the report while simulation continues. A carried item can report its own change with verified direct custody. Storage contents and distant reports remain separate. [Play evidence](Verification/MachineSystems/CombatThaw20261216/README.md)

## December 16 · When water puts a fire out

A puddle can make the difference between spending a carried measure and saving it. Finite fuel, real residual heat, fresh ignition and ordinary cooking retain separate rules. This is a world interaction and gives no new away-processing or route guarantee. [Play evidence](Verification/MachineSystems/CombatQuench20261216/README.md)

## December 16 · Stay stops the chase

**Companions on a route.** A traveler can tell a recruit to stay during a chase and later ask them to follow. Only direct personal danger can prompt a close response while they wait. Party assistance, paid commitments and explicit step-aside requests retain their own rules. This grants no unattended site security, offscreen simulation or freight benefit. [Play evidence](Verification/MachineSystems/CombatOrders20261216/README.md)

## December 16 · Put out the fire on someone beside you

The same water a traveler can drink, pour onto a tile or give to someone on fire now has a clear choice at the recipient. All nine authored water carriers use the existing payment. Fire clay offers another outcome without adding wetness. The Sill comparison is a combat interaction check. Machine and delivery acceptance stays unchanged. [Play evidence](Verification/MachineSystems/CombatDouse20261216/README.md)

## December 16 · What did you actually see at the yard?

The same fight can be visible from only one side. An observer should decide whether to investigate from what was actually visible. Keep both the result and the explanation usable when the observer moves closer. [Play evidence](Verification/MachineSystems/CombatWitness20261216/README.md)

## December 16 · Can you slip past a pale hunter?

Test the first ordinary action after a quiet approach. Waiting gave no free location, the strip covered only its own tile and a saved noise did not follow the traveler onto it. A field tool’s usefulness should survive timing differences and a reload. [Play evidence](Verification/MachineSystems/CombatHearing20261216/README.md)

## December 16 · Who can you see in a chase?

Keep an actor’s own perception separate from the information the player receives. A scrabbler searched the same remembered square with and without a visible message. Tests also covered pale stalker and matriarch hearing. No change to routing, shipments or the 45 acceptance gates. [Play evidence](Verification/MachineSystems/CombatPursuit20261216/README.md)

## December 16 · Where did the blow land?

A shared clothing slot should describe the hands it protects in the combat log. The same distinction applies to individual animal feet. The audit exercised 137 authored bodies and four matched private encounters. The 45 requirements and machine delivery gates are unchanged. [Play evidence](Verification/MachineSystems/CombatContact20261216/README.md)

## December 16 · How much time does changing gear take?

Use the actual turn cost where the player chooses equipment. The same ordinary swap is free from Pack or Equipment, and a changed outfit gives nearby creatures time to act. Review the actual occupied slots again before a replacement. No changes to machine acceptance or the 45 requirements. [Play evidence](Verification/MachineSystems/CombatGear20261216/README.md)

## December 16 · What will one dose do for them?

Helping a wounded worker during a pickup now shows how much each carried item can restore. The porter keeps the same physical load and job. The meal option can preserve a tonic for the road. One treatment takes a turn. The payment still depends on delivering the cargo. [Play evidence](Verification/MachineSystems/CombatAid20261216/README.md)

## December 16 · See who is in a spell’s path

A pull beside water is useful when there is room for movement. The player can compare pulling a distant creature across the trap with stepping away to let it approach. The direction preview explains the adjacent exception without promising a landing. Existing terrain, movement and trap rules determine the result. [Play evidence](Verification/MachineSystems/CombatLine20261216/README.md)

## December 16 · Tell which creature set off the trap

At the eastern shoulder beyond North Works a traveler can walk south and let a pursuer spring the trap, step onto it personally or draw an enemy over the water with Undertow. Immediate reports distinguish the square that triggered the trap from the square the victim occupies after sliding. These are existing approaches. The change makes their outcomes readable. [Play evidence](Verification/MachineSystems/CombatLanding20261216/README.md)

## December 16 · Confirm the first person in reach

The same decision applies at arm’s length and across a gap. The player can decline a direct skill and still negotiate passage with the person in its path. At Tally, asking Darret to move took one turn. Cancelling Lunge took none. Area effects, charging movement and indirect contacts retain independent rules. [Play evidence](Verification/MachineSystems/CombatReach20261216/README.md)

## December 16 · Confirm an adjacent skill before hurting a bystander

Changing the use of a tile need not change a relationship. A player beside a farmer can reconsider a targeted skill and resume trade. An earlier event listener cannot redirect the attack to a new occupant. This input check leaves NPC decisions, secondary contacts and faction policy intact. [Play evidence](Verification/MachineSystems/CombatCourtesy20261216/README.md)

## December 16 · What counts for Shank and Flurry

Skill and ability details use the same authored text. The common range reader distinguishes one cell from several. The comparison covers the linked effects and the separate timing of reading and acting. [Play evidence](Verification/MachineSystems/CombatSkillTerms20261216/README.md)

## December 16 · Tell neighboring attackers apart in a counterattack

Visible names now distinguish the two actors during player melee, automatic replies, parries and physical throws. A committed projectile reports at the same HP change as a direct hit. Attacker selection, effects, odds and the single action cost stay intact. The coverage includes one forced miss per eligible creature type and separate sight, footprint and interruption cases. [Play evidence](Verification/MachineSystems/CombatReply20261216/README.md)

## December 16 · Inspect the pile under a nearby creature

The same visible-source check covers every offered ground type and all eight neighboring directions. The exact pile stays attached to the menu until it closes. A lost or changed source gets no new detail or substitute transfer. These are transient interaction checks with no saved data changes. [Play evidence](Verification/MachineSystems/CombatPile20261216/README.md)

## December 16 · Return to the chosen throwable

Keep action origin separate from the cursor’s starting position. Test the same physical object through each entry and exit, then check a stack that breaks on impact. This changes no vendor, freight, fitting, save or action-cost rule. [Play evidence](Verification/MachineSystems/CombatQuickThrow20261216/README.md)

## December 16 · See the creature under the controller cursor

The shared physical contact check serves the first blocker when held, the normal controller attack and the adjacent preview. The latter two can also select a visible creature on passable ground. A short description of health and conditions is shared with thrown item aiming. These changes grant no new permission and change no machine acceptance. [Play evidence](Verification/MachineSystems/CombatAim20261216/README.md)

## December 16 · Choose which adjacent enemy to attack

Keep choosing an adjacent opponent independent from walking, forcing an attack or using the nearest shortcut. Check the first contact before interpreting a later reaction. Coverage includes 135 creature variants under controlled hostility. No changes to machine or route acceptance. [Play evidence](Verification/MachineSystems/CombatDirection20261216/README.md)

## December 16 · Stop safely and choose one deliberate turn

Reuse the current safety check for automatic local movement, destinations and both long waits. A saved route, freight contract and paid rest have their own terms. They do not inherit this controller UI. No change to the 45 project requirements. [Play evidence](Verification/MachineSystems/CombatWaiting20261216/README.md)

## December 16 · No new condition announcements after death

Keep the subject of a status message separate from the source of the hit. The same contact can end one fight, start a condition on a survivor and alarm a witness. Tested at Gleaners and on a 1 HP snake. No change to event dispatch, progression or the 45 requirements. [Play evidence](Verification/MachineSystems/CombatOnset20261216/README.md)

## December 16 · Read the hit before the death

The evidence for a decision should survive another action or a reaction. While rooted beside an opponent with one HP left, the traveler could attack in place or wait for bleeding. Both outcomes now show the last loss before the death and reward. No change to turn costs, attack strength or the machine roster. [Play evidence](Verification/MachineSystems/CombatSequence20261216/README.md)

## December 16 · When someone blocks your retreat

A route can have a temporary obstruction even when the ground is passable. A player attempting a step now sees who is in the way and whether there is a supported request to move. This adds no porter pathfinding, forced movement or new machine dependency. [Play evidence](Verification/MachineSystems/CombatPassage20261216/README.md)

## December 16 · The southern dispatch yard and its movable beam

A site can reuse a portable skill without prescribing it. The same opening now supports the slower intact haul or a single cut that yields two timber. Both leave the same cache and the other entrance in place. The change restores a missing encounter and leaves all 45 statuses as recorded. [Play evidence](Verification/MachineSystems/CombatYard20261216/README.md)

## December 16 · Wake on actual harm and keep renewed sleep quiet

An effect ending can trigger other changes. Resolve sleep from actual HP loss, keep unrelated restrictions and process each existing turn effect at most once per phase. Keep the live encounter and the map generation tests separate. No additional machine or route gate is claimed. [Play evidence](Verification/MachineSystems/CombatConditions20261216/README.md)

## December 16 · Show which outfit costs a turn

Reusing working clothes is optional. A player switching in the field can see whether to spend a turn, replace one item directly or retrieve something first. Save, preparation, turn and possession rules stay the same. No change to the 45 acceptance gates. [Play evidence](Verification/MachineSystems/CombatEquipment20261216/README.md)

## December 16 · See where a spell will reach

The player can use the same cue to judge a creature, a nearer exposed object or an interactive pool. Learned powers keep their distinct requirements. An out-of-range creature is useful information even when the player chooses to spend a turn elsewhere. No change to the original 45 acceptance gates. [Play evidence](Verification/MachineSystems/CombatRange20261216/README.md)

## December 16 · Explain a fatal condition without announcing recovery

The combat pass now separates fatal condition, credited attacker and ordinary recovery. A traveler choosing between waiting and rinsing can see whether corrosion ended the fight. No changes to the original 45 requirements or their acceptance status. [Play evidence](Verification/MachineSystems/CombatDefeat20261216/README.md)

## December 16 · Report only the health each effect took

Periodic damage messages use the amount lost to the hit itself. Burning scenery still uses its own hardness and structural health. No changes to production, rewards, progression or the 45 acceptance gates. [Play evidence](Verification/MachineSystems/CombatDamage20261216/README.md)

## December 16 · Know when to rinse away acid

At the Morrowfast sundew a flask serves as an immediate defense. Focus explains that acid weakens and tells the player how much clean water a rinse costs. Item previews give the starting value. Existing movement, enemy, liquid and combat rules still determine the outcome. No change to the 45 acceptance gates. [Play evidence](Verification/MachineSystems/CombatAcid20261216/README.md)

## December 16 · Fight in place when held

An input can have two meanings. While trapped, the player can still respond to an adjacent enemy without leaving the tile. Test the intended action independently of walking. Visible footprint contact, doors, neutral actors and full action blocks stay separate. This combat change adds no routes, machines or project requirements. [Play evidence](Verification/MachineSystems/CombatRetreat20261216/README.md)

## December 16 · Keep a refused ability’s reason in view

A free action can still be confusing if the last message contradicts the first. Share refusal handling across active skills and powers, and keep the control needed to fix an empty slot in the log. No route, machine or public package changes. Continue the combat rotation before returning to the 45. [Play evidence](Verification/MachineSystems/CombatRefusal20261216/README.md)

## December 16 · See who else a thrown treatment can reach

The shared throw preview now names possible splash recipients, including the traveler and non-hostile bystanders. First contact and ground effects remain separate. Choosing another landing square or cancelling stays free. Grenade dispersal and later terrain reactions keep their own rules. [Play evidence](Verification/MachineSystems/CombatSightline20261216/README.md)

## December 16 · Tell natural recovery apart from treatment

Use an effect’s actual removal cause when a player could reasonably credit the last item used. The first two cases are bleeding and stun. A second run of the same ordinary drink still left bleeding active. No new recovery rule or machine dependency. [Play evidence](Verification/MachineSystems/RecoveryCause20261216/README.md)

## December 16 · Know what a dose will restore

Use an injured traveler’s actual missing HP to show the return from a dose. Preserve the choice between restoring health and treating a condition. A mixed brew points to its other effects. Keep storage access and prepared food rules independent. [Play evidence](Verification/MachineSystems/CombatRecovery20261216/README.md)

## December 16 · Choose one tile for a ground pour

Ground delivery, direct treatment and giving liquid to a fixture have different results. Keep the original physical commands and distinguish the destinations on screen. Underfoot water can both leave a puddle and wet an occupant. The check covers local contact and persistence, with no new machine or route acceptance. [Play evidence](Verification/MachineSystems/PourCursor20261215/README.md)

## December 15 · Which sari-snake is selected?

Combat now uses the same visible information for inspecting a creature and aiming a carried item. Selecting a body, pointing at ground and first contact are separate observations. This is a presentation fix with no new effects or changes to the 45 milestones. [Play evidence](Verification/MachineSystems/CombatTarget20261215/README.md)

## December 15 · Filling a flask at the peat bank

One visible edge is enough to identify a reachable supply. Multiple edges of one pool share stock. The selected contact sets the direction shown through C. The exact supply and liquid still control payment. This is a field interaction and changes no machine acceptance gate. [Play evidence](Verification/MachineSystems/FlaskBank20261215/README.md)

## December 15 · Moving a young crop by direction

The rain allowance stays with the soil, while growth and moisture travel with the crop. In one shower the original plot stayed dry after a wait and an unspent southern plot provided nine more moist rounds after the move. This uses the existing weather rules. [Play evidence](Verification/MachineSystems/TransplantDirection20261215/README.md)

## December 15 · When a visible obstacle stops a step

A traveler testing a ledge can distinguish an obstruction from a missed input and choose a different step. A visible obstacle gives no direction to another entrance. The change carries no new route, machine or terrain capability. [Play evidence](Verification/MachineSystems/RimStep20261215/README.md)

## December 15 · Sharing a garden bed with camp gear

Let a traveler change the purpose of the same patch of ground without buying or preparing another bed. Recheck both action orders before spending the seed or installing a kit. Other locations and machines keep their own rules. [Play evidence](Verification/MachineSystems/GardenCamp20261215/README.md)

## December 15 · Examining a cloud over mire

Compare a free inspection and a wait with the existing fan and bellows. Contact risk remains visible as the cloud changes. No new simulation or machine capability is claimed. [Play evidence](Verification/MachineSystems/CloudContact20261215/README.md)

## December 15 · Walking around a visible hazard on the way to the stairs

Automatic stair travel now tests the same faction exemptions as actual contact and takes account of visible spent state. An interrupted traveler can recheck the nest and decide whether to proceed. This changes neither porter planning nor the acceptance status of any machine. [Play evidence](Verification/MachineSystems/StairDetour20261215/README.md)

## December 15 · Returning to an emptied cache

When a traveler returns to a cache, distinguish what they saw from what someone might have placed there since. Opening, taking and storing update the traveler's memory. No new route, delivery or machine acceptance claim. [Play evidence](Verification/MachineSystems/EmptyCache20261215/README.md)

## December 15 · What blocked the step?

Plain fixed obstacles can now explain their own effect on foot travel. The sentence makes no promise about alternate routes, tools or special movement. Route pricing, hauling and machine acceptance remain unchanged. [Play evidence](Verification/MachineSystems/CaveObstacle20261215/README.md)

## December 15 · Gathering at your feet

One-step field work uses a common reach check at selection and again at commitment. Physical access to an exposed surface includes the tile the traveler occupies. Gathering takes a turn, makes noise and shares the source with other tools. Paid collection and site security remain separate. [Play evidence](Verification/MachineSystems/UnderfootGather20261215/README.md)

## December 15 · First contact with Ginmere mire

Local work depends on the actual liquid at the traveler's feet. The generation tests now verify mire, brine and spray water by identity. This verification change adds no new gathering rule or machine acceptance. [Play evidence](Verification/MachineSystems/GinmereMire20261215/README.md)

## December 15 · Returning to a pricklebrow nest

Movement and the nest reader now share one physical fact. A returning traveler can recognize a disturbed hollow without learning which animals are nearby. This adds local route information and leaves hauling, security and machine acceptance unchanged. [Play evidence](Verification/MachineSystems/NestReturn20261215/README.md)

## December 15 · Reading the sounding rod in a cave

The sounding rod now supports comparing previously heard bearings in place. The existing log and the reader share the same saved words. The action does not survey again, identify a destination or establish a new survey machine. [Play evidence](Verification/MachineSystems/RodNotebook20261215/README.md)

## December 15 · Lighting a wickrush candle

Wickrush already yields a portable candle. Its ignition and extinguishing messages now follow that candle, even with a lit torch in the pack. The same rule covers borrowing a flame at a lamp. No change to crafting, fuel rates or machine status. [Play evidence](Verification/MachineSystems/CandleAtCamp20261215/README.md)

## December 15 · Casting between two ponds

Catching the same fish can leave a different pond ready for a second cast. The carried net identifies the bank before the traveler spends a turn. The same stock still supports traps. No new catch, replenishment rule or machine acceptance. [Play evidence](Verification/MachineSystems/NetBank20261215/README.md)

## December 15 · Choose the right water carrier

Growing a water carrier gives the traveler another choice at a scarce source. A shell with one drink needs only one more to fill it. The seven-way puddle menu shows that before committing and the receipt names the chosen container. No changes to production, prices or machine acceptance. [Play evidence](Verification/MachineSystems/WaterCarrierNames20261215/README.md)

## December 15 · Where a portable light shines

A hand can be worth more than a moving light. Leaving the torch on the ground lets the traveler work with both hands. Packing it instead saves fuel. The compact detail keeps the ignition choice visible beside that tradeoff. [Play evidence](Verification/MachineSystems/PackedLight20261215/README.md)

## December 15 · Seven notes, one trail menu

The cave rubble already read as terrain. No free resource was introduced. Its menu exposed seven ways to spend the same sand. One trail entry now keeps the other choices visible. An explicit result name can identify a choice even when every option uses the same item. [Play evidence](Verification/MachineSystems/TrailNoteMenu20261215/README.md)

## December 15 · Pack the catch without a fire

Pale-salt can start the field recipe alongside its existing trade and infusion uses. A lake pair comes first where possible. Recheck exact ingredients through payment and reject a late reservation or freeze. The raw alternative left one more portion and the salt. [Play evidence](Verification/MachineSystems/PerchFieldSalt20261215/README.md)

## December 15 · Choose a bottle from the ground

A traveler can identify the water left at a supply stop and leave it for the return trip. Both nearby interaction and pickup use the existing public vessel reading. Unknown contents stay unknown. [Play evidence](Verification/MachineSystems/GroundFlasks20261215/README.md)

## December 15 · Choose a flask for heat-proofing

The same numbered flasks and player marks work for protective coatings and water collection. Choosing the destination remains a practical way to prepare gear while saving room for another use. [Play evidence](Verification/MachineSystems/ProofingFlask20261215/README.md)

## December 15 · Leave the book by the fire

The player can leave supplies at a camp and still reach the fire in one selection. The shortcut uses the same target as Everything here. A loose hearth kit or scattered cooking coals still have their own actions. [Play evidence](Verification/MachineSystems/UnderfootFire20261215/README.md)

## December 15 · How long will I sleep?

Rest uses the existing clock and local light names. The same choice now makes sense when waiting for a few moments of daylight, planning a longer trip or budgeting fuel. No clock, healing or access changes. [Play evidence](Verification/MachineSystems/RestTiming20261215/README.md)

## December 15 · Two timber from the wreck

The existing harvesting and cutting actions now work on a fallen cart. Taking the wood clears the path. Saving the strap first costs another turn. A burning cart can cook a meal, and a surviving doused cart can later yield wood. [Play evidence](Verification/MachineSystems/CartTimber20261215/README.md)

## December 15 · Cooking at zero flame turns

Show the traveler when cooking still works after a flame dies out. A field fire with finite heat makes no such offer. No change to fuel, rest or cooking costs. [Play evidence](Verification/MachineSystems/CampfireService20261215/README.md)

## December 15 · Choose supper before spending a stack

A lone stack now shows exactly how many items would go on the fire. With two lake perch and one hearthbulb, a traveler can spot the smaller meal and save the fish for later. An overturned cart offers the same choice only while hot and burning. [Play evidence](Verification/MachineSystems/FireCookRows20261215/README.md)

## December 15 · Leave a clue for the next traveler

A traveler can follow the drover’s honey tip and leave the page at the hedge. Taking the tally along for later remains a separate decision. Learning the words does not reveal the state of a distant hive. [Play evidence](Verification/MachineSystems/StoredTally20261215/README.md)

## December 15 · Save the moss for the road

Leave both torches together and light the coals from the pack. A nearby fire and a carried flame both let the traveler save the last striker charge or a piece of fire-moss. [Play evidence](Verification/MachineSystems/SharedFlame20261215/README.md)

## December 15 · Decide whether to spend the last five drams

A traveler among the reeds can read the cost and duration of protection before leaving an offering. Repeated offerings explain the added layer. The player can carry on without spending a turn or any money. [Play evidence](Verification/MachineSystems/ShrineOffering20261215/README.md)

## December 15 · Understand what survives clearing a path

Breaking clears an obstacle. The new hint warns which resources would be lost. A berry bush offered one to three berries through Harvest. The traveler chose it and kept three through Continue. The post by the trough could be walked around. [Play evidence](Verification/MachineSystems/BreakPreview20261215/README.md)

## December 15 · Keep heat and collection accessible

A nearby natural vent fed a tray on clear ground. The cold campfire kept its own fuel and ignition actions. Set Down, Move and Make Camp use the same rule for all carried kit types. The player can lift old overlapping trays. [Play evidence](Verification/MachineSystems/FixtureGround20261215/README.md)

## December 15 · Reuse a campsite square

The same grass supports a hush strip or a fire. Retrieve the strip to put down a fire there. Layered paths and liquid films remain useful. The ground check applies to both the selected item and the selected place. [Play evidence](Verification/MachineSystems/DeviceGround20261215/README.md)

## December 15 · Keep the last moss for later

A traveler with one fire-moss and a lit torch could save the moss, light the cooking coals in one turn and make a meal after returning. A deliberate choice of moss still spends the moss. C keeps the option of nearby heat. [Play evidence](Verification/MachineSystems/PackCoals20261215/README.md)

## December 15 · Two ways to use the last fire-moss

Both fires can cook a meal. A traveler on Choir ground sees the cost of a spreading fire before committing. The same action elsewhere still warns about spread without quoting a local penalty. [Play evidence](Verification/MachineSystems/ChoirFire20261215/README.md)

## December 15 · Keep the load together

The two sprigs from the Grovelands compost row traveled in a waysite basket. Another visit took only its honeycomb and left the sprigs behind. The marsh basket held physical coins until collection and retained both frog oils. This gives a traveler a choice between capacity now and supplies for the return trip. [Play evidence](Verification/MachineSystems/WovenBasket20261215/README.md)

## December 15 · A field opportunity from either direction

Two opposite choices on a Grovelands walk now name the action at first contact. One earned sprig stack survived Continue. A working still remains an optional next step. No new route or production gate. [Play evidence](Verification/MachineSystems/CompostRow20261215/README.md)

## December 15 · Route work and material recovery

Cutting or hauling the beam both clear the same square. Decisions depend on what to keep, a movable barrier or two lengths of timber. The traveler walked into the gap after Continue and used a length at a fire in another branch. No route reward or machine gate changed. [Play evidence](Verification/MachineSystems/BeamSalvage20261215/README.md)

## December 15 · A short stop on the trail

One dry patch can supply the fuel for supper. Two matched branches compared a handful with a piece of timber, then spent the same ignition item. The smaller fire lasted long enough to cook and expired when predicted. This adds an outdoor use of gathering, carrying and cooking. Machine acceptance and route guarantees are unchanged. [Play evidence](Verification/MachineSystems/BrushFuel20261215/README.md)

## December 15 · A short move can favor leaving the sled in the pack

Compare the current load with the fitted load before spending an action. At Peat Works, six extra pounds raised required Strength from 8 to 9 and improved hauling Speed from 70 to 81. The single pull was quicker overall without fitting. Repeated hauling and travel between chunks remain separate questions. [Play evidence](Verification/MachineSystems/HaulRequirements20261215/README.md)

## December 15 · Decide whether a return trip for liquid is worthwhile

Before collecting, read the nearby pool's remaining amount. The pack and C draw from the same stock. A visible film alone supplies no extra measures. Water under steam and brine on grass confirmed the distinction. No machine acceptance or route status changed. [Play evidence](Verification/MachineSystems/PuddleAmount20261215/README.md)

## December 15 · A reliable crossing needs a reliable return

A traveler can check the anchor from a ledge or from carried cord. Rig a valid pair once and return on the same line. A nearer ordinary stair cannot pull the traveler away from the destination. This is a local crossing and grants no hauling or buyer privileges. [Play evidence](Verification/MachineSystems/RopeAnchor20261215/README.md)

## December 15 · Choose what catches at a seep

A traveler at a tar seep can collect finite oil, ignite the coating for smoke and embers, or set the seep itself alight. C and the carried item agree on payment for the chosen target. The separate brine approach offered no ignition. [Play evidence](Verification/MachineSystems/TarSeep20261215/README.md)

## December 15 · Open a path beside a cache

A carried woodcutting tool can selectively clear plant barriers one square at a time. A matched chest stayed at 14/14 after the traveler opened a route and fell to 10/14 when fire spread. This demonstrates local access and preserved surroundings. No remote routing or security guarantee follows. [Play evidence](Verification/MachineSystems/VineWall20261215/README.md)

## December 15 · Use the crossing that is actually here

Standing on a stair now lets the player take it from C. A paid, linked rope also offers a climb through the corresponding stair capability. No automatic approach, generated link or new route credit. [Play evidence](Verification/MachineSystems/CaveStairs20261215/README.md)

## December 15 · Check the destination of a clue

Two Sodden slates describe what travelers can still do. One actual gourd slicked the reeds. A separate pair from an earned harvest went through Peat Works and fueled a torch. These were separate visits, with no new carrier or ferry service. [Play evidence](Verification/MachineSystems/FerrySlate20261215/README.md)

## December 15 · Carry a backup for the fire

When the southern campfire burned out, the same eastern coals could still be relit from a striker or dry moss. The remaining fuel limits useful heat. [Play evidence](Verification/MachineSystems/SoakedCoals20261215/README.md)

## December 15 · Recover a local clue

A player can reopen the world log at the wall and see which surface blocks glare. Both the Beating and the Spread kept their existing environmental rules. [Play evidence](Verification/MachineSystems/TerrainNames20261215/README.md)

## December 15 · Plan the next stop

A traveler can see whether filling a flask will exhaust the supply. Three drinks at the covered cistern passed no time. Bottling all three cost one action and carried water onward. [Play evidence](Verification/MachineSystems/CisternReadout20261215/README.md)

## December 15 · Reading a shelter before moving

At the same time and with the same gear, moving one square changed whether midday glare worsened thirst. Visible, explored ground now says where the protection begins. [Play evidence](Verification/MachineSystems/BeatingFloor20261215/README.md)

## December 15 · Reading a field action

The same comb offers food or coating. The recipient, cost and end of the effect are now distinguishable across a save. The world log preserves older turn boundaries. [Play evidence](Verification/MachineSystems/CoatingWords20261215/README.md)

## December 15 · Take it or leave it

A traveler sees what a patch will yield before it disappears. A harvested comb can become food or a sticky coating. Existing public, finite harvests only. [Play evidence](Verification/MachineSystems/WildHarvest20261215/README.md)

## December 15 · A use for the water you carried back

A returned tonic flask filled in Sodden can prevent further greatdew damage while the plant still holds the traveler. Underfoot and inventory actions share the actual charge and treatment. A wet target can still be corroding. Practical field interaction only, no new machine or route acceptance. [Play evidence](Verification/MachineSystems/DewRinse20261215/README.md)

## December 15, 2026 · Choosing a source in Sodden

At a bank between two supplies the returned flask can collect either. Ground and pack agree on the water cost. Show the ground once and keep distinct effects in view. No new production rule. [Play evidence](Verification/MachineSystems/PeatWater20261215/README.md)

## December 15, 2026 · A choice on the approach

The same entry warning applies at greatdew and wine-leaf sundew. Keep adjacent travel available, show the actual risk before entry and preserve the use of carried supplies while held. The learned detour in Sodden cost two ordinary steps. [Play evidence](Verification/MachineSystems/DewStep20261215/README.md)

**December 15 • A field cache or a clear path.** The carried tool now offers visible timber choices, including a warning before sacrificing storage. In Sodden the paid spill survived Continue. In the Grovelands the tree gave three lengths and left walkable ground. [Play evidence](Verification/MachineSystems/SoddenReeds20261215/README.md)

**December 15 • A place to leave a spare.** A traveler can cache a carried item in a visible hollow log from either side of the interaction. The same shortcut covers ordinary accessible storage. A cache does not become a freight or automatic supply point. [Play evidence](Verification/MachineSystems/LogCache20261215/README.md)

**December 15 • Two stacks and two fires.** Switching the selected timber stack changed which one was spent while the eastern fire still gained ten fuel. A stored stack paid the camp hearth independently. [Play evidence](Verification/MachineSystems/PackFuel20261215/README.md)

**Fuel choice in the field.** Extra fuel can matter now or after relighting. Distinguish that from wasted capacity. C on a new fire over steam still reaches the shared catch. [Play evidence](Verification/MachineSystems/VentCamp20261215/README.md)

**Water from steam.** Two vents sharing a catch offer one pack choice per vessel. Distinct supplies remain selectable. A hidden or lost target cancels the original choice. [Play evidence](Verification/MachineSystems/VentDirection20261215/README.md)

**Gathering for regional processing.** A traveler can leave wet spoil on the seam to dry or make room first. Sill shows the heavier alternative before it spends the sand. Four known packets share the rule. [Play evidence](Verification/MachineSystems/GatherPacket20261215/README.md)

**Morrowfast • Screen a known mixture.** Wet and dry gathering now lead to distinct tool and drying advice across five packet types. A hot field campfire dried all five natively. Ground drying and actual separation were played. [Play evidence](Verification/MachineSystems/ClayScreening20261215/README.md)

**December 15 — Choose camp ground before committing.** Moving north one cell allowed two settling trays instead of one. A partial camp names what stayed packed. Placement counts do not promise production. [Play evidence](Verification/MachineSystems/CampPlacement20261215/README.md)

**December 15 — Wet ground and planting.** One visible explanation directs the player to the bank, where ordinary planting still works without a hoe. Verified on an acid pool and adjoining grass. [Play evidence](Verification/MachineSystems/PoolPlanting20261215/README.md)

**Outdoor work — two small water supplies.** The same finite cleanup can use a flask, a skin or two single measures. At the Workshop a transfer alone allowed 35 acid to dry. Rinsing removed 20 more. No health difference claimed. [Play evidence](Verification/MachineSystems/SplitRinse20261215/README.md)

**Outdoor decisions — stay at the lake or move on.** The bank and carried net give the same remaining time, with a set trap as an alternative while fish remain. Both perch types covered in tests and ordinary perch in live play. [Play evidence](Verification/MachineSystems/ShoalReturn20261215/README.md)

**Environmental actions — clear, freeze or electrify a film.** Brine on grass exposes the different costs and consequences of four actions. A separate ordinary oil trial verified removing a slick and crossing the cleared square after Continue. [Play evidence](Verification/MachineSystems/GroundFilmChoices20261215/README.md)

**Local processing — choose among visible supplies.** A spent vent, fresh ash and independent multi-cell pools now have distinct pack choices without changing tray budgets, reach or daily renewal. [Play evidence](Verification/MachineSystems/ScraperChoice20261215/README.md)

**Second pass — Save water or grow now.** A field reader distinguishes a useful shower from one the bed has already received. A single flask measure can still buy real growth. [Play evidence](Verification/MachineSystems/ReplantedRain20261215/README.md)

**Second pass — Mark the way back.** The traveler can see when to clear the ground, move, or keep silver sand for slippery footing. The placed note reflects the author’s choice and makes no claim about the route ahead. [Play evidence](Verification/MachineSystems/SandTrail20261215/README.md)

**Second pass — Find the bed.** Start at the seed or at a prepared patch. Show the missing ground condition before spending, keep usable neighbors distinct and avoid refunding independent actions. [Play evidence](Verification/MachineSystems/SeedDirections20261215/README.md)

**Second pass — Choose shelter or heat.** A wet item can show the direction and result for a nearby hearth alongside shelter in the rain. Neither requires dropping the equipment or refueling an already usable fire. [Play evidence](Verification/MachineSystems/DryByFire20261215/README.md)

**Second pass — Cinderhold.** A traveler with a damp light can stop drying once moisture permits ignition, step beside a visible flame or bring a portable source. The reader and Light distinguish moisture from access. No new weather penalty. [Play evidence](Verification/MachineSystems/TorchReadiness20261215/README.md)

**Second pass — A wet torch in the rain.** Use nearby cover directly from the item, or browse the gear at the awning. Moving out of reach removes the choice. This expands access to existing surface work without adding a recipe or changing natural drying. [Play evidence](Verification/MachineSystems/AirOutFromPack20261215/README.md)

**Second pass — What to try next.** At the carry limit the tray says to make room and promises the catch will stay put. The same preview explains the different requirements to cook or salt a perch. [Play evidence](Verification/MachineSystems/BlockedActionReasons20261215/README.md)

**Second pass — Leaving the vent.** Keep a tray working and gather in place or carry it away and gather later. Both paths kept the same spent vent, and the pack offered heat-proofing after Continue. [Packed tray comparison](Verification/MachineSystems/PackedTray20261215/README.md)

**Second pass — Supper on the way out of the Stump.** A traveler can lift a working trap and take its stored fish later. Staying by the water saves a turn and keeps the trap working. Both approaches preserve the same pond balance. [Retrieving a packed catch](Verification/MachineSystems/CarriedCatch20261215/README.md)

**Two neighbors at the allotment.** A flask can distinguish south from southeast when both targets have the same name. The chosen creature alone was soaked through Continue. Shared direction and visibility rules cover clay rescues too. [Choosing the right creature](Verification/MachineSystems/DrenchDirection20261215/README.md)

**Morrowfast in the rain.** The visible frames share one finite supply. A traveler can fill a flask from the pack and leave the remaining water for another vessel or walk on. Verified at both frames and across Continue. [Catching rain](Verification/MachineSystems/CatchRain20261215/README.md)

**Second pass — A reason to leave the ore.** A traveler deciding between the local vein and iron from elsewhere can see the Rot Choir cost before taking the first piece. A seam outside Choir ground carries no such charge. [Mining on Choir ground](Verification/MachineSystems/ChoirGround20261215/README.md)

**Second pass — Harvest at the bank or carry the body.** A visible reedfrog now offers a known chance at oil before the player takes on ten pounds of weight. The same preview covers all 21 creature sources with a harvest product. [Harvesting remains](Verification/MachineSystems/FieldHarvest20261215/README.md)

**Second pass — One measure of sand.** Choosing a direction in the pack shows the same slip hazard as the ground action. Spending a turn for traction, risking the short crossing or keeping the material for later all remain possible. [Grit and ice](Verification/MachineSystems/GritFooting20261215/README.md)

**Second pass — Timber on a walk.** A Grovelands tree and a hollow log on the peat bank share a tool. The hatchet now shows the local action and makes the cost of losing a container clear before the cut. [Timber reader](Verification/MachineSystems/TimberReader20261214/README.md)

**Second pass — From the still to the garden.** Clean water can be rationed from the flask itself. The Sodden traveler could compare two extra rounds on damp soil with seven later and keep a drink through harvest. No machine acceptance changed. [Water from the pack](Verification/MachineSystems/WaterFromPack20261214/README.md)

**Second pass — Leave camp with water to spare.** The traveler can keep unused water in the chosen vessel, leave a cool fire with fuel ready for a return journey, or spend a full flask and recover the surplus from the ground. Built campfires and installed portable hearths share the heat rule. [Fire and water](Verification/MachineSystems/WorldWater20261214/README.md)

**Field equipment.** Check how a work tool helps before paying. Tally showed the scraper’s use, weight, price, refund and shortfall. [Rental checks](Verification/MachineSystems/RackInspection20261214/README.md)

**Second pass — Village hospitality.** Use the same occupied, reserved and standing-place rules in the world menus and the actions they offer. [Village chairs and beds](Verification/MachineSystems/FurnitureAvailability20261214/README.md)

**Second pass — Near ordinary provisions.** Water drawn at a Wellmeet well fits a returned tonic glass. At the Peat Works a traveler can eat one ration from a packed chest while its remaining food stays put. [Flask drinking](Verification/MachineSystems/DrinkFreshWater20261214/README.md) · [Eating from storage](Verification/MachineSystems/StoredProvisions20261214/README.md) · [Well choices](Verification/MachineSystems/SourceDrinkingLabels20261214/README.md)

**Second pass — Separate provisions while traveling.** A traveler carrying a camp box and a packed chest can choose the pantry for a stack of food and keep the other box available for work supplies. Packing goods costs no turn and leaves total weight unchanged. [Sill and Peat Works playtest](Verification/MachineSystems/ItemFirstStow20261214/README.md)

**Second pass — Return field tools along the journey.** Borrow a sieve in Tine, pack it for travel and return it at Tally or Sill. The traveler can choose a convenient counter without unpacking the bag. [Counter playtest](Verification/MachineSystems/PackedLoanReturns20261214/README.md)

**Second pass — Food on a full-pack journey.** A traveler can stop for one loose portion without rearranging cargo. Cooked food still grants its earned preparation, and a wrapped field meal can stop bleeding where it is found. [Play evidence](Verification/MachineSystems/LooseFood20261214/README.md)

**Second pass — Move a field trap.** One earned coil can cover a different approach tomorrow if the traveler returns before anything springs the loop. The same coil can go back to repairing a well line. Compare those choices with spending the coil by walking into the trap. [Play evidence](Verification/MachineSystems/UnstakeCordSnare20261214/README.md)

**Second pass — Choose what two coils are worth at the well.** The cord description keeps water, a snare and both fishing tools visible before the traveler spends anything. An earned two-coil stack lost exactly one when the traveler staked a loop. [Cord at the allotment well](Verification/MachineSystems/ReadingKnotflaxCord20261214/README.md)

**Second pass — Hear how town repairs are holding up.** A newcomer and someone returning with the manual can ask the same question about a well, oven or watch lantern. The answer follows the condition saved for that town. [Village repair conversations](Verification/MachineSystems/VillageRepairNews20261214/README.md)

**Second pass — Judge a load before moving it.** A traveler collecting supplies can see exactly how much a partial pickup leaves them carrying. The same calculation covers loose material and public crate stock. [Cinderhold pickup details](Verification/MachineSystems/WholeStackReadout20261214/README.md)

**Second pass — Take the instructions to either town.** Sill and Wellmeet share a working oven design and well lining. A traveler can use the same repair references in both villages. [Repair manual playtest](Verification/MachineSystems/SillRepairManuals20261214/README.md)

**Second pass — Read a method on site.** The traveler can consult the elder’s loose paper and plan a trip for ward oil ingredients, or take the paper along to the warden. [Ground-book playtest](Verification/MachineSystems/GroundRecipeBooks20261214/README.md)

**Second pass — Leave part of the load for later.** Partial pickup lets a traveler collect a small usable amount while keeping room for another find. The same action applies to food, materials and unsellable loose reagents. Tested on a Cinderhold pile and open crate. [Cinderhold pickup playtest](Verification/MachineSystems/TakeOne20261214/README.md)

**Second pass — Sell part of a harvest.** A cash-poor buyer can take a smaller quantity of an ordinary resource. The traveler can keep the rest, or turn a sale into enough money for a needed purchase on the same visit. [Sill cash trade playtest](Verification/MachineSystems/AffordableTrade20261214/README.md)

**Second pass — Carry the key past the crossing.** A traveler can unlock the iron strongbox they find on the road while keeping their key packed. NPCs can use the same rule on an accessible retreat door. [Strongbox and satchel playtest](Verification/MachineSystems/CarriedKeys20261214/README.md)

**Second pass — Use the harvest when the need arises.** A sumpsieve pad grown from recovered water treated naturally acquired marsh-gas poisoning from the traveler’s bag. Loose use and direct use produced the same result. [Stored medicine playtest](Verification/MachineSystems/StoredRemedies20261214/README.md)

**Second pass — Getting a reason to travel.** A visible map in Quillhold leads to a practical question about preservation. A traveler can decline, take the memory-marble, or follow the directions to compare Teodra’s account in person. [First meetings at the archives](Verification/MachineSystems/ArchiveFirstQuestions20261214/README.md)

**Second pass — Find a place for the next loose item.** The Containers filter finds satchels and both kinds of packed camp storage. The traveler can stow a spare key and get that exact key back after Continue. Camp Equipment still leads to the box and chest. [Pack storage playtest](Verification/MachineSystems/PackStorageCategories20261214/README.md)

**Second pass — Treat an injury from the field satchel.** Both plain HP-restoring consumables now offer their own action in the expanded pack. The stored pad costs one turn, leaves the second pad selected, and survives Continue in place. [Carried knitmoss playtest](Verification/MachineSystems/CarriedKnitmoss20261214/README.md)

**Second pass — Follow a letter back to its sender.** The First Tent gives the original host’s name. At Wellmeet, the traveler can ask the arriving keeper about the guest or report directly to the local host. The host distinguishes delivery from payment. Both routes earned one reward in native play. [Wellmeet playtest](Verification/MachineSystems/WellmeetKeeper20261214/README.md)

**Second pass — Teaching after a repair.** A repaired lamp leads to its warden, who tells the traveler what book he would keep. The traveler bought the scribe’s real copy and returned to find the warden’s beacon after Continue. [Sill lantern playtest](Verification/MachineSystems/SillWatchLanternReader20261214/README.md)

**Second pass — Trade terms follow a seed account home.** On two trips Sill’s farmer recognized the outcome of Tally’s account. A real seed purchase showed the local price change. Separate sealed letters can travel in the same pack for different recipients. [Tally seed account playtest](Verification/MachineSystems/TallySeedAccount20261214/README.md)

**Second pass — Carry ward oil home or take it farther.** One shallow cave salt plus two ordinary supplies became a portion at Sill’s still. The warden used one, and a separate trip to Tally and the Quiet completed Kelmra’s three-portion delivery. A merchant who stocks prepared oil offers a shorter path. [Ward oil playtest](Verification/MachineSystems/WardOil20261214/README.md)

**Second pass — Borrow a tool at one town and leave it at another.** A Tally sieve reached Tine, became available beside the local net, and went back to Tally in the same traveler’s pack. A return can change what a town offers without generating a new tool. [Regional loan playtest](Verification/MachineSystems/RegionalToolReturns20261214/README.md)

**Second pass — Walk from Sill’s square to the armorer.** An existing traveler reached Yevven without breaking the inn wall. The 25 lb chain mail was too heavy. The 6 lb iron helmet cost 51 drams and stayed in the pack through Continue. [Sill armorer playtest](Verification/MachineSystems/SillShopAccess20261214/README.md)

**Second pass — The eastern expedition.** Darret’s clearing alternative unlocked an actual 91-dram warded cloak and 227-dram panacea. The traveler bought and wore the cloak. Encounter placement now gives atlas arrivals room to approach when the terrain permits. [Expedition playtest](Verification/MachineSystems/LastCounterExpedition20261214/README.md)

**Second pass — Travel or underwrite a post.** The Last Counter’s two approaches changed the cost of later trade. A real ledger trip kept shop rates steady and cost the traveler health. Paying avoided that trip and raised local rates. [Last Counter comparison](Verification/MachineSystems/LastCounterTerms20261214/README.md)

**Second pass — Harvest, carry and offer a mineral.** The pack held one of two Stump chips. The traveler could leave Olderdeep with that chip or give it to the tender and earn a hearing from Kelmra. The named landmark and remembered gift are verified on a copy of the existing traveler. [Stump–Olderdeep playtest](Verification/MachineSystems/StumpFoundingTrust20261214/README.md)

**The Quiet’s Door, second pass.** A neutral visitor can use an existing mineral and service to earn standing for the ward-oil job. The elder explains whom to see and where to find a chip. [Quiet’s Door playtest](Verification/MachineSystems/QuietDoorTrustDirections20261214/README.md)

**Sumphold fuel, second pass.** A returning traveler can turn access to the east cut into a portable fuel reserve. Buying one brick left the other for later. Taking the Concord contract reduced the initial local supply. A traveler with other fuel could decline at the same quote and keep the money. [Sumphold counter playtest](Verification/MachineSystems/SumpholdPeatCounter20261214/README.md)

**Field storage and hand delivery, second pass.** Sumphold oil and Wellmeet filter-sand recovery now preview the load. In actual Sumphold play the light pack needed no depot. Staging a three-pound tool made a six-pound parcel fit in a controlled heavy pack. A fresh Continue preserved the earned payment, buyer stock and stored tool. [Field evidence](Verification/MachineSystems/SumpholdDepot20261213/README.md)

**Sodden Fen camp gardening, second pass.** Earned seed, a timber hoe, brine from the pack and a camp still supported two harvests by Sella’s shelter. A trip to Sumphold paid three drams. The traveler returned for the second crop. A controlled full pack left the complete yield at the bed through Continue. [Camp garden playtest](Verification/MachineSystems/CampGarden20261213/README.md)

**Peat Works fitting and route payoff.** A seller can keep working beside the still after Ressa collects one measure, or walk back to the rig to claim payment and take both measures for repair. Matched play earned 16 drams either way. [Field payment playtest](Verification/MachineSystems/PeatBoxPayment20261213/README.md)

**December 13 — Witness an earned harvest reach the shop shelf.** A local idle weaponsmith can work one actual quench or ore into a due special. A second Cinderhold visit tested ordinary consignment away from the forge. Both saved outcomes retained exact stock. [Cinderhold playtest](Verification/MachineSystems/CinderholdLocalSmith20261213/README.md)

**December 13 — Hospitality at Gantry.** Gantry now makes three options visible on arrival. Claim three days of guest-right, use the caravan tent, or restore the public guest-cloth. The first two are possible while the pole is torn. [Host, tent and saved outcomes](Verification/MachineSystems/GantryHostOath20261213/README.md)

**Sodden Fen shelter to Sumphold, second pass.** A grown sumpsieve pad sold for one dram at the elder’s counter. The traveler kept the other pad and seed through Continue. Examine and aiming distinguish applied treatments from bottles and report the actual residue. [Pad sale and treatment comparison](Verification/MachineSystems/SumpsievePadMarket20261213/README.md)

**Morrowfast forge and Lampwell mineral, second pass.** A traveler can spend one glow-quartz on a dagger for light while equipped or on a torch for extra reach while held and lit. The pack and recipe previews explain both before payment. [Quartz forge playtest](Verification/MachineSystems/QuartzTorchChoice20261213/README.md)

**Drowned Ledger survey line, second pass.** Two local willow hafts buy 14 hours at the line or through the sorter. Supplying six compatible lengths funds two days. The buyer can distinguish the work through Continue, and the next shortage reopens on its existing deadline. [Survey-line playtest](Verification/MachineSystems/LedgerSecondPatch20261213/README.md)

**Second-pass forge usability, December 13.** Selecting an existing short sword and a carried tonic exposes Quench short sword throughout the ingredient list. The old traveler used both exact items in an isolated playtest and retained the resulting effects through Continue. [Forge playtest](Verification/MachineSystems/ForgeCompletion20261213/README.md)

**One northern harvest can serve two different people in Gantry.** The existing exchange buys two sheaves of emberwheat for six drams and a tonic. The guest-cloth host accepts the same grain alongside two portions from the traveler’s pack. The choice changes what the traveler keeps, who benefits and which work is still open. [Matched Gantry outcomes](Verification/MachineSystems/GantryGuestBowl20261213/README.md)

**Reuse a writing vial between local jobs for #2, #21–27 and #39.** After giving its ink to the Tine scribe, the traveler bottled a Morrowfast seamleaf tonic in the empty vial. Drinking returned an empty vial that bottled a second sprig after Continue. [Writing vial playtest](Verification/MachineSystems/WritingVialReturn20261213/README.md)

**Give one local crop several uses for #21–27 and #39.** Two sprigs from the western allotment near Morrowfast let the traveler sell one to Sella, brew a dose for personal recovery, or throw a dose near an injured villager. Drinking preserved enough equipment to brew the second sprig. The existing buyer and healing effects supplied all three choices. [Mac playtest and saved outcomes](Verification/MachineSystems/SeamleafHarvestTrade20261213/README.md)

**Keep local repair and the service it restores connected for #21–27 and #39.** At a village oven, one recovered fire clay and the retained guide restore permanent heat even when the farmer is absent. A traveler can also work with the farmer. At Sill the direct repair cooked two bulbs from another region. [Sill firebox](Verification/MachineSystems/SillOvenRepair20261213/README.md)

**Use a harvest at a working settlement fitting for #21–27 and #39.** The same bulb can help buy a finite seed from a Tent-Right farmer, supply Pell’s cash order, or become a cold-resistant meal at a repaired public oven. The first and third outcomes were played from the same crop. See the separate Pell receipt for the second. [Wellmeet oven and harvest](Verification/MachineSystems/VillageOvenHarvest20261213/README.md)

**Show the local cost of completing a project for #33 and #39.** At Tine a fisher can sell the catch before restoring the weir or trade afterward at the ordinary price. The elder gives the terms before either repair approach. [Matched Tine sales](Verification/MachineSystems/TineWeirCatchChoice20261213/README.md)

**Compare a physical pickup with a counter sale for #33 and #39.** A two-pound ore from the mine pump fits easily into the pack. Staging it at the verge would still require walking to the smith, so the marked spot now explains which materials warrant a pickup. [Cinderhold playtest](Verification/MachineSystems/WorkshopOrePickup20261213/README.md)

**For #8 and #39, let the player see what a material choice closed.** After spending both cords on the cast net, the hoist still shows its repair and the missing cord. The other well still takes clay. [Matched inspection and payment](Verification/MachineSystems/AllotmentCordChoice20261213/README.md#after-the-last-cord-is-spent)

**Use harvested cord or use clay for #8, #33 and #39.** One coil restores the western allotment hoist. Two coils make a cast net, and two measures of lining clay can restore the other well on the same trip. Both routes provided drinking water and survived Continue. [Matched allotment play](Verification/MachineSystems/AllotmentCordChoice20261213/README.md)

**Supply a workshop or keep the material for #21–27 and #39.** The ore from Cinderhold's mine pump now changes one long sword in Brinna's next lot. A trip to the public forge uses the same ore on a weapon the traveler already owns. A matched shop visit without the ore produced an ordinary sword. [Mine to smith and personal forge](Verification/MachineSystems/CinderholdWorkedOre20261213/README.md)

**Use a fitting’s output to fill a town request for #21–27 and #39.** An earned piece of choir-iron from Cinderhold’s mine pump reached Orrit in Morrowfast. The supply offer recognizes materials the traveler brought from elsewhere and previews the reward. Orrit held it on his shelf. Porter collection of this ore remains open. [Mine to rope shop](Verification/MachineSystems/PumpOreRequest20261213/README.md)

**Spend a catch on the route or sell it for #21–27 and #39.** Mira accepted the Stump perch raw or roasted while carrying Sella’s independent freight. A camp box can reserve the same meal and show its healing range. [Matched Morrowfast play](Verification/MachineSystems/MiraCatchChoice20261213/README.md)

**Recover the brewing vessel on a working delivery for #21–27 and #39.**
Direct first aid spent one tonic on an injured workshop porter, returned
the empty flask to the seller and left the three fire-moss available
for delivery. The same recovery worked at a village scribe.
[Wound, vessel and delivery payment](Verification/MachineSystems/CareVessel20261213/README.md)

**Spend a measured dose elsewhere for #2, #8, #36 and #39.**
A Quillhold note's five blots can refill one spent charge in Ivrin's
book. A local paid job covered the gap between the traveler's first
offer and the book price. The deal now reports that gap for either
payer. The loan shelf remains useful to a lighter traveler.
[Playtest and exact quantities](Verification/MachineSystems/QuillholdBookCharge20261213/README.md)

**Collect fuel at a Stump foothill seep for #11, #14 and #18.**
Nearby C and Examine show the drawable oil and its practical use.
The traveler can walk around the slick or fill a flask from the dry
edge. Ground oil can remain after the last drawable measure is gone.
[Mac playtest](Verification/MachineSystems/StumpSeepOil20261201/README.md)

**Show why one water pour can change footing for #11, #18 and #36.**
The selected flask previews slippery ice when visible cold terrain and
the existing reaction support it. An ordinary cave crossing stayed
available. Actual play compared the same water on a sheet and adjacent
limestone, then carried the marked ice state through fresh Continue.
[Matched Mac playtest](Verification/MachineSystems/NaturalIcePour20261201/README.md)

**Take a loose spike or bring a sieve for #2, #14 and #19.**
In a newly generated Cinderhold, the released workshop crate holds one
loose iron spike and a separate clay-spoil packet. Take the spike by
hand and the packet stays available. The carried sieve recovers two
fire clay and one coarse grit from the ordinary packet. The smith
still sells spikes and the original forge still takes reclaimed stock.
An actual 22-pound carry limit left the clay in the crate. After making
room, the traveler turned the find into a hearth nozzle and firm footing.
[Workshop choice](MACHINE-GENERAL-SIFTING-CONTENT.md#cinderholds-released-workshop-stock) ·
[Mac playtest](Verification/MachineSystems/CinderholdScreenedStock20261201/README.md)

**Show where moving a cloud opens ground for #11–14 and #36–40.**
Hand bellows name the direction and one-square displacement in the
preview. The selected cloud must actually move before the action can
finish. A longer walk around the same plume remains available when
ground allows. The quick route still has ordinary footing, contact
and heat consequences after the gas moves.

**Explain a blocked collection leg for #21–27 and #36–39.**
At Morrowfast a traveler can have the correct catch in the verge box
and still stand in Mira's delivery approach. Sella's booking menu
reports the blocked leg once the goods are ready. Stepping aside makes
the same local pickup available. Two small brew vessels also enter
Sella's ordinary opening and eligible refill stock, matching the
manual stock already supplied by the settlement.
[The Second Bowl](TRADE-ROUTES.md#a-clear-walk-for-boxed-fish)

**Serve two buyers from the same bridge for #21–27 and #41–45.**
Mira carries a perch from the marked west-bank camp box to Sella and
can carry a separate bulb back west to Pell. Both trips used the same
open lane in Mac play. The player stepped aside when the approach was
blocked. Each buyer received their own goods, and Continue kept both
payments. The sign, east-bank box and direct sales remain available.
[Shared bridge playtest](Verification/MachineSystems/MorrowfastSharedBridge20261130/README.md)

**Open a workshop loading verge for #21–27 and #41–45.**
An ordinary loaded camp box can stand off the road at Cinderhold’s marked
grass. Moving the box pauses its old agreement. The seller can set up a new
agreement with Brinna and keep hand sales available. The Mac trial kept
the exact two fire-moss through Continue, delivered them and paid once.
[Native loading and delivery](Verification/MachineSystems/CinderholdWorkshopVerge20261130/README.md)

**Carry a second daily lot to a buyer elsewhere in the same town for #21–27 and #41–45.**
The same Cinderhold box and agreement worked when Brinna was out of the
workshop. The loaded walker followed the existing clear terrain, and the
fare used the longer walk. Both delivered units appeared in her shop.
A loaded Continue and a paid Continue kept the same finite order.
[Native long return, exact custody and payment](Verification/MachineSystems/CinderholdLongReturn20261130/README.md)

**Use another side of a camp box for #21–27 and #41–45.**
One authorized box can be approached from any reachable side that leaves
a valid loaded walk. The search keeps the same local distance, safety and
capacity rules. Both legs govern the one-off booking. The longer daily
service keeps its own quote, and carrying the goods yourself remains an
option. The Cinderhold trial used the original verge and finite fire-moss
to complete a sale the old quote refused. Sella’s native cases confirm
the same route rule applies to her permitted box.
[Mac playtest](Verification/MachineSystems/CinderholdBoxApproach20261201/README.md)

**Air out carried gear under a portable roof for #14 and #31–40.**
A player who carries and sets down the waxed camp awning can use it as a
sheltered workplace during a shower. The same moisture rule also serves
Gantry's fixed cloth. An ordinary warm fire dries more per action.
Ground conditions, weight and the shower window give each approach a use.
Three actual airing actions made the same wet torch dry enough to light
from a public fire after the traveler returned to town.
[Awning and shelter](MACHINE-SYSTEMS-DESIGN.md#a-standing-awning-can-air-out-gear-in-a-shower) ·
[Mac playtest](Verification/MachineSystems/AwningDrying20261201/README.md)

**Make a recovery request readable before handover for #21, #24 and #39.**
Wellmeet's real trade request pays for the original finite filter-sand
parcel. The delivery row names that cargo and both rewards, or tells
the traveler where to find the parcel. Other regional requests share
the accepted-supply count and trade-stock preview. The Mac run carried
the sealed parcel back from the Beating and verified that the original
merchant's Barter stock gained two silver sand. The cash, reward and
completed receipt survived Continue.
[Mac playtest](Verification/MachineSystems/WellmeetFilterDelivery20261201/README.md)

**Make a finite botanical find useful at Marrowstye’s desk.**
The gallery case supplies the existing ink bill. The desk previews two
pulp, one resin, three drams and one vial, then names missing ingredients
after they are spent. In native play the vial gave 25 spendable rental
ink that survived Continue.
[Marrowstye playtest and evidence](Verification/MachineSystems/MarrowstyeInkPreview20261130/README.md)

**Carry prepared ink to another settlement for #2, #8, #36 and #39.**
Marrowstye’s finite botanical materials can supply a portion of Tine’s
last copy. A player can combine measured writing ink and sealed vials
or bring back the Quillhold account. The scribe uses the same quote for
all physical deliveries and returns the reusable shells. Focused
native verification passed. The Mac trip carried one earned vial to
Tine and used it alongside two supplied sealed vials. Fresh Continue
kept the empty vial, completed copy and 50 XP.
[Tine playtest](Verification/MachineSystems/TineMeasuredInk20261201/README.md)

**Make regional gear-work choices easier to compare.**
At Posy, the same bench offers lacquer and the Bower sign under
distinct headings. It previews exact gear, materials and effects.
Fresh Mac play carried real quartz from the Gleaners’ glade to the
bench, spent it on a worn piece and kept the saved regard. One
supplied resin in the controlled branch exposed the lacquer choice.
[Posy menu, supply and Continue](Verification/MachineSystems/PosyBenchMenu20261130/README.md)

**Pack a screened clay pair for a one-measure buyer under #21–27 and #41–45.**
The Gleaners' sale box takes one measure from a carried pair and leaves
the other with the traveler. Booking reserves the exact unit for the
steward's trip. The seller can collect 16 drams at the post, take the
delivered measure and the steward's stock to the well, and draw water
after lining it.
[Native packing, delivery and repair](Verification/MachineSystems/GleanersPackOne20261130/README.md)

**Stage a delivery without blocking the bridge for #21–27 and #41–45.**
At Morrowfast, a player-placed camp box off the bridge can hold a real
catch until Sella books Mira. The same parcel travels to the cooking
stock. The sign and hand sale still serve players carrying small lots.
The Mac run kept the fish and fare through Continue and later kept the
same serving on the shelf. [Ordinary placement and pickup](Verification/MachineSystems/SecondBowlCampBox20261130/README.md)

**Combine compatible oil sources for #2, #4, #8, #21–27 and #40.**
One bottle from the Peat Works strainer can fill the final measure for
Slip's road lamps or Quillhold's copy desks. The action quotes the liquid
in one carried flask plus the bottled remainder. The same lighting
benefit comes from the compatible total, and the player keeps the flask.

**Produce straight into a pickup box for #21–27, #36 and #41–45.**
The Peat Works still can bake to its linked box or to the pack. Both
choices consume the same mire and heat. The box choice makes the single
physical measure available to Ressa’s existing order. The same clay
continues to work for an ordinary repair.
[Peat Works field setup](SECURE-FIELD-SITES-AND-COLLECTION.md#candidate-production-pickup-at-peat-works)

**Share a staffed loading point for #21–27 and #41–45.**
Morrowfast’s west bridge loading point connects one carried fish lot to
Sella’s actual stove stock. Mira shares her time between this handoff and
the existing produce work. Opening either bridge lane serves the same
physical passage. The traveler can still carry, sell or cook the fish
independently. [West bridge dispatch](TRADE-ROUTES.md)

**Quote an outfitted carrier's pace for #21–27 and #41–45.**
The Gleaners' porter can wear boots that trade armor for walking pace.
The hire quote uses his loaded Speed to estimate the clear walk, with
the route steps and boxed fare unchanged for the same parcel. The two
matched deliveries and fresh Continue preserve the original clay and
payment. The next route comparison needs an actual step cost on a
traversable surface and a useful firm alternate.
[Loaded pace verification](Verification/MachineSystems/PorterPaceQuote20261129/README.md)

**Differentiate a wet road from a pool for #21–27 and #41–45.**
The Gleaners' porter crosses a short-lived fresh-water film on firm
ground without detouring or using grit. The player can create that
film with Jet Blast. A real pool or charge still changes route
eligibility, and the fitting survey identifies a usable wet approach
before a pump outlet would close it. Slower traversable ground needs
its own movement-cost proof.
[Loaded footing verification](Verification/MachineSystems/PorterShallowFooting20261129/README.md)

**Add a real receiver before the bridge for #21–27 and #41–45.**
Pell’s west-bank counter pays eight drams for one raw hearthbulb.
The earlier allotment harvest can be carried in person, with other
produce kept for the player. Native Continue preserves the purchased
unit and the same closed order. A courier can use this endpoint once
the escorted crossing meets its own gate.
[West-bank order](Verification/MachineSystems/WestBankProduceOrder20261129/README.md)

**Leave a finite supply for hired freight for #21–27 and #41–45.**
The same paid Gleaners’ carrier can use authorized grit from the
loading post if it restores the current walk. The dose has an ordinary
use outside freight. The clear matched walk skips the stop. The paused
and treated branches keep the same cargo and fare across Continue.
[Supply stop](Verification/MachineSystems/PorterGritStop20261129/README.md)

**Stage a catch in an adjacent camp box for #21–27 and #41–45.**
The existing fish trap can store the current catch directly. This keeps
the same physical output available as a personal cache or later cargo.
The adjacent box uses ordinary capacity and reservation rules. The
next trade-route test needs a real carrier with an optional service stop.
[Trade routes and field storage](SECURE-FIELD-SITES-AND-COLLECTION.md#trade-routes-as-a-core-mechanic)

**Switch between ready frames for #21–27 and #41–45 — November 29, 2026.**
The same box or intake can pass its assignment to a second installed
frame in one action. The player can keep the original frame, fit a longer
spar to the spare, or use a different pad. A guarded pickup checks reach
to the same loading square before allowing the swap, and its exact clay
and payment stay reserved. The single-contact limit remains in force.
[Field guard design](SECURE-FIELD-SITES-AND-COLLECTION.md#change-an-assigned-frame) · [Peat Works guard swap](Verification/MachineSystems/SwitchFieldGuard20261129/README.md)

**One finite draw opens a real buyer route — November 29, 2026.**
For #4, #8, #21–27, #36, #40 and #41–45, the same clay supply also
left a dry step that the original cutter used in both directions. The
traveler carried already-stocked fixtures to a different landing. The
same saved layout produced two different personal risks on the return.
The buyer paused after a visible witness reaction and kept the sale
intact while settling.
[Native route, conditions and exact freight](Verification/MachineSystems/PeatWorksOpenedCrossing20261129/README.md)

**Paid work with local equipment and live wildlife — November 29, 2026.**
For #2, #4, #8, #21–27, #36, #40 and #41–45, Peat Works now has
native evidence of the entire loaded repair order using acquired
equipment, compatible local clay and a locally made box. A nearby snake
delayed the opportunity to book. Ressa then made the short dry journey
and returned with both measures. The ordinary patch and 16 drams
survived Continue. The paid walk did not experience a route closure.
[Native Peat Works clay purchase](Verification/MachineSystems/PeatWorksWildOrder20261129/README.md)

**A portable still supplies an actual repair buyer for #21–27 and #41–45.**
At Peat Works the traveler boxed one compatible clay measure. Ressa held
16 drams while the exact landing was occupied, kept the booking through
Continue and collected it when the player moved. Her two returned measures
repaired the original rig through the ordinary action. The clear shed replay
used an additional empty box and excluded the four pursuers recorded during
the first attempt. Natural interruptions on a paid long route remain open.
[Native Peat Works clay purchase](Verification/MachineSystems/PeatWorksPaidClay20261129/README.md)

**Second pass, repair-stock feedback — November 28, 2026.**
For #2 and #36, the shared clay repair bill shows the current compatible
count in the nearby action card and on an attempted shortfall. Peat Works
actually showed one of two before the player chose Patch. The same
count was reported on refusal with no lost material, fuel or turn.
The lined well and batch pan share the rule and the mixed-grade tests.
[Notice, attempt and retained stock](Verification/MachineSystems/CompatibleRepairStock20261128/README.md)

**Peat Works local clay route — November 28, 2026.**
For #2, #4, #8, #36 and #40, a recovered camp still and carried torch used
the finite north-shed pools to fire two ordinary repair measures. The
exact field rig restored the same workshop service as the earlier
prepared-clay purchase. One measure was refused at no cost. Fresh
Continue kept the repair and the physical remainder.
[Local method and evidence](Verification/MachineSystems/PeatWorksPortableClay20261128/README.md)

# Replayable work through compatible physical outcomes

November24,2026 (America/Chicago). **Implementation roadmap, not acceptance or
a promise that every example exists.** This expands the direction in
[Composable world systems](SYSTEMS-DESIGN-PRINCIPLES.md) and
[Local porters and visible shipments](WORLD-LOCAL-PORTERS-AND-SHIPMENTS.md).

The intended experience is that one run makes repeated workshop deliveries
worthwhile, while another favors portable tools, small loads and different
projects. Local materials and seasonal surplus suggest useful choices. Ordinary
exploration and baseline services remain comfortable. Compatible methods earn
the same resulting service benefit because of what they accomplish, rather than
which tool or menu command the player used.

This requires shared rules for needs, material suitability, work and receiving
goods, followed by varied physical opportunities. More road projects or recipes
alone cannot establish it. Implement small complete connections; a universal
particle simulation, job scheduler or autonomous economy is unnecessary.

## What can already be reused

Current source has explicit cutting and screening capabilities, guarded material
processing, real inventory/container custody, recursive carried mass, local
dragging/sled assistance, saved repairs and functional gates. An installed own
camp box can supply selected nearby material work; it is not arbitrary remote
workshop access. Fixed public rain collectors offer optional finite water.

The bounded hand-sieve operation and coarse-grit consumer have Editor evidence,
with their documented acquisition limits. G2 now has guided heap harvest200,
screen210, repair240, draw240 and grit250, with selected F5/fresh comparisons
passing at210 and250. G2 is published as `7ecee70b3` after Editor qualification
and independent review. The current Mac package includes the change and passed
startup verification. Wider mixtures and discovery remain open. Its finite
size manifest is a useful foundation, not a general material-grade system.

Cinderhold already gives the same future paid sounding-rod availability after
either a stable/improved pump or the existing sealed-seep condition. This is an
accepted bounded authored alternative, not a general physical-outcome service.
All twelve whole-machine acceptance gates remain open. One paid local porter
route and one selected NPC shipment have working candidates. Wider seeded
logistics opportunities remain proposals.
Existing seeded Spread roads and bounded hauling situations are useful starting
points; they do not establish the full proposed logistical experience.

Most place-site and structural repairs still name materials or tools, and
registered processes name their sources and extra ingredients. A first shared
structural payment accepts explicit lining-clay suitability for two recipes.
Receiving and shipment demand still need that suitability boundary.

## Work queue and evidence

**Inspect storage coverage and loading access for #21–27 and #41–45.**
The exact box's assignment determines its own coverage. The loader entry
read follows visible cardinal steps around the recorded standing point.
A visible pool closes a local step. The adjacent footing check also keeps
the ordinary grit rule. A candidate buyer's travel and collection still
need their own checks.
[Causeway survey, safe read and liquid recovery](Verification/MachineSystems/PickupAccessSurvey20261129/README.md)

**Fit a longer response for #21–27 and #41–45.** One sound timber extends
an installed guard frame. The field preview checks where the spar can
actually reach over clear, dry ground. Unseen response paths are uncertain.
The lesser investment of moving a standard frame can still suit a narrow
site. The pickup draft still describes only the exact roles and positions.
[Causeway fit, matched strike and restored state](Verification/MachineSystems/FieldGuardSpar20261129/README.md)

**A field pickup draft has exact physical roles for #21–27 and #41–45.**
An installed intake records one standing camp box and a dry loading place.
The player chooses the box from the machine menu while standing where a
visitor would load. Moving that exact box invalidates its role. The box
retains ordinary manual storage and recovery. Defense certification,
production reservations and paid visits remain separate.
[Causeway draft and native storage use](Verification/MachineSystems/FieldPickupDraft20261129/README.md)

**Plan defense placement before work for #21–27 and #41–45.** A braced
pump intake looks at immediate dry bite positions. A Stump box previews
the ground contacts a roaming hunter could reach. Highlight the frame
assignment to see its coverage before committing. The C and Examine
readers agree on coverage and exposed approaches. Examine Details holds
the individual scores. A layout preview gives no
information about unseen creatures and advances no game time. Whole-site
certification and unattended collection remain separate.
[Two field site previews](Verification/MachineSystems/TwoFieldSitePreviews20261129/README.md)

**Quiet and guarded work reach the same market for #21–27 and #41–45.**
Each Causeway bank produced one clay. The corresponding Sumphold elder
paid one dram for each. Two one-time oils paid another six drams in the
guarded branch. Use the paid repair precedent when assessing recurring
buyer demand. The loaded route leaves unattended collection and recurring
economics open.
[Matched route and sale](Verification/MachineSystems/CausewayTradeComparison20261129/README.md)

**A real carrier has a destination at Peat Works for #21–27 and #41–45.**
Ressa is a visiting Sumphold cutter who stands beside the original rig.
The player can learn its ordinary clay bill by examining her. Finite
buyer funding and delivery to the rig remain the next work.
[Native visitor at Peat Works](Verification/MachineSystems/PeatWorksCutter20261129/README.md)

**Local salvaged timber can supply storage for #21–27 and #41–45.**
An ordinary stack of four sound timbers makes one empty camp box.
Players can buy a stocked box or build one from local salvage. Both
follow the ordinary carry and installation rules.
[Peat Works box craft](Verification/MachineSystems/CampBoxCraft20261129/README.md)

Sodden offers two more ordinary sources. One loaded hollow log yielded
one timber and left its contents to pick up on the ground. A dead tree
yielded two timber and opened its square for walking. Both used the same
packed hatchet from Tine. Continue kept the recovered goods, timber and
cleared square with its original water.
[Sodden log and tree playtest](Verification/MachineSystems/HollowLogChop20261129/README.md)

**A camp still can supply a planned pickup for #21–27 and #41–45.**
Peat Works links one placed still, an exact camp box and the dry loading
square. The traveler draws separate mire, bakes one measure of fire
clay and puts it in the planned box. Fresh Continue retains that
measure and the draft. The next step needs a buyer who can reach the
layout and use the clay.
[Peat Works layout and stocked draft](Verification/MachineSystems/PeatStillPickup20261129/README.md)

**An occupied loading square can hold up an agreed pickup for #21–27
and #41–45.** The Gleaners’ clay sale names the exact square before the
seller books. Standing on that square holds the same parcel and 16 drams
through Continue. Moving aside lets the steward use the same booking.
The money becomes available only after the buyer reaches the named
square and takes the exact parcel. A field purchase tied to a producing
machine still needs its own receiver and buyer.
[Exact loading playtest](Verification/MachineSystems/ExactBuyerLanding20261129/README.md)

**A funded buyer uses the existing route for #21–27 and #41–45.** The
Gleaners’ steward buys one compatible measure to complete the actual well
lining bill. The seller packs a real box, is paid at pickup, and can complete
the well repair with the exact two delivered measures. Existing public freight
still uses its own box and receiving shelf. A displaced steward can return to
the well when its normal safety behavior allows. Recurring or away work remains
open. [One real clay purchase and repair](Verification/MachineSystems/GleanersPaidBuyer20261129/README.md)

**A mire draw can disturb a resident for #21–27 and #41–45.**
A registered Causeway maw-toad turned toward the guarded pump intake after a
real finite draw. It made one native bite attempt. Two ordinary frame positions
on the same bank produced either an intact brace and one corpse, or a damaged
brace and the living toad. Both runs transferred the same stock. Owner
assignment and saved habitat limits keep the behavior bounded.
[Causeway draw and contact trials](Verification/MachineSystems/CausewayMawReaction20261129/README.md)

**Wildlife reacts to an exact stocked fixture for #21–27 and #41–45.**
A traveler stocked the installed Stump box from the nearby fish trap. One
existing snake finished pursuing the traveler, then chose the box and bit
from the uncovered east approach. In the matched replay an east frame
protected both fish and produced an ordinary corpse to harvest one gland.
The guard placement was the only controlled geometry change. The whole site,
away activity, and a buyer’s actual collection keep their own gates.
[Stump admission, damage and physical harvest](Verification/MachineSystems/FieldSiteNatural20261129/README.md)

**Ordinary response assignment for #21–27 and #41–45.** Salvaged timber
gives the pack a field guard frame that uses ordinary camp placement. The
box menu selects one exact visible frame and explains which ground contacts
it covers. Moving either fixture clears the old assignment. Physical
collection and a certified site have their own remaining gates.
[Stump craft and assignment evidence](Verification/MachineSystems/FieldGuardAssign20261129/README.md)

**Placement preview for #21–27 and #41–45.** Moving an assigned fixture
from west to south of a Stump camp box changes which ground contacts it
can stop. Examine reports both the weakest observed strength and every
possible contact. The real water-side approach stays relevant. This lets
player-built coverage use physical placement in the next slice.
[Stump move and coverage](Verification/MachineSystems/FieldSiteCoverage20261128/README.md)

**First site-defense proof for #21–27 and #41–45.** The controlled Stump
replay connected an actual creature step, an exact stocked box, and the
native damage and death paths. Raising one assigned response from 5 to 6
prevented the damage and produced one corpse. Player-built coverage and
physical buyer collection remain separate steps.
[Matched Stump contact](Verification/MachineSystems/FieldSiteContact20261128/README.md)

**Design follow-up for #21–27 and #41–45.** A secured field machine gives a physical collection route a recurring purpose. Gleaners’ existing public loading point, lined well and real wall crossing give us a matched first route to compare for a proposed clay buyer. Existing freight proves the detour, the shortcut and hostile interruption. The new buyer still needs an actual funded contract and both walking legs. Improved footing, access or scheduling can help that trip and other eligible trips through the same cells. [Secure field sites and collection routes](SECURE-FIELD-SITES-AND-COLLECTION.md)

**Another consumer for #21–27 and #41–45.** The Second Bowl buys
lake perch for its actual outdoor stove. Selling by hand is useful
before a porter service exists. The cook walks to the stove and
adds the meal to trade stock. A blocked approach holds the raw
fish. Keep physical carriage and loaded-site work distinct from
the future recurring route.

**Repeat sale for #21–27 and #41–45.** Cinderhold supports an opt-in
daily pickup from one camp box. Each departure reuses the physical
sale and local route. Collection depends on finite moss and the
workshop’s available funds and room. Daily checks apply while the site
is active. [Daily pickup agreement](MACHINE-WEAPON-MERCHANT-SUPPLY.md#daily-pickups)

**Shared walking cost for #21–27.** Optional soft peat at fresh Peat Works
gives the traveler a reason to take firm ground. The same movement rule
charges time to a loaded carrier. Keep that cost distinct from hazard
refusals. Ressa's local clay sale shows estimated walking time on the
standard route and an eligible recorded approach to the same box. Both
quotes use the same clear loaded return. The recorded approach can be
longer and still encounter soft ground.
[Trade routes](TRADE-ROUTES.md#ressas-clay-pickup-over-soft-peat)

**Second pass across #13–14 and #36–40.** Below Tine, a steam vent
behind solid rock was within the scraper’s former pack range. The
current rule makes sight, reach and the exact source part of the
quote. The traveler can walk around the rock and collect from the
clear approach through the pack or the adjacent world menu.
[Tine scraper route](Verification/MachineSystems/ScraperReach20261128/README.md)

**Second pass across #14 and #36–40.** At natural steam, a condenser
distinguishes two compatible vessels even when both have the same fill.
The pack, tool reader and vent menu use the carried label and show the
same one-measure change. When the choices still look alike, they are
numbered. Three or more choices open together under Condense water.
Keeping an empty vessel for another kind of field work is an ordinary
alternative to filling it with water.
[Exact water and heat-proofing playtest](Verification/MachineSystems/CondenserVesselChoice20261201/README.md)

At planted soil the watering row also carries a vessel’s label. A
player can spend one carried measure in fair weather and keep a marked
reserve. The ordinary shower remains a separate local opportunity.
[Exact flask and saved crop growth](Verification/MachineSystems/CropVesselChoice20261201/README.md)

**Second pass across #13–14 and #36.** Hot ash is another source of
steady heat for a still. The result names the disclosed source that
settled the mire, and the clay row explains when a fire is needed.
The ordinary scraper can take a finite scale separately from the heat.
[Water, fire clay, and field proofing](Verification/MachineSystems/AshBedChoice20261201/README.md)

Glacier salt can also cool hot objects in ordinary play. Its hostility
warning is tied to a target that can react. Cooling the ash surface and
using its steady heat are separate consequences of the existing rules.
[Matched field cooling](Verification/MachineSystems/AshColdPack20261201/README.md)

**Second pass across #11–14 and #36.** The pump menu points to
ordinary flask recovery at the outlet. Fill previews the eligible
amount and what stays in the pool. At Peat Works the moved mire
cleared a shortcut and yielded one clay plus one oil after recovery
and portable still work. Direct flask collection and the dry detour
offer other ways through.
[Peat Works physical loop](Verification/MachineSystems/PeatPumpedMire20261128/README.md)

**Second pass on #36.** Tile summaries keep their overview, and an
action menu for one selected object names that object. In the Sill
playtest, the settling pocket’s gravel row and details kept the same
owner and highlight even while a gremlin shared the tile.
[Matched selection and reader](Verification/MachineSystems/SelectedWorldHeading20261128/README.md)

**Second pass across #13–14, #19 and #31–33.** At Sill, draining one
visible finite pocket enables either hand-picking sand or carrying
the whole gravel. The sieve freed sand and grit for separate ordinary
uses. The player treated a slick bank step and crossed it, then used
the sand for an exit mark that survived Continue. See
[Sill gravel](Verification/MachineSystems/SillGravelSieve20261128/README.md)
and [work suited to each environment](#work-suited-to-each-environment).

For #5, #18–20 and #36–40, the existing oil delivery at Slip now
also supports lighting a dry, fueled torch at a town lamp. Its
reachable wick uses the same kindling receipt as other portable
ignition. The exact torch lit in one action and survived Continue.
The player picked it up, held it and took its light beyond the
stationary lamps. Both fixed lights retained the original delivery
condition. [Slip’s lasting torch service](Verification/MachineSystems/SlipRoadWick20261128/README.md)

For #13, #14, #19 and #36–#40, a sound flexible-stock blade can
skim a catch from a visible natural pool. The selected blade and pool
share the finite deposit already used by the dedicated scraper and
settling tray. The equipped starter dagger gathered acid and brine
crust at two ordinary Brine Camp pools. The player brewed both into
one tonic that kept both effects through a fresh Continue.
[Brine Camp tool alternative and brew](Verification/MachineSystems/AcidBrineField20261128/README.md)

The same earned brew now has an ordinary Brine Camp application
receipt. A step onto dry ground and the throw preview let the player
choose a position outside the splash. Nine finite acid films stayed
through Continue. The original brine and crust quantities held.
[Brine Camp throw and reload](Verification/MachineSystems/BrineTonicThrow20261129/README.md)

For #31–#40, the Tools tab shows nearby and carried processing
equipment with available work, setup and requirements. The actual
standing tray's displayed catch can open the ordinary Gather action,
which pays from the same finite source. [Tools tab and live route](Verification/MachineSystems/InventoryTools20261128/README.md)

For #31–#40, an actual Fen harvest reached the normal Sill still and
the existing detox recipe. A paid fruit and ordinary brewing made
a 2d4 tonic. Its effect, exact custody and the refusal to spend the
remaining raw material separate safe processing from a raw preview.
[Actual Fen source, Sill still and mending tonic](Verification/MachineSystems/GrovelandsRedDetox20261128/README.md)
The growth’s Examine now teaches this route before the player commits
to harvest. [Actual clue](Verification/MachineSystems/GrovelandsStillClue20261128/README.md)

For #36–#40, the usual Lampwell stairs and walking route reach a
finite natural Glow-Quartz vein. The player can spend one piece
in the passage for light that survives Continue and expires in
game turns. The spare could fund Posy setting work. The route
and light used ordinary travel, harvest and Interact.
[Earned Lampwell mineral, fixed-position light and expiry](Verification/MachineSystems/LampwellQuartzReach20261128/README.md)

For #36–#40, a worn Gripfrond Wrap names the wall action that
accepts a real solid outcrop. Ironshod Boots name their pack action
and stable footing. The Stump wrap and Ditch boots use the same
physical stance under their respective conditions. An ordinary
Slam compared displacement with and without the boot stance from
the same saved start. The action still allows stun.
[Field bracing with different equipment](Verification/MachineSystems/GripfrondFieldBrace20261128/README.md)

For #36–#40, the poisonous plume cues a practical carried option
while the underlying mire remains readable. A normal route joined
an earned Peat Works hood, Sill’s recovered torch and a Brine Camp
source. Wearing the hood reduced the gas in the same first step.
The player still acquired poison and the source identity survived
Continue. This checks one player reaction to a disclosed hazard.
[Matched Brine Camp touch and filter protection](Verification/MachineSystems/FilterHoodGasContact20261128/README.md)

For #36–#40, the held Groundwire Screen explains its one-turn
transfer and how wet or metal surfaces can carry charge. The
ordinary route combined earned Sill brine crust, a portable brew,
stored Peat Works equipment and wetness. Grounding and waiting
ended the same held charge within one turn. Only grounding changed
the selected tile, and that state survived a fresh Continue.
[Groundwire transfer and matched wait](Verification/MachineSystems/GroundwireDischarge20261128/README.md)

For #36–#40, Examine now connects a visible temporary slick to a
carried pith action when the current ground and pack permit it.
A ripe Stump crop supplied the pith. An ordinary Sill purchase
supplied the oil used to lay the test film. One action cleared
the slippery ground and retained the neighboring physical water.
The next step and fresh Continue verified the cleared footing.
[Earned prismreed and a finite slick](Verification/MachineSystems/StumpPithGround20261128/README.md)

For #36 and #39, the ordinary Tatterjay interaction quotes one food
unit even when it comes from a stack. The nearby no-food branch
showed the requirement and left the exact dropped food and carried
find alone. The paid branch linked a naturally carried cudgel to
ordinary inventory and preserved it through Continue.
[Visible collector and finite barter](Verification/MachineSystems/CollectorBarterCost20261128/README.md)

For #18–#19, the Peat Works locker’s placed reader shows the current
haul weight by the same rule that checks the load. Taking the exact
acidworker apron lowered it from 76 lb to 64 lb. An ordinary pull moved
the original locker with its remaining stock. The apron added its worn
acid resistance after recovery, and both outcomes survived Continue.
[Optional withdrawal and hauling](Verification/MachineSystems/PeatWorksLockerHaul20261128/README.md)

For #19 and #36–#40, the ordinary Ginmere stairs remain an option
while locally bought cord can improve a return trip. The anchored
route requires checking both floors and spends two physical cords.
The reader gives the current requirement, and the original landed
rope then serves both directions. This qualifies one optional
material-to-route consequence and its saved state.
[Ginmere rope with an ordinary purchase](Verification/MachineSystems/GinmereRopeReadout20261128/README.md)

For #19 and #36–#40, the original Olderdeep descent light explains
the choice between leaving it mounted and taking it in hand. Normal
unhooking, equipment and a step east changed the physical light map.
Fresh Continue kept the same equipped jar and the held description.
[Olderdeep lamp choice and continuation](Verification/MachineSystems/OlderdeepLampReadout20261128/README.md)

For #19 and #36–#40, Tally’s existing quartermaster offers a priced
alternative to carrying or buying every weapon. The same physical
dagger leaves and returns to the rack. The borrower sees the exact Ink
price, refund and current availability before deciding. The amount
remaining can make a different weapon affordable or out of reach.
[Tally rack and wallet comparison](Verification/MachineSystems/TallyRentalQuote20261128/README.md)

For #19 and #36–#40, carry a normal tonic into a small, ordinary
encounter in Sill. The scribe’s wound, active pursuit, and calm window
give different choices. A successful treatment uses one dose and heals
the actual resident. Saved health and the remaining dose give the
handover a lasting consequence. This is one bounded civilian case.
[Sill rescue and treatment](Verification/MachineSystems/SillCivilianAid20261128/README.md)

For #19, #36 and #40, a traveler can also gather mendleaf and brew a
plain dose for the same wound. Ordinary travel, harvest and work at
Sill's public still turned two sprigs into one mending tonic. The
existing aid menu offered this alongside the stronger carried tonic.
The player chose the brewed dose and Kesset's healing survived Continue.
[Foraged mending and civilian care](Verification/MachineSystems/SillEarnedMending20261129/README.md)

For #13, #18, #31–#33 and #36–#40, the fallen cart near Sill supplies
one offcut before it burns. The original worn dagger made the cut.
The real cart, strongbox, sacks and note stayed where they were.
The traveler made the same leather binding as from bought material.
In a matched branch, the original torch made the normal cooking row
available and the fire charred the loose strap. One water stopped the
flame and the charred state stayed saved. Both outcomes survived Continue.
[Two ordinary cart outcomes](Verification/MachineSystems/CartHarness20261128/README.md)

For #18, #19, #31–#36 and #40, one natural Beating Brine Lens has a
visible weather-dependent rim reserve. A shower hides the one loose
flake. Fair weather opens a paid scraper action on dry ground. The
scraped crust fits the same flask proofing already used for material
from the still and the pool. Ordinary atlas travel carried it back to
Sill for pressing and coating. The pool held the same 90 measures and
the saved rim retained its scrape mark. This covers one local reserve.
[Rain, scrape, and gear evidence](Verification/MachineSystems/BrineRimDryCrust20261128/README.md)

**Gantry guest-cloth trial.** The existing lasting repair also opens a
local rest at Gantry's physical pole. A carried cloak and sound wooden peg
pay once. An oak haft and a sound rough field haft serve the same peg role.
The pole action and the host's existing repair choice use that bill and
the same saved structure state. The hanging cloth, repair reader and
rest action visibly reflect that state. Rest is free and uses the
usual elapsed time, healing, bleeding and safety rules. A well traveler
can continue through Gantry. The host's social concern keeps its own
report and reward.
[Ordinary repair and rest evidence](Verification/MachineSystems/GantryGuestCloth20261127/README.md)

For #18, #19 and #34, that same repair now makes local showers useful.
The player brought home a naturally damp seam packet and dried it in two
ordinary actions under the cloth. A separate trial used a supplied sieve
to turn the same dried material into two fire clay and grit for firm
footing. The original rest remains available under its usual conditions.
[Drying and downstream use](Verification/MachineSystems/GantryShelteredDrying20261127/README.md)

For #12, #14, #19, #36 and #40, a newly generated Morrowfast gives Orrit
one buyable sieve beside the retained fabrication route. An ordinary
traveler paid 29 drams and screened the same Gantry-dried packet without
supplied tools. One clay gave the watch bell a quiet call and the two
watchkeepers reacted. Fresh Continue kept the chosen outcome and sold stock.
[Ordinary purchase and use](Verification/MachineSystems/MorrowfastHandSieve20261127/README.md)

For #12, #14, #19, #36 and #40, Peat Works offers one ordinary
portable still as recoverable equipment. The shared repair recognizes
two suitable payments and the case uses common container access.
Local cord paid for the same 18 lb kit in ordinary play. The player
chose a dry deployment spot by a natural vent and settled finite
mire into oil. Fresh Continue preserved the exact installed still
and exhausted case. [Case recovery and vent playtest](Verification/MachineSystems/PeatWorksStillRecovery20261127/README.md)

For #18, #19, #34 and #36, the recovered portable still supplied
clean water to the existing dry sumpsieve. One paid measure and one
shower or two paid measures in fair weather gave the same exact
harvest. The wet return left one extra carried water. Real wounds
and interruptions came from regional wildlife in both branches.
[Portable water and crop evidence](Verification/MachineSystems/PortableStillCrop20261127/README.md)

The field-water run revealed a recovery interruption. An empty Brine
Camp bedroll kept a stale NPC claim through Continue. It now releases
an orphaned reservation and retains a real sleeper. The available
bedroll and neighboring campfire gave the same 22 HP and 60-tick result
from the same ordinary starting save. [Bedroll recovery and campfire comparison](Verification/MachineSystems/BedReservationLoad20261127/README.md)

The still-grown pad led to a second practical choice after harvest.
Two reclaimed timber restored an existing paid service. One grown
pad, a cord and a fee became a field dressing, while a second grown
pad stayed available for portable use. [The Peat Works timber and still-grown pad](Verification/MachineSystems/SellaStillPads20261127/README.md)

For #19 and #36, the same paid service now names a missing ingredient
or fee in Examine and the action menu before anyone pays. The bracing
options and local timber direction remain visible. The dressing's
combined use and cost are on the overview. Details explain the separate
pad and bandage alternatives.
[Read and use Sella's bench](Verification/MachineSystems/SellaBenchExamine20261129/README.md)

For #19, #36 and #40, the commissioned dressing then treated a natural
sari-snake bleed. A matched wait lost two more HP. Applying took one
action, left HP steady, spent one dressing and kept the other pad
through Continue. A separate exposed application cleared the old
bleed before a fresh bite started another.
[Live treatment comparison](Verification/MachineSystems/SoddenDressingActive20261127/README.md)

The remaining field-grown pad treated marsh gas from a Brine Camp mire
pool. A follow-up fixed Continue so a traveler still carrying the
effect retains the exact gas source after leaving the site.
[Portable gas treatment](Verification/MachineSystems/SumpsieveGasPad20261127/README.md) ·
[Cross-zone source persistence](Verification/MachineSystems/GasSourceContinue20261127/README.md)

For #12, #14, #19, #36 and #40, the mineral reader explains how a
gathered ore becomes an optional tool enhancement. Cinderhold's
western vein yielded two choir-iron ore. One went into the exact
carried dagger and the other remained for trade or other work. The
enhancement persisted through Continue. The fungal hit was checked
in an independent controlled Lampwell encounter. The current seed's
ordinary route reached the forge, the nonfungal control and the
Lampwell depths without finding a qualifying fungal creature.
[Ore, forge and combat evidence](Verification/MachineSystems/ChoirIronField20261127/README.md)

For #9, #18, #19, #32 and #36, the Drowned Ledger's original line offers
two visible spare willow stakes. The same line takes them for a temporary
patch and shows when it fails. Ordinary local waiting demonstrated expiry
at the recorded tick and that Continue preserves the spent stock. The
native checks retain the oak and binding option for lasting work.
[Local stock and on-site expiry](Verification/MachineSystems/DrownedLedgerSpareStakes20261127/README.md)

Implement the 45 requirements in connected slices. Once a slice is verified
and recorded, start the next unblocked slice in the same run. The scheduled
check-in provides continued work across runs.

| Slice | Requirements and status |
| --- | --- |
| Clay suitability and repair result | 1, 4–8 have bounded well/pan evidence. 2 drives repair payment and physical parcel admission for lining clay. 3 has actual separate storage, collection and well repair. The selected NPC shipment has a bounded exact-stock receipt. |
| Regional preparation and optional services | 9–12 and 14–18 have bounded material, carrying or receiving trials. 13 has a second explicit flexible-stock provider. 19 has free ordinary cooking, portable treatment and an affordable local kit-to-catch route. 20 has bounded equivalent Tine weir benefits. |
| First paid physical delivery | 21–24 and 28 have bounded Gleaners' hire, movement, shelf receipt and well use. The order-bound actions also have an actual cancel, rebook and reload branch. Items 21–24 and 40 also have an ordinary one-measure hire that combined delivered and hand-carried clay for the same well repair. |
| Selected NPC shipments and overdue searches | 25 has finite supplier payment, visible physical carrying, exact trade stock and pan repair. 41–42 have a saved deadline and local notice. 43–45 have bounded personal search, recognition, returned reporting, late delivery and intact recovery. A refilled parcel remains shelf storage with the inquiry open. One delegated v22 search has a finite wage, ordinary movement, physical reporting and trade continuity. Broader staffing and settings remain open. |
| Contrasting generated opportunities and seasons | 26–30 have two local alternatives, sorting or imported clay and ordinary hoist or a finite haulable timber pallet. Both pallet methods cleared passage in Editor play. The boards repaired the garden wicket. The public frame gives the existing rain collector a second use and connects optional seasonal knotflax to ordinary planting and watering. 35 has a bounded ordinary harvest with a live shower offer left unused. Broader road, load and seasonal variation remain open. |
| Readers, transactions and comparisons | 36–39 have bounded action, material, delivery and kitchen receipt checks. 40 has guided wayside meals, portable and prepared treatment, ordinary quarry processing and distinct Peat Works approaches. At the Causeway, one supplied scraper supports both garment protection and an ordinary brew with a physical effect on the local brine. The next comparisons still need varied current layouts and discovery without navigation guidance. |

For #18, #20, #36 and #40, the same Slip oil job now produces two
actual east road lamps. From one ordinary save the traveler saw the
lamps out, paid the warden and returned to the same spot to see light
on the nearby ground. The fixtures and lit state survived Continue.
[Physical road lighting](Verification/MachineSystems/SlipEastLamps20261127/README.md)

For #2, #12, #18, #20, #36 and #40, Slip's east-lamp supply now
accepts one flask holding three measures of settled oil alongside
three separate lamp-oil items. Two ordinary branches paid the
bill, received the same report reward and kept the same condition
through Continue. Brinna later voiced the condition during ordinary
waiting. The physical receiver was verified in the trial above.
[Slip measured and bottled supply](Verification/MachineSystems/SlipSettledOil20261127/README.md)

For #12, #14, #19, #34, #36 and #40, one natural mire draw now
supports a documented comparison at Sill's public still. From the
same worksite, the player settled a full flask to water or baked
eight measures into one clay. The remaining four measures settled
to oil and refilled the same torch. The reader and menu agree on
heat for each action. Fresh Continue preserved both branches.
Ordinary vent-side camp processing and more layout variation remain open.
[Mire gathering and both branches](Verification/MachineSystems/MireHeatReadiness20261127/README.md)

For #36, ordinary fire readers now share two separate fuel and flame
readouts. The common reading/turn-cost footer is removed. Actual lit,
exhausted and packed views were checked alongside native authority and
countercases. This improves comprehension without changing the work.
[Compact fire readers](Verification/MachineSystems/CompactFireReader20261127/README.md)

For #36, #37 and #40, the nozzle names visible ice before asking for
five fuel. A cancelled quote kept fuel and tile unchanged, and an
ordinary nozzle use and spell heat thawed the same patch in separate
supplied-camp branches. Fresh Continue kept the nozzle result. The
ordinary gear acquisition and natural-ice route stay open.
[Nozzle cue and heat alternatives](Verification/MachineSystems/HearthNozzleIceCue20261127/README.md)

For #14, #19, #36 and #40, the fixed Sill still gives a practical
alternative to buying a camp still. An ordinary purchase and natural
brine haul reached both batch choices with the same loose torch.
The still names the actual missing requirement. One branch gave two
water. The other kept crust and applied it to the original buckler,
with the result preserved through Continue.
[Public-still purchase and proofing](Verification/MachineSystems/BrineBatchReadiness20261127/README.md)

For #9, #38 and #39, the open-pool fill checks custody and finite volume
through commit. Late changes preserve their own effects. Ordinary
travel reused the bought flask at the same brine bank. An exact
four-measure top-up and its pool balance persisted through Continue.
[Finite pool refill and rollback](Verification/MachineSystems/FiniteFlaskPoolReceipt20261127/README.md)

For #14, #16 and #40, a visible deployed settling tray now shows when
the same finite stock allows a gather. A retained supplied tray used a
natural steam vent to make one garment heat coat. A competing scraper
spent the final shared measure and closed the waiting choice. Real shop
acquisition and a separate Sodden route remain open.
[Shared vent and proofing playtest](Verification/MachineSystems/SettlingTrayCue20261127/README.md)

For #18 and #20, the existing copy-room supply also has a visible local
result. The same saved oil condition lights the two Quillhold work bays.
A real purchase in Sill and the existing handover in Quillhold reached
the light and the ordinary ink reward. Collation retains its own outcome.
[Copy-room payment and lighting](Verification/MachineSystems/QuillholdDeskLamps20261127/README.md)

For #15–17, a singular flask in an adjacent own installed box can now
feed an installed hearth directly. The same empty flask survived stored
custody through Continue, was retrieved, and received two water from a
finite brine batch using that hearth. Carried oil, timber and resin are
alternatives. This controlled supplied-camp trial extends the connection;
it does not close #40 ordinary acquisition or comparison across layouts.
[Stored oil trial](Verification/MachineSystems/StoredHearthOil20261127/README.md)

For #15–17, #36 and #39, the same direct camp stock can refill a carried
dark torch. The menu quotes one oil and the exact fuel change. Ordinary
ignition after walking away made the resulting light visible in the
world. The separately measured oil and moss expenses and saved custody
remain part of the comparison.
[Camp storage to path light](Verification/MachineSystems/BoxedTorchOil20261127/README.md)

For #14–17 and #39, the same stored dry clay packet and carried sieve
can now supply the pack with two fine measures and leave the grit in
camp. The three-pound withdrawal and ordinary portable routes remain.
Actual travel from an earned Morrowfast allotment packet to eligible
Stump camp ground and back used the exact clay to repair the catch-well.
The well and boxed grit persisted through Continue. The box and pack cap
were controlled for this comparison.
[Camp screening and well repair](Verification/MachineSystems/StoredScreeningGrit20261127/README.md)

At the western Morrowfast allotment, #32 has one visible rain-exposed
deposit with four appearances and an actual material loop. The same
clay working supplies an ordinary loose dry heap and bank as alternatives.
The player dried and sieved the gathered packet, spent both parts on local
work, and retained the spent seam, working well and grit through Continue.
Other visible condition cues and comparison across layouts remain open.
[Native playtest](Verification/MachineSystems/RainClaySeam20261126/README.md)

The existing western allotment knotflax stand also makes #32–33 visible
through early stems, ripe heads and dormant stalks. A guided native
comparison used the same view with controlled calendar advances. The
player harvested the ripe heads and retained the exact bundle through
Continue. [Knotflax playtest](Verification/MachineSystems/KnotflaxWorldCue20261126/README.md)

At North Works the shallow frost lichen's growing phase also changes
its shape while the ordinary deep patch keeps its year-round appearance.
The two map views and existing one-pinch gathering passed a controlled
calendar comparison and ordinary Continue in one seed. This extends
#32 to native art and a separate regional material.
[North Works playtest](Verification/MachineSystems/NorthLichenWorldCue20261127/README.md)

The seed 65 cave route demonstrates two uses for the same regional
lichen and a choice about exposure. One lichen from an ordinary crate
became carried cold-proofing. At a natural vent, the coat shortened
the remaining thaw estimate while water still froze on the ground.
One diagonal step to dry limestone avoided the freeze. The vent's
Examine gives the clue without requiring a particular tool or garment.
[Cold-proofing and avoidance](Verification/MachineSystems/FrostVentColdProof20261128/README.md)

**Use a carried or worn blade at a visible cave deposit for #2, #11 and #36.**
An adjacent frost vent or natural ice sheet can give one rime flake to
a sound flexible blade. The same deposit supports the dedicated scraper,
whose pack menu reaches two cells. There is no second stock. The flake
goes into the existing cold-proofing recipe. The adjacent dry route
and ordinary lichen remain useful. The signed Mac replay harvested one
flake from a natural vent and used the existing flask and clothing
actions. The same blade, remaining catches and coat survived Continue.
[Rime playtest](Verification/MachineSystems/RimeBlade20261201/README.md)

The proofing trough makes the lasting route easier to compare with
that portable coat. It shows whether a garment can be treated now
and keeps the observed local threats visible. A controlled workshop
run checks real pressing, applying and unpicking on one worn cap.
[Trough guide and workshop play](Verification/MachineSystems/ProofingTroughReader20261129/README.md)

The two public catch-cloths in Morrowfast now show #32’s water
opportunity and its spent state on the map. One ordinary collection
changed both frames. The second frame withheld collection and a fresh
Continue kept the common spent allowance.
[Catch-cloth playtest](Verification/MachineSystems/PublicCatchClothCue20261127/README.md)

In Posy’s outskirts the early wild pitchpod now shows a separate
finite resin opportunity before Examine. Its normal dry look follows
the same seasonal rule as the hand harvest. Taking the bead leaves the
two ordinary crops available. This extends #32–33 to the shorter
one-measure resin trip.
[Pitchpod map comparison](Verification/MachineSystems/PosyPitchpodWorldCue20261127/README.md)

The wet-to-dry packet comparison extends #32’s visible-state requirement.
A dropped item's existing wet color now clears at effect removal during
stationary waiting. The actual test packet was supplied on a retained
camp fixture. Its dry state and identity survived Continue.
[Drying display evidence](Verification/MachineSystems/WetGroundAppearance20261127/README.md)

The Sumphold oil recovery also supports #39–40 through an earned purchase
and paid lasting Sill repair. Actual play returned to the same path
approach and measured greater light in two already visible cells. Fresh
Continue kept the lamp's reach and the retained recipe.
[Sill light playtest](Verification/MachineSystems/SillLanternLight20261126/README.md)

For #40, two real sources paid the same lasting Sill well result across
distinct seeds. One player collected the sand locally after buying a
flask. The earlier player earned it through a physical Sumphold
consignment. Both paid one sand and retained the elder's manual, and the
same stable repair persisted through Continue in each world.
[Local and freight comparison](Verification/MachineSystems/LocalSillFiltration20261127/README.md)

An earlier connected regression passed 615 executable cases. Actual play used
separate guided branches. Requirements for ordinary discovery and complete
cross-seed comparisons remain open.
[Recovery evidence](Verification/MachineSystems/PorterParcelIntegrity20261125/README.md)

At Peat Works, #11/#13/#14 now have two distinct recovery choices from the
same earned mallet and a useful field outcome. A sound cutter recovers the
head while a usable forge recovers the head and haft. The player kept the
field head through Continue, prepared local timber and cord, and assembled
and equipped a new mallet away from the rig. A later field cut on that
same plain knotflax assembly returned one head and kept both clay measures
and the cutter through Continue. The broader recovery and reclamation
forge gates remain open.
[Initial field recovery](Verification/MachineSystems/PeatFieldHead20261126/README.md)
[Rebuilt mallet playtest](Verification/MachineSystems/VentAndCord20261126/README.md)

For #36, the original mallet's forge choice now explains the adjacent
rig fault before payment. The ordinary patch changed that choice while
field cutting remained available. Continue kept both choices.
[Readiness playtest](Verification/MachineSystems/ForgeRecoveryReadiness20261126/README.md)

For #11/#13/#14, the loose rough field haft now has another use at a
visible mechanism that accepts a wooden wedge. The existing plain
timber bill has priority. At one dispatch yard, the direct branch spent
its haft, crossed the jammed gate and kept one recovered spike. A branch
from the same arrival hauled the beam, kept the haft and came to the
same crate from the other side. This adds a guided #40 tool-versus-haul
comparison. Wider discovery and layout coverage remain open.
[Dispatch yard playtest](Verification/MachineSystems/FieldHaftTrapWedge20261126/README.md)

For #14/#15 and #36, liquid oil earned from mire has a second heat use.
The finite hearth takes whole units from a selected flask, leaving the
vessel available. At one expedition camp, either oil or timber funded
the same next batch of brine. The oil kept the timber for other work.
The timber kept the oil and left more fuel. Cold coals required a
separate ignition. This guided comparison used a supplied camp.
[Hearth and still playtest](Verification/MachineSystems/LiquidHearthFuel20261126/README.md)

Stump and Morrowfast now have an extra connected choice for #14/#19/#40.
The earlier paid-trap branch ate the catch raw. A branch from its earned
return took the same raw fish to the existing Second Bowl stove and used
the ordinary meal afterward. One raw fish yielded one cooked meal with
the same carried weight and base trade value. Fresh Continues confirmed
the meal and eating. The cooking bonus uses the authored healing modifier.
[Perch playtest](Verification/MachineSystems/RoastedLakePerch20261126/README.md)

The portable collection loop now keeps its catch and finite source
in sync with a successful pickup. The ordinary shoreline refusal
left a due fish available and the pond unchanged. The retry spent
one pond unit and carried the same trap with its catch through a
fresh Continue. A concurrent scraper can still work an independent
source while a tray pickup is pending.
[Pickup and machine playtest](Verification/MachineSystems/SharedStockPickup20261127/README.md)

For #36, a small ring now signals each visible stocked Stump basin
before the player has a trap. Look explains the surface activity.
Quiet and recovering water read from the same finite stock. Actual
play connected one marked basin to a trap catch, retreat and meal.
[Fish activity and catch](Verification/MachineSystems/FishActivityCue20261127/README.md)

The Stump trap now gives the next step at each point in that loop.
The installed trap shows the ready catch and expected next catch.
The same trap in the pack says that it still holds its catch and must
be set down to collect it. Pond-stock rules live in Details.
[Placed and carried trap readers](Verification/MachineSystems/StumpFishTrapReader20261129/README.md)

For #34 and #36, each clean public seed frame shows when its dry
mesh can save chaff. At the Morrowfast allotment, one ordinary wait
after a shower changed both cues. The exact same earned bundle
could be winnowed immediately for seed or after the shower for
seed and chaff. The player planted that exact seed in a vacated
tilled bed and kept its companion chaff through Continue.
[Weather and frame playtest](Verification/MachineSystems/SeedFrameCue20261127/README.md)

For #14, #19 and #34, directed air from a carried tool can keep knotflax
chaff when paired with a sound sieve on a dry interior floor. One bundle
makes the same seed and chaff the public frame can produce. The sieve-only
choice still works. An actual player gathered the bundle, walked into The Dry
Hem, winnowed it and planted the resulting seed. This verifies one more
alternative using the same finite outputs and ordinary cultivation.
[Sheltered winnowing playtest](Verification/MachineSystems/WinnowBellows20261127/README.md)

For #14, #19 and #36, Sill's finite north-bank pocket exposes silver sand
when either the carried flask or hand pump clears the same twelve units
of water. The same cell state changes the visible mark and permits one
gather. Ordinary trade paid for the flask in play. The exact new sand
became a saved trail note. Native tests also verified the pump alternative.
[Settling pocket playtest](Verification/MachineSystems/SillSettlingPocket20261127/README.md)

For #11, #12 and #16, a player beside Sumphold's public crate can take
one timber board, take the whole stack through Open, or haul the crate.
With only one pound of room, the one-board option fed ordinary field
haft work. The original crate kept its remaining board and weighed one
pound less through Continue.
[One-board playtest](Verification/MachineSystems/CargoOneBoard20261127/README.md)

For #14 and #19, the same flint striker and iron spike support portable
knapping or more effective service at a ready cold-work fixture. The
ordinary hearth relight spends one of those strikes. The same fixture
can also serve other cold-work jobs.
[Bench and hearth playtest](Verification/MachineSystems/BenchStriker20261127/README.md)

For #31–33, early dry weather exposes one length of fallen wood near
the Gleaners' fire in a newly generated glade. The same branch's
appearance and cut action depend on current weather and local footing.
The traveler bought Tine's hatchet through ordinary trade and cut
one board, then shaped it into a field haft. Continue kept the scar
and the exact tool and haft. Trade and pallet salvage offer other
ways to acquire that material.
[Seasonal timber playtest](Verification/MachineSystems/GleanersDryBranch20261127/README.md)

For #14, #19, #36 and #37, an equipped Lampvein fan previews how much
gas will remain in the selected visible cloud immediately after use.
The player can wait for ordinary dispersal, reduce a cloud with the
fan or move a suitable cloud with bellows. A native test shows the
same cloud becoming eligible for bellows when fanning brings it
from 45 to 40. A separate Brine Camp comparison records the exact
native action, ordinary dispersal and further emissions.
[Gas handling](Verification/MachineSystems/LampveinFanPreview20261127/README.md)

For #14, #19, #36 and #40, the same raw-food recipe accepts a nearby
burning prop. An ordinary Sill purchase supplied the raw meat and the
torch. The torch lit a naturally generated overturned cart and the
named cooking action made one meal in one turn. Water can end that
opportunity by extinguishing the same fire.
[Burning cart and dousing comparison](Verification/MachineSystems/BurningCartCooking20261127/README.md)

For #14, #19 and #36, one perch bought after Tine's weir work traveled
to the Gleaners' cooking fire and became one roasted perch. The pack's
Cook row and item guide reflect the same finite fire readiness. The
player can still Eat the catch raw. The trial followed a trade item
into a portable meal using existing ordinary cooking and travel.
[Field cooking](Verification/MachineSystems/PerchFieldCook20261127/README.md)

The cooked perch now has a second use for #14/#19. An earned meal paid
one portion to heal a recruited, injured warden. The other option is
self Eat. The selected Share reader supports #36 by naming the actual
recipient and one-item cost. Ordinary sales paid for the recruitment
bell and fresh Continue preserved the warden's health and meal payment.
[Sharing playtest](Verification/MachineSystems/SharedRoastedPerch20261126/README.md)

For #2/#13/#18, the covered dressing bench has a mixed structural bill.
One loose rough field haft can supply the second support when the
player carries one timber. The original two-timber bill has priority.
Actual trade and field shaping allocated the four earned timber, then
the repaired bench supplied its ordinary paid dressing through a fresh
Continue. This is a useful second job for the shaped part.
[Bench playtest](Verification/MachineSystems/SellaMixedBrace20261126/README.md)

For #12/#16/#17, the old Concord route now takes one loaded field satchel
as a sealed parcel. A paid Sill bag traveled at seven pounds and four
drams. The same supplies came back together after the ordinary travel
time and survived Continue. The player used a delivered dose directly
from the bag. Ordinary trade and the local porter rules keep their own
transfer terms.
[Packed freight playtest](Verification/MachineSystems/PackedConcordFreight20261126/README.md)

For #39 and #40, useful regional job pay now supports the next equipment
purchase. The two iron jobs each offer 24 drams and one fire clay.
The Cinderhold player surrendered one of two earned ore and purchased
an iron spike for 22 drams. Fresh Continue kept the purchased part,
unspent materials and settled job. Morrowfast then accepted the exact
spare ore already carried from Cinderhold. Its ordinary sale offered
six drams, while the work paid 24 and a measure of fire clay. The same
ore joined Orrit’s stock and survived Continue.
[Work and purchase playtest](Verification/MachineSystems/RegionalIronRewards20261126/README.md) ·
[Carried-in ore comparison](Verification/MachineSystems/MorrowfastCarriedOre20261126/README.md)

The same player spent both rewarded clay and the exact bought spike on
the existing forge recipe for a reusable hearth nozzle. Continue kept
the exact nozzle. This extends the reward-to-tool part of #40.
[Earned nozzle checkpoint](Verification/MachineSystems/EarnedHearthNozzle20261126/README.md)

In a separate ordinary run for #19 and #40, two paid Cinderhold jobs
funded Sill's 102-dram portable hearth. Bought timber and found fire-moss
made it hot enough to toast one public Gleaners’ grain. Free or already
lit field sources remain alternatives to buying and carrying a hearth.
[Bought hearth field trial](Verification/MachineSystems/SillHearthField20261127/README.md)

For #36 and #40, an otherwise usable forge recipe now explains when the
selected component is set aside for crafting. In Cinderhold, the normal
mark survived Continue. Taking back the carried spike restored the
nozzle and condenser choices without spending the spike or clay.
[Reserved material playtest](Verification/MachineSystems/ReservedMaterialReader20261126/README.md)

For #2, #4, #18 and #40, the quiet watch bell uses verified lining clay.
One exact purchased Wayside shipment measure established the same quiet
setting as fire clay. Carrying it to another town made that purchase useful
outside the original pan repair. Ordinary ringing reached the two guards,
and the free bare setting remains available.
[Morrowfast bell playtest](Verification/MachineSystems/MorrowfastCompatibleBellClay20261126/README.md)

For #14/#18/#19/#20, two earned silver sand now earn Wellmeet's working
scale rate while the physical patch holds. A native test matches the
manual lasting repair to the same trade factor. The actual merchant's
quote changed from 129 to 125 for the same three tonics and then returned
to 129 after expiry. The lasting report and ordinary goods stayed in
their existing paths.
[Wellmeet playtest](Verification/MachineSystems/WellmeetWorkingScales20261126/README.md)

The temporary patch can use two measures in any mix of silver sand and
coarse grit. A traveler can use the two fractions from a single Sill gravel
packet together, or use each separately for footing and route work. The
local rate follows the physical working scales and the saved expiry.

## Priority 1: make needs and benefits independent of method

1. **Describe one practical need in physical terms.** Start with a bounded need
   such as a sound well lining or suitable bracing stock at a workbench. State
   quantities, access, accepted condition and what usable service follows.

2. **Introduce a shared suitability matcher.** Let a receiver request material
   capabilities and required grades instead of one blueprint. Keep existing
   exact requirements supported. The same matcher must drive previews, payment,
   player handover and later shipment demand.

3. **Separate supply from completed work.** Receiving compatible clay establishes
   stock at the destination; it does not repair the well. A separately validated
   work action consumes actual materials and establishes the supported result.

4. **Commit a common functional result.** Supported repair methods must converge
   on the same authoritative saved condition when they achieve equivalent work.
   Retain independent consequences: sealing a seep need not erase its grove or
   faction effects merely because another method earns the same smith benefit.

5. **Have services read their real prerequisites.** Benefits depend on committed
   function, usable storage, traversable access or measured work, as applicable.
   A tool name, animation, project button or completion message cannot substitute
   for that state. Read-only checks never create missing sites or goods.

## Priority 2: make compatibility truthful and preserve material differences

6. **Define only the material facts needed by real consumers.** Initial examples
   might require repair-clay suitability or sound bracing strength. Particle
   size, dryness, purity and workmanship are distinct facts; coarse material is
   not automatically strong, clean or suitable for masonry.

7. **Separate reusable declarations from altered instances.** Content declares
   supported capabilities and defaults. Saved item Parts retain meaningful
   changes such as wetness or damaged workmanship. Missing or contradictory
   declarations refuse rather than acquiring permissions from descriptive prose.

8. **Select exact payment units through the matcher.** A compatible substitute
   must satisfy the whole requirement, including quantity and condition. Capture
   actual selected owners and revalidate them before commitment; do not count the
   same unit twice across overlapping requirements.

9. **Preserve differences through ordinary handling.** Stacking, splitting,
   containers, trade, processing and save/reload must retain relevant material
   state. Introduce explicit adapters where current payload rules cannot safely
   preserve it; do not broadly permit unknown Parts or flatten unlike grades.
   The two original Gleaners’ cellar measures now form one valid stack. In
   Editor play the exact marked stack was taken, reloaded, carried back above
   ground and spent to reopen the well while two purchased prepared measures
   stayed in the pack. Focused native checks cover split, merge, processing,
   scoped reversal and unrelated fatal interruption.
   [Evidence](Verification/MachineSystems/OriginalClayHandling20261125/README.md)

10. **Prove substitution and refusal together.** Use at least two explicitly
    qualified commodities with one consumer, plus plausible incompatible
    controls. Screening separates declared sizes; it cannot identify unknown
    substances, purify equally sized mixtures or invent recoverable stock.
    The Peat Works rig now uses the same material match as the well and pan.
    Purchased prepared clay restored the actual station and enabled ordinary
    weapon reclamation. Native controls also checked mixed stock, wrong
    material and the unchanged timber-only repair bill.
    [Evidence](Verification/MachineSystems/FieldRigCompatibleClay20261125/README.md)

    The hand bellows now uses either an oak haft or a rough field haft in
    explicit, separately quoted bills. The iron spike and leather binding
    are shared ingredients. The rough haft from Sumphold's original cargo
    worked at Cinderhold's forge and made the same portable bellows. Loose
    timber and a willow haft were refused by both bills in native tests.
    [Evidence](Verification/MachineSystems/FieldHaftBellows20261126/README.md)

## Priority 3: give methods distinct costs and useful portable work

11. **Offer genuinely usable ordinary alternatives.** For a chosen load, support
    personal carrying and explicitly quoted smaller batches before advertising
    another mode. Retain local hauling/sled work only where existing load and
    route rules admit it.
    The public Gleaners’ tray now gives a real one-pound withdrawal choice
    beside the ordinary whole take. The smaller load preserved both physical
    origins and later supplied the same well repair. The native capacity
    comparison admitted one carried pound where the whole stack refused.
    [Evidence](Verification/MachineSystems/TrayOneMeasure20261125/README.md)
    At Cinderhold an earned hand pump gives a no-flask clean recovery route
    beside the existing compatible flask and wet reach options.
    [Evidence](Verification/MachineSystems/CinderholdTrayPump20261126/README.md)

12. **Compare complete costs.** Show actions, total carried mass, capacity,
    consumed material, discarded fractions, fuel/water and fees where relevant.
    Include container shells and gear. A portable method may save travel while
    requiring more handling; neither method needs to dominate every circumstance.
    The paid clay option now compares both load weights, remaining capacity,
    walking distance, action and fee. The actual crossing branches showed
    both fares for the same parcel, a free cancel and fresh re-quote. This
    verifies the local carrier comparison. Other work costs remain scoped
    to their supported actions.
    [Evidence](Verification/MachineSystems/PorterLoadComparison20261125/README.md)
    Cinderhold’s actual shop quoted 22 for two cured offcuts and 44 for
    two finished bindings. With one 22-dram spike the first option fit
    the 50-dram purse. Two ordinary cuts supplied the forge bill. The
    finished-binding price is an observed quote.
    [Evidence](Verification/MachineSystems/OrdinaryHandPumpAcquisition20261125/README.md)

13. **Extend work providers through explicit capabilities.** Add a narrow provider
    contract only when a second real supported operation requires it. A sound
    capable alternative tool can qualify; combat damage types, item names and
    equipment ownership alone do not authorize material work.
    The existing short sword now uses the same explicit capability as the
    dagger. An actual Sill branch used it as the sole available blade to cut
    a bought offcut into one binding. The plain hatchet retained its existing
    work admission.
    [Evidence](Verification/MachineSystems/ShortSwordCutting20261125/README.md)

    A loose rough field haft also fits the ordinary iron-spike door brace.
    The same door rule blocks opening for either material. Fitting and
    recovery each cost one action and preserve the exact piece. The actual
    Gleaners' wicket reopened after the haft came out, while native checks
    cover both materials and refusal of unshaped or stacked stock.
    [Evidence](Verification/MachineSystems/FieldHaftDoorBrace20261126/README.md)

    The recovered iron blank has an anvil method with a sound carried
    or wielded hammer. The ready forge and anvil pay the same blank and produce the
    same spike. At Cinderhold the player used the new spike and recovered
    wood to make bellows with an ordinary bought and cut binding.
    [Evidence](Verification/MachineSystems/AnvilColdDressing20261126/README.md)

14. **Make source-side processing physical.** Consume an eligible finite batch,
    produce declared fractions and account for any loss. Leave unwanted material
    in an actual accessible store or ground location. Portable processing cannot
    silently delete the heavy fraction to grant free transport.
    At the finite Morrowfast heap, the one-action portable choice reduces
    carried weight by one pound and leaves exact recoverable grit. The clay
    and grit both have ordinary uses that worked after fresh Continue.
    The original all-in-pack choice remains available.
    [Evidence](Verification/MachineSystems/GroundScreening20261125/README.md)

    At a hot still, the player can keep one recoverable brine crust in
    place of one of the two water units. The optional output occupies a
    clear adjacent work cell until someone takes it. The same canonical
    crust works in portable garment proofing. Ordinary distillation and
    scraping remain separate choices.
    [Evidence](Verification/MachineSystems/RetainedBrineCrust20261126/README.md)

    A quoted pump stroke drained a real 12-unit oil tray into a selected
    ground outlet. The destination kept the exact volume through Continue.
    [Evidence](Verification/MachineSystems/CinderholdTrayPump20261126/README.md)

15. **Keep installed advantages earned and bounded.** A workshop can offer a
    supported process, storage convenience or larger admitted batch. Portable
    tools retain their supported work elsewhere. Current forge supervision and
    own-camp-box limits remain until a specific replacement adapter is qualified.
    An adjacent installed own box now lets the carried sieve work on its
    exact direct stock, with three pounds of real output capacity and one
    inventory transfer saved. Both carried destinations retain
    their ordinary actions elsewhere.
    [Evidence](Verification/MachineSystems/CampBoxScreening20261125/README.md)

    The same installed box now gives the hearth a real local fuel supply.
    One exact stored timber can feed it without retrieval. The matched
    native branches show one action from stock and two via ordinary
    retrieval and pack feed. The heat then powered two still batches.
    [Evidence](Verification/MachineSystems/CampBoxTimberFeed20261126/README.md)

## Priority 4: make storage and lasting projects optional investments

16. **Provide real receiving storage.** A shelf, bay or bench needs an actual
    endpoint with entry limits, mass rules where applicable and lawful access.
    Being labelled a loading bay grants neither capacity nor ownership.
    The optional public clay tray adds a fixed two-measure loose endpoint
    beside Gleaners’ well. It uses ordinary inventory and accepts either
    valid lining grade. The packed freight shelf has its own actual limit.
    [Evidence](Verification/MachineSystems/PublicClayTray20261125/README.md)

17. **Persist stored work without unpaid upkeep.** Goods and completed supported
    improvements survive departure and reload. Do not introduce routine decay,
    maintenance bills or settlement deterioration merely to keep the player
    performing deliveries.
    In the tray trial one exact pound of fire clay survived fresh Continue and
    normal world-map departure and return. A second deposit produced two usable
    measures. Ordinary collection and well repair used those same units.
    [Evidence](Verification/MachineSystems/PublicClayTray20261125/README.md)

18. **Tie each improvement to an observable change.** A cleared approach may
    shorten a valid route; a larger receiver may admit another load. Recalculate
    the actual relevant constraint. A Road tag or project flag cannot make an
    impassable corridor usable.
    At Gleaners’ ordinary structural work removes a real walking obstruction.
    In seed 64 the same parcel quoted 25 steps and eight drams before work,
    and 23 steps and seven drams after the gap opened. An agreed fare stays
    fixed when a later obstruction changes the live path. The marker also
    explains ordinary loose carries for 11–12.
    [Evidence](Verification/MachineSystems/PorterCrossing20261125/README.md)
    One coarse grit gave temporary footing across a loose oil film in a
    matched trial on a paid route. The porter resumed movement on the
    same turn and delivered the original box after Continue.
    [Evidence](Verification/MachineSystems/PorterGritFooting20261128/README.md)
    A farmer's idle water visit now follows the available local supply.
    In matched Sill play, drawing the last unit from the cistern caused
    the resident to turn back on the next turn.
    [Evidence](Verification/MachineSystems/FarmerUsableWater20261128/README.md)
    The emptied Cinderhold tray opened for an ordinary clean pickup. The
    oil still coated the player on contact at its new destination.
    [Evidence](Verification/MachineSystems/CinderholdTrayPump20261126/README.md)

19. **Preserve baseline convenience.** Ordinary porter service, shops and useful
    exploration work without completing a new project first. Investments become
    attractive through repeated chosen use; do not place a mandatory loading-bay
    or road-repair step in front of every run.
    In two guided wayside layouts, the free oven cooked a carried item with the
    same purse while the optional batch pan remained broken. The native shops
    and public fields supplied both routes.
    [Evidence](Verification/MachineSystems/KitchenOrdinaryContrast20261125/README.md)
    A carried satchel can supply one exact ordinary healing dose
    directly from its expanded row. Taking it into the loose pack
    first remains free and both routes spend one turn to drink.
    The labeled remainder keeps its chosen custody on Continue.
    [Evidence](Verification/MachineSystems/StoredTonicUse20261126/README.md)
    At Sella’s shelter the carried pad and bandage treated the ordinary
    conditions after the player skipped the bench project. The prepared
    option used one application after up-front repairs and payment.
    [Evidence](Verification/MachineSystems/SoddenTreatmentChoices20261125/README.md)
    Fresh Morrowfast sells one mended kit that an ordinary starting purse
    can buy. A current route took it to natural Stump water, waited by
    ordinary turns, caught a fish and ate it. The exact trap and pond
    count persisted. Current shop stocks and direct provisions continue.
    [Evidence](Verification/MachineSystems/MorrowfastMendedTrap20261125/README.md)

20. **Keep lasting benefits independent of repeated repair.** Once equivalent
    durable work qualifies, apply the same stated benefit at its ordinary
    boundary. Preserve current merchant lots and prices; a future-stock benefit
    is neither an immediate free item nor evidence of physical production.
    Tine’s existing four-perch line now follows the stable saved weir, with
    one legacy stock window for hand work and the Concord contract. Both
    actual branches supported paid trade after returning, with their own
    prices and remarks.
    [Evidence](Verification/MachineSystems/TineWeirStock20261125/README.md)

    Three measures of settled oil now qualify for Quillhold's existing
    copy-desk supply. The flask stays with the player. The same lamp
    condition appears through the existing storylet and affects the
    next consignment. Actual trade after completion kept the exact
    active stock and lot date. Bottled oil and collation still work.
    [Evidence](Verification/MachineSystems/QuillholdMeasuredOil20261126/README.md)

    Cinderhold's hand seal accepted the original fire clay mixed with
    purchased prepared lining clay. The same lasting seal condition gives
    the smith a payable sounding rod at the next due consignment. Actual
    trade preserved the old lot through its ordinary window, then the
    player bought the exact rod and retained it on fresh Continue.
    [Evidence](Verification/MachineSystems/CinderholdMixedClay20261126/README.md)

    Gantry's entered manifest admits one paid Wellmeet pale-salt on the
    existing daily consignment schedule. The normal eleven shelf entries
    matched the closed-route control during the observed window. The route
    adds a source of a mineral that can already be used by a public forge.
    [Evidence](Verification/MachineSystems/GantryCaravanStock20261128/README.md)

## Priority 5: add actual local carrying, then selected NPC shipments

21. **Implement the first paid local delivery.** Start with one real packed
    portable package, lawful same-zone endpoints and a carrier's actual free
    capacity. Quote route, fee, loading terms and interruption before payment.

22. **Give the order one durable authority.** Save reservations, custody, escrow,
    participants, phase and settlement independently of the walking goal. Ordinary
    pickup, unpacking, trade and consumption must respect booked cargo; hiding
    menu actions alone is not a reservation.

23. **Move the same goods through visible ordinary actions.** Loading removes
    the package from its source. Walking obeys doors, hazards and capacity.
    Handover checks the exact receiver and settles once. Full storage or a blocked
    doorstep pauses; neither counts as successful delivery.

24. **Make failure and time honest.** Yield to danger and incapacity. Cancellation,
    theft, death and destroyed endpoints preserve surviving goods and refund only
    unearned fees under stated terms. Initially pause with an unloaded zone;
    reload never manufactures completion or replacement cargo.

    A paid order survived ordinary map departure, movement and fresh
    Continue while away. The same porter resumed the same packed
    clay delivery after return. Its receiving shelf accepted it once.
    The prehire guide explains the existing pause.
    [Evidence](Verification/MachineSystems/PorterAwayLifecycle20261126/README.md)

25. **Reuse that service for selected ordinary NPC work.** One opted-in supplier
    reserves finite actual stock and budget for a compatible receiver. Physical
    imports use real separate storage and cannot also trigger abstract restock.
    Watching or ignoring a shipment creates no compulsory quest or food shortage.

## Priority 6: vary roads and movable opportunities within safe bounds

The current wayside installer selects the first admissible loading approach
in a fixed distance and direction order. The separate Spread hauling pocket
already checks two physical routes and moves only generation-owned objects.
The regional plan already supports stable ranking by world seed, zone and
purpose. Reuse those boundaries to compare a longer loaded approach with a
nearer source that supports small hand-carried batches. Keep the same usable
receiving service and test each advertised method with its actual load. A
fresh layout with only a different compass direction is a placement variant.
The replayability gate requires a practical difference in the choices.

The v23 loading trial uses the actual path of a porter with the same
five-pound clay parcel. Prefer one seeded band of up to eight walking steps
or one band of nine to sixteen. Those bands already cost the supplier five
or six drams respectively and set different expected arrival times. The
retail value, finite cargo and restored meal service stay consistent. Trial
placement must validate the settled route with the marked box, supplier and
optional kitchen hand present. If the preferred band cannot fit, keep the
existing admissible approach. Earlier layouts and sorting lots keep their
own construction rules. Road geometry and loaded sled paths have separate
qualification gates.

Two fresh Editor branches reached the real kitchen after ordinary map
travel. The short eight-step quote was five drams and arrived at tick 160.
The longer twelve-step quote was six drams and arrived at tick 200.
The supplier paid each fare. Both deliveries kept the opening stock and
stocked the two measures from the actual box. Fresh Continue retained each
generated layout and completed receipt.
[Evidence](Verification/MachineSystems/WaysideLoadingApproaches20261125/README.md)

The first local candidate uses two allocations at the established wayside
kitchen. One keeps the existing paid clay shipment and its physical import.
The other places one finite, public sorting lot within a few safe steps of
the kitchen, so a traveler with a sieve can screen repair clay on site. Both
keep opening trade stock and the original pan and oven. The lot reuses the
known fire-clay and grit composition from the existing screening work. Pick
the allocation with a dedicated seed salt in fresh version 19. Preserve the
literal version 18 shipment policy. The optional allocation depends on the
accepted kitchen graph and safe ground. Its omission leaves ordinary trade
available. Save the actual placed lot and depletion with the existing graph.
[Evidence](Verification/MachineSystems/WaysideClayLayouts20261125/README.md)

The second candidate changes what occupies an optional Spread heavy opening.
Fresh version 20 uses an independent seed and site choice between the original
hoist frame and a reclaimable timber pallet. The pallet can be hauled aside
intact or dismantled for two portable boards. Both clear the same opening,
and the outside walk stays available. Existing encounters and cache contents
keep their own provenance. The literal version 19 keeps the hoist frame.
The timber can travel to existing consumers. No site-specific repair credit is
awarded for moving it. [Evidence](Verification/MachineSystems/TimberOpening20261125/README.md)

The v24 heavy opening trial uses the existing dry shoulder for side
parking. A traveler can mount the ordinary cargo sled, draw the intact
pallet south, turn east, park it out of the passage and recover the same
sled. The extra six pounds still count toward hauling capacity. The place
cue checks the final parking position after normal site acceptance. Editor
play followed both physical objects through the turn, recovered the same
sled, crossed the gap, returned by the detour and reached both cache sides.
Ordinary bare hauling and the two-board dismantle remain available.
[Evidence](Verification/MachineSystems/TimberSledShoulder20261125/README.md)

26. **Compose circumstances, not mandatory project lists.** Vary eligible source
    quantities, load size, destination, existing access and service availability.
    Keep regional identity, lore, protected geometry and mandatory entrances
    authoritative. Generation does not inspect the player's tools to force a build.

27. **Generate an accessible baseline first.** At selected admitted sites, optional
    bends, forks and loading approaches can create different tradeoffs. Preserve
    an ordinary entrance and convenient services. If an optional layout fails,
    omit it without clearing unrelated owners or removing the original site.

28. **Validate routes for the advertised actor and load.** Check standing space,
    width, turns, doors, hazards and endpoint access. A package that a person can
    carry does not prove a beam can be dragged or a sled can turn there.
    Ressa walked around a strip of soft peat to the same clay box. The two extra
    steps delayed payment by one turn. The saved route applies to her approach
    and to the loaded leg of a merchant pickup. Both offers identify the leg.
    Standing on the recorded start now leaves the route visible with a reason.
    [Peat Works comparison](Verification/MachineSystems/RessaFirmBend20261213/README.md) ·
    [Two occupied starts](Verification/MachineSystems/OccupiedRouteStart20261213/README.md)

29. **Give movable goods provenance and finite ownership.** Place real quantities
    from a declared source budget, with supported custody and recovery rules.
    Destruction, consumption and player relocation persist. An exhausted site
    stays exhausted; new orders need goods that still exist.

30. **Save the generated opportunity itself.** Use a deterministic world/site/
    version stream independent of cosmetic randomness. Revisits, seasons, reloads
    and generator updates never reroll an existing site. Promise multiple
    approaches only after validating at least two there.

A retained seed 64 cave trial compared two ordinary rubble landings
from the same stance. One had recoverable felt. The same natural Pale
Stalker acquired the player on bare rubble and kept wandering on felt.
Continue now preserves a completed wander child, which had made the
older matched comparison inconclusive. The felt was taken up in a paid
action and conserved through another Continue. This covers one route
tool and one hunter response inside an existing cave.
[Evidence](Verification/MachineSystems/CaveFeltAndSteamTopUp20261126/README.md)

Fresh v27 Peat Works can use the realized north gaps for optional mire work.
The ordinary southern approach stays dry. The generation check compares the
dry detour with the cleared route after spending one action and treating
the real outlet as wet. Native seed cases move the gap with the wall layout.
Actual seed 64 play used the detour, an ordinarily bought flask and a pump
supplied to a separate copy. The last two cleared the same floor and kept
all 24 units in physical stock. Tests and fresh Continue verified retention
of the actual owners and coating. This is ordinary walking evidence.
[Evidence](Verification/MachineSystems/PeatWorksMireShortcuts20261125/README.md)

### Sumphold cargo allocation

Two cold entries from retained version 26 worlds reached the real boatyard
from ordinary map travel. Seed 64 has an empty crate at `(20,19)` and a
six-move dry route from its east side to the working finger. Seed 65 has an
empty crate at `(65,19)` and an eight-move dry route from its west side to a
roadside berth, using its existing duckboards. Both routes were walked at
full health. The scout left the original empty crates in place.

Fresh v30 supplies one eligible finger with two salvage timber units in
the existing crate. Seed 64 took the loaded western route, restocked from
the pack, then removed the exact timber and shaped a rough haft. Seed 65
took the same amount in place from its eastern crate. The optional loaded
route has native coverage in both layouts. The shared storage allowance is
eight entries and 24 pounds above the shell. Existing inventory commands
check the released, unlocked crate and the real owners. The road, well
and other approved furnishings keep their existing services.

[Walking scout](Verification/MachineSystems/SumpholdCargoScout20261126.md) ·
[Loaded movement and real use](Verification/MachineSystems/SumpholdPublicCargo20261126/README.md)

## Priority 7: add seasonal bonus work without making travel a chore

Requirements 31–32 have an additional optional material near Morrowfast. A
shower exposes one finite slat and changes its appearance before Examine.
The existing Prepare action turns it into a board, which shares the original
gate bill with ordinary salvage. The existing timber pile covers the whole
bill in dry weather. Native tests cover the fair weather and spent states.
[Mixed-material repair playtest](Verification/MachineSystems/FallenSealbark20261127/README.md)

A real local shower now moistens an exposed prepared crop bed once per
rain window. An ordinary western Morrowfast sowing compared the same
bed and seed during rain and afterward. The wet branch earned early
growth and its saved dose ran out normally. The fair branch kept
ordinary manual watering available.
[Paired Editor playtest](Verification/MachineSystems/NaturalCropRain20261127/README.md)

Fresh v31 North Works can offer one late-cycle lichen crust before the
deeper yard. The ordinary patch continues to yield year-round. The new
source uses the existing four-phase clock and yields one lichen once.
Actual seed 64 play reached it in two dry steps, read the dormant source,
then earned and spent its exact harvest on temporary ice after advancing
the test calendar. The freeze kept the finite puddle and remaining flask
volume. The field comparison supplied the flask.
[Evidence](Verification/MachineSystems/NorthSeasonalLichen20261126/README.md)

The ordinary deep North Works patch furnished a second field-use
comparison in seed 65. A paid spring trap can postpone the same
water-to-ice result until a crossing, while direct lichen is immediate
and leaves the frame unspent. The spring trap consumes its frame and
can freeze the traveler who sets it off. The follow-up reader makes
that risk explicit. [Matched comparison](Verification/MachineSystems/FrostSpringTrap20261127/README.md)

Requirements 31–33 have one local candidate. An admitted fresh Morrowfast
allotment has one late knotflax bundle, a shared frame process and an ordinary
prepared-bed consumer. Editor play used the same frame for rain collection
and seed work, then planted and watered the seed. Requirement 35 has bounded
coverage of the continuing alternatives. Requirement 34 has one qualified
bonus. Fair, dry winnowing retains a pound of chaff which can supply five
fuel to a compatible fire. Both branches yield the same seed for the same
action and leave rainwater alone. Ordinary travel and fresh Continue proved
the retained chaff and the fuel it supplied. Broader seasonal density remains open.
[Evidence](Verification/MachineSystems/SeasonalSeedFrame20261125/README.md)
[Fair-weather trial](Verification/MachineSystems/FairWeatherChaff20261125/README.md)

For #34 and #40, a later ordinary branch connects that dry processing
bonus to the Sill-bought portable hearth. One naturally gathered bundle
gave one seed and fuel for one meal at Stump. The exact purchased board
stayed in the pack. The separate timber branch cooked the same food
with more fuel remaining. Both methods use the same ordinary flame and
cooking checks. The late-season trial deliberately used the free Dry Hem
guest bed to reach the weather window.
[Ordinary chaff fuel trial](Verification/MachineSystems/SeasonalChaffFieldHearth20261127/README.md)

31. **Start with one additional material opportunity.** Choose finite flexible
    stems, ripe heads or another lore-compatible stock whose output has a real
    consumer. The existing optional rain collection does not establish those
    different seasonal tool uses.

    Fresh v28 can add one early resin bead to a real pitchpod patch near Posy.
    Same-arrival play compared thirteen steps to one resin with nineteen
    steps to the ordinary two resin and seed. The shorter path supplied
    one worn-cloak treatment through the existing bench and earned regard.
    [Evidence](Verification/MachineSystems/PosyEarlyPitchpod20261125/README.md)
    A separate native comparison kept the exact one early bead where the
    Posy supply quote needed two. Two resin from the ripe path sealed the
    existing composition and left the exact seed available. The held
    alternative, saved reputation and single report use their original rules.
    [Evidence](Verification/MachineSystems/PosyResinHandover20261126/README.md)

32. **Expose material state through observable cues.** A suitable tool acts on
    actual ripe, dry or flexible stock, subject to access and gathering rights.
    A calendar label changes opportunities; it does not supply work permission
    or forbid an otherwise compatible material outside its usual season.
    Proposed weather window: a rain-loosened clay seam stays collectible
    during the shower and briefly afterward. The collected packet remains
    usable later. Some optional materials can have genuinely weather-exclusive
    wild collection windows. [Workable-seam design](WEATHER-AND-SEASONAL-TOOL-USES.md#weather-exposes-a-workable-seam)
    The source or its surroundings show the change during ordinary
    exploration. Compare the same approach before and during the opportunity,
    then after the window closes or the stock is taken. Examine explains
    the visible cue. [Visual acceptance](WEATHER-AND-SEASONAL-TOOL-USES.md#show-the-change-in-the-world)

33. **Allocate the source once.** Alternative fibre, seed and produce uses share
    the source's declared finite budget. Seasonal transitions cannot reset
    harvested sources or grant both an entire ordinary harvest and an unaccounted
    bonus harvest.
    The exact Morrowfast stand now supplies early cord or a later seed-head
    bundle. Editor play made a bandage from the cord and confirmed the spent
    stand stayed absent in the later phase. In the uncut comparison the same
    stand supplied the existing seed frame. This is one bounded seasonal site.
    [Evidence](Verification/MachineSystems/SeasonalKnotflaxStems20261125/README.md)
    A carried hand sieve now cleans the same gathered bundle away from
    a fixed frame. It preserves the one-seed output and discards chaff.
    Actual rainy-phase play used that seed in the ordinary prepared bed
    and watered the resulting crop. Fair dry frame work remains a
    useful option for retaining chaff.
    [Evidence](Verification/MachineSystems/PortableKnotflaxSieve20261126/README.md)

34. **Make favorable conditions improve a supported process.** A useful weather
    bonus can reduce paid work or retain a declared otherwise lost fraction.
    Specify the accounting before preview/payment. Sunshine is not kiln heat;
    rain is not automatic purification or free output.
    At Sella’s shelter one saved shower portion can replace one carried water
    unit in the existing crop moisture process. Actual normal travel and
    tending combined the channel with spell water, then harvested two pads
    and one seed. Fair weather preserved the baseline and the other ripe
    plant remained available. [Evidence](Verification/MachineSystems/SoddenRainGuide20261125/README.md)
    Fair air at a newly generated North Works shelf removes up to 25
    points from one packed item's actual moisture. The quoted change
    enabled a damp striker to light an ordinary torch using one strike.
    [Evidence](Verification/MachineSystems/NorthFairWeatherDrying20261126/README.md)

35. **Qualify comfortably ignoring the opportunity.** Keep ordinary sources,
    bought supplies, hand methods and NPC services practical. No exposure chores,
    seasonal progression keys or baseline damp-weather penalties are required.
    Preserve lasting improvements when the favorable period ends.
    In actual fresh v26 seed 64, a live shower offer could be left alone.
    The neighboring ripe crop gave two pads and one seed at full health
    with the dry bed, shower portion and unrepaired bench preserved on
    fresh Continue. The Quillhold loan service also worked before its
    supply project. A separate Sill detour changed wildlife and was fatal.
    [Evidence](Verification/MachineSystems/OptionalWorkOrdinaryRoutes20261125/README.md)
    North Works air drying is optional and its existing approach remains
    contested. Native checks retain ordinary hearth drying and shelf
    storage. An older North Works save kept both of its ordinary shelves.
    [Evidence](Verification/MachineSystems/NorthFairWeatherDrying20261126/README.md)

    At Height, a set-down awning gave one real wayfaring merchant a
    closer shaded place to wait and trade. The same standing shade covered
    the player and the merchant. Carrying the packed kit still leaves the
    merchant's usual stop available.
    [Evidence](Verification/MachineSystems/WayfarerMiddayShade20261128/README.md)

## Priority 8: explain choices and prove the combined experience

One matched cave playtest connected the portable sounding rod's
survey and sound risk. The action and guide identify survey reach
and separately explain that the strike can draw sound hunters.
Quiet waiting left a natural Pale Stalker wandering. Sounding
from the same saved position drew it into pursuit and left a coarse
terrain entry that survived Continue. [Matched playtest](Verification/MachineSystems/SoundingRodHearing20261127/README.md)

At Brine Camp the same hand bellows gave a free reason beside a
thick cloud and moved a separate thin cloud from nearby burning
mire. The player can read the exact local refusal in either menu.
The subsequent Continue preserved the displaced gas's identity,
strength and creator. [Bellows evidence](Verification/MachineSystems/BellowsMarshGas20261127/README.md)

36. **Use one truthful preview across entry points.** Explain accepted result,
    selected stock, output, loss, cost and exact blocker in player language.
    Material, tool, shop and receiver readers must agree. Reading and cancellation
    remain free and cannot replace a still-valid selection or reserve goods.
    The finite-source Focus hint now uses the same configured label as the
    world action menu. Editor play confirmed the pallet label, free opening
    and free cancellation. [Evidence](Verification/MachineSystems/TimberOpening20261125/README.md)
    The repair action and structured Examine fact also share the actual
    material bill. The Peat Works trial read the matching clay requirement
    before repairing, and native controls checked intact and exact-only bills.
    [Evidence](Verification/MachineSystems/FieldRigCompatibleClay20261125/README.md)
    The equipment reader now shows the signed accuracy or armor loss
    consistently. Actual Sill play used the same saved broken dagger
    before and after the correction and kept the same condition and turn.
    [Evidence](Verification/MachineSystems/BrokenPenaltyReadout20261126/README.md)
    The hot-fire action shows moisture before and after drying one item.
    An ordinary Cinderhold playtest wetted the bought torch with an earned
    ability. Two waits left it too wet to light. Two drying actions brought
    it within the ordinary lighting limit. Fresh Continue kept its flame.
    [Evidence](Verification/MachineSystems/CinderholdTorchDrying20261127/README.md)

37. **Let discovery suggest connections.** A found tool names a few supported
    uses; a stock description explains its useful fractions; a recipient explains
    why it accepts them. Show actual nearby work and observed shipment labels
    without exposing sealed contents or unexplored live positions.
    Two eligible packets now explain their declared fractions and loss in
    Examine. The sieve points to four supported uses. Actual play used the
    grit and sand in the world and preserved those effects through reload.
    Broader ordinary discovery remains open.
    [Evidence](Verification/MachineSystems/ScreeningReader20261125/README.md)
    Lining-clay recipients show the full mixed-grade bill in a wrapped
    action hint and the existing details reader. The working well accepted
    one locally staged measure and one bought measure in actual play.
    Older authored discovery copy still names the original fire-clay source.
    [Evidence](Verification/MachineSystems/RepairBillReaders20261125/README.md)
    A fresh Gleaners’ notice uses the well and pan’s shared bills while
    keeping the cellar and free oven directions. The earlier save’s well
    now shows the live grade options without replacing its stored text.
    [Evidence](Verification/MachineSystems/GleanersDiscovery20261125/README.md)
    A normal ore cache’s loot reader explained the packet’s useful fractions
    before pickup. The screen action and the new natural cave mark described
    the exact costs.
    [Evidence](Verification/MachineSystems/OrdinaryQuarryLoop20261125/README.md)
    The purchased sounding rod now uses the same natural ground check
    as trail marking on dry, bare floor. Actual play compared the refusal
    with the available 12-pace action at the same native sandstone cell,
    then made a saved ordinary notebook entry.
    [Evidence](Verification/MachineSystems/SoundingRodBareFloor20261126/README.md)

38. **Record causal diagnostics.** Trace exact source units, selected method,
    committed result, receiving owner and benefit qualification. Distinguish
    quoted, paid, paused and completed work. Diagnostics help establish
    equivalence; they do not become hidden reward or capability flags.
    One actual wayside order connected agreed cost, exact box, paid carrier,
    receiving shelf and the delivered clay in Orven’s stock. Native controls
    verified rollback and stocking retry. Broader process tracing remains
    on the same shared diagnostic boundary.
    [Evidence](Verification/MachineSystems/PorterCausalTrace20261125/README.md)

39. **Validate transactions, saves and generation together.** Cover aliases,
    partial stacks, competing claims, callback veto, changed grades, independent
    injury, full receivers and exactly-once settlement. Test mid-phase saves,
    fresh Continue, old sites, retained lots, finite budgets and omitted layouts.
    Kitchen commission coverage now includes a changed cook or pickup board,
    independent injury and death, replaced item parts, duplicate pack
    membership and a working save with three exact escrow entries. A controlled
    actual-game interruption preserved the payment and ingredients through
    fresh Continue, then resumed to one meal on recovery.
    [Evidence](Verification/MachineSystems/KitchenStaffAvailability20261125/README.md)
    In the current seed 2 Sumphold layout, the exact sealed oil sack
    survived a mid-route Continue. Intact delivery spent it once, paid
    base and preservation rewards, and the same merchant displayed all
    three ward oil portions after a separate fresh Continue.
    [Evidence](Verification/MachineSystems/SumpholdOilRecovery20261126/README.md)
    The same player then used the exact silver sand reward at Sill.
    The elder's manual stayed carried, the sand was used once and the
    original MainWell kept its stable filtration repair after reload.
    Native before and after water draws both worked.
    [Evidence](Verification/MachineSystems/SillEarnedSandFiltration20261126/README.md)

40. **Compare complete runs in actual play.** Use ordinary acquisition and normal
    carrying limits, not only supplied fixtures. Measure whether choices differ,
    equivalent results earn equal service and ignored bonuses remain comfortable.
    Preserve useful screenshots and independent review; tests alone do not prove
    discovery, pacing or replayability.
    Two fresh version 31 Gantry runs reached the same request result.
    Seed 64 followed the merchant's note to the marked field. Seed 2
    brought public Gleaners' grain without visiting that field. Both merchants
    stocked the exact sheaves and paid six drams and one tonic. Their
    different clocks and HP outcomes reflect both the route and the seed.
    The paired play remains guided.
    [Evidence](Verification/MachineSystems/GantrySupplyComparison20261126/README.md)

    A fresh seed 2 Tine comparison split one 50-dram start after reading
    the weir and talking to its elder. One branch paid the Concord.
    The hand branch bought local stock and earned timber and an oak
    haft at Peat Works. Both restored the working weir, unlocked the
    paid perch shelf and bought and retained one fish on Continue.
    The hand route took longer, kept useful gear and paid one dram
    less for fish. This covers a second guided ordinary comparison
    for #20, #37 and #40.
    [Evidence](Verification/MachineSystems/TineOrdinaryWeir20261126/README.md)

    The paid alternative now takes its promised game day. A fresh seed 2
    booking survived Continue and an early return. One ordinary wait at
    the deadline changed the same physical weir, and the next eligible
    arrival stocked its two existing merchants. The traveler collected the
    one-time report, bought one perch and retained it across Continue.
    This adds one observable time-and-cost consequence to #20, #37 and
    #40. Hand repair still gives an immediate result before booking.
    [Current paid evidence](Verification/MachineSystems/TineWeirContractDay20261127/README.md)

    The lasting hand repair also accepts two sound rough field hafts
    or a mixed pair of oak and rough. Chop ordinary salvage, shape the
    stakes in the pack and keep two separate lengths for the bracing.
    The hand mend still needs a carried hatchet. Both hand bills earn
    the same working weir and four fish at each eligible merchant on
    arrival. This connects ordinary salvage and pack work to #20, #37
    and #40 without adding a new repair command or a second stock grant.
    [Rough-stake Mac playtest](Verification/MachineSystems/TineFieldStakes20261130/README.md)

    The earlier ordinary Gleaners' sign route now continues to a mature
    drawgourd and a second usable water vessel. From the same dry crop,
    one carried water or Conjure Rain reached the same harvest. The
    learned spell kept one extra drink. Actual transfers into each new
    shell survived Continue and the player kept the returned seed.
    [Evidence](Verification/MachineSystems/DrawgourdWateringComparison20261126/README.md)

    An actual fresh v26 seed 2 route earned the sieve and screened nearby clay.
    A retained v18 seed 64 route bought the actual delivered clay. Both paths
    repaired the same service and then paid, collected and ate the same kind
    of meal with identical timing and recipe. Broader regions, current-version
    comparisons and player-led discovery remain to be verified.
    [Evidence](Verification/MachineSystems/KitchenOrdinaryContrast20261125/README.md)
    A newer ordinary v31 pair realized both opposite Wayside allocations.
    Seed 64 bought the exact delivered clay while keeping the opening lot
    intact. Seed 2 used Peat Works timber and cord plus a purchased spike
    for its own sieve, then sorted the same saved local packet on return.
    Both restored Orven's pan and took the same paid meal after a
    120-tick commission. The sieve outlasted the job and left one grit.
    Both meals survived Continue and were eaten once. This adds a current
    two-seed guided comparison. Wider region and discovery coverage remain.
    [Evidence](Verification/MachineSystems/WaysideCurrentMealComparison20261126/README.md)
    A same-save Sodden pair compared two free portable applications with
    one prepared application, using the same earned pad and cord and
    comparable temporary effects. Both results survived fresh Continue.
    [Evidence](Verification/MachineSystems/SoddenTreatmentChoices20261125/README.md)
    Two guided current-version forks from the same starting sign used
    Quillhold’s Ink loan and the independent ripe Sodden plot before any
    project work. The loan taught a rite that cleared Wet after using one
    drink of locally drawn water. The other fork skipped a live seasonal
    offer. Both retained their exact results after fresh Continue. The
    injured detour remains separate from the two full-health routes.
    [Evidence](Verification/MachineSystems/OptionalWorkOrdinaryRoutes20261125/README.md)
    One ordinary starting-purse fork bought and deployed the local kit,
    caught a single fish, then recovered the hardware and ate the fish
    after wildlife damage. The same trap, sold-out allocation and
    finite pond count matched on fresh Continue.
    [Evidence](Verification/MachineSystems/MorrowfastMendedTrap20261125/README.md)
    A guided ordinary hand-pump acquisition connected exact public tray
    stock, the Cinderhold merchant, the starting dagger and the real forge.
    Fresh Continue kept the pump and remaining purse.
    [Evidence](Verification/MachineSystems/OrdinaryHandPumpAcquisition20261125/README.md)
    The v27 Peat Works north entry gave a 23-step dry detour and two
    17-action clearing paths to the same work rig. One used a bought
    flask and one a supplied pump. Both kept the exact liquid in a
    carried vessel or the chosen outlet through fresh Continue.
    [Evidence](Verification/MachineSystems/PeatWorksMireShortcuts20261125/README.md)
    A continuation from that same world earned its own pump with cellar
    clay, a real barter and two hand-cut bindings. It used 17 local actions
    to reach the original rig. Fresh Continue kept 12 units at the pump
    outlet, 12 in the other pool and the earned pump and empty flask.
    The longer acquisition and return used real healing supplies.
    [Evidence](Verification/MachineSystems/PeatWorksEarnedPump20261126/README.md)
    An ordinary condenser cost one gathered clay, one purchased spike and
    a bought flask. The player used both tools to catch one water from an
    existing Sodden vent. The route measured actual local injury and saved
    finite remaining stock. [Evidence](Verification/MachineSystems/OrdinaryCondenser20261125/README.md)
    The same flask now accepts a second measure from the same steam catch
    budget. Actual play spent one of the two measures on a dry sumpsieve
    and saved the actual crop moisture and flask remainder. Ordinary
    empty-flask catch, scrape and tray options still use their existing
    rules. [Evidence](Verification/MachineSystems/CaveFeltAndSteamTopUp20261126/README.md)
    The player can now bring a found waterskin or harvested drawgourd
    shell to the same vent. Each condenser catch spends one shared
    measure. The vapor's wet coating no longer offers an uncapped fill.
    The ordinary route used one catch on a planted drawgourd and
    kept the second vessel's drink through fresh Continue.
    [Evidence](Verification/MachineSystems/CondenserWaterVessels20261126/README.md)
    A spent vent now names the shared supply and its game-day renewal.
    Selecting the unavailable choice and reloading kept the same vessels,
    stock and turn. This gives #36–37 another observed reason for a
    missing opportunity under ordinary play.
    [Spent supply playtest](Verification/MachineSystems/VentAndCord20261126/README.md)
    A version 29 Causeway surface vent and its local cave stain made an
    optional cue visible on a crossing that kept its six-step stair
    approach. The two existing portable tools compete for the same
    surface stock. The contrast across additional ordinary layouts and
    any distinct cave processing reward remain open.
    [Evidence](Verification/MachineSystems/CausewaySteamSeam20261125/README.md)
    Examine and carried storage now expose exact repair inputs and let
    the player sort materials into labeled portable vessels with the same
    combined weight. These support maintenance and freight opportunities
    through their ordinary shared actions.
    [Evidence](Verification/MachineSystems/RepairAndCarriedStorage20261126/README.md)
    The pack can reveal its vessels' exact contents inline and label both
    carried supplies and stored goods. The native trial moved a marked
    tonic stack into a satchel without changing the pack's total weight.
    [Evidence](Verification/MachineSystems/InlineInventoryLabels20261126/README.md)
    A guided version 26 underground route found a packet, carried it,
    screened it and used both fractions in separate saved branches.
    The player used one sand for a cave exit mark and one salt to
    enhance the original dagger at Cinderhold. This is one actual cache
    draw. General exploration and current cross-seed coverage stay open.
    [Evidence](Verification/MachineSystems/OrdinaryQuarryLoop20261125/README.md)
    The exact enhanced dagger later landed its four-point bonus on a
    natural Charred Husk below Spivenor. The corrected log reports the
    actual extra damage and saved target health. This adds one guided
    ordinary use of the screened pale-salt against a compatible target.
    [Evidence](Verification/MachineSystems/QuarryPaleSaltFieldUse20261126/README.md)

## Additional requirement: overdue shipments have social consequences

41. **Agree and save an expected arrival date.** A recipient knows when the
    package is due, using the same game clock and an explicit grace period.
    Reconcile this with local unloaded-service pause before enabling deadlines;
    time passage cannot fabricate offscreen travel, injury or discoveries.

42. **Let a missed delivery open one saved inquiry.** Record the actual order,
    recipient, known route/reports and noticed lateness. A missed date alone
    does not reveal death, theft or a culprit, and reload cannot dispatch twice.

43. **Use actual people and resources for searching.** A capable recipient may
    search personally; a wealthy/staffed recipient may send available real
    followers or employees with finite expenses/provisions. Ordinary movement,
    threat/retreat behavior, bounded search effort and essential service
    availability still apply. No spawned replacement army.

44. **Make searches meet the player through the world.** Searchers follow known
    leads, inspect the route and learn from supported observations. The player
    who killed a porter can encounter those actual people. Recognized cargo,
    a body or a witness can matter; proximity and global hidden flags do not
    automatically prove guilt. Accusation/justice systems remain separate work.

45. **Close or revise cases through real news and events.** A living delayed
    porter, committed late delivery, recovered goods or recipient death changes
    the case once. Searchers receive reports through supported communication,
    not omniscience. Preserve assigned actors, evidence and budget on save/load.
    Timeliness terms never secretly change the physical benefit of equivalent
    completed work or turn every missing shipment into a compulsory player quest.

    A wayside search can now record seeing the exact live porter and publish
    that news only after the searcher returns or the paid hand reports in person.
    The notice remains open and the reserved cargo remains in transit. Corpses
    still require a separately supported sighting.
    [Evidence](Verification/MachineSystems/WaysideLivingPorter20261126/README.md)

    A player in Wayside can also note the exact visible body and report
    its location to the available cook in person. He investigates inside
    his existing outbound budget. Player testimony, firsthand recognition
    and physical receipt have separate saved consequences. The original
    box remains recoverable. Paused pacing progress survives Continue.
    [Evidence](Verification/MachineSystems/WaysidePlayerWitness20261126/README.md)

    The same testimony actions now accept the exact living porter.
    In the retained delay fixture, the player noted the place and went
    to Orven with the report. He actually turned back to check it and
    resumed the route inside his original search budget. Two Continues
    preserved the note and the report separately. The carrier still
    held the parcel.
    [Evidence](Verification/MachineSystems/WaysideLivingPlayerWitness20261126/README.md)

## Raised banks and shelves

The mire above a dark peat bank can read as a shallow raised pool in
the flat view. Preserve the clear top rim and visible bank face in a
small terrain trial. A wetland shelf could hold a shallow rain basin,
with a clearly visible approach around one end. Limestone shelves and
salt pans could use the same composition with local materials.

Start with a single ordinary wetland bank. Align the visible face
with its actual collision edge and give the accessible opening a
consistent shape. Look and Examine should identify the same bank and
pool that the player sees. Compare both approaches in motion and
check the edge in rain and fair weather. Add runoff or a real change
in height only where a supported interaction needs it.

Cutbank Crossing is the first candidate. Its west bank has a solid
face at (26,10), an opening at (26,12), and a dry duckboard route
around the mire. Walk both routes in the existing layout and check
the appearance and reader at the face and opening. The west shore
also gives ordinary flask access to the finite mire pool. If the
existing paths already read clearly, reuse the layout as a reference.

Ordinary Cutbank play confirmed the solid face, passable mire opening
and both dry detours. The solid banks cast visible shadows and form
readable edges around the mire on the flat map. The north boards
cross watched ground. The south bank gives a free dry detour. The
existing west notice described both paths without the watched stretch.
The revised notice and post now describe the north claim and the free
south route on the same physical signs, including visited worlds.
Use the longer horizontal peat faces as a separate visual reference
for the raised-pool silhouette.
[Cutbank routes and screenshots](Verification/MachineSystems/CutbankRaisedBanks20261127/README.md) ·
[Updated route readers](Verification/MachineSystems/CutbankRouteReaders20261127/README.md)

In Stump Cascade Gorge, a visible stocked spray pool backs the layered
face of the existing solid wall. Look and Examine retain the real stone
owner. A separate ordinary approach filled an earned flask from dry
shore and kept the exact finite draw through Continue. The raised look
and physical route stay distinctions the player can test in the world.
[Matched ledge and water access](Verification/MachineSystems/StumpSprayLedge20261127/README.md)

## Second pass across the 45 requirements

The November 28 direction resumes the second pass after the menu polish.
Revisit the systems and their content in connected slices. Keep any
remaining first-pass evidence gaps explicit. Check the actual player experience using
contrasting routes, builds and regions. Record the concrete evidence behind
each finding and implement the most valuable improvements in connected slices.

### Work suited to each environment

**Reclaimed leather supports an existing field repair.** A sound strip
cut from the overturned cart can patch torn leather equipment. The
same strip can be trimmed into a finished binding and used for the
same result. Both use the existing worn-gear repair contract after
unequipping. The field patch saves one preparation action. This
connects #2, #4, #8 and #11–14 to the same persistent armor benefit.
[Matched repair playtest](Verification/MachineSystems/LeatherPatch20261130/README.md)

| Environment | A local use for the shared systems |
| --- | --- |
| **Spread riverbanks and farms** | Sill’s exposed gravel can give filtration sand and footing grit. A second use for the same grades would be a farm approach where the traveler can carry small loads by the dry path, scatter grit over a short slick, or arrange one heavier delivery once the same footing is safe. |
| **Sodden peat and raised settlements** | At Peat Works a flask or pump can clear a mire-covered shortcut and a dry detour stays open. The player recovered the exact pumped mire in a flask and made clay and torch oil. A raised loading point could make a nearby delivery worthwhile while the lower approach is wet. |
| **Beating salt and exposed routes** | A dry brine rim gives one useful flake independently of a nearby pool. A walker can skim loose crust from a natural pool or take brine to a still for two water or one water and crust. An awning that already gives a wayfarer shade could also shelter a dry place to sort and pack. A shaded route and smaller hand-carried batches remain practical. |
| **Grovelands and tended growth** | A visibly ripe grove gives a finite choice. Carry fruit to a public still, bring a portable preparation route where it is permitted, or buy the finished preparation. Local harvesting permissions and the existing mending-tonic consequence make resupply feel different from taking rock or scrap. |
| **Stump pools, spray and exposed shelves** | A visible shoreline ring points to food. Clearing a slick with prismreed pith, steadying a selected step with grit, or bracing at a real handhold can make a closer work spot practical. A dry detour and ordinary purchased food can serve the same trip. |
| **Overwrit’s pilgrimage rim** | On an admitted ordinary approach outside the bleeds, record a walked junction with a personal sand mark beside a present-day landmark. A changed approach can invalidate an old route. Return accounts can describe the actual opening, blockage or draft one person observed. |
| **Cold and flooded passages** | A visible frost deposit can produce rime for worn protection. Near a frozen threshold, use actual warmth to reopen the wet route or keep a dry detour. Shallow flooding can take several flask trips or one pump batch, with an explicit outlet. |
| **Lampwell, Olderdeep and mining works** | Finite Glow-Quartz and existing portable lamps can light different stretches of one route. A safe receiving point makes a heavy load practical. In ordinary unprotected caves, a noisy portable sounding can suggest a rough direction. Walking the route earns the detail for a personal return note. In an ore workshop, screen loose sweepings or buy the grade a real repair or forge job accepts. |
| **Road hubs, shores and archives** | Gantry and Tally give freight a customer with a shelf, schedule and expected arrival. Tine can use the same access rules for shore work. Quillhold shows how delivered supplies can alter an existing shared workroom. The service follows the actual route, stock or working fixture. |

Use visible and finite opportunities at these sites. Local supplies and
tools should create a reason to stop, and equivalent work should always
reach the same supported physical outcome. Keep ordinary travel and
services available. The Overwrit route report concerns witnessed terrain.
It conveys no conclusion about the cause of a change.

Local differences also change who does the work and what persists.
The same parcel can be carried or sent with a porter to a dry receiving
place, where its actual contents determine what a vendor or workshop
can offer. A route can be useful because someone walked a safe detour,
gritted a slick step, lowered the water, or prepared a dry landing.
Weather can expose bonus work and shift which route or tool pays off.
One finite parcel and its custody still matter when a recipient checks
an overdue delivery or follows a witness’s lead. Show routes, goods and
behavior changing where the player can see them.

Across the 45, the suitability and repair rules (#1–10) give a Sill
well and a Sodden rig their own real material needs. Work methods and
installed benefits (#11–20) let a traveler use a portable kit or a town
workshop, and justify useful receiving shelves and dry bays. Freight
and overdue inquiries (#21–25 and #41–45) fit settlements with an actual
sender, recipient and local route. Site and seasonal variation (#26–35)
can choose between dry salt at a Beating rim, ripe growth in the
Grovelands, or a newly accessible Sodden landing. Previews and play
checks (#36–40) show and verify the real quantities, conditions and
effects in each environment.

- **Depth benchmark.** Use the Wayside porter playtest as a reference.
  The player reported a witnessed location, Orven checked the spot, and the
  search resumed with the effort already spent still counted. The actual
  parcel and handover remained separate. Look for comparable follow-through
  wherever it fits each requirement. Ask what a player can notice and do,
  what the world demonstrably changes in response, and how that response
  handles delay, interruption, revised information or reload. Check that
  the consequence matters in an ordinary playthrough.
  [Wayside playtest](Verification/MachineSystems/WaysideLivingPlayerWitness20261126/README.md)
- **Content and variety.** Look for useful materials, tools, recipes, regional
  work, customers and lasting projects that give existing mechanics a longer
  life. Check whether each opportunity teaches itself through the world and
  whether different playthroughs support meaningfully different decisions.
- **Quality in play.** Revisit discovery, action previews, controls, pacing,
  consequences, interruption and recovery. Check that the alternatives remain
  practical and that skipping optional work leaves exploration comfortable.
- **Expandability and modularity.** Trace new content through shared Parts,
  capabilities, events, receipts, saves and readers. Identify where adding a
  material, tool, NPC job, region or station requires unnecessary special
  cases. Improve extension points where a concrete second use proves value.
- **Verification and delivery.** Keep what works, rank findings by player
  impact and cost, and verify changes through the same native, actual-play,
  reload and independent review gates. Continue the improvement work through
  the scheduled task after recording the initial 45-item audit.

## Smallest useful slice and contrasting runs

G2's bounded qualification is complete. Next implement one receiver requirement
for suitable repair clay, retaining today's exact
FireClay route and adding one separately authored, genuinely suitable commodity
only after its material state and acquisition are supported. Prove both with the
same matcher and functional repair result, plus incompatible controls. Reuse the
requirement at a second receiver so this is not a special-case substitution.

Make carrying a small batch and one portable preparation useful choices, with
actual remaining fractions. This establishes the outcome/material foundation.
Next qualify P1 paid delivery and P2 selected NPC shipment through that receiver.
Only then add one optional storage/access investment and two admitted seeded
arrangements. Seasonal material work follows with its own complete contract.
These are priorities, not permission to call the entire statement implemented
after the first slice.

In the workshop-oriented run, a lawful nearby source, reusable receiver and
repeated chosen work make paid packages or existing eligible hauling worthwhile.
An optional improvement earns measured storage or travel value. In the portable
run, scattered lighter stock and different accessible work favor small carried
batches, supported source-side preparation and a different lasting investment.
Both runs retain comfortable shops and exploration. Compare one common repair
result directly: suitability and resulting service must agree despite differing
sources and methods. The other projects may legitimately differ.

Later scope includes cross-zone freight, NPC sled/heavy-beam adapters,
multi-trip scheduling, live/hazardous cargo, adjustable meshes, nested mixed
fractions, automatic production and dynamic markets. None is a prerequisite for
the bounded experience above, and none inherits acceptance from it.

## Source map for implementation

### First compatibility trial

The clay-lined well and Orven's batch pan share a two-unit payment. Each can
accept one grade of prepared lining clay alongside ordinary fire clay. Each
unit contributes one measure. The two recipes opt in explicitly. Exact fire
clay remains valid, including old saves and the marked clay from Gleaners'
cellar. The field work rig and hand pump still require their own exact bills.

Prepared lining clay is a separately authored plain commodity. A finite
opening reserve of two measures at a fresh wayside cook gives it a paid
acquisition route. Opening stock already has an allocation fence, so the lot
can sell out without reappearing through regular restock. The resident's food
range remains available. The preparation and clay-working context follow the
surface functional pottery in [Material Culture](../Lore/History/08_MaterialCulture.md).

The structural recipe reads the prepared grade from the actual carried
item and check its canonical payload. Raw clods, spoil, mire, grit and attached
private state cannot fill the bill. The payment stays in the native repair
transaction, with exact owners, quantity and existing clay provenance. The
existing repair readers describe the accepted materials without listing
a specific stack from the pack. Validate the selected stock before paying
and verify its commitment after the action's callbacks. Inventory stacking
and save/load must preserve or reject changes to the grade.

Actual play used prepared clay from a finite shop allocation on both fixtures.
The well provided the same ordinary drink action previously earned with Fire
Clay from screening. The patched pan displayed the normal commission instructions.
Mixed payments, invalid stock and interrupted payments have targeted native
tests. Purchase and the two separate repairs have fresh Continue evidence.
The planned porter receiver still needs lawful storage and a shared admission
check. [Evidence](Verification/MachineSystems/CompatibleRepairMaterial20261124/README.md)

- Exact material/tool requirements: [structural repair](../Assets/Scripts/Gameplay/Repairs/RepairablePart.cs)
  and [place-site checks](../Assets/Scripts/Gameplay/Settlements/PlaceSiteRepairs.cs).
- Existing capability and payment boundaries: [cutting](../Assets/Scripts/Gameplay/Preparation/CuttingToolPart.cs),
  [work receipt](../Assets/Scripts/Gameplay/Preparation/MaterialWorkReceipt.cs),
  [planner](../Assets/Scripts/Gameplay/Preparation/MaterialProcessPlan.cs),
  [processing](../Assets/Scripts/Gameplay/Preparation/MaterialProcessService.cs),
  [own-box stock](../Assets/Scripts/Gameplay/Preparation/CampBoxWork.cs).
- Bounded material precedents: [size manifest](../Assets/Scripts/Gameplay/Preparation/SiftableStockPart.cs),
  [grit consumer](../Assets/Scripts/Gameplay/Items/GritMaterialPart.cs),
  [G1/G2 evidence and limits](MACHINE-GENERAL-SIFTING-CONTENT.md).
- Saved benefits and optional weather: [merchant service](../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs),
  [Cinderhold acceptance](MACHINE-CINDERHOLD-PROJECT-SUPPLY.md),
  [rain collection](../Assets/Scripts/Gameplay/Items/RainCollectionParts.cs),
  [seasonal dependencies](WEATHER-AND-SEASONAL-TOOL-USES.md).
- Proposed delivery, custody, routing and comparative acceptance remain governed
  by [Local porters and visible shipments](WORLD-LOCAL-PORTERS-AND-SHIPMENTS.md).
