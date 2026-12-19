# Caves of Ooo — Codebase Overview & Dialogue Voice Audit

*Recorded 2026-12-18. Synthesis of the repository across runtime C# (~1,858 scripts), automated tests (2,293 EditMode tests), JSON content registries, lore bible, presentation/art pipelines, and a targeted audit of live dialogue against canonical voice cards.*

---

# Part 1: Codebase, Systems, Mechanics, and Lore Overview

## 1. What *Caves of Ooo* Is

Despite the title (an artifact of its early Adventure Time prototype era) and its Caves of Qud–inspired `80×25` grid and architecture, **Caves of Ooo is a persistent, systemic turn-based RPG — explicitly *not* a roguelike** (see [PROJECT-IDENTITY.md](PROJECT-IDENTITY.md)).

- **Persistent character & world:** Death is recoverable via save/load; world state, faction reputations, town repairs, settlements, and permanent choices (oaths, closures, endings) persist.
- **Core design philosophy ([SYSTEMS-DESIGN-PRINCIPLES.md](SYSTEMS-DESIGN-PRINCIPLES.md)):** Build everything from composable `Part`s, shared world rules, and finite causal accounting so players can reason from the world—learning one tool, machine, or physical rule unlocks surprising applications across travel, towns, crafting, and combat without single-solution puzzles or mandatory upkeep chores.
- **Scale & engineering discipline:** Built in Unity 6 (`6000.3.4f1`, live scene [SampleScene.unity](../Assets/Scenes/Main/SampleScene.unity)) with heavy Qud-parity rigor, structured diagnostic telemetry (`Diag`), deterministic scenarios, and 2,293+ automated EditMode tests.

---

## 2. Core Engine Architecture

The pure-C# simulation is cleanly separated from Unity presentation:

- **Entity / Part / Event Spine:**
  - [Entity.cs](../Assets/Scripts/Gameplay/Entities/Entity.cs) is a data container holding `Parts` (**434 concrete `Part` subclasses**), `Statistics`, `Tags`, and `Properties`.
  - [BlueprintLoader.cs](../Assets/Scripts/Data/Blueprints/BlueprintLoader.cs) and [EntityFactory.cs](../Assets/Scripts/Data/Factories/EntityFactory.cs) instantiate **859 blueprints** from [Objects.json](../Assets/Resources/Content/Blueprints/Objects.json) with single inheritance and load-bearing Part ordering.
  - [GameEvent.cs](../Assets/Scripts/Gameplay/Events/GameEvent.cs) provides pooled string-keyed events (~62 distinct IDs like `GetInventoryActions`, `BeforeMeleeAttack`, `TakeDamage`, `ApplyHeat`, `TickEnd`) dispatched across Parts.
- **Turn Loop & World Clock:**
  - [TurnManager.cs](../Assets/Scripts/Gameplay/Turns/TurnManager.cs) runs an energy scheduler (`ActionThreshold = 1000`, `DefaultSpeed = 100`). Every actor turn fires `BeginTakeAction` → Player input or NPC `TakeTurn` → `EndTurn` → `TickEnd` on the singleton `World` entity (which hosts `NarrativeStatePart`, `StoryletPart`, `GasSystemPart`, and `CropSystemPart`).
  - [WorldClock.cs](../Assets/Scripts/Gameplay/Turns/WorldClock.cs) derives a 12,000-tick day split into 4 bands (`Dawn / Height / Dusk / Dark` on the surface; `Bright / Half-Bright / Dim-Down / Dark-Watch` underground), plus a seeded 4-season regional weather calendar ([RegionalWeather.cs](../Assets/Scripts/Gameplay/World/RegionalWeather.cs)).
- **World Structure & Spatial Model:**
  - **20×20 hand-authored Overworld** ([WorldMapAuthoring.cs](../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs)) with `Overworld.X.Y.Z` zone IDs, embedded inside a Qud-style `"WorldMap"` singleton zone (`<`/`>` to ascend/descend).
  - **80×25 Zones** ([Zone.cs](../Assets/Scripts/Gameplay/World/Map/Zone.cs)) built by 98 `IZoneBuilder` pipelines, with optional sparse walkable upper floors ([Zone.UpperLevel.cs](../Assets/Scripts/Gameplay/World/Map/Zone.UpperLevel.cs)), multi-cell entity footprints (`SpatialFootprintPart`), and a sparse per-cell **Palimpsest TileState** layer ([ZoneTileState.cs](../Assets/Scripts/Gameplay/World/Map/ZoneTileState.cs)) tracking coatings, residues, clouds, and heat/cold/charge energies.
  - **Transactional Mutations & Binary Saves:** Inventory, crafting, forging, and repair flows use claim-and-rollback transactions ([InventoryTransaction.cs](../Assets/Scripts/Gameplay/Inventory/InventoryTransaction.cs)). [SaveSystem.cs](../Assets/Scripts/Gameplay/Save/SaveSystem.cs) writes atomic binary graphs (`COO0` format v8/v9) preserving the full entity graph, cached zones, settlements, tile states, reputations, and narrative facts.

---

## 3. Lore, Worldbuilding & Narrative Arc

Authoritative canon lives in [10_Bible.md](../Lore/10_Bible.md), [11_SecondSpine.md](../Lore/11_SecondSpine.md), [MYSTERY-LEDGER.md](../Lore/MYSTERY-LEDGER.md), and `Lore/Design/`.

### The Premise & Palimpsest Cosmology
- **The Felling (~1,080 years ago, Generation 36):** A sentient world-binding **Tree** that held older chaos in Named coherence grew senile and ordered seven chosen mortals to fell it with seven strikes of a shared axe, secretly intending to ascend them into gods to carry its functions. **Six struck and ascended.** The seventh, **Naro**, refused aloud in the circle. The Tree fell anyway, regretting it too late; its surviving **First Root** still sleeps under the petrified stump, maintaining a weakening holding-field.
- **The Palimpsest:** The Tree did not create the world—it *scraped an older world and wrote over it*. Naming is inscription. Where the binding thins (**the Thinning**), older layers bleed through (**the under** / **scraped** / **underreading**). The eerie sound *sari... sari...* holds two intentionally unresolved readings: the unborn seventh god failing to be born, or a stylus scraping the page from beneath.
- **Tonal Triad:** Biological horror (mycelial immortality, living salt-curing & resin-casting, cordyceps hijacking, tattooed skin-pages), cosmic horror (selfhood as an untieable knot; apocalypse arriving first as a grandmother's festival flower-charm failing), and dry comedy/everyday wonder (bureaucratic corpse-filing, mercantile apocalypse disclaimers, and folk-magic flower-fields turning out to be the same binding force that holds reality together).
- **Protected Mysteries ([MYSTERY-LEDGER.md](../Lore/MYSTERY-LEDGER.md)):** Nine questions are deliberately never resolved in-world—including *why Naro refused*, *what the Root dreams*, *how many layers down the writing goes*, and three canonized "under-text relics" from earlier repo drafts (*the tenth fire*, *the doll in the wall*, *the Glassblown Remnant*).

### The Six Living Gods & Urqu
1. **Maeleth (The Reader — Memory / Grief):** Bodiless ~700 years, distributed across Recension archives; estranged from Othren for a millennium.
2. **Selen (The Wedded — Substrate / Joy):** Voluntarily encased; *is* the Rot Choir's distributed mycelium (warm inclusion as horror). Only Tovreth still remembers her mortal name.
3. **Othren (The Salted — Preservation / Grief):** Salt-cured herself alive and conscious in the Salt-Vault; files an annual line: *"Status: continuing."*
4. **Ylaes (The Bower — Beauty / Appetite of the Eye):** Resin-cast herself alive in Posy; arranges living people into held aesthetic compositions.
5. **Tovreth (The Counter — Exchange / Wit):** The only mortal-looking god; sleepless ~900 years, personally running Tally's Exchange, trapped by the irony that unfinished business feeds Urqu.
6. **Dohren (The Rooted — Roots / Contentment):** Reclined beneath Olderdeep reaching for the Root; his dreams generate all catacomb bio-light.

- **Urqu (The Unborn Seventh):** **Pressure, never an agent.** Like weather rather than a devil, the empty seventh Naming seat pulls along a gradient toward **abandonment and un-naming**.
- **The Three Pre-Tree Spirits:** *Inquiry* (`?`), *Bloodlust* (`!`), and *Apatheia* (`-`)—factionless, pre-moral drives.

### Geography & The 10 Factions
- **6 Surface Biomes** with hand-authored Strangeness Tiers (1–5) decoupled from travel distance, 17 authored settlements, 6 multi-level sinkholes, plus the Felling-Site and Root:
  - **The Spread** (Tier-1 river country: *Sill* [start], *Gantry*, *Tine*, *Cinderhold*, *Marrowstye*, *Quillhold*, *Posy*, *Slip*, *Morrowfast*)
  - **The Sodden** (blood-flood peat bog: *Sumphold*, *Drowned Ledger*)
  - **The Beating** (raw-sun salt pans: *Tally* [road/trade hub], *Wellmeet*, *First Tent*, *Salt-Vault*, *Last Counter*)
  - **The Grovelands** (Choir country: *Deepest Cathedral*, *Spivenor*, *Lampwell*, *Olderdeep*, *Quiet's Door*)
  - **The Stump** (*Felling-Site*, *Root of the World*)
  - **The Overwrit** (Tier-4 scraped quarter with zero camps/lairs, where older strata bleed through)
- **The 10 Factions (`Lore/Factions/`):** *Rot Choir*, *The Recension* (internal ID `Palimpsest`), *Pale Curation*, *Saccharine Concord*, *Bower-Folk*, *Catacomb-Villagers* (`CatacombFolk`), *Tent-Right* (godless wasteland survivors who reinvented mortal Naming via an inviolable 3-day hospitality oath), *Driving Bloom* (mindless cordyceps Choir heresy that drives hosts to abandon work—unwitting agriculture for Urqu), *Imminent Archive / Catchers* (trauma-born Curation splinter preserving wounded people alive), and *Inkbound* (Recension skin-page vow-takers carrying colleagues' inked corrections on their bodies).

### Dramatic Core: The Closure-Ledger & Four Unadjudicated Endings
- **Closure-Ledger ([ClosureLedger.cs](../Assets/Scripts/Gameplay/Storylets/ClosureLedger.cs)):** Every undertaken act is **Closed** (completed), **Refused** (ended via a deliberate *spoken no*), or **Abandoned** (ghosted). Both *Closed* and *Refused* drain Urqu's gradient—so a principled refuser and a completionist can both keep a clean ledger.
- **Four Endings (none canonically "best", wired in [EndingSpine.cs](../Assets/Scripts/Gameplay/Storylets/EndingSpine.cs) & [EndingRoutes.cs](../Assets/Scripts/Gameplay/Storylets/EndingRoutes.cs)):**
  1. **Gathered / Consume:** Feed the Root to Selen (`ChoirCutting`)—nothing is ever lost, but no individual self remains.
  2. **Kept / Preserve:** Seal the Root (`Tepuibone`, `MemoryMarble`, `MuteStone`)—halts the Thinning and saves the Six as themselves, but freezes every wound forever.
  3. **Renewal — Vessel-Path:** Be struck at the Felling-Site as the seventh god—holds for centuries until choice wears into habit.
  4. **Renewal — Practice-Path (requires clean Closure-Ledger):** Answer the empty seventh through mortal Naming (oaths & everyday charms). The Six begin to age and die, the work never ends, and the Root wakes and dissolves.

### What’s Wired Live vs. Roadmap / Legacy
- **Wired now:** The full 20×20 map, all 6 biomes, 17 settlements, 6 sinkholes, 15 factions (`Factions.json`), all 13 Codex documents (`CodexDocuments.json`), 22 multi-approach settlement **Concerns** with spoken refusals, **Closure-Ledger**, all **4 Endings**, **Dohren / The Rooted** in Olderdeep, `FlowerCharmPart` (shrinks under `UrquBleedLevel`), Tent-Right cloth hospitality, GroveLaw fire/digging taboos, 2 `HouseDrama` arcs (*House Thresker*, *House Vex*), and `SillHearsIt` / `UrquPressure` systems.
- **Still ahead on the v1/v2 roadmap:** Encounterable NPCs for the other five named gods, the named faction leadership cast, physical Spirit manifestations (`?`/`!`/`-`), interactive *First Account* underreading & Naro Staking ritual, and narrative character origins (currently 7 combat builds in [StartingBuilds.json](../Assets/Resources/Content/Data/Builds/StartingBuilds.json)).
- **Quarantined legacy data:** A handful of early Adventure Time files (`BMO_Quest`, `CandyTax_Quest`, `EnchiridionQuest`, etc.) still sit in `Conversations/` and `Storylets/` as noted in [TERMS.md](../Lore/TERMS.md).

---

## 4. Gameplay Mechanics & Interlocking Simulation

### Combat, Anatomy, Statuses & Skills
- **Qud-Parity Combat ([CombatSystem.cs](../Assets/Scripts/Gameplay/Combat/CombatSystem.cs)):** Multi-weapon body-part melee (15% base off-hand chance + skill bonuses), `1d20 + AGI` vs `DV`, weighted body-part hit locations, exploding triple-`1d10-2` penetration vs per-part `AV`, fixed-order elemental resistance pipeline (`Acid → Heat → Cold → Electric`), and layered on-hit procs (weapon class effects, tempered brew specs, gas clouds, item enhancements, crits).
- **Blade Defense & Provenance ([BladeDefense.cs](../Assets/Scripts/Gameplay/Combat/BladeDefense.cs)):** Ranked `Deflect` / `En Garde` / `Riposte` with typed `MeleeStrikeProvenance` preventing infinite counter loops.
- **Tree-Structured Anatomy ([Body.cs](../Assets/Scripts/Gameplay/Anatomy/Body.cs)):** 17 body-part types, cascading limb loss (`Arm` → `Hand`), proportional mobility speed penalties, physical `SeveredLimb` drops, instant death on `Mortal` severing, and limb regeneration.
- **45 Concrete Status Effects ([StatusEffectsPart.cs](../Assets/Scripts/Gameplay/Effects/StatusEffectsPart.cs)):** Effects sit at `Parts[0]` so action-blocking precedes AI; elemental resistances dampen both damage *and* status severity/duration (`ElementalStatusResistance`).
- **15 Skill Trees / 107 Powers ([SkillRegistry.cs](../Assets/Scripts/Gameplay/Skills/SkillRegistry.cs)):** 8 martial/utility trees (`Long Blades`, `Short Blades`, `Axe`, `Cudgel`, `Acrobatics`, `Throwing`, `Persuasion`, `Hospitality`) and 7 magic trees. *(Note: legacy mutations were fully migrated into `SpellSkillPart` skills.)*

### Two-Tier Magic: Primers, Resonance & Grimoire Ink
- **Tier 1 — Elemental Skill Spells (`Pyromancy`, `Cryomancy`, `Galvanism`, `Hydromancy`, `Corrosion`, `Spellcraft`):** Free of mana/ink (cooldown + turn only); players start with a 6-spell kit (`EmberSpit`, `FlamingHands`, `JetBlast`, `GroundSurge`, `RimeGrip`, `Calm`) so elemental combos work from turn 1.
- **Tier 2 — Consuming Rites & Resonance ([ResonanceSystem.cs](../Assets/Scripts/Gameplay/Magic/ResonanceSystem.cs)):** 11 Rites consume primed elemental statuses (`Wet`, `Electrified`, `Frozen`, `Burning`, `Acidic`) for super-linear damage multipliers (`1 + sum(Mult) + 0.25 * n^2`) plus riders (`Arc`, `Stun`, `Shatter`, `Steam`, `Spread`).
- **Physical Ink Economy ([GrimoireInkService.cs](../Assets/Scripts/Gameplay/Items/GrimoireInkService.cs)):** Reading a grimoire teaches a Rite without destroying the book, but **casting any Rite spends 1 ink charge** from a carried grimoire (re-inkable via `InkVial` or measured `iron-gall-ink` from vessels).

### Machines, Camp Kits & Five Crafting Loops
- **Town Installations & 15 Packable Camp Kits ([PackableFixtures.cs](../Assets/Scripts/Gameplay/Installations/PackableFixtures.cs), [MACHINE-PROGRAM-HANDOFF.md](MACHINE-PROGRAM-HANDOFF.md)):** 9 authored town installations (forges, Cinderhold mine pump, Tine weir, Wellmeet scales, Posy Bower benches) plus 15 portable camp kits (`camp-hearth`, `camp-bench`, `camp-still`, `camp-trough`, `camp-awning`, `camp-fishtrap`, `camp-tray`, `camp-box`, `timber-wall`/`door`, etc.) using same-entity set-down/take-up semantics and capability/readiness contracts (`IStationCapability`, `IStationReadinessGuard`). *(Several roster machines—restoration cradle, assay cabinet, culture vat, capstan—remain parked/design-only.)*
- **Five Interlocking Crafting Loops:**
  1. **Material Preparation & Reclamation ([MaterialProcessService.cs](../Assets/Scripts/Gameplay/Preparation/MaterialProcessService.cs)):** 18 finite data-driven processes (screening, cold-forging, tool-making, salvage).
  2. **Modular Weaponcraft & Tempering ([WeaponForgingService.cs](../Assets/Scripts/Gameplay/Weaponcraft/WeaponForgingService.cs), [WeaponTemperingService.cs](../Assets/Scripts/Gameplay/Weaponcraft/WeaponTemperingService.cs)):** Assemble `Blade + Haft + Binding` into custom weapons, then **quench** them in any brewed alchemy mixture (up to 2 tempers, trading max durability for permanent on-hit procs).
  3. **Emergent Property Alchemy & Proofing ([BrewResolver.cs](../Assets/Scripts/Gameplay/Alchemy/BrewResolver.cs)):** 9 property-matching rules merging reagent traits by `MAX` (not sum) so multi-effect tonics/coatings/throwables emerge cleanly; stills settle bog mire into water/oil/fire clay or distill brine; proofing coats or permanently proofs armor against 4 elements.
  4. **Qud-Style Tinkering ([TinkeringService.cs](../Assets/Scripts/Gameplay/Tinkering/TinkeringService.cs)):** Bit-based weapon builds and 8 mods including lore mineral infusions (`PaleSalt`, `ChoirIron`, `GlowQuartz`).
  5. **Structural & Portable Repairs ([RepairablePart.cs](../Assets/Scripts/Gameplay/Repairs/RepairablePart.cs)):** 11 composition-matched repair recipes fixing both town infrastructure (wells, pumps, ovens, weirs) and broken gear.

### Two-Layer Physical Sim, Farming, Survival, Social & Economy
- **Materials, Liquids, Gases & Tile Reactions:** Continuous entity temperature/ignition/shattering ([MaterialSimSystem.cs](../Assets/Scripts/Gameplay/Materials/MaterialSimSystem.cs)), 13 entity material reactions, **30 liquids** with chaining slip physics, **9 gases** with wind dispersal/burn-off/gas masks, and **7 per-tile Palimpsest reactions** (oil fires crawling, lightning arcing across wet puddles/conductors, water freezing/melting).
- **35 Biome Crops & Environmental Survival:** No hunger/thirst tick chore—survival comes from Beating midday glare (`BeatingGlareSystem` → `ParchedEffect`, countered by shade/awnings/wells/hats), rest, and prepared meals. Farming ([BiomeCrops.json](../Assets/Resources/Content/Data/Farming/BiomeCrops.json)) grows 35 biome-specific reagent/utility crops watered by rain, vessels, or `Conjure Rain`, reconciling growth lazily by world ticks.
- **AI, Concerns & Settlement Consequences:** [BrainPart.cs](../Assets/Scripts/Gameplay/AI/BrainPart.cs) uses a LIFO stack of 25 `GoalHandler`s + composable `AIBehaviorPart`s (pack hunting, sound-hunting stalkers fooled by hush strips, hoarding, undertakers, ambushers). Conversations (80 dialogues), Storylets (31), and Concerns (22) all share the same 41 `ConversationPredicates` and 47 `ConversationActions`. Fixing a town site or resolving a Concern updates `SettlementState` via `PlaceConsequences`, directly shifting local prices, restocking merchants, spawning arrivals, and updating neighboring-town gossip.
- **Economy & Truthful Look/Examine:** Drams (anti-arbitrage buy/sell spread + regional salt pricing + `PlaceDemands` shortages + paid `ConcordCarriage` parcel shipping) plus Ink-denominated weapon/tool rentals ([RentalSystem.cs](../Assets/Scripts/Gameplay/Economy/RentalSystem.cs)). [ExamineDocumentBuilder.cs](../Assets/Scripts/Gameplay/Entities/ExamineDocumentBuilder.cs) generates truthful, ownership-checked state & live "what you can/cannot do right now" guides.

---

## 5. Presentation, Audio & Tooling

- **Visual Architecture ([ZoneRenderer.cs](../Assets/Scripts/Presentation/Rendering/ZoneRenderer.cs), [WorldPresentationSettings.cs](../Assets/Scripts/Presentation/Rendering/WorldPresentationSettings.cs)):**
  - **Live Default — `Flat16x24`:** A continuous **16×24 flat pixel-art 2D presentation** (`1×1.5` tilemap cells) driven by ~50 specialized regional/actor/fauna sprite catalogs under `Assets/Resources/Sprites/Live16x24/`, relief/fog painters, animated actors, and graceful fallback to canonical CP437 glyphs where art isn't authored yet.
  - **Retained Legacy Mode — `Previous` (`F11`):** Keeps the earlier **3D Voxel / Model** render surface (`NativeZone3DRenderSurface` + 30+ baked `*Voxel3D` mesh libraries), hybrid 16×16 sprite overlays (`\`), URP 2D lighting, and pure runtime-generated **CP437 ASCII** intact underneath.
  - **UI & Input:** Persistent tilemap sidebar + UGUI **"Ledger View"** hotbar, modals, and 7-tab fullscreen inventory/crafting/loadout ledger, driven by a 24-state [InputHandler.cs](../Assets/Scripts/Presentation/Input/InputHandler.cs) supporting keyboard, mouse, and Steam Deck/native gamepad.
- **Audio (`WorldAudioRuntime` & `StarterSpellAudioPlayer`):** 204 licensed/tracked audio resources across 16 pooled 2D sources (equal-power crossfading regional/danger/settlement music with sample bookmarking, visible-radius biome soundscapes, stereo-panned combat/footstep/work SFX, and contact-synced spell stems).
- **Verification & Tooling:**
  - **2,293 EditMode NUnit tests** runnable in Unity or headlessly via the .NET 8 runner in `Tools/EditModeRunner/`.
  - **Structured Observability:** [Diag.cs](../Assets/Scripts/Shared/Utilities/Diag.cs) emits queryable records exposed via Unity MCP (`diag_query`, `diag_count`, `diag_assert`).
  - **271 Scenarios** (`Assets/Scripts/Scenarios/Custom/`) + `Tools/PlayHarness/` (isolated standalone Mac builds driven with scripted inputs and state dumps) + 100+ Python/C# asset builders in `Tools/Live16x24/`.

---

# Part 2: Dialogue Quality & Voice Audit (Dry Comedy / Everyday Wonder)

Comparing the live conversation files side by side with [VOICE-CARDS.md](../Lore/Voices/VOICE-CARDS.md) reveals a stark gap: the game currently has **two completely different writing eras** living next to each other.

## 1. Where the voice already shines (the standard)

[VOICE-CARDS.md](../Lore/Voices/VOICE-CARDS.md) and the newer settlement Concerns ([SaltVault.json](../Assets/Resources/Content/Data/Concerns/SaltVault.json), [LastCounter.json](../Assets/Resources/Content/Data/Concerns/LastCounter.json)) already nail the deadpan comedic-uncanny sweet spot:

- **Pale Curation ([SaltVault.json](../Assets/Resources/Content/Data/Concerns/SaltVault.json)):** *"Last words: not witnessed. Index position: unrecorded, which is a shelf with very many people on it. Grief noted."*
- **Saccharine Concord ([LastCounter.json](../Assets/Resources/Content/Data/Concerns/LastCounter.json)):** *"The reason on the order is 'deliveries east of this point are not arriving'. The order doesn't say what is not arriving them... We still can't guarantee delivery past this point. We can guarantee the point."*
- **Voice Cards ([VOICE-CARDS.md](../Lore/Voices/VOICE-CARDS.md)):** *"Sit down before you fall down; falls damage the subject."* / *"We insure against the Hush now. Payout's triple if you can describe what took you. No one has collected."*

## 2. Where the live dialogue falls flat (and why)

The core NPC conversation trees that players actually bump into most often were written earlier—before the Phase 11–12 lore lock—and read like generic RPG exposition:

- **Saccharine Concord ([Factions.json](../Assets/Resources/Content/Conversations/Factions.json)):** Sounds like a chatty fantasy merchant giving a keynote (*"Every trade is a relationship... Ah, the grand tapestry of post-Felling society... Knowledge is the most valuable commodity."*). Almost no priced clauses, riders, disclaimers, or dry actuarial dread.
- **Pale Curation ([Factions.json](../Assets/Resources/Content/Conversations/Factions.json)):** Still reads like an older sci-fi/artifact-salvage draft (*"Pre-Felling manufacture, consistent with late-period industrial output... We set policy based on data."*). They barely talk like **body-preservation intake clerks indexing people by their last words**.
- **Villagers & Elders ([FriendlyNPCs.json](../Assets/Resources/Content/Conversations/FriendlyNPCs.json), [Villagers.json](../Assets/Resources/Content/Conversations/Villagers.json)):** Open with generic/Qud stock lines (*"Greetings, traveler. The roads have been dangerous lately."*, *"Live and drink, wanderer."*), still mention outdated terms (*"temporal distortions"*, *"five factions"*), and have **almost zero everyday folk-magic wonder**. Nobody is casually annoyed that their kitchen hearth-charm went out ten minutes early, bragging about a festival clover-bloom, or treating a deeply weird world as normal Tuesday errands.
- **Shopkeepers ([Shopkeepers.json](../Assets/Resources/Content/Conversations/Shopkeepers.json)):** Competent tutorial copy, but breaks tone with raw game-mechanic terms (*"Armor value stops teeth; dodge value stops everything else... Antidote before the jungle, burn salve before the ruins"*—even using legacy biome names).

## 3. What makes this register *actually* work (and the trap to avoid)

The best lines in the project land because of **sincerity meeting absurdity**, never winking irony:

1. **Bureaucratic corpse-filing (Pale Curation):** Funny because they are *genuinely polite and conscientious* while treating mortal grief as an intake-form defect. Never sarcastic, never cartoonishly evil—just *"Please don't bleed on the intake ledger; iron-gall stains look like amendments."*
2. **Mercantile apocalypse disclaimers (Saccharine Concord):** Funny because they aren't greedy villains—they're *consistent* accountants pricing unnameable dread like shipping insurance (*"Force majeure now includes un-naming, un-building, and third-party mycelial acquisition; see Schedule C"*).
3. **Everyday wonder (Spread / Sill / Catacomb folk):** The magic shouldn't feel "epic"—it should feel like **small domestic pride and neighborly gossip** (*"My sister spent all week coaxing yellow clover onto the wash-stone for the naming-day, and it held till dusk—longer than last month, thank the river"*), which quietly makes the Thinning heartbreaking when those little charms start failing.
4. **Cut exposition dumps; deliver lore through *friction*:** Instead of `"Tell me about the Falling-Due"` → 80-word essay, let an NPC mention the world only when it affects their invoice, shelf space, wet boots, or soup.

## 4. Recommended high-leverage starting pass

A focused **3-file rewrite** (preserving all node IDs, predicates, and actions so zero quests/tests break) would transform the player's first impression immediately:

1. **[Factions.json](../Assets/Resources/Content/Conversations/Factions.json)** — Rewrite `SaccharineEnvoy_1` (mercantile disclaimers, riders, priced lore) and `PaleCuration` (body-intake procedure, last-words indexing, sincere forms-over-feelings) to match their Voice Cards and purge the old `"late-period industrial output"` / `"temporal anomalies"` strata.
2. **[Villagers.json](../Assets/Resources/Content/Conversations/Villagers.json) & [FriendlyNPCs.json](../Assets/Resources/Content/Conversations/FriendlyNPCs.json)** — Replace generic `"Greetings, traveler"` / `"Live and drink"` + `"temporal distortions"` with grounded Sill/Spread folk voices full of small everyday magic, domestic dry humor, and subtle Thinning omens.
3. **[Shopkeepers.json](../Assets/Resources/Content/Conversations/Shopkeepers.json)** — Translate the mechanical advice into in-world craft/Concord/folk voice (and swap legacy `"jungle"`/`"ruins"` references to actual Spread/Sodden/Beating/Grovelands places).
