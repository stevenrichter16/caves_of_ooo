# Machine readers: one collector for the quick and full Examine

Living record for slice S5 of the machine architecture spec. Date 2026-11-18.

## Problem

The quick Examine line (`ExaminablePart.BuildDescription`) and the full Examine document (`ExamineDocumentBuilder.Build`) each listed, by concrete Part type, the Parts that contribute a "current state" line, and the
two lists disagreed. A new machine Part needed edits to both builders.

## The contract

`IDescribeState { Scope, Order, DescribeState(DescribeContext) }` on a Part, and one `StateReader.Collect(owner, full, zone, cell, viewer, into)`. Lines are ordered by `Order` then Part insertion order, filtered by
`ReaderScope` (Quick, Full, Both), deduplicated, skipped when empty, and isolated: a describer that throws is skipped and recorded (`event/DescribeStateFailed`), never allowed to hide the others. Describing is read-only.

The seven shipped providers moved onto it with their legacy order and scope: film (10, quick only), kitchen batch (20), sodden dressing (30), oil straining (40), contained liquid (50, quick only), repair (60), trap jamming (70).
Both readers now call the collector instead of naming those Parts, so a new Part appears in both without editing either builder (pinned by a source test and by a test-assembly Part that shows up in both).

## Decision recorded, not made

The full reader has never shown the film and contained-liquid lines. This slice keeps that exactly (they are `Quick` only) and records the question for the owner: should the full document gain them? Flipping their scope to `Both`
is a one-word change and a behaviour change; it is not done here.

## Evidence (native)

`StateReaderTests` (11): order, scope, duplicates, empties, isolation, read-only, null safety, a new Part in both readers, a quick-only line absent from the full document (counter), the shipped order/scope table, a real repair
line in both readers, and the source pin. The adjacent reader, examine, announcement, kitchen, dressing, oil, contained-liquid, trap, repair and film suites (2,423 tests) pass unchanged.

## Limits

Player-visible marker lines ("set here to be used") and a truthful "works here" line are not added: every authored string needs a voice card and the blind gate, and the forge's shipped description overstates its use
(single weapons assemble anywhere from the pack). Those are separate owner decisions.

## Public forge and camp bench

The standing guide gives separate directions for forging, replacing a part
and tempering. It tells the player what happens to the old part and the
weapon's temper. To make tools or reclaim materials, the player chooses an
action on the material in their pack. A packed bench explains placement.

Details shows exact inputs, outputs and losses from the same `ForgeCold`
registry as the field rig. It also explains batch craft, the temper limit,
and assembling one weapon from the pack anywhere. `StationReaderTests`
check the full catalogue, the short reader and the excluded hand-cutting
recipes. The field rig continues to report readiness as current state.


## Update 2026-11-21: "how to use" (IDescribeUse), the owner's descriptions request

The owner: descriptions of machines and tools should "tell the player how to use them, if they're usable in that moment, or what materials are needed, or what environmental factors are needed", not a long flavor text. This is a second contract beside the state readers, because use is not state.

- **`IDescribeUse { Order, DescribeUse(DescribeContext, UseGuide) }`** (`Gameplay/Entities/UseGuide.cs`) on the Part that owns a thing's verbs. A Part adds to three lists on the shared `UseGuide`: `How` (sentences, in the order a player does them), `Needs` (phrases for what must be carried, true or near; a machine with several verbs writes "to brew: ...", "to settle: ...") and `Limits` (what it costs or risks), and may set `WhyNot` (the reason it offers nothing at this moment; the first reason given stands, so a kit still being carried is not overruled by a machine's narrower one). Every number comes from the constant of the rule that enforces it (`SourceStockPart.MinCapacity`, `LiquidSettlingPart.Ratio`, `ProofingRules.PermanentUnits`, `PlacementCheck.ZoneCap`, `RestSystem.HostileScanRadius`...), so the text cannot drift from the rule.
- **One collector, `UseGuides.Collect(owner, zone, cell, viewer, into)`,** composes the block: `How to use: ...`, `Needs: a; b.`, `Cost and limits: ...`, then the live line. A thing being carried is asked about its carrier, but only when the carrier is the player (a thing in a chest, or in a merchant's stock being previewed, is not asked about as the chest or the merchant). A throwing describer is skipped and recorded (`event/DescribeUseFailed`). Both readers call it: the quick Examine puts the block ahead of the flavor text, and the full document has a "How to use" section between "Current state" and "Description" (its first line does not repeat the heading).
- **The live "Right now" line is built from the thing's own menu rows, not from a second set of predicates.** The collector asks each describing Part for the `GetInventoryActions` rows it would show this viewer (the same event, answered by that Part alone, with the same two parameters the menus pass). Enabled rows become `Right now you can: <row>, <row>` (four named, the rest counted; a crowd of rows under one `Group` heading is said the way the interact menu shows it, `lay a device here (8)`; inert picker headers are left out), disabled rows `Not now: <row> (<reason>)` or `Right now you cannot: ...`, and when the Part shows no row at all its `WhyNot` is given. A machine standing in the world with the viewer more than one step away says only `Right now: you are not beside it.` (its menu cannot be opened from there), and a carried tool lying on the ground says to pick it up first.
- **`IDescribeUseRows`**: a Part whose menu lists rows that are always there but only sometimes work states its rows for describing itself instead (the collector then does not fire its menu handler). The forge's Craft row is enabled only for a valid pick (a weapon's parts, a weapon and a part, a weapon and a quench), the still's brew rows only with reagents picked, a waterskin's drink and fill only when it holds water or is not full and fresh water is beside you, and a hearth's rest rows are refused with a hostile creature near; each says so, with the reason, as a disabled row.
- **State moved out of how-to.** The providers that used to mix instructions into their state line (the scraper, tray, fish trap, awning, proving post, frame, setting bench, spring trap, trough) keep only state in `DescribeState`; the instructions are in `DescribeUse`.
- **Static descriptions are flavor only.** `MachineUseGuideTests.AMachinesStaticDescriptionIsWhatItIsAndNeverHowToUseIt` pins every shipped machine and tool blueprint at 130 characters, no number and no instruction word; the how-to lives in the guide. A new machine ships a guide (the kit census test fails otherwise).
- The torch uses `ItemExamineService` for fuel and lighting, and crafting materials use `MaterialUseDescription` for field uses. The Concord's carriage uses its conversation. The older oil strainer, kitchen batch pan and ink desk describe their recipes, costs and limits using their existing readers.

## Examine essentials and optional descriptions

The default Examine shows practical use, current condition, warnings and
mechanics. Put reviewed flavor behind **Details**. The player can click
Details, press Tab, or press Y on a controller. Back returns to the same
overview page. Both views read the same authorized snapshot.

**Field work rig.** The repair warning leads with the current bill. The
readiness check supplies the available or hauled state. A short guide points
to the rig's weapon work and the pack's material actions. Dismantling's
two-timber yield and irreversible loss stay visible. Details contain the
registry's cold-work inputs, outputs and costs, plus the hauling rules and
the weathered plate. The quick reader follows the same overview. The player
can still read the full rules from world Examine.

**Sella's dressing bench.** The repair warning keeps the live brace bill.
The use guide gives the service's cost and what one dressing treats. It
keeps the direction to the old works visible while the bench needs timber.
The action menu, Examine and execution check the same carried supplies and
fee. A missing ingredient disables the action and names the ingredient.
The reader uses one generic response when the keeper cannot serve. Details
hold the separate pad and bandage uses and the description. The exact
reviewed blueprint metadata also applies to older saved benches.

Camp kits and the hand pump already keep their operation in their guides.
For other reviewed items, an `ExamineFlavor` tag matching the exact blueprint
marks its description as optional. Subtypes need their own review. Older
instances can use the current blueprint's metadata. If the authored prose
is the only source of a use or clue, keep it in the overview or give that use
a dedicated visible section. A raw meat bait instruction, filter hood
protection and the Sodden guard's route advice stay visible. The pack's
existing **Full details** shortcut still opens the full equipment comparison.

The braced intake guide names the working hand pump, the action and its
limit, and how to fill a flask at the outlet. Its pump rows name compass
directions. Camp-management actions are available in the interaction menu.

The fish trap's carried guide names a suitable shore and the set-down step.
The placed guide shows the current catch, whether more fish can be caught,
and the same collection action offered in the live menu. An existing catch
stays visible if the adjacent water stops supporting fishing. Details keeps
pond recovery, storage and the wicker description.

The proofing trough names the exact material bill and resistance bonus.
Its current-use summary follows the live garment rows, including worn gear.
When every proofing choice is blocked it gives one concrete reason.
Current state keeps the carried supplies and observed local threats.
Preparation, temporary coating, lasting proofing removal and the wooden
trough description remain available in Details.

Keep the first read focused on the next action, any prerequisite that
changes that action, and meaningful hazards. Put placement specifications,
alternative controls, shared stock rules and other longer explanations in
**Use notes** under **Details**. Read both from the same part snapshot.
An installed intake should lead with pumping and filling. A guard frame
should explain assignment from the box or intake menu. Keep observed guard
coverage visible. The interaction menu and Examine name the number of checked
approaches the guard covers and the exposed directions. Ground outside sight
stays uncertain. Details gives the score for each visible approach.

The cargo sled gives different instructions in the pack and under a load.
The carried overview names **Fit sled beneath** and **Haul** on the load's
menu. A fitted sled points to **Everything here** and **Recover cargo sled**.
If you are hauling it, the guide puts **Let go** first. The extra weight and
reduced hauling slowdown stay visible. Detailed limits and flavor sit behind
**Details**.
The pack can show the same short use instructions for a selected tool.

The camp still lists its four uses while carried. On the ground, brewing,
settling, baking and distilling each get their own line. The overview
gives the minimum liquid charges, the separate empty brine receiver and
the heat options. It shows which process uses the entire flask of mire.
Exact fuel costs, batch yields, crust handling and lore are in Details.
The live action rows still report what the current setup can do.

The Peat Works oil strainer shows the current gourd count and the
two-to-one recipe. Its nearby menu identifies a shortfall. The first
page gives the time and loss. Details holds the capped torch refill,
weight, raw-oil uses and the authored description.

For keyboard actions that ask for a direction, name the target after the C
prompt. The braced intake's outlets are a later menu choice. The tray overview
shows how to gather and what the tray can hold. Use notes keeps the reagent
sources and shared-stock rules. A flask shows its actual contents and names
the well's **Draw water into flask** action. A waterskin shows its current water
and the actions for drinking, filling, dousing and rinsing acid. Longer camp
management instructions are available in Use notes.

An accessible pool's interaction menu explains why the Fill row is missing
when all usable flasks are full or contain a different liquid. It names the
liquid and gives the immediate next step. The line clears as soon as a
carried flask can fill from that exact pool.

The first read for fire clay, silver sand, salvaged timber, knotflax cord
and ward oil shows their main field uses. Settlement repair rows state
whether the appropriate guide is carried. **Details** holds the full
instructions, authored description and handling information. Loose
materials retain the authored clues they show before pickup. The pack's
selection pane and ordinary Examine use the same carried-item readout.
Full details remains available directly from the pack.

- **Every wording in one place:** `Docs/MACHINE-USE-TEXTS.md` is generated by the explicit test `MachineUseGuideTests.ExportUseTextsForTheVoicePass` (run it by name in a clone and copy the file back) and shows each machine's block in the states a player meets it in, for the owner's voice pass.
