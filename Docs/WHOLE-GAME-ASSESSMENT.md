# Whole-game assessment

2026-12-25. Base `6f9349af2`. Question: how well does the game deliver *I noticed
something, formed a theory, tried it, understood what happened, and can use it elsewhere*?

**How to read the evidence.** Each finding is marked:
**[test]** I ran the game's rules headlessly. **[source]** I read it in code or content.
**[record]** someone else's recorded play or screenshot already in this repository.
**[guess]** my judgment. I had no Unity and no attached computer, so **I observed no gameplay
myself** and took no screenshots.

## 1. Overall alignment

The rules are ahead of the experience. The world really is built from shared parts, and many
theories a sensible player would form are true. Three things stop that from being felt:

1. **Exceptions.** The same idea works in one place and silently fails in the next. This is the most damaging,
   because one false negative teaches a player to stop trying.
2. **Quiet results.** The world changes and nobody says so.
3. **Few reasons.** Walking around, waiting or resting is often as good.

## 2. Strongest existing depth: protect this

- **Properties over recipes.** Liquids, coatings, heat and charge combine by family. Brewing also works by property. [source]
- **Several ways to put out a fire, each with a different aftermath.** Water leaves the person wet and easier to shock. Clay does not. [test]
- **Physical, interruptible work.** Porters, the curer and Brinna's forge move real items. A sold fire-moss was seen becoming a specific sword. [record: CinderholdLocalSmith20261213]
- **Trade-offs that stay open.** Repairing Tine's weir cut the perch price from 5 drams to 2 but put roasted perch on the shelf. [record: TineWeirCatchChoice20261213]
- **Item identity.** Marked and tracked objects let players run their own experiments, such as a marked rental dagger followed across two towns. [record]
- **Refusals that name a reason,** and menus that state cost before commitment. [source, record]
- **Restraint.** The ground menu says brine "conducts electricity" and leaves the idea to the player. [record: GroundFilmChoices20261215]

## 3. Accessibility problems

- **Possibilities start in the pack, not in the world.** Soaking a snake meant opening the flask and finding the row among 24. [record: DrenchDirection20261215] *Changed, §S14.*
- **Impossible ideas vanish.** Some rows are listed as disabled with a reason, others are simply missing. The player cannot tell "no" from "not yet". [source] *Fixed for lighting, §S16, and for watering and planting, §S21.*
- **Some bench and equipment refusals never reach the player.** `EquipmentUtilityActions.Reject` writes only a diagnostic. [source] *On a second look this matters little: those refusals fire only when an offered row has gone stale, which is rare in a turn-based menu.*
- **Menu letters shift** with context, and there are two spell lists. A companion list reached 60 rows. [record: FirstTenHours]

## 4. Availability and opportunity problems

- **Rest heals fully almost anywhere,** so preparation and medicine compete with a free option. [source]
- **Early enemies die before a combination pays off.** [source, guess]
- **Rites do nothing without an inked book,** so the richest combination system arrives late. [source]
- **Kindle cannot ignite most living targets on its first cast.** [test] *It now says why, §S4.*
- **Discovery earns almost no experience.** Four accomplishments in the connected Spread give 30 each. Reading a place, learning a rule or calming a creature gives none. [source]

## 5. Underused mechanics

- **Acid, rust and conductivity** barely touch ordinary objects outside fights. [source]
- **Weather** waters crops but leaves no wet ground. This is deliberate and documented. I would revisit it. [source]
- **Predator diversion** with food works once per predator, and little hints at it. [source]
- **Crops ignore fire and frost,** the two forces a farmer would expect to fear. [source] *Fire is done, §S20.*
- **Strange liquids, material reactions, books and what people are doing** worked and were invisible. [test] *Done, §S54–S57.*

## 6. Inconsistent or disconnected rules

The game has two elemental layers, one for bodies and one for ground, joined only where a piece of code
asks for it. I ran 620 spell, target and ground combinations. Before my changes, charge reached
standing water from two abilities only. Fire lit oil from four and failed from four others. [test]
*Mostly fixed, §S1–S3, §S10 and §S17.* Every directed flame now lights oil. Rendered Steam does not, and
should not. Charge still reaches the ground only from some abilities.

Outside combat:

- Killing any creature costs reputation even when nobody saw. Theft costs none. [source] *Killings now need a witness, §S44.*
- Ordinary shelves refill after 300 ticks without a delivery, beside a careful physical supply chain. Goods made by local labor do not refill this way. [source]
- Prices follow the region and a few authored shortages, such as Tine's weir. They never follow how many are on the shelf. [source]

## 7. Interactions that deserve better feedback

- A worker who dies or fails to return is never explained. [source]
- Ink and iron supply chains have no reader like the rabbit pen's. [source]
- Goods sold in time by an ordinary sale leave no trace that they mattered. The keeper's request now does, §S13. [source]
- "Witnessed, 17 turns left" does not say who saw what. [record] *It now names the death seen, §S22.*

## 8. What I changed

Fifty-nine changes, described with their checks in [SYSTEMIC-DEPTH.md](SYSTEMIC-DEPTH.md):

- **Consistent rules:** bolts and blasts act on the ground they reach; fire dries a watered crop and burns a dry one; metal carries charge; burning bodies light oil; Rime Grip freezes brine and mire; awnings keep rain off crops; grit works on recorded routes.
- **Honest results:** rites name what they spent and actually did; Kindle explains a failure; flooded beds say so; acid kills have a killer; Sill says when the rabbit was spared.
- **Kept knowledge:** the journal records reactions the player has seen, and brewing discoveries now survive a save.
- **Making things:** the brew follows its ingredients, the strength number is honest, coatings that do nothing are refused with a reason, forged weapons sell for what went into them, and fire cooks every raw food.
- **Easier to notice:** objects say whether they burn or conduct; creatures' menus offer the water you carry.

Results: 987 tests on the first fifteen changes ran with 3 failures, and the later changes' own classes with 1. All four also fail on untouched code. The full suite
was not run. Every changed file compiles against Unity's own types. **Please treat this as unplayed work.**

### Making things: what the closer look found

**Works, leave alone.** Processing costs about what it returns, so nothing prints money. Every ingredient
can be obtained. Cooking always improves food. The five numeric weapon and armor
modifications give what they preview [test]; the three mineral edges were checked by reading [source].

**Decided by the owner and done.** Forged weapons now beat cheap bought ones (S39). Taking gear apart always gives back
material (S40). Prices follow the shelf (S41). Tinkering is part of ordinary crafting, without bits (S42), and its iron and
leather can be gathered (S43). Only a killing that someone saw changes reputation (S44).
The material put into a weapon or armour now changes it, and large beasts give bone for weapons that need no forge (S45).
Scorpions and giant spiders give shell for light armour (S46).
Each material has a trait of its own instead of a small bonus: worn metal makes shocks worse, shell sheds liquids, choir-iron
stops spores and iron can be improved twice (S47). Tepuibone is hard to shove, shoves back and slows you (S48). A bone weapon can be dipped (S49).

**Approved in December 2026.** Enemies have weaknesses that follow from what they are made of. A hit shows it once and the game
remembers it for you (S50). Animals keep clear of fire until they are hurt or cornered, and a light in the dark shows you to
people from farther away (S51). The plainest enemies each have one habit to spot and use, such as a bear that stops for meat or a
sentry that keeps to its own ground (S52). Intelligence and Willpower now do something: more skill points and more from what you
work out, and shorter waits and a clearer head (S53).

**Easier to notice, no new rules (December 2026).** The owner asked for existing but underseen mechanics to be brought into view. Strange
liquids say what they just did (S54). Quiet reactions such as food cooking in a fire are told and remembered (S55). Books say what they
teach before you buy or read them (S56). Every creature has a description, and Look says what it is busy with (S57).
Magpies notice more than coins, and Tally's burial ground has the undertaker who was written for it (S58). Fourteen people and a roadside
note pass on something they have seen the world do (S59).

**Decided: not yet.** Gear does not break. A simple version is sketched in SYSTEMIC-DEPTH.md.

## 9. Where I disagree with the previous investigator

- **"Combat clarity first."** Unclear combat text is real, but the larger loss was silent *failure of true theories*, most of it outside rites.
- **"Scalding Veil may reject a wet caster."** Correct, and I reproduced it. The cause was slot order, so the fix is in the shared rule. [test]
- **"Would anyone notice the spared rabbit?"** Partly wrong. The curer, the pen and the keeper already explain the stakes well. Only the ending was missing. [source]
- **"The smith's goods just appear."** Mostly wrong. Brinna visibly forges when at her post. The off-duty case still appears without work. [record, source]
- **"Porters ignore the grit."** Right only for recorded routes. The ordinary route worked and was well tested. [test]
- **"Show carried tools on targets."** Agreed. I added only soaking, since a list of solutions on every target would do the thinking for the player.

## 10. Remaining opportunities, ranked

1. Say why something can't be done, wherever a sensible attempt is refused or missing. *Lighting is done, §S16; watering and planting, §S21.*
2. Let prices and shelves follow real stock.
3. Join the remaining body and ground rules, including crops.
4. Close the loop on consequences: lost workers, spared animals, finished repairs. *Done at Sill, §S13 and §S18.*
5. Make resting a choice, with a place, a cost or an interruption.
6. Bring one combination within reach of a new character's first hour.
7. Make reputation depend on what was seen. *Done for killing (S44). Theft still costs none.*
8. Give discovery a small lasting reward. *Done, §S53: the first time you work something out pays what a fair fight pays.*
9. Stable menu letters and one spell list.

## 11. The five most valuable next improvements

| | Improvement | The later decision it changes |
|---|---|---|
| 1 | **Answer the attempt.** One shared "not now, because…" for hidden and refused actions | "It needs to be dry first" sends the player to find cover or clay instead of giving up |
| 2 | **Prices that follow real shelves** | Whether to repair the weir, sell now or carry goods onward becomes a judgment about a place the player knows |
| 3 | **One set of elemental rules,** finished across spells, crops and objects | A lesson from a puddle fight tells the player how to protect a field in a frost |
| 4 | **People who mention what changed** | Seeing that help mattered makes the next stranger's shortage worth a detour |
| 5 | **A reason to prepare:** rest with a cost, and one early enemy that survives long enough for a plan | Water, oil or a trap becomes worth carrying before the fight, not after |

**Which changes would add the most possibilities a player can recognize, understand and act on?**
Not more interactions. Make the existing rules hold everywhere a player would expect, and have the world answer
every sensible attempt, including the failed ones. Then each thing learned opens many situations, and that
knowledge survives a new character because it belongs to the player.
