# Player action audit

Look for small breaks in ordinary player actions across Caves of Ooo. Start at the moment a player expects to be able to do something. Check whether they can find it, see what it costs, do it, and make the next input. Keep each check to one action and its immediate result.

| Finding | What to look for | Recent example |
| --- | --- | --- |
| Missing action | The game supports the result, but ordinary play gives the player no practical way to cause it. | Seeds can grow in a tilled bed, but a player at camp needs a way to till soil. |
| Skipped or inconsistent rule | A way of doing something skips the action time, tool, material, capacity, or ownership check used elsewhere. | A liquid brew could appear without an empty flask. |
| Hard to discover | An action exists but is hidden, named unclearly, or gives too little information to explain why it is unavailable. | An empty chest needs a visible way to store items. |
| Interrupted workflow | A successful action drops the selection, closes a useful screen, or forces the player to redo setup before the next action. | Healing from the pack should keep the pack open and keep the item selected when a dose remains. |

## First pass

- **Liquids.** Can a half-full flask be topped up at a compatible source? Does a basin explain why filling is unavailable?
- **Equipment.** Does trying on a two-handed weapon show both items it will displace before confirming?
- **Combat.** If a throw is out of reach, can the player adjust aim without picking the item again?
- **Trading.** Can the player sell three out of ten? Is the remaining stack still selected?
- **Crafting.** If a recipe needs two timber, does the menu explain whether two separate compatible pieces count?
- **Repair.** Can the player see which item or tool is missing from a repair before taking any action?
- **Exploration.** Can the player use a carried light from the menu where they need it? Does it spend the expected turn?
- **Gathering.** When a harvest or deposit runs out, does the next attempt clearly explain why?
- **Camp and farming.** Can the player light a fire with a carried tool or till the next tile without having to reopen the pack?
- **Doors.** Does an adjacent locked door offer to use the matching key already in the pack?
- **Loot.** Can the player take a single wanted item from a pile and keep browsing the pile?
- **Trade details.** After examining a merchant's item, does closing the reader return to that item?
- **Equipment slots.** When putting on a second ring, does the menu offer the empty slot first?
- **Targeting.** If the player cancels an aimed action, is the object still in the pack and has the turn stayed put?
- **Containers.** Can the player see whether a selected item is too heavy or too large before trying to store it?
- **Map.** After opening and closing a route note, does the map keep the same location selected?
- **Dialogue.** Can the player back out of a question without losing the conversation or repeating the greeting?
- **Tools.** If one copy of a carried tool is broken and another works, does the target offer the working copy?
- **Food.** Once a meal is cooked, does the menu show where it went and return to the fire's usable choices?
- **Gathering.** When a fruit tree is empty, does Examine make that obvious without a second harvest attempt?
- **Hazards.** Before stepping into a visible liquid, can the player tell whether it is water, oil, or something unknown?

## Twenty checks with complete category coverage

These are the next fix queue after the November 30 player reports. Run the checks in small batches across systems, record each eligible member, and fix confirmed gaps at the action or Part that owns the rule.

Each example is a starting case. For each check, list every eligible item or world-object blueprint from the registered Parts, inherited blueprint data, and the action's compatibility rules. Include existing saved and generated variants where they can reach the action with different state. Give every eligible authored blueprint its own result, including ones that look identical. For generated items, cover each distinct payload form and rule that changes the result. A category is complete when every member has a result or an explicit reason the action deliberately excludes it.

| # | Starting case | Apply the same check to | Immediate result to check |
| --- | --- | --- | --- |
| 1 | Hatchet a filled hollow log. | Every destructible, salvageable container. Include every eligible carried salvage tool and a loaded hard case with one stack and one unique item. | Contents transfer to the ground intact and are available to take. |
| 2 | Fell a living tree with a hatchet. | Every harvestable living or dead tree, branch, stump, and woody prop. Try regional variants and any compatible carried cutter. | The action and material yield match the object. Adding salvage behavior preserves its sprite. |
| 3 | Open Ignite with a torch and a flint striker. | Every compatible ignition source and ignitable target family. Give every eligible source one grouped and one sole-source test where supported. | One menu choice lists usable tools, with the right tool and cost on selection. |
| 4 | Read a fueled, unlit campfire. | Every readable fire owner with fuel and flame state, including campfires, hearths, torches, and burning props that track fuel. | Fuel and remaining flame time are distinct. A cold fire has zero flame time. |
| 5 | Open C on a burning overturned cart. | Every usable cooking heat source, including ordinary fires, hearths, and qualifying burning objects. Try each cookable item at a compatible source. | The available action names its food and reports any heat or fuel limit. |
| 6 | Open Pour with water and oil in the pack. | Every vessel that can pour and every supported liquid, including the same liquid in different vessels. | Each choice identifies the liquid and source. Grouping keeps the right vessel and dose. |
| 7 | Fill at the spawn pool or basin. | Every pool, well, basin, caught-water source, and dispenser that offers or deliberately refuses filling. Cover every vessel type on a compatible source. | Fill is easy to find where supported. A refusal identifies the real constraint. |
| 8 | Pour one unit from a partly full flask. | Every reusable measured vessel and accepted liquid. Include individual and grouped copies with matching or different volumes. | One unit leaves the selected vessel and its visible quantity updates. |
| 9 | Brew with every flask occupied. | Every drinkable or throwable recipe and any other liquid brew form. Try every eligible shell, each near-miss vessel state, and food as a separate case. | A liquid dose needs one compatible empty shell. Missing shells spend nothing. Solid food needs no flask. |
| 10 | Use the last healing tonic in the pack. | Every self-healing or curative item usable from the pack, including tonic, bandage, dressing, food, and brew variants. Include carried storage wherever use is supported. | One use pays one turn. A remaining dose stays selected, or the last dose disappears and selection moves sensibly. |
| 11 | Read the Hydromancy skill tree with the Rainward Bead worn. | Every item or effect that grants a skill and every direct prerequisite that accepts that skill, including unequip and an already learned copy. | A grant satisfies the prerequisite for as long as the grant is active. |
| 12 | Inspect a spring trap loaded with frost lichen. | Every accepted load for every loadable trap. The spring trap currently offers fire moss, frost lichen, and spark root. Also check loaded state on laid versions. | The reader identifies the actual payload and whether it is ready or spent. |
| 13 | Open C on an emptied settling tray. | Every settling tray and comparable collecting fitting, with each supported output, empty state, and partial catch. | The reader or C menu shows what remains to gather and when another catch can become available. |
| 14 | Scrape a source whose catch is exhausted. | Every source accepted by every scraper variant. Include source stock already used by another tool sharing it. | The visible refusal explains that the shared catch is spent. The attempt spends no turn or stock when it cannot work. |
| 15 | Preview the braced pump intake's outlet. | Every hand pump, installed intake, and transfer fitting with a destination choice. Try every supported outlet type and compatible liquid. | The preview identifies the actual destination and any obstruction or capacity limit. |
| 16 | Try to carry a full camp box above the carry limit. | Every pickup-capable storage vessel, including chests, boxes, and satchels. Include contents heavy enough to tip the limit. | Combined weight controls pickup. The refusal leaves vessel and contents where they are. |
| 17 | Apply a knotflax bandage with bleeding and poison active. | Every targeted remedy and the full list of conditions it can remove. Pair each with an unrelated active condition. | Each treatment removes the conditions it claims to treat and leaves unrelated conditions visible. |
| 18 | Check a pickup box after Mira reserves a load. | Every shipment-capable container or fitting and eligible cargo type. Include partial reservations and unrelated stock. | Reserved goods are distinguishable from stock the player can still take. |
| 19 | Tell Orven about a living overdue porter you actually saw. | Every enabled overdue-shipment receiver or search party and every eligible porter or shipment observation state. | A genuine sighting creates the appropriate dialogue choice and points the search at the observed spot. |
| 20 | Browse routes for a fitting with a saved route. | Every pickup contract and fitting that can book a porter. Try a registered route, a remembered route where supported, and standard routing. | Each available route source has an understandable name and can be selected unambiguously. |

Try a handful of checks across different systems using normal controls. Repeat with a second compatible item or entry point when the behavior should be shared. Check Continue for actions that change lasting state. The examples are prompts for play, with results to be recorded when observed.

Record what the player tried, what the game showed, and what it spent or changed. Prioritize actions that block everyday play or cause an unexpected cost. Keep changes at the shared action that owns the rule.

## Twenty further checks for the next pass

Use the same category coverage for these. Each row starts with one action in the current game and describes the immediate result to verify.

| # | Starting case | Apply the same check to | Immediate result to check |
| --- | --- | --- | --- |
| 21 | Choose to leave coarse grit behind while sieving a clay clod. | Every screening recipe that can put one fraction in the pack and the other on the ground. | The two fractions go where the preview says and the screen stays with the player. |
| 22 | Pick the option to keep chaff when winnowing knotflax. | Every supported winnowing method, including the public seed frame, hand sieve, and assisted work where offered. | The receipt names the actual seed and chaff outputs and charges one quoted input. |
| 23 | Replace a weapon's binding in the field. | Every compatible assembled weapon, binding, and cutting tool. | The selected binding changes, the blade and haft remain, and the usable cutter is kept. |
| 24 | Apply a proofing coat to clothing that already has a treatment. | Every proofing liquid and compatible clothing or armor Part. | The preview and outcome agree on the new effect and any occupied treatment slot. |
| 25 | Re-ink a partly charged grimoire. | Every refillable grimoire and its compatible ink sources at empty, partial, and full charge. | Only the needed ink is spent and the reader shows the updated charge. |
| 26 | Refill an unlit torch from an oil flask. | Every refillable light and accepted fuel source. | The fuel increases by the quoted amount, the light stays unlit, and the fuel source updates. |
| 27 | Repair a damaged well lining with its accepted substitute. | Every repair recipe with an alternate material or grade. | The matching material is spent once and the same object shows its repaired state. |
| 28 | Read the starter recipe book. | Every authored recipe book and supported lesson form, including single-recipe fixtures and reading a known book a second time. | The promised recipes appear once and remain learned when the book leaves the pack. |
| 29 | Make ink at a botanical ink desk. | Every desk and supported recipe, including short and exact stock. | The quote matches the inputs consumed and ink received. |
| 30 | Gather the loosened clay from a rain-exposed seam. | Every environmental opportunity with a visible cue and a finite gather action. | The cue reflects the current deposit and changes when the available material is taken. |
| 31 | Return a rented item to its desk. | Every accepted rental item and desk, including modified or damaged rentals where permitted. | The exact item changes hands and the refund matches the displayed terms. |
| 32 | Claim a guest locker. | Every locker supporting guest-right, with eligible and ineligible visitors. | One claim grants access to that locker and reports why a refused claim failed. |
| 33 | Ask a locksmith to open a specific chest. | Every supported lock and paid locksmith service. | Only the chosen lock changes and the displayed fee is charged once. |
| 34 | Ask a resident to step aside. | Every resident offering the action, with a clear adjacent space and with surrounding tiles blocked. | The resident finds a valid nearby spot or gives a clear refusal without spending anything. |
| 35 | Release a loaded cargo sled. | Every load supported by a sled, including loads with contents and harnessed states. | The same load and sled stay on the ground, with their contents and ownership intact. |
| 36 | Move a filled camp box one tile. | Every movable installed fitting and supported stored-content state. | The same fitting arrives on the chosen tile with its existing contents and configuration. |
| 37 | Pack up a camp with several nearby kits. | Every packable fixture, including nearby handed-over and reserved copies as controls. | The action takes only eligible owned kits and previews the consequences of pickup. |
| 38 | Switch to a saved loadout with one item no longer in the pack. | Every gear slot and saved loadout operation, including two-handed gear. | The missing item is identified and change to the remaining equipment follows what the preview promised. |
| 39 | Direct heat at an ice-coated tile from a hearth nozzle. | Every heat delivery method that can act on a coating, across its supported materials. | The chosen tile reacts to the delivered heat and the source pays only the quoted fuel or charge. |
| 40 | Distil brine and choose to keep the crust. | Every processing choice that trades one output for another or uses a different destination. | The chosen yields and destinations agree with the preview and drawing one output does not pay out the other choice. |

## November 30 fixes

- `b92fc41a7` and `a9fcb8afd` add an explicit Store action to the container popup and group its item picker by category.
- `08200f194` adds merchant item Examine, paid pack healing, flask requirements for liquid brewing, campfire placement, and the wooden hoe.
- `e8c99b71b` adds name-only item choices in expanded world menus, native art for hoe-tilled soil, recipe weights and requirements, collapsed recipe categories, in-place crafting, and counted drop and sale. The focused Unity run had 670 passes, zero failures, and three inconclusive renderer allocation probes. The universal Mac package built successfully.
- On the packaged Mac build, a private Continue from the earned Sodden tree save at turn 2230 read the God Recipe Book and opened Recipes. All eleven categories started collapsed. Making a rough field haft kept the recipe selected and updated its timber from 3/1 to 2/1. Fresh Continue at turn 2250 showed two hafts and two timber in the pack. The run rechecked 866 normal save files, restored the two preference files byte for byte, and verified the app and the original save archive stayed exact. Screens and the preservation receipt are in `/Users/steven/coo-verification/runs/RecipeRequirements20261130/packaged-equipment-rdl44byo`. Other interactive paths remain open.
- A second private Mac run crafted the wooden hoe using the remaining two timber. Recipes stayed open with the hoe selected and showed red `0 / 2`. From `(42,12)` the traveler tilled dry grass at `(42,13)` using the packed hoe. The seed chooser listed emberwheat and gladroot by name. Fresh Continue at turn 2270 kept the visible soil sprite beside the original water. No seed was spent in this run. The second preservation receipt also passed. Screens are in `/Users/steven/coo-verification/runs/RecipeRequirements20261130/packaged-equipment-gj96sjwb`.
- The live seed chooser still showed a coordinate string in Action Details. Its hint now says where the seed goes in ordinary language. The targeted planting, world-action and recipe recheck passed all 109 cases.
- The recipe audit caught three wrong flask counts and a proofing selection that moved to another flask after a successful press. Recipes now count only the receivers the chosen proofing or distillation action accepts, using its exact capacity rule. The selection follows the original command when it remains available. Ordinary brewing still recognizes stacked empty flasks. Four targeted failures reproduced against the preceding source, with two controls passing.

## First category audit

- **1. Container contents.** `HollowLog` is the only authored container with timber salvage. The standard Break action is also relevant for `WellmeetGuestLocker`, `CounterStoreChest`, `SoddenWorksLocker`, `WoodenBarrel`, `Chest`, `BaseChest`, `StillleafFileCabinet`, `LockedChest`, `Crate`, `GantryExchangeCounter`, `QuillholdArchiveShelf`, and `CampBox`. The iron field case and botanical conservation case are protected fixtures and deliberately offer neither action.
- **2. Timber sources.** Inherited blueprint data gives eight sources. `Tree` yields 3, `DeadTree` yields 2, `HollowLog` yields 1, `RepairTimberPile` and `SoddenWorksSalvage` each yield 4, `GleanersTimberPallet` and `AbandonedFieldWorkRig` each yield 2, and `GleanersDryBranch` yields 1 under its dry-ground and seasonal rules. The hatchet is the only authored wood-stock cutter. Hollow stumps give coins, the old stump serves a quest, and processing a sealbark slat is a pack recipe. The timber pile and collapsed drying frame previously offered generic “harvest” wording. Their shared fallback now identifies timber and a fixed yield in both the available and disabled row.
- The Unity tests broke the 12 authored breakable containers and took the spilled items through ordinary pickup, including the single-slot cabinet. A round trip restored the log's spilled cord stack and dagger with their original identities. Both protected cases retained their contents. The timber tests covered all eight sources, including the generated dry branch. The Grovelands follow-up verified the prepared bed with an actor and a crop, and verified that floodwater takes over its ground layer until the water is gone. Interactive depth and site coverage remain open.
- **3–5. Fire.** The first content scan found torches, wickrush candles, and flint strikers as portable ignition sources. The choices also depend on nearby fires and, for targets that accept it, carried fire moss. Campfires, field campfires, hearths, and cooking coals have distinct fire states. Fuel-bearing props and consumables include wooden barrels, oil seeps, and lantern oil. Follow the target's existing ignition and cooking rules to derive the eligible combinations, then exercise each. The current hearth picker already has a torch-and-flint input test.
- The ignition review distinguishes controlled fires and tool flames, direct kindling of combustible objects, ignitable surface coatings, and commissioned road-lamp wicks. Include hot loose torches and candles alongside packed or equipped ones, and include the hearth nozzle and dry fire moss where supported. Default relighting and explicit choices share the visible-ground-fire rule. Surface ignition now also rechecks that the oil is visible, including after a choice is shown and before a use commits. The Ignite picker names the ground coating versus the object and shows the direct cost when the same item can do both. Eight targeted checks reproduced the old gaps and all 303 checks passed after the fixes. Continue the remaining item and site combinations across this category.
- **4. Fuel and flame.** Torch and wickrush candle share the same readout in Look, C and Examine. Fractional fuel remains visible and the estimate follows the controlled flame, including a final partial fuel tick and zero turns when wet. Packed lights show the estimate for when they are held or set down. Eight reader failures reproduced on the old code. All 277 checks in the portable-light follow-up passed. Compare the remaining campfire, hearth, coals and burning prop families separately from portable lights.
- **Packaged Mac comparison.** `ad6878b00` was built and signed for arm64 and x86_64. A private fork of the earned Sodden bed save supplied a bush, torch, flint striker, lit candle and oil coating. The candle read `0.25/24` and about one turn. Both ordinary Ignite choices started from the same turn 2270. Lighting the ground removed the oil, left three turns of embers and kept the torch at 50 fuel. Lighting the bush left it burning and used one torch fuel, while the oil remained at 29 turns. Both runs kept 20 flint strikes and 40 HP through fresh Continue at 2280. Offline save reads matched the exact source and target IDs. The two preservation receipts checked 866 normal saves, both preference files, the previous apps and the initial archive. Independent source reviews cleared these bounded changes. The full receipts and screenshots are in `/Users/steven/coo-verification/runs/FireCategoryAudit20261201`.
- **Remaining ignition and reader checks.** The Mac picker can clip longer fire-moss captions, though the two targets are identifiable and Action Details shows the full text. Check if the visible slick warning names a kit the player cannot see. The candle also still uses the generic “extinguish torch” action text. These cases and the remaining source/target matrix are open.
- **5. Cooking.** The authored food inputs are starapple, emberwheat, mushroom, raw meat, lake perch and hearthbulb. Burned scenery uses an exact fire choice, while the regular C-menu cook row can still pick a different authored fire in reach. Reproduce with two ordinary fires, then extinguish the selected one while the alternate stays ready. Keep the pack cooking path available when adding exact fire identity to the world action.

## Sprite identity and behavior

Use `RenderPart.VisualID` and its authored variant to give an entity a stable base appearance. Route its in-world sprite and Examine portrait through the same base selection. Biome and terrain can select a regional atlas for that appearance. Migrate by family and use the existing blueprint fallback for older saves that lack a visual ID.

Let Parts expose only the visual states they own. A crop Part can change a plant's growth frame, and fire can add its overlay. Tool access, salvage yield, storage contents, and other action rules should be readable through their own Parts and leave the base appearance alone. Use an appearance-specific check for malformed art, and respect the entity's placement and visibility when drawing it.

For each migrated family, add and remove a nonvisual Part on a real authored entity and compare the base sprite and Examine portrait before and after. Then change a supported visual state and verify the intended frame or overlay. Include a legacy save, a regional variant, and a custom visual override. Start with trees and soil, where the player already found these gaps.
