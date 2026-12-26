# Systemic depth: changes from the whole-game investigation

Status: implemented on `claude/systemic-depth`, checked headlessly, **not played in Unity**.
The findings behind these changes are in [WHOLE-GAME-ASSESSMENT.md](WHOLE-GAME-ASSESSMENT.md).

Every change had to pass one test: does it let a player form a correct theory, or
use one somewhere new? Nothing here adds a system, a currency, a tutorial or a
forced event. Text describes properties and results. It never names a solution.

| § | What a player could not rely on before | What happens now | Main code |
|---|---|---|---|
| S1 | Kindle, Arc Bolt and a missed or killing Ice Lance ignored the ground they hit | Each bolt acts on the tile where it lands, on a hit, kill, miss or wall | `ProjectileSpellSkillBase.OnLanded` |
| S2 | A dropped steel sword did not carry charge between puddles, though metal conducts elsewhere | Things tagged Metal or Conductor carry it | `TilePropagationSystem` |
| S3 | A burning creature stood in oil without lighting it | It lights ground fuel at the end of its turn; bare ground and puddles are left alone | `BurningEffect.LightGroundFuel` |
| S4 | Kindle on a living target silently failed to ignite | The log says it is too wet, or not hot enough yet | `Pyromancy_Kindle.ReportUnlit` |
| S5 | Nothing recorded what the player had worked out about the world | The first time a ground reaction happens in sight, it is put into words once and kept in the journal | `WorldLessons`, `Reactions.json` |
| S6 | Discovered brewing rules were lost on save and load | They are saved, and listed in the journal | `BrewKnowledgePart.DiscoveredRulesRaw` |
| S7 | Examine did not say whether an object burns or conducts | One "Behaviour" fact, read from the rules the simulation uses | `MaterialBehaviour` |
| S8 | A creature finished by acid had no killer, so no credit or blame followed | The person who applied it is remembered | `AcidicEffect.DamageSource` |
| S9 | A flooded bed was described as dry or unprepared; an awning did not stop rain on crops | The bed says it is flooded; built cover stops rain, leaves do not | `CultivatedSoilPart.IsFlooded`, `ShadePart.CanopyFromAbove` |
| S10 | Rime Grip froze empty water but not empty brine or bog mire, which freeze under every other cold | It freezes whatever cold freezes | `TileReactionSystem.HasCoatingFamily` |
| S11 | Rites reported spent conditions as "dried off" and "thaws", claimed a fizzle on a hit, or refused although Wet was present | One "Spent: wet, frozen." line; honest results; the condition a rite needs is taken first | `ConsumingRiteSkillBase`, `ResonanceSystem` |
| S12 | A porter used the player's grit on an ordinary route, but stood still on a recorded one | The same grit opens a recorded walk | `LocalPorterLedgerPart`, `BookedFreightWalk` |
| S13 | Sill's keeper asked for meat so "we can leave [the rabbit] be", then never said whether it was | The receipt says the third rabbit stays, only when that is true. A full shelf at dusk says so too | `MarketRequestPart.ShelfSparesTheRabbit` |
| S14 | Soaking a creature was only in the pack, among as many as 24 rows | The creature's own menu offers it as a separate row that says when it provokes | `EmergencyDousingActions` |
| S15 | Wet text mentioned shocks but not that cold also bites deeper | "Stronger shocks and deeper freezing." | `EffectDescriber` |
| S16 | Holding a flame beside a wet barrel, the "set ablaze" row was simply absent | The row stays, greyed out, with the reason: too wet, too cold, burned out, or needs more heat | `MaterialFieldActions.KindleRefusal`, `FireStarting.AddRefusal` |
| S17 | Conflagration and Ember Vein crossed spilled oil without lighting it | They heat the ground they cross, as Flame Jet does | `ZoneTileStateSystem.ApplyFireToTiles` |
| S18 | If Sill's curer or oil strainer died, the keeper talked on as if nothing had happened | "We lost the curer." The keeper still buys dried meat, so the gap is also an opening | `MarketRequestPart.CurerLost`, `MerchantStockService.ShopReply` |
| S19 | Thunderclap promised a charge to "every conductor in the blast" but skipped standing water | Water and metal ground in the blast carry it on, as with Arc Bolt and Ground Surge | `ZoneTileStateSystem.AddCharge` |
| S20 | A bush burned while the crop beside it ignored fire | Flame dries a watered bed, then burns a dry crop. Standing water or ice shields it. Burning Nella's tied row in her sight costs the same rights as cutting it | `CropFire`, `ZoneTileStateSystem.ApplyFireToTile` |
| S21 | An empty waterskin at a dry crop, or a seed beside a flooded bed, showed no row and no reason | One greyed row says the vessel is empty or holds something else, or that the bed is flooded | `CropWateringService.AddActions`, `SeedPart.AddFloodedRefusal` |
| S22 | A bystander who saw a death read "Witnessed - 17 turns left" | "Shaken - witnessed a death: marsh viper. 17 turns left." The newest death replaces an older one | `WitnessedEffect.Saw`, `EffectDescriber` |
| S23 | Lamp oil brewed into **water**: a thrown oil flask soaked its target, made it harder to light and left a water film, and oil in a fire bomb weakened it | A viscous mix with something combustible in it makes oil: the coat an oil pool leaves, an oil film where it breaks, fire biting deeper, and a fire bomb that lights its own ground | `BrewRules.json` (`brew_oil`), `TonicEffectFactory`, `ThrowPayloadResolver` |
| S24 | The mix preview read "Frozen 3" against "Frozen 1" for brews that do exactly the same | The number is shown only where it changes the result | `BrewMenuReadout.Strength` |
| S25 | Chillcress and rime flakes froze a fish blade but not wet ground | Any plainly cold reagent freezes wet ground, by the rule the fish blade already used | `MaterialFieldActions`, `FishBladeActions.Freezes` |
| S26 | A sling ball took frost and fire brews and silently ignored poison, acid and shock ones | It takes any brew that does something to whoever it lands on | `BrewItemPart.WorthLanding` |
| S27 | A dropped long sword carried a charge between puddles; a claymore, a hatchet, an iron helmet or the sword you forged did not | Plainly metal gear is metal, and a forged weapon is whatever its head is | `Objects.json`, `WeaponAssemblyPart.HeadConducts` |
| S28 | The forge offered to quench a sword in a stoneskin brew, which armours whoever the sword hits, and said a healing brew "is not a brewed mixture" | Neither is offered; the refusal says it would only help whoever the blade strikes. A venom quench is named | `BrewItemPart.WorthLanding`, `WeaponTemperingService` |
| S29 | Every forged weapon was worth 25 drams, whether its parts cost 11 or 109 | It is worth its parts, and a refit moves the worth with the part | `WeaponForgingService.ApplyComponentStats` |
| S30 | Rotlings and spore shamblers were hurt by, and fled, the gas they are made of: their immunity named the gas, the rule compared its type | Either name works, for the dose and for path finding alike | `GasImmunityPart.Covers` |
| S31 | Fire on the ground cooked raw meat and starapple but not fish, mushroom, emberwheat or hearthbulb, and it turned a whole stack into one piece | Fire cooks whatever a hearth would, and all of it | `fire_plus_raw_food.json`, `MaterialReactionResolver.SwapBlueprint` |
| S32 | Dune lurkers, canopy stranglers and riverwardens showed sleeping z's while lying in wait | They lie still. The real sleepers still snore | `Objects.json` (`SleepParticleInterval`) |
| S33 | A town with two things to say only ever said the first, and never passed on news | Each remark and each piece of news takes a turn | `PlaceConsequences.LineFor` |
| S34 | Reading the tare-book was thanked as mended scales; reading the old survey as stakes driven | Each is thanked for what was done | `Wellmeet.json`, `DrownedLedger.json` |
| S35 | Three rites spent marks to leave a creature "broken", which does nothing to a creature | They crack its armor, as the sister rites do | `Rites_SunderingWord`, `Rites_HollowCoin`, `Rites_StormAnvil` |
| S36 | The Hammer skill could mark a torch or claymore "broken": no penalty, and no repair would take it off | It breaks only gear that a break weakens and a repair mends | `Cudgel_Hammer` |
| S37 | Saying the same agreeable line again and again raised a faction's opinion without limit | A kind word wins goodwill once. Lines with a condition (a quest, an item handed over) pay as before | `ConversationManager.GoodwillKey` |
| S38 | The elder sent you to ask people who were dead or gone | The list says they are gone, and keeps the trouble | `ConcernConversation.ListNode` |
| S39 | A weapon you forged was weaker than a cheap one off a shelf | Fitting parts at a forge adds 2 damage and 2 penetration to any head, and four heads hit harder | `WeaponForgingService.Fit` |
| S40 | Old gear could only be sold | Any weapon or armour can be taken apart and always gives material back: metal at a forge, the rest with a knife | `GearDismantling` |
| S41 | A shop paid the same for the first and the fortieth | Prices follow the shelf, and people buy a flooded shelf down between visits | `ShelfPrice` |
| S42 | Tinkering was a developer-only screen paid for in bits; none of its 59 weapons and armours could be made | 59 things and 5 improvements are made from carried goods in the ordinary Crafting list | `GearMaking`, `Materials_V1.json` |
| S43 | Iron blanks and leather could not be gathered, so the metal and leather recipes had no start | Raw iron seams in the Sodden, the Stump and caves; hides from six large beasts; both worked into the existing materials | `IronSeepBuilder`, `Objects.json` |
| S44 | Every killing changed standing, even alone in a cave with nobody near | A killing changes standing only with people a witness would tell, and only if the witness saw both the victim and the killer | `KillWitness`, `GivesRepPart`, `TabooKillPart`, `Objects.json` |
| S45 | Every metal recipe took iron blanks and nothing else, and bone went into two recipes | The main material is a choice: choir-iron, tepuibone or bone make a different weapon or armour, and any finished weapon binding can replace the cord. Eight kinds of large beast also give bone | `GearSwap`, `GearPlan`, `GearMaking`, `Materials_V1.json`, `HarvestablePart`, `Objects.json` |
| S46 | Scorpions and giant spiders left only venom, and leather was the only light armour material | Their remains always give shell plates, which make lighter, nimbler armour that acid eats into | `Materials_V1.json`, `GearSwap`, `GearPlan`, `Objects.json` |
| S47 | A material mostly moved numbers by one, and worn metal meant nothing to lightning | Each material has a trait. Worn metal makes shocks worse, for anyone. Oil, brine and water run off shell. Spores find no hold on choir-iron armour. Iron can be improved twice | `MaterialTraits`, `CombatSystem`, `StatusEffectsPart`, spore gas parts, `GearMaking`, `BalancedTinkerModification`, `Materials_V1.json` |
| S48 | Tepuibone was iron with bigger numbers | It is heavy. Each worn piece takes a step off any shove, slam, hook or drag, and a stone body never moves. A heavy tepuibone weapon knocks back what it hits. Every piece slows you | `MaterialTraits`, `FirmFootingEffect`, `CombatSystem`, `SkillCombatHelpers`, `Cudgel_Slam`, `HookedEffect`, `GrapplePart`, `Materials_V1.json` |
| S49 | Bone was a weaker metal, and nothing could be put on a blade by hand | Bone is porous. Dip a bone weapon in any flask or pool, or in venom, and its next three wounds carry some. What it then does is up to the liquid | `BoneDipping`, `DippedWeaponPart`, `OnHitWeaponEffects`, `CombatUtilityActions`, `ItemExamineService`, `Objects.json`, `Materials_V1.json` |
| S50 | Three of the 72 wild enemies had a weakness, nothing said so, and 22 had no description | A hit says how its element took. The first time, you notice it, and Look, Examine and the journal remember it for that kind of creature. Bodies of one sort answer alike | `CreatureLessons`, `CombatSystem`, `StatusEffectsPart`, `LookQueryService`, `ExamineDocumentBuilder`, `WorldLessons`, `Objects.json` |
| S51 | Fire was only a weapon: every animal walked straight up to it. A light in the dark had no drawback | Animals stay two cells clear of an open flame until they are hurt or cornered, and after a while they give up and go. In the dark, a light shows whoever holds it to people up to six cells farther off | `FireShy`, `SeenByLight`, `SlinkOffGoal`, `KillGoal`, `BoredGoal`, `AIHelpers`, `StairTravel`, `CreatureLessons`, `CombatIntentReadout`, `Objects.json` |
| S52 | The plainest enemies all did the same thing: walk up and hit | Each has one habit you can see, that the game remembers, and that you can use. Bears and hounds stop for meat, scavengers run off with what you drop, snakes and spiders wait for you to come close, sentries keep to their ground, a stalker moves only when you do. Most hold until you hurt the creature | `HabitPart`, `DrawnToPart`, `BidesPart`, `KeepsPostPart`, `FlitsPart`, `BluffsPart`, `KillGoal`, `BloomGoal`, `CommittedMeleePart`, `CreatureLessons`, `CombatIntentReadout`, `Objects.json` |
| S53 | Intelligence and Willpower were sold on the skills screen and did nothing | Willpower gives every ability back sooner, and shortens confusion, sleep and a spell's calm, for enemies as well as you. Intelligence earns extra skill points and more experience from what you work out. The first time you work something out now pays experience, for everyone | `Willpower`, `Learning`, `LevelingSystem`, `AttributeAdvancement`, `SkillsPart`, `ThrowingRules`, `StatusEffectsPart`, `NoFightGoal`, `CreatureLessons`, `WorldLessons`, `BrewingService`, `SkillBrowserModel`, `Objects.json` |
| S54 | Strange liquids (memory bath, mirror mucilage, convalescence spring and others) saved lives, threw blows back and healed without a word | When one does something you can see, the log says what, and the game remembers it for you. Wearing one, or reading its flask, says what it does. The pools have descriptions | `LiquidWords`, `LiquidCoveredEffect`, `EffectDescriber`, `WorldLessons`, `InventoryDecisionDetails`, `Objects.json` |
| S55 | Food cooked by a burning bush, ice melted, metal froze brittle, and only the result changed | Seven quiet reactions between materials now teach a line the first time you see them. Food that cooks and ice that melts say so each time. So does an animal that breathes poison and takes no harm | `MaterialReactionBlueprint`, `MaterialReactionResolver`, `MaterialReactions/*.json`, `GasImmunityPart`, `CreatureLessons`, `FungalInfectionEffect` |
| S56 | 27 books showed only a title, in the pack and in the shop | Each names the power it teaches, what that does, and whether you already have it | `GrimoirePart`, `Objects.json` |
| S57 | Merchants, farmers, children, dogs, magpies and about thirty other kinds had no description, and nobody showed what they were busy with | Every creature has a description. Look and Examine say what one is doing: "After you.", "Looking for you.", "Bringing the torch back to you.", "Going to the well." | `GoalHandler.Doing`, `ActivityReadout`, `LookQueryService`, `ExaminablePart`, `ExamineDocumentBuilder`, `Objects.json` |
| S58 | Magpies hoard shiny things and only gold coins counted as shiny. An undertaker who carries the dead to a graveyard was written and never placed | Glow-quartz, glacier salt and the glass ember also catch a magpie's eye. The burial ground at Tally has its undertaker | `SecondExplorationSites`, `Objects.json` |
| S59 | Asking anyone for advice taught nothing about how the world behaves | Fourteen people and one roadside note mention something they have seen: what a flame does to beasts and to bandits, what bone drinks up, what a wet bed survives. Farmers and well keepers have a new question to ask | `FriendlyNPCs`, `Wardens`, `Shopkeepers`, `Hermits`, `Morrowfast`, `CodexDocuments` |

## Decisions worth knowing

- **S1.** COLD-TILE-BRIDGE.md §4.4 had kept a killing lance from icing the ground on
  purpose. Two of the three bolts already acted on a kill, and the skill text
  promises the ground is reached, so all three now share the rule.
- **S3.** It runs last in the turn, because the ground fire can kill its own cause. It
  asks whether anything would light before it writes heat.
- **S5.** Unseen reactions are never listed, so the page is a memory and not a hint.
  Knowledge stays with the player. A new character starts with an empty page.
- **S11.** Quiet removal applies only to the player's own visible targets. Slot counts,
  multipliers and damage are unchanged, except that a rite's required condition
  now takes the first slot.
- **S14.** WORLD-TOOL-ROWS.md had left soaking in the pack on purpose. The reason was
  that a rescue must not become an unwanted soaking. That is kept: the soaking row has its own
  name and heading, and a rescue still refuses if the fire goes out. Soaking yourself
  stays in the pack.
- **S16.** The row appears only with a lit torch or fire-moss in the pack, for the adjacent thing
  the menu is about, and only when nothing there can be lit. It names the state, never the
  remedy. Stone, creatures and things already burning get no row.
- **S22.** It names the death, not the killer: a bystander within sight of a body has not always
  seen who did it. Older saves have no name recorded and simply read "Shaken".
- **Left for the owner: reputation by witness.** Making unseen kills free would let a player murder
  a lone merchant for their stock at no cost, in every faction. The present rule is blunt but safe.
  If it changes, theft should start costing something at the same time.
- **Left for the owner: prices by shelf stock.** Buying a shelf empty and selling it back at the
  raised price is an easy exploit, and many tests fix current prices. It needs a design, not a patch.
- **S21.** Only someone carrying a vessel or a seed sees these rows, one per bed. A crop that is
  still moist, ripe, or can be watered from another vessel shows no refusal. The reason names the
  fault and leaves the remedy to the player.
- **S20.** The rule lives where flame is written to the ground, so every fire spell, burning oil
  and enemy flame shares it, and hearths and warm days cannot cook a field. I did not add burn
  parts to the 40 crop blueprints, because several art checks refuse objects with unexpected parts.
  The bed survives and can be replanted. Seed, crop and produce are lost. Frost still does
  nothing to crops: slowing growth would touch the saved growth clock.
- **S19.** A caster standing in the same pool can be shocked by it. That is the rule Arc Bolt and
  Ground Surge already follow. Rail Spike and Backlash Coil stay as they are: one grounds in a
  body, the other is written never to prime.
- **S18.** Neither worker is ever replaced, so the lines stay true. The keeper does not say who
  did it, because nothing records what they know. Sill only: other counters have no spoken stock line.
- **S17.** Conflagration spares the caster's own tile, so standing in oil is not punished by the
  spell itself, though lit oil next door can still spread to it. Both spells act on ground only
  when cast from ground level. Rendered Steam was on my list too. I took it off: steam should
  not light oil.

- **S39.** Owner's decision: forged beats cheap bought. A steel blade with an oak haft (24 drams of parts) now
  averages 11.4 damage a turn at Strength 16 against no armour. A long sword does 8.7, a mace 12.4, a greatsword 17.5.
- **S40.** Owner's decision: always give material. It asks what the item is made of, so new gear needs no recipe and gear
  in old saves works. You get about half the weight back, one to three pieces, never worth more than the item.
  Borrowed, rented, quest and no-trade gear is refused. A forged weapon keeps its own way of recovering the head.
- **S41.** Each unit is priced by its place on the shelf. Past 8 (or twice the shop's usual stock) each one is 3% cheaper,
  down to 70%. Below half the usual stock they rise to 120%. In between, where shops normally stand, nothing
  changes. Buying out a shelf and selling it back cannot pay. Not affected: weapons, armour, salt, daily specials, one-dram
  goods and counters that make their own stock. The trade screen says why in one line. Shops now also bring in goods they
  have run out of, once a day, so a bare shelf does not stay bare.
- **S42.** Owner's decision: one crafting system. Bits are gone for ordinary play. The old recipes stay in
  `Recipes_V1.json`; `Materials_V1.json` says what each costs, where it is worked and which list it sits in. A recipe
  without materials is not listed. Costs are at least the value of the product, so making and selling never profits, and
  making then taking apart never returns more than went in. Rows are in Recipes and "Craft with", not in the item popup.
  A piece can be improved once (iron twice since S47). Improved, rented, borrowed, marked or broken gear is never used up as material.
  Studying a schematic adds its pattern to the recipe list. Tools and camp goods with a forge or knife recipe can also be
  taken apart, for about half of their main material. A box must be empty.
  The Tinkering tab stays for developer characters and points everyone else to Crafting.
- **S43.** Two raw lumps make one iron blank at a forge. A hide becomes leather over a fire with timber, or three at a time
  with pale salt. Seams use their own dice, so no other generated content moves; saved zones do not gain seams.
- **S44.** Owner's decision: only a witnessed killing affects reputation. A witness is awake, has a faction, is not in the
  player's own company, and has both the victim and the killer in sight within its own sight range. A person tells their own
  people and anyone not at odds with them. An animal teaches only its own kind, so a dog tells nobody. The gain for killing
  a faction's enemy needs a witness too, so clearing monsters alone no longer raises the Villagers' regard. The log names a
  witness the player can see, says "Someone" for one they cannot, and says when nobody who might tell saw. Fights with
  declared enemies stay quiet. Theft and every other source of standing are unchanged. Killing a witness afterwards undoes nothing.
- **S45.** The table says what a material is like, not which recipe may use it, so it holds for every recipe with that main
  material. Choir-iron: about a quarter heavier, +1 damage, +1 armour, +6 against fungal enemies. Tepuibone: half as heavy
  again, +2 damage on blunt weapons, +1 damage and −1 penetration on edged ones, +2 armour and −1 dodge, carries no charge,
  nothing that takes more than five blanks. Bone: half the weight, −1 penetration, two bones for each blank, only the five small weapons,
  cut with a knife instead of forged. Bindings use the bonuses they already state, added by the forge's own rule.
  The row, its preview, its cost and the made thing all read one `GearPlan`. A swapped or specially bound piece is never
  taken as the plain input of another recipe, can still be improved, and comes apart into its own material (tepuibone into
  grit). Choir-iron ore now weighs 4, not 2, so a heavier sword does not appear from lighter ore. Bone comes from the
  remains along with the usual meat or hide, in the same single harvest (`AlsoYields` on the creature).
- **S46.** One plate from a scorpion, two from a giant spider, whether or not the venom gland is whole. Shell takes the place
  of leather one for one in armour, boots, gloves and a cap: same armour, +1 dodge, about 60% of the weight and −15 acid
  resistance for each piece, because the beasts themselves are weak to acid. A piece with a bonus of its own, such as the acid or
  kiln apron, is a special make and keeps its leather. Recipe details now show resistances, so the acid apron's +50 is
  visible before making it. Glass scorpions belong to the Concord and still leave nothing.
- **S47.** The trait is asked of the piece, not of how it was made or who wears it, so a bought helmet and a sentry's helmet
  answer like a forged one. Each metal piece takes 15 points of shock resistance, on top of whatever else the wearer has, so
  a groundwire screen still helps under chain mail. The message names the piece the shock ran through. Shell on the body
  sheds a liquid completely and a smaller piece sheds a third. Acid, lava and sticky liquids stay on. Scorpions and giant
  spiders shed liquids too, so the trait can be seen on the animal before the armour is made. Water still puts out a fire.
  Choir-iron stops new spores and cures nothing. Weapons had only one improvement, so "balanced" (+1 to hit) was added, and
  blunt weapons can take it. The flat bonuses on choir-iron and shell were removed.
- **S48.** One rule answers every shove, whoever makes it: a riverwarden can hold someone in a tepuibone helmet but not haul
  them to the water. Stone golems, guardians, sentinels and obsidian brutes do not move at all, so a player who tries to
  shove one can guess what the stone would do for them. A weapon needs a weight of 10 to knock back, which leaves out the
  dagger and short sword. The target then stands firm for three turns, so nobody can be kept away for good. The knock comes
  after every hand has struck. Each piece costs 5 speed, and the larger armour and damage bonuses became +1.
- **S49.** The dip has no list of effects. The wound gets the same coat a pool or spill would leave, so oil makes fire worse,
  brine carries a charge, acid eats, and shell sheds all of them. Venom is the one thing that is not a liquid. The dose is
  fixed and the liquid decides how long it lasts: acid is gone within a turn, oil clings for about three. A miss or a killing
  blow spends nothing. One dip costs a turn and one measure, or one whole gland, oil or tonic (the tonic's flask comes back).
  Venom glands, lamp oil, frog oil, poison and acid tonics carry a `Dip` tag, which older saves pick up on loading. Lava is
  refused. The found choir spine is bone, so it works too. Bone still penetrates one less than iron.
- **S50.** Weaknesses follow what the body is made of, using the rules things already obey: fire is worse for fungus and
  bone, cold for glass, shock for brass and wet skin. Cold-blooded creatures dislike cold, fur keeps a little of it out, and
  shell gives way to acid. Stone grounds a shock. It was going to dislike acid too, until a check showed acid here only eats
  living things. So what one lizard teaches holds for the next. Only the kind's own nature is remembered: metal it wears or a
  coat of plasma changes the hit, is said there, and proves nothing about the next one. An attacker out of sight stays
  unidentified, so the element is not named either. Slow damage teaches once and does not repeat itself. Descriptions hint at
  the material and never use the words weak or resistant. The gin frog keeps its silence, which is deliberate canon.
- **S51.** An open flame is anything that would light a torch: a campfire, burning grass, somebody on fire, a lit torch in
  anyone's hand. A glowing plant is a light but not a flame. The rule asks what is burning and not whose it is, so a raider's hearth
  protects the raiders too. Two cells and not one, so that someone beside a campfire is safe from every side. An animal that is
  held off looks for a way round, then leaves for a while, so you can rest by a fire. Hurt it and it stops caring, which keeps a
  torch from being a shield in a fight you started. 26 kinds mind a flame. The other wild ones each have a reason in the test: no
  eyes, in the water, above it, dead, stone, fungus. Being seen by your light is for whoever hunts by eye and is not an animal.
  Ambushes, guards and witnesses keep their own distances. The faint glow you always have does not count.
- **S52.** The habits come from the creatures' own descriptions, which already promised them: the stalker "stops whenever you stop",
  the ape "beats the ground before it decides", the toad "does not chase, because it has never needed to". One rule covers nearly
  all of them: a habit holds until you hurt the creature, so none is a way to kill for free. Meat works for an animal that has not
  been hurt, and only when it lies clear of your feet. One animal eats one piece, so a pack needs a pile. It walks to the meat, so
  whatever lies under the meat gets it. A thief takes anything worth its while, uses it, and drops it when killed. It leaves alone
  what you have set up, what somebody owns, and keys. The prowler follows five cells behind, comes in when you are below 60% health
  and goes away after 30 turns without an opening. The bat bites, is gone, and swoops back in. The sand wurm, which has no eyes, now
  hears instead of seeing, so felt laid underfoot works on it. Both scorpions draw back before they sting, so you can step aside.
  Companions and posted guards have no habits.
  *Changed from the plan:* the two bloomed creatures were to get a new "strikes whatever is beside it" rule. They already had one,
  so the new one was dropped and watching the old one now teaches it.
- **S53.** Ten is ordinary for both, and at ten or below nothing is different. Each point of Willpower is 5% off the wait after an
  ability and off anything that clouds the mind, up to 75%. A few percent of a short wait is less than a turn, so the rest is carried
  over to the next one, as magic practice already does. It works for whoever has it: five kinds whose descriptions say they were told
  to stand (the ancient guardian, the obsidian brute, both riverwardens and the skeletal sentry) are now hard to confuse, put to
  sleep or calm. The end says so ("shakes off the calm"), and seeing it once is remembered. A stun is of the body and is not
  shortened, and what is forced on somebody is not resisted.
  Each point of Intelligence is one more skill point in ten levels, past levels included, so it does not matter when it is raised.
  Someone who never spends a point on it still has 5 more by level 18, because every attribute rises at 6, 12 and 18; three points
  spent on it make that 10, on top of the usual 17. Working something out pays what a fair fight pays: one creature of your level,
  or of the creature's level when that is lower, so easy lessons are not worth saving. A creature's own Intelligence does nothing.
  *Changed from the plan:* a calm used to end without a word, for everybody. It now says it wears off.
- **S54–S57 add no rules.** The owner asked for what the game already does to be easier to notice, not for new mechanics. Every line reports something
  that was already happening.
- **S54.** The liquids' own data writes the words, so a new liquid explains itself. A lesson is learnt from seeing it work, not from owning the flask.
- **S55.** `lightning_plus_conductor` and `cold_plus_chitinous` stay silent on purpose. The first shows nothing and the second never runs: creatures are
  skipped by the material pass and no object is chitinous.
- **S56.** The words are the power's own from the skill list, so book and skill cannot disagree. A blank book claims nothing.
- **S57.** Each goal words itself, so the line cannot describe something the creature is not doing. An ambusher lying in wait shows nothing. A target out of
  sight is "something". The line comes after health in Look, because the panel is short.
- **S58.** The undertaker is placed in a step of its own after the graveyard, so if the court has no room only the undertaker is missing. Towns already
  saved do not gain one. Keys, tools and quest things are not shiny, so a magpie cannot take what a player needs. It drops what it holds when killed.
- **S59.** The lines are what a person saw, not instructions, and each was checked against the rule it describes. They sit in answers a player already asks
  for, so nobody is stopped to be taught.

## Idea, not built: gear that breaks but is easy to mend

Gear does not break today, by the owner's decision. If it should later, the smallest version is:

1. Three states only: sound, **worn**, **broken**. No wear numbers to watch.
2. Only events wear gear, never ordinary swings: blocking a crushing critical hit, acid, fire on wood or leather,
   striking stone. The message names the cause, so the player can avoid it next time.
3. Worn gear works fully and says so. Broken gear still works at a clear penalty (about half its armor, or 2 less
   penetration). It is never destroyed.
4. Mending takes **one** unit of the material the thing would give when taken apart. Worn gear is mended anywhere;
   broken metal needs a forge, everything else a knife. Any smith does it for a few drams.
5. It reuses `BrokenEffect`, `RepairablePart` and the material rule in `GearDismantling`, so new gear needs no new data.

## Overlap with `research/astra-discovery`

Both branches credit acid to its source (S8) and ice the ground when a lance kills (S1).
Expect small conflicts in `AcidicEffect.cs` and `Cryomancy_IceLance.cs` if both are merged. That branch's own
fixes were not copied: Drench Lob and Jet Blast watering crops, Kindle on hearth coals,
bystander warnings for rites, and Conjure Rain wording.

## Checks

The game code ran headlessly through `Tools/EditModeRunner` (real game rules, stubbed Unity).

| Check | Result |
|---|---|
| New tests on the old code | Failed as intended, with their counter-checks passing. S13–S15 and the Ice Lance kill case were written alongside the change, so they have no recorded failing run. S15 has no test of its own. The S16 tests first failed partly because their test world was unlit, which I corrected |
| 41 test classes that pin the changed rules | 987 run, 983 passed, 1 skipped, 3 failed |
| The same 3 failures on untouched code | Present (`SavedPartContractTests`; two integer overflows and `RoadsideOfferPart`) |
| Sill counter | 5 of 5 and 3 of 3 |
| S16 and S17 with neighboring fire, tool-row, torch and dousing classes | 359 of 359 |
| S19 with the spell and ground classes around it | 130 of 130 |
| S18 and the Sill counter lines it sits beside | All pass, run by name. Two wider economy groups ran out of time and have no result |
| S20 with reserve, tile-reaction and ground classes | 136 of 136 |
| Farming, fieldwork and fire-spell classes after S20 | 433 of 433 |
| S21 with farming, tool-row and planting classes | 459 of 460. The failure, `GreenfoldTests.GreenRimsKeepWildStocks…` (19 banks, 21 expected), is identical on the starting commit |
| S22 with effect, save, death and AI classes | 191 of 191 |
| Ice Lance kill rule, with neighboring spell classes | 87 of 87 |
| S23–S35 with the classes around each | All pass except failures that are identical on the starting commit (five in `W2ContentTests`, three gas tests, one cooking case) |
| S36–S38 on the old code | 4 failed as intended, counter-checks passing |
| S36–S38 with skill, conversation, concern and quest classes | The same five `W2ContentTests` failures, nothing new |
| S39–S40, 104 classes in two halves | 23 failures, all of which also fail on the untouched code |
| S41 with shop, credit, demand and consignment classes | 320 run, all pass. One lot-splitting test now counts each sale landing on the shelf |
| S42–S43: making, dismantling, schematics, tinkering, seams | 139 run, all pass after one schematic wording test was updated |
| S43 with corpse, Sodden, Stump, waysite, density and cave generation classes | 671 run, 7 failures. Four were rerun on the untouched code and fail there too; the other three are the known `SavedPartContractTests` failures |
| S42–S43 with pack actions, recipe books, shops, loot, forging, harvest and mineral classes | 1,097 run. One failure was mine (a seam tagged as plant forage) and is fixed; the other, `MoneySupplyTests`, was already known |
| S44: witness rule, faction, death, taboo, bestiary, oath, composition and content classes | 290 run, 8 failures, all already known (3 `SavedPartContractTests`, 5 `W2ContentTests`). Two older tests now include an onlooker |
| S45: swaps, making, dismantling, tinkering, minerals, harvest, remains, bestiary and biome classes | 571 run, 2 failures, both known `SavedPartContractTests`. A last weight and input fix came after that run; the 145 cases nearest to it were rerun and pass. The new class first failed on weight, a dismantling yield and one wrong test ingredient |
| S46: the S45 classes with reclaiming, shelf prices, forge wording and item text | 576 run, all pass. The new cases first failed on gloves that gave nothing back when taken apart |
| S47: the new trait class with gear making, equipment comparison and text, proofing, liquids, spores, shocks, status and combat classes | About 1,900 run, 11 failures, none from this change: 2 known `SavedPartContractTests`, 2 `BloomFrontTests` that read a world-building record the current filter drops, and 7 `GameAuditDiagnosticTests` that need the Unity editor tools. With the traits switched off, 22 of the 40 new cases fail and the counter-checks pass |
| S48: the trait class with shoving, slams, hooks, grips, throwing, effects, bestiary, liquids and gear making | About 1,010 run, all pass. With the stone rule switched off, 10 of the 18 new cases fail and the counter-checks pass |
| S49: dipping, with gear making, liquids, flasks, throwing, on-hit effects, examining, tonics, brewing and saves | About 1,850 run. Nine fail. Eight failed before this work, and the ninth, a save memory check, gives the same number with the original save code. With the wound step switched off, 8 dipping cases fail and the rest pass |
| S50: the new class with resistance, hit text, spells, rites, retorts, thrown weapons, bestiary, Look, Examine, saves and hazard paths | About 1,080 run. Two fail, both known `SavedPartContractTests`. With the "is this its own nature" and "can you see who did it" checks removed, their two cases fail and the rest pass |
| S51: the new class (56) with pursuit, goals, companions, ambush, bestiary, territory, meat bait, Look, Examine, saves, stairs, rest and camp tools | About 1,470 run. Three fail, all known before (two `SavedPartContractTests`, one `SpreadCookingPipelineTests`). Seven `DensityPhase1AdversarialTests` need diagnostics switched on and pass with that. Five rules removed on purpose were each caught |
| S52: the new class (92) with pursuit, companions, ambush, bestiary, bloom, raiders, supplies, thrown goods, corpses, venom, hunting by sound, wind-up attacks, Look, saves, and the torch and light classes S51 should have run | About 1,650 run. 56 fail, and the same 56 fail on the version before: map seeds that come out differently in this runner, and two known `SavedPartContractTests`. Eight rules broken on purpose made exactly their own ten cases fail |
| S53: the new class (61) with levels, kills, lessons, habits, brewing, gas, status effects, practice, throwing, skills, calm, companions, bestiary, Look, equipment text and saves | About 2,080 run. Three fail, all known before (two `SavedPartContractTests`, one `FellingSiteAdversarialTests`). The skills screen was compiled and its own tests run for the first time. Fifteen rules broken on purpose were each caught |
| S54–S57: four new classes (75 cases) with liquids, lessons, reactions, gas, food, Look, Examine, books, consignment, AI goals, Tally, art and saves | About 2,200 run. The failures also fail on the pushed version: one `SpreadCookingPipelineTests`, two `SavedPartContractTests`, two `SillCourtPopulationTests`, two `DensityPopulationTests`, one `StillleafArchiveTests`. With the old files put back, 42 of the new cases fail. Fourteen rules broken on purpose were each caught |
| S58–S59: two new classes (27 cases) with the second exploration sites, Tally, magpies, rentals, conversations, guidance, hermits, shops, waysites and notes | About 790 run, all pass. 22 of the new cases fail with the old files. The other five check what must not change |
| Weapon and armor modifications, run on every weapon and armor item in the game | All eight apply or refuse with a reason. For the five that change numbers, the preview matched the result on the three items compared. The three mineral edges show no numbers, and their combat effect was checked by reading only |
| Four fixes removed on purpose (S8, S9 twice, S13) | Each caught by its own test |

The full suite of about 24,700 tests was **not** run, at the owner's request.

**Compiled, December 2026.** All 172 source files and 56 test files this branch changes, and every file that calls them, were
compiled against Unity's own reference assemblies (2021.3) at Unity's language version (C# 9, .NET Standard 2.1). There is no
error that was not there before the branch. Unity's input, rendering and editor packages were not available, so lines that need
them are unchecked, and Unity 6 itself has not opened the project. Three planted mistakes were caught, so the check works.
Sixty-four older rule-test files that could not be loaded here before were also run: 1,544 cases, all pass.

**Not verified:** anything visual. Unity was not available. `JournalLessonsTests` and `GameAuditCraftingFlowTests` need a real
screen and have not been run. No one has played these changes.

## Self-review

- 🟡 Fixed: the Ice Lance text promised ground cold that a kill did not deliver.
- 🔵 S14 adds one row to every adjacent creature's menu while carrying water. If it
  feels noisy in play, showing it only on hostile creatures is a small change.
- 🔵 S16 also shows on every tree and locked door while a torch is lit ("needs more heat than
  one small flame gives"). True and useful once, possibly noisy after that. Judge it in play.
- 🔵 S20 lets enemy fire destroy a dry field. Watering is the defense, and the message says why
  the crop survived or did not. If it feels harsh in play, sparing ripe crops is a one-line change.
- 🟡 Fixed: S8 changed what acid does and left eight test expectations stale. Corrected with S23–S27.
- 🟡 Fixed: the first S38 text could say someone was gone and also waiting to hear from you.
- 🔵 S37 remembers the line, not the speaker, so a second elder does not reward it again.
- 🔵 S38 cannot tell dead from away, so it says "gone" for both.
- 🔵 Most gear can't be broken or repaired at all: 47 of the 59 weapon and armor items have no
  repair, including spears, plate and everything you forge. Whether damage should reach them is a design choice.
- 🟡 Fixed: the first sharpening recipe needed frog oil, which the game does not class as a usable item, so it could never be worked.
- 🧪 S42 edits four inventory screen files, which now compile, and updates one screen test (`GameAuditCraftingFlowTests`) that has
  not been run.
- 🔵 S43's seam, iron lump and raw hide have no world picture yet and will show as letters on the ground. In the pack the lump
  borrows choir-iron's icon and the hide borrows leather's.
- ⚪ S44 does not count leaf cover: a witness can recognise a player standing under a fruiting tree that hunters would lose.
- 🔵 S44 makes a lone merchant free to murder unseen. The owner accepted this for now.
- 🔵 S45 adds a row for each material and binding carried, so a pack holding every metal and several bindings gets a long weapon list. Rows for one weapon stay together.
- ⚪ S45 pieces use the ordinary weapon and armour pictures. A bone or stone piece cannot be mended with the metal brace, and nothing else mends it yet.
- 🔵 S46: shell plate borrows the sunbladder shell's pack icon and has no world picture, so it shows as a letter on the ground.
- 🔵 S47: only skeletal sentries and marlback breachers wear metal, so the enemy side of worn metal shows up rarely.
- ⚪ S47: old saves need nothing. The trait is worked out when it matters, so a helmet already worn has it too.
- 🔵 S48: a tepuibone dagger or short sword only has the drawbacks and carries no charge. Its recipe shows that.
- 🔵 S49: only the player dips. An enemy or companion given a dipped weapon uses up what is on it.
- 🔵 S49: acid from a pool is free, so a patient player can dip before every fight: about 3 damage on each of three hits.
- ⚪ S49: the dip shows in the name ("oil-soaked bone dagger") and has no picture of its own.
- 🔵 S50: 30 more kinds have a weakness and 5 more a resistance, so a player who carries the right element hits those half again as hard. Judge the balance in play.
- 🔵 S50: spells that hit a crowd and print no numbers show only the first-time notice.
- ⚪ S50: two kinds share the name "spore shambler", so they share a lesson. Both burn, so it is true of both.
- 🟡 Fixed: an animal guarding marked ground starts a new one-turn hunt every turn, so it would have repeated "no longer minds the flame" each turn.
- 🔵 S51: a lit torch lasts about 166 turns and keeps most unhurt animals off, so early wandering is safer for the price of a hand. If that is
  too much in play, let the biggest animals ignore a hand torch but not a campfire.
- 🔵 S51: the furrowstalker's private hunt for its reedback does not look for flames. It does once it turns on you.
- 🟡 Fixed: a thief could have carried off a key you had yet to find.
- 🟡 Fixed: an ape facing somebody else was said to look *you* in the eye, and the strike warning read "stone golem's a stone fist".
- 🔵 S52: an animal that lies in wait still stops you resting and stops the walk to the stairs, as any enemy within ten cells does.
- 🔵 S52: vipers, spiders, toads and sentries are now easier to leave alone, bats bite half as often, and a scorpion's sting can be
  stepped away from. Early travel is safer for whoever pays attention. Judge it in play.
- 🔵 S52: when you attack a lair, a raider may grab one of its one to three loose pieces of loot and run. It drops it when killed.
- ⚪ S52: three frogs have no habit, and the test says why.
- 🟡 Fixed: shaking off a confusion yourself would have been noted as a lesson about "the you".
- 🟡 Fixed: a calm that had just run out when the blow landed would have ended twice in the log.
- 🟡 Fixed: `UpperBestiaryTests` still expected a taboo killing to count with nobody to tell (S44). It could not be run here until now.
- 🔵 S53: an echo of a superseded world (`PalimpsestEcho`) already had a strong will, so its Ice Lance now comes back in 4 turns instead of 8.
- 🔵 S53: the first two levels come about a quarter sooner for someone who looks closely. After that the reward is small. Judge it in play.
- ⚪ S53: the domestic rabbit had no level, which two `CreatureLevelTests` had been reporting on `main`. It has one now and still pays nothing.
- 🟡 Fixed: "sprout visible fungal growths, and they shed spores" was the first notice that a fungal infection spreads. It used to read as broken grammar.
- 🟡 Fixed: the first draft said an iron key was cut for one lock. One iron key opens any iron lock, and the description now hints at that.
- 🟡 Fixed: a calmed animal would still have been shown as "After you."
- 🔵 S55: a lit campfire does not cook food lying beside it. A burning bush does. The line says "strong heat" and no text points at campfires.
- 🔵 S55 found and left alone: an ice creature that burns becomes a puddle without counting as a kill, so it pays nothing.
- 🔵 S57: "After you." also tells a hidden player whether they have been noticed. That was only in the debug view before.
- ⚪ S57: the stalagmite keeps no description, because a blank obstacle already explains that it blocks the way.
- 🧪 S54–S57: `ExamineDocumentTests` used the hollow stump as its example of something with no words. It has words now, so that case was removed.
- 🔵 S58: people rarely die at Tally, so the undertaker mostly stands by the graveyard. Bodies from a fight in town do get carried in.
- 🔵 S58: the undertaker sells from its written stock (bone, salve, antidote, a cloak and one old text), so Tally gains a small shop.
- 🔵 S59: "If nobody saw it, I've nothing to go by" comes close to saying that unseen killings are free. That is the owner's rule (S44), said by a warden.
- 🔵 Hides come only from creatures that left nothing before; bears still give meat.
- 🧪 Run `JournalLessonsTests` and `GameAuditCraftingFlowTests` in Unity before merging. `RitePreviewTests`,
  `CryomancyRimeGripTests` and `LocalPorterOrderTests` have since been run here and pass.
- ⚪ The S5 line can land in the middle of a fight. It appears at most once per reaction.
