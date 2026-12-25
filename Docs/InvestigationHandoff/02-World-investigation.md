> **Historical reference only** · Codex conversation `01a29c13-e0b3-7b73-9c86-c3734acc6032`. These are the earlier investigator’s final reports from `codex/npc-mystery-thread` at `3251a66127867a6b73a1a1ffed494c15337fde77`. Steven’s current prompt governs permissions, scope and priorities. Statements about read-only investigation or Unity restrictions below describe the earlier pass. Claims, examples and suggested changes need independent checking. Repo links point at that historical revision. Local concept images are illustrative.

# Caves of Ooo — Systemic depth investigation

**My honest assessment is that Caves of Ooo has a considerably deeper simulation than its current player experience consistently communicates.**

There are some genuinely exceptional interactions here. There are also places where the game actively discourages the kind of thinking you want to cultivate, simply because a reasonable experiment produces an inconsistent or uninformative result.

I would prioritize addressing that before substantially expanding the number of mechanics.

I conducted this investigation on `codex/npc-mystery-thread` at `3251a6612`, using its committed source, gameplay data, existing tests, archived play reports and screenshots. I made no edits and did not use Unity or Unity MCP. I distinguish previously observed gameplay from conclusions drawn through code inspection.

## 1. Overall assessment

These are qualitative design judgments based on the systems investigated, rather than measured player statistics.

| Dimension | Assessment | Principal issue |
|---|---|---|
| Mechanical depth | Excellent | Considerable capability already exists |
| Discovery | Inconsistent | Important possibilities often require deliberate investigation |
| Reasoning | Good | Properties are explained unevenly |
| Opportunity | Mixed | Some excellent interactions require unusually specific circumstances |
| Motivation | Mixed | Simpler alternatives sometimes undermine experimentation |
| Accessibility | Mixed | Capabilities depend too heavily on which interaction menu is opened |
| Consistency | Concerning | Some shared physical rules diverge between systems |
| Feedback | Mixed | Results are frequently clearer than their causes |
| Failure | Inconsistent | Some refusals teach, others obscure genuine possibilities |
| Transferability | High potential | Several important exceptions undermine learned knowledge |
| Memory | Underdeveloped | Economic history is stronger than mechanical discovery history |
| Agency | Very good | Meaningful activity outside formal quests is already possible |
| Surprise | Excellent potential | Much of it remains difficult to encounter or recognize |

## 2. The most important problems I found

### A. The simulation sometimes teaches players incorrect rules

**This is my highest-priority criticism.**

Consider a player who spreads glimmer-brine and discovers that frost lichen freezes it.

That interaction has actually been demonstrated in gameplay. The same patch offers three interesting possibilities — freezing, electrifying and absorbing the liquid.

![Existing gameplay showing multiple applications of brine](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/GroundFilmChoices20261215/choices.png)

The natural next experiment is to cast Rime Grip on another patch of brine.

I found a discrepancy.

- Frost lichen recognizes brine as belonging to the water reaction family.
- The underlying freezing reaction recognizes brine too.
- Rime Grip, when aimed along an empty line, explicitly searches for a coating named `water`.
- Consequently, a line containing only brine can produce the message that Rime Grip closes on nothing.

Put a valid target on that brine, however, and the spell applies cold to the ground through the shared reaction system.

The liquid hasn't changed. The player's understanding of it hasn't changed. The presence of a target changes which implementation handles the experiment.

[Freezing with materials](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Items/MaterialFieldActions.cs#L313) · [Rime Grip targeting](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Cryomancy_RimeGrip.cs#L62) · [Shared reaction rules](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/World/Map/TileReactionSystem.cs#L352)

This is a source finding requiring gameplay reproduction.

Its design significance is substantial. A player who encounters enough exceptions like this eventually stops experimenting. They start thinking in terms of which combinations the developers happened to implement.

That is precisely the mindset your philosophy is trying to prevent.

### B. Water has wonderful depth, but the player must understand too many invisible distinctions

Water is probably the strongest representative system I investigated.

| Experiment | Existing support |
|---|---|
| Carry water between regions | Yes |
| Drench a nearby creature | Yes |
| Extinguish burning creatures | Yes |
| Increase electrical vulnerability | Yes |
| Increase freezing duration | Yes |
| Contribute to multiple magical rites | Yes |
| Create conductive ground | Yes |
| Freeze temporary water | Yes |
| Water crops | Yes |
| Clean certain hazardous coatings | Yes |
| Grow a plant that becomes a water carrier | Yes |
| Throw a water tonic to create reactive films | Yes |
| Throw an ordinary filled flask to splash its contents | No, it lands intact |
| Use visually rain-soaked ground as an ordinary water coating | No |
| Use Conjure Rain to soak nearby enemies | No, its implementation targets crops |

The last three warrant different design responses.

A durable flask remaining intact is perfectly reasonable when the player can anticipate that behavior. The existing throw preview actually communicates this fairly well.

Rain is more problematic.

Natural rain visually darkens terrain and produces splashes and reflections. That appearance adds no actual liquid coating. Conjure Rain waters crops but doesn't generally wet nearby creatures or ground.

Meanwhile, Jet Blast creates genuine reactive water even when cast into empty space.

There are understandable implementation reasons for these distinctions. The player needs understandable **world reasons** for them.

[Regional rain evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/RegionalRain/README.md) · [Conjure Rain](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Hydromancy_ConjureRain.cs#L57) · [Jet Blast](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Skills/Hydromancy_JetBlast.cs#L79)

I wouldn't automatically make every rainy tile conductive. That could create significant balance and performance problems. I would establish recognizable differences between damp ground, saturated ground, standing liquid and collectible water, then consistently honor those distinctions.

### C. Your Shattered Rime example exposes a broader communication problem

I traced the actual implementation behind your example.

The underlying resonance system is good. It supports reusable elemental relationships, multiple marks and nonlinear rewards for combining them.

Shattered Rime has the following base behavior.

| Target condition | Resonance | Base damage before other modifiers |
|---|---:|---:|
| Unmarked | ×1 | 6 |
| Wet | ×2 | 12 |
| Frozen | ×2 | 12 |
| Wet and Frozen | ×3.5 | 21 |

The ability manager already contains a genuinely useful, free preview. Selecting a rite with `M` and pressing `P` can show which statuses it will consume, which it will retain and the resulting multiplier.

The problem is how fragmented that knowledge is.

The Wet reader explains ignition resistance and stronger shocks. Yet Wet also increases the initial magnitude of freezing by 50% above the relevant moisture threshold.

That relationship is absent from the general Wet description.

![Archived examination of a soaked creature](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/DrenchDirection20261215/soaked.png)

The rite's casting summary counts marks without identifying them. Consuming Wet and Frozen can also invoke their ordinary removal messages about drying and thawing.

The armor penalty implementation now acknowledges when a target already has zero armor. That improves accuracy, although it still gives prominence to a consequence with no immediate defensive benefit.

I also found that the preview distinguishes neither incompatible marks nor marks excluded because all slots are occupied. Both appear under `Keep`. The diagnostic system knows the difference.

[Resonance resolution](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Magic/ResonanceSystem.cs#L187) · [Rite preview](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Rendering/RitePreviewBuilder.cs#L33) · [Wet description](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/EffectDescriber.cs#L74) · [Freezing interaction](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Effects/Concrete/FrozenEffect.cs#L131)

I would want the resulting combat history to contain something like this.

> Shattered Rime consumes Wet and Frozen from the diving bird.
> Resonance ×3.5 · 22 damage · 2 HP remaining.

That teaches an enormous amount in two lines. It preserves the satisfaction of discovering the combination.

I would also make the same preview readily accessible during ordinary targeting. The current keyboard shortcut is buried in the ability manager, and I found no equivalent native gamepad binding for entering it.

### D. The interaction interface conceals reasonable experiments

Suppose I approach a hostile creature carrying water.

If it is burning, its contextual menu can offer to put out the fire.

If it is dry, deliberately drenching it is available through the water vessel's inventory actions. The creature's own contextual menu deliberately excludes that experiment.

[EmergencyDousingActions.cs](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Items/EmergencyDousingActions.cs#L18)

This matters because a player examining a creature is already thinking about what they might do to it.

The current design makes the player switch from reasoning about the creature to reasoning about the inventory interface.

I understand the concern about excessive contextual actions. The answer should be better grouping, filtering and optional exploration of applicable carried tools.

The existing provocation warning is good. Keep it. Let players discover the possibility from either direction.

## 3. The economy contains some of the game's most interesting hidden consequences

### Sill — Supplying food can save an animal

This is one of my favorite findings.

Sill's meat curer physically walks to a rabbit pen, takes an animal when meat is required, returns to the drying rack and produces dried meat.

The provisioning system can also request dried meat from the player.

If the player fulfills that request while the curer is walking, the curer rechecks whether additional supplies are needed. The rabbit can survive because the player supplied the food instead.

This is exactly the kind of emergent compassion your Holt example describes.

The ordinary harvesting sequence has archived gameplay evidence. The intervention is covered by an existing automated test, which I inspected without running.

[Recorded curer behavior](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/AutonomousTrade/Renewal/Sill/Curing/README.md#L19) · [Player intervention test](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Tests/EditMode/Gameplay/Economy/TradeFoundingTests.Curing.cs#L226)

**The problem is that the player has very little reason to connect these events.**

The market request communicates the payment and deadline. The opportunity to prevent the harvest occurs considerably earlier.

A player might save an animal and never know it.

I would love to see the curer return empty-handed and, when approached, mention that the provisioner's shelves were already stocked.

No achievement. No morality points. No formal objective. Just an observable consequence.

### Tine — A genuinely successful economic interaction

When the weir is damaged, the inn pays extra for fresh fish. Repairing it ends the shortage and adds cooked fish to subsequent stock.

An archived comparison used the same caught fish and the same trader.

| Outcome | Damaged weir | Repaired weir |
|---|---:|---:|
| Payment for the fresh perch | 5 drams | 2 drams |
| Roasted perch available | No | Yes, 12 drams |

[Matched Tine playtest](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/TineWeirCatchChoice20261213/README.md#L7)

This is excellent.

The player can reasonably decide to fish before repairing the weir. They can benefit financially from the shortage. They can decide that reliable prepared food matters more.

Knowledge influences strategy.

I would use this as a benchmark for other economic systems.

### Cinderhold — The simulation undermines its own credibility

In recorded gameplay, Brinna purchased fire-moss harvested from the yard, used one measure while working near the forge, and produced a flame-quenched longsword that the player could buy.

That is wonderful.

In another recorded branch, she was sitting on a bed away from the forge. Waiting left her ore untouched. Opening trade produced a fungal-edge blade anyway.

The current source still distinguishes physical workshop production from some shop-opening consignment calculations.

[Recorded smith behavior](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CinderholdLocalSmith20261213/README.md#L13) · [Merchant stock processing](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Economy/MerchantStockService.cs#L500)

This is particularly damaging in a game that encourages players to watch NPCs and understand their livelihoods.

If opening a shopping interface accomplishes what the worker couldn't accomplish physically, why should the player spend time understanding the workshop?

I would preserve offscreen production where appropriate, while requiring credible physical production or credible outside provenance for the goods.

## 4. Two more places where knowledge fails to transfer

### Shelter and rain

An awning visibly prevents rain from falling underneath it. An archived experiment demonstrated drying a wet torch beneath one during a shower.

Crop watering, however, checks whether a bed is indoors. It doesn't use the same overhead-cover rule as the rain renderer.

A qualifying outdoor crop underneath a nearby awning can consequently receive natural rainfall despite the visible absence of rain.

[Awning playtest](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/AwningDrying20261201/README.md) · [Rain rendering](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Presentation/Rendering/RegionalRain.cs#L184) · [Crop exposure](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Farming/CropRain.cs#L10)

This is a source-level inconsistency requiring a matched playtest.

### Porters and slippery ground

A player can leave grit at the Gleaners' loading post. A loaded porter can use it to make a slippery route traversable.

Recorded gameplay demonstrated the porter treating the oily ground, crossing it on the following action and delivering the original cargo.

However, a porter following a player-recorded route can bypass the grit-use logic entirely when a required waypoint becomes blocked. The loading post still offers the supply.

[Porter playtest](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/PorterGritStop20261129/README.md#L14) · [Route selection and movement](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/AI/LocalPorterLedgerPart.cs#L231)

The player has invested additional effort in teaching a worker a route. That investment can silently remove the worker's ability to solve a problem.

I would treat that as a significant design defect.

## 5. The opening experience deserves particular scrutiny

The opening glade has an unusually strong collection of interconnected resources.

It contains a reed pond, finite water basin, waterskin, cooking fire, harvestable grain, drawgourd cultivation, damaged infrastructure and access to a supply cellar.

There is archived evidence of an ordinary player discovering a particularly satisfying sequence.

1. Notice ripe crops.
2. Harvest a drawgourd.
3. Discover its shell carries water.
4. Find the reed basin.
5. Fill the shell.
6. Replant the saved seed.
7. Water it using the shell.
8. Grow another water carrier.

[Ordinary discovery report](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/OrdinaryDiscovery20261124/README.md#L34) · [Second harvest comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/DrawgourdWateringComparison20261126/README.md)

That is exactly the experience you described.

**But why would most players pursue it?**

The opening already provides a waterskin near the basin. Both the shell and waterskin have a capacity of three and weigh one pound. The basin contains precisely three measures. Fresh characters also receive a watering grimoire that can water multiple plants without spending carried water.

The drawgourd's additional carrying capacity becomes useful later. Its immediate practical advantage is weak.

This is an important distinction between proving that an interaction works and proving that the interaction is compelling.

I would create more ordinary circumstances where having a second vessel enables an interesting decision. Preserve the existing convenient alternatives. Give players a reason to value the extra capacity.

### The opening also risks explaining too much

The glade's signs, descriptions, working notice and guided lessons collectively communicate a substantial amount of procedural instruction.

For example, the existing guided freight lesson explicitly describes which menu, pile, box, storage action and hiring sequence to use.

[Guided lessons](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Storylets/GuidedLesson.cs#L26)

Optional instruction is valuable. I would retain it.

I would be considerably more selective about putting complete solutions into environmental descriptions. Let the world establish the problem, let Examine explain relevant properties, and let the optional instruction system help someone who wants more guidance.

## 6. Where the game already gets this philosophy right

### Healing tonics

Every current starting build receives two healing tonics, including Classic. That makes this an excellent opportunity for early experimentation.

The throwing system already supports surprisingly nuanced behavior.

In one archived encounter, the traveler had 18 HP. One neighboring snake was injured, and another was healthy.

![Healing tonic splash preview](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuickThrow20261216/4-aim.png)

The preview showed the splash area and warned that the traveler and the neighboring snake could also be affected.

After throwing:

![Healing tonic result](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuickThrow20261216/5-after.png)

The traveler regained 15 HP. The injured hostile snake regained 10.

That is excellent systemic design. The same property creates an opportunity, a risk and an interesting tactical decision.

[Recorded comparison](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/CombatQuickThrow20261216/README.md#L13)

### Repairing an oven independently

In a recorded Sill playthrough, the farmer had died.

The traveler possessed the oven builder's guide and fire clay. They could still approach the damaged oven and rebuild it themselves.

When the guide was dropped, the repair remained visible and explained exactly what was missing.

![Useful failure feedback at the damaged oven](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/SillOvenRepair20261213/missing-guide.png)

After repair and reload, the traveler cooked food from another location. The elder could subsequently describe how the rebuilt firebox held heat.

[Oven repair evidence](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/SillOvenRepair20261213/README.md#L5) · [Village reactions](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Docs/Verification/MachineSystems/VillageRepairNews20261214/README.md#L7)

This should be a standard against which other settlement interactions are evaluated.

### Player-authored meaning

I found the text behind the tradition in your Holt example.

> I eat the bread's half and leave the half.

[The Oath of the Cloth](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Resources/Content/Data/Documents/CodexDocuments.json#L27)

The existing physical inventory, item labeling, stack separation and dropping systems provide the necessary expressive tools.

I would strongly resist formalizing that particular ritual.

Instead, I would protect and expand the player's ability to manipulate and remember ordinary things.

- Leave personally named objects in meaningful places.
- Preserve distinctions between otherwise identical possessions.
- Arrange belongings around a campsite or grave.
- Leave supplies for someone who might need them.
- Revisit places and recognize personal traces of previous decisions.

These mundane capabilities can produce emotional consequences that an authored mission would struggle to reproduce.

## 7. Memory is an overlooked opportunity

The economic system already demonstrates a good approach. It remembers previous transactions, including prices, locations and days, and can surface the previous price while trading.

[Market history](https://github.com/stevenrichter16/caves_of_ooo/blob/3251a66127867a6b73a1a1ffed494c15337fde77/Assets/Scripts/Gameplay/Economy/MarketReceipts.cs#L5)

I would borrow that approach for mechanical discoveries.

The game has saved message history, field notes, guided lessons and route records. I found considerably weaker support for recovering relationships the player personally discovered through experimentation.

Imagine returning after two weeks and examining frost lichen.

A small optional section might contain observations from previous experiments.

> **Previously observed**
>
> Frost lichen froze spilled brine.
> A creature standing on the resulting ice became frozen.
> The ice thawed after several turns.

Only record observations the player actually had an opportunity to perceive. Preserve unknown combinations and uncertainty.

I would also allow a player to retain personal notes independently of automatic observations.

## 8. What I would prioritize next

| Priority | Refinement | Expected impact |
|---|---|---|
| 1 | Audit inconsistent physical rules across different sources and actions | Restore confidence in experimentation |
| 2 | Improve causal feedback for combat, status consumption and environmental reactions | Make existing depth understandable |
| 3 | Make applicable carried tools discoverable from their potential targets | Reduce invisible interaction barriers |
| 4 | Surface NPC decisions and production consequences through observable behavior | Make the economy feel alive |
| 5 | Reevaluate ordinary opportunities and incentives for existing mechanics | Give players reasons to experiment |
| 6 | Preserve personally discovered knowledge | Make familiarity a lasting form of progression |
| 7 | Review opening-area instruction density | Preserve independent discovery |

I would temporarily reduce investment in additional machines, materials, spells and isolated interactions while conducting these refinements.

## 9. How I would judge future playtests

There is a fundamental weakness in much of the existing verification evidence.

A considerable amount of it establishes that a mechanic works after the necessary circumstances, equipment and intended action have already been identified.

That is valuable engineering evidence. It is much weaker evidence of experienced depth.

I would separate future testing into three stages.

| Stage | What it establishes |
|---|---|
| Unprompted exploration | Whether players notice possibilities and develop their own intentions |
| Deliberate experimentation | Whether reasonable theories produce coherent, understandable outcomes |
| Later reuse | Whether the discovery changes a subsequent decision in a different context |

The third stage is especially important.

A player successfully freezing a puddle proves the mechanic works.

A player later buying a water vessel because they anticipate needing to create ice demonstrates that the mechanic has changed how they understand the world.

**That second moment is the one I would optimize the game around.**

My biggest concern for Caves of Ooo is that it could continue accumulating impressive mechanical depth while achieving diminishing improvements in what players actually experience.

The foundation is already strong enough to support extraordinary discovery. The next challenge is making the world consistently reward the player's willingness to think.
