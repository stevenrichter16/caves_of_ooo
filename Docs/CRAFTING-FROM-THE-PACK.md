# Crafting from the pack — forge and brew without a station

## Recipes subtab

### Recipe books

Every new build starts with one God Recipe Book. Older characters receive
the same weightless book in their pack on Continue or Quick Load. A
character who already carries a copy keeps it. The saved grant prevents a
second copy if the book is later dropped or sold. Choose **Read recipe
book** to learn all ordinary recipes. Learned recipes stay in the
character save after the book leaves the pack. Smaller books can teach a
list of stable recipe IDs. Study carries no ingredient or station cost.

New characters start with an empty Recipes list. Once learned, a recipe
shows its reference and requirements even with none of its materials in
the pack. Available actions still come from the existing inventory
providers, which check the exact ingredients, tools, stations and capacity
at use time. A reference entry is read-only. Variable crafts such as
weapon assembly and brewing get instructions for the method, while their
own panels still preview individual combinations. The older developer
Tinkering system keeps its own schematic learning and access rules.
Existing characters keep any recipes they already learned. Reading the
God Recipe Book unlocks the whole list.

Open **Pack & Equipment → Crafting → Recipes** to browse what you have
learned and see what the things you carry can make. The list groups work by weapon parts, medical
supplies, tools and gear, food, alchemy supplies, field supplies, materials,
reclamation and equipment work. Categories appear when there are recipes in them.
The list shows each crafted item's name, short stat and effect labels where
applicable, and whether the recipe is available. These labels describe the
output, so an unavailable meal can still show its healing and temporary bonus.
The selected item's full effects, inputs and requirements appear in the right
pane. On keyboard, **P** opens Recipes from Crafting and **Enter** makes the selected
recipe. The controller's **X** command menu offers Recipes, with **A** to
choose and make. Mouse users can select the tab and choose **Make**.

The original item action contributes each executable row, including its station or
tool requirements, losses, quantities and failure reason. The tab uses the
same command on the same carried entity and shares the inventory menu's
turn receipt. Cooking says **Cook stack** and previews the whole yield.
Food bonuses use the same prepared-meal rule as eating. Weapon
components describe their contribution to the finished weapon. Conditions
such as damaging hits, applying a proofing coat or triggering a trap travel
with their effects. When several products have effects, the preview names
the product that provides each one. Blueprint previews read the product
definition without creating items.
If a selected input becomes unavailable while the tab is open, the refused
row stays selected. Forge and Brew keep their ingredient picks and use
their own previews. Tinkering holds learned builds and modifications.

### Comparing equipment materials

Open **Crafting → Recipes → Weapons & armor**, or choose **Craft with** on an
ingredient. A recipe with several possible materials shows them together,
even if your pack is empty. The recipe must already be visible in that view.
Each binding has its own row, so comparing materials keeps the binding fixed.

Use **Space**, click a material, or choose a preview from the controller's
**X** menu. **Pack/need** counts usable loose supplies. The table compares
weight and either damage and penetration or armor and dodge. The selected
result shows how it differs from the usual material, what else you need and
where you can work. **F1** opens full details. The description gives a clue
such as bone's porosity. Specific uses appear when you can try them.

Browsing spends nothing and teaches no recipe. **Make** uses the original
inventory action and checks the supplies again. In **Craft with**, a choice
that would omit the chosen ingredient is for comparison only. A stored
ingredient still requires a separate transfer to the pack and review.

**2026-10-03 equipment discoveries:** the live picker now calls the striking slot **Heads / blades** and previews weapon family, signed penetration/hit modifiers and strength cap. Steel heads support learned LongBlades skills; geographically sourced mallet, hook-axe and counterweight blade heads offer distinct costs. The internal `Blade` slot and pack/station rules remain compatible. See [Equipment discoveries](EQUIPMENT-DISCOVERIES-DESIGN.md) for exact contracts, sources, saved-steel repair and verification. The historical panel sketches below describe the earlier layout.

> **Request (2026-08-10):** *"allow the player to forge weapons and create
> alchemical brews from their menu. instead of needing dedicated in world
> objects the player can craft from their inventory. plan out and design
> the UI first. then implement the full feature."*

Living doc per CLAUDE.md. Plan → verification sweep → UI design →
sub-milestones → implementation log.

---

## 1. What exists today (verification sweep)

Read before planning; every claim below is cited.

| Thing | Where | Shape |
|---|---|---|
| Forge gate | `ForgeWeaponCommand.cs:75` → `ForgePart.IsNearForge` | 3×3 adjacency to a `ForgePart` entity |
| Still gate | `BrewReagentsCommand.cs:109` → `AlchemyStillPart.IsNearStill` | same shape |
| Selection model | `CraftingMarkPart.cs` | per-item "set aside" mark; `CollectMarked(actor)` returns `MarkedSelection { Reagents, Components, Coatings, Weapons }` |
| Forge UI | `ForgePart.HandleEvent("GetInventoryActions")` | sectioned toggle rows on the **world-action menu**, one `>> Craft <<` button |
| Brew UI | `AlchemyStillPart.HandleEvent` | flat toggle rows + `brew the mix` |
| Forge math | `WeaponForgingService.ApplyComponentStats(weapon, bladePart, haftPart, bindingPart)` (private, :368) | derives stats from the three component parts **and nothing else** |
| Brew math | `BrewResolver.Resolve(...)` (:30) | **pure** — reagent property lists in, `BrewResult` out |
| Reagent data | `ReagentPart.GetProperties()` | `IReadOnlyList<BrewPropertyAmount>` |
| Batch paths | `TryForgeBatch`, `TryBrewBatch`, `GetMaxBatchCount` ×2 | already exist, already pure for the count |
| Inventory screen | `InventoryUI.cs` (4039 lines) | 80×45; tab bar at x=1/13/25/37; panels Equipment/Inventory/**Tinkering**/Abilities |
| Closest UI precedent | `RenderTinkeringPanel` (:2287) | divider at x=50, mode header `> Build    Mod`, scrolling list with `>` cursor, `<cost>` right-aligned, affordable=Gray / unaffordable=BrightRed |

### Three findings that shape the design

**1. Brewing already crafts without a station.** `BrewReagentsCommand.cs:109`
reads `if (!foodOnly && !AlchemyStillPart.IsNearStill(...))`. A food-only
mix is already legal anywhere. So "craft without a station" is not a new
concept being introduced — it is an existing exception being generalised.

**2. The result of a craft is predictable before you commit.**
`BrewResolver.Resolve` is pure and takes only reagent property lists.
`ApplyComponentStats` takes only the three component parts. **Both
outcomes can be computed without consuming anything** — which means the
new UI can show the player what they are about to make. Today they mix
blind and find out afterwards. This is the single biggest quality-of-life
win available here, and it falls out of the existing architecture for
free.

**3. Selection is already modelled and already shared.**
`CraftingMarkPart` marks live on the items, not on a station. A new panel
should be a better *view* onto the same marks — not a second selection
concept. Mark something at a forge, walk away, open your pack: it is
still marked.

---

## 2. Decisions (stated, not asked — veto any of these)

The request is unambiguous about the goal. These are the routine calls I
made to get there; each is cheap to reverse.

| Decision | Why |
|---|---|
| **A new 5th panel, `Crafting`** — not more Tinkering modes | Tinkering is *recipe-driven* (pick a known recipe from a list). Forging and brewing are *selection-driven* (assemble from what you carry). Merging them gives one panel with four modes and two incompatible interaction models. |
| **Stations are no longer required — but keep a real benefit: batching** | Craft-anywhere makes **one** at a time; standing at a forge or still unlocks **batch**. Every forge and still already placed in the world keeps a reason to exist, the code path already exists (`TryForgeBatch` / `TryBrewBatch`), and it costs nothing. The convenience the request asks for is fully delivered either way. |
| **Reuse `CraftingMarkPart`, add no new selection state** | One source of truth; the station menu and the pack panel stay in sync automatically. |
| **The panel previews the result** | See finding 2. This is the reason to build a panel rather than just deleting two gate checks. |
| **Keep the station menus working exactly as they do now** | Zero regression for a player who likes the current flow. |

---

## 3. UI design

80×45 grid, same conventions as every other panel: `>` cursor, `[x]`
marks, DarkGray chrome, White selection, BrightRed for "you can't".

### 3.1 Tab bar

```
Equipment  Inventory  Tinkering  Abilities  Crafting            Wt:98/240 $85 i7
```

`Crafting` sits at x=49. The existing header info block is right-aligned
and unaffected.

### 3.2 Forge mode — incomplete selection

```
Equipment  Inventory  Tinkering  Abilities  Crafting            Wt:98/240 $85 i7
────────────────────────────────────────────────────────────────────────────────
 > Forge    Brew                                 │  ON THE ANVIL
                                                 │
 ══ Blades ══════════════════════════            │   Blade    iron blade
 > [x] iron blade                     x2         │   Haft     oak haft
   [ ] obsidian shard                 x1         │   Binding  —
                                                 │   Quench   —
 ══ Hafts ═══════════════════════════            │
   [x] oak haft                       x3         │  ┌ RESULT ─────────────────┐
                                                 │  │                         │
 ══ Bindings ════════════════════════            │  │  Pick a binding to      │
   (none carried)                                │  │  finish the weapon.     │
                                                 │  │                         │
 ══ Quench (optional) ═══════════════            │  └─────────────────────────┘
   [ ] flask of burning oil           x1         │
                                                 │
                                                 │
────────────────────────────────────────────────────────────────────────────────
 space pick   enter craft   C clear   F/B mode   tab panel
```

### 3.3 Forge mode — complete, with a live preview

```
 > Forge    Brew                                 │  ON THE ANVIL
                                                 │
 ══ Blades ══════════════════════════            │   Blade    iron blade
 > [x] iron blade                     x2         │   Haft     oak haft
   [ ] obsidian shard                 x1         │   Binding  leather cord
                                                 │   Quench   flask of burning oil
 ══ Hafts ═══════════════════════════            │
   [x] oak haft                       x3         │  ┌ RESULT ─────────────────┐
                                                 │  │  iron sword             │
 ══ Bindings ════════════════════════            │  │                         │
   [x] leather cord                   x1         │  │  Damage    1d6+2        │
                                                 │  │  Pen       3            │
 ══ Quench (optional) ═══════════════            │  │  Weight    8            │
   [x] flask of burning oil           x1         │  │  Quench    burning      │
                                                 │  └─────────────────────────┘
                                                 │
                                                 │   At a forge: batch up to 2
────────────────────────────────────────────────────────────────────────────────
 space pick   enter craft   C clear   F/B mode   tab panel
```

The `At a forge:` line is the station's advertisement. Standing at one it
reads `Batch up to 2  [shift+enter]` in BrightYellow.

### 3.4 Brew mode — the mix resolves as you pick

```
   Forge  > Brew                                 │  IN THE MIX
                                                 │
 ══ Reagents ════════════════════════            │   bloodroot
 > [x] bloodroot                      x3         │   ashcap
   [x] ashcap                         x2         │
   [ ] glowmoss                       x1         │  ┌ RESULT ─────────────────┐
   [ ] rot cap                        x4         │  │  tonic of healing       │
                                                 │  │                         │
                                                 │  │  Healing        6       │
                                                 │  │  Poison         2       │
                                                 │  │                         │
                                                 │  │  drink  heal 6          │
                                                 │  │  throw  splash, poison  │
                                                 │  └─────────────────────────┘
                                                 │
                                                 │   At a still: batch up to 2
────────────────────────────────────────────────────────────────────────────────
 space pick   enter brew   C clear   F/B mode   tab panel
```

**Picking a third reagent updates the RESULT box before you commit.** That
is the feature. Alchemy stops being a slot machine.

### 3.5 Keys

| Key | Does |
|---|---|
| `F` / `B` | Forge mode / Brew mode (mirrors Tinkering's `B`/`M`) |
| `↑ ↓` / `K J` | move the cursor, skipping inert section headers |
| `space` | pick / unpick the item under the cursor |
| `enter` | craft one |
| `shift+enter` | craft a batch — **only at a station** |
| `C` | clear every pick |
| `tab`, `← →` | panel navigation (existing convention) |

### 3.6 Layout constants

Mirrors the Tinkering panel so the two read as siblings.

```
CRAFT_DIVIDER_X   = 49     // vertical rule
CRAFT_LIST_START_Y = 4
CRAFT_LIST_END_Y   = 40
CRAFT_ANVIL_X      = 51
CRAFT_RESULT_Y     = 12
```

---

## 4. Sub-milestones (smallest blast radius first)

Each ships one complete testable behaviour and commits independently.

### C1 — Pure preview services 🔑
Extract `WeaponForgingService.PreviewForge(bladePart, haftPart, bindingPart)`
returning a `ForgePreview { DisplayName, Damage, Penetration, Weight, … }`
by refactoring `ApplyComponentStats` to write *from* that struct — so the
preview and the real forge cannot drift, because the forge computes the
preview and then applies it. Add `BrewingService.PreviewBrew(reagents)`
wrapping the already-pure `BrewResolver.Resolve`.

**Invariant:** what the panel shows is what the craft produces. Tested by
forging and comparing the produced weapon's stats to the preview.

### C2 — Ungate the commands
`ForgeWeaponCommand.Validate` and `BrewReagentsCommand.Validate` stop
requiring a station for a single craft. Batch keeps the station
requirement. Diag records the station-vs-pack provenance so
`diag_query category=craft` can answer "where was this made?".

**Counter-check:** batch without a station still refuses, with a message
naming the station.

### C3 — The Crafting panel: navigation + selection
New `PANEL_CRAFTING`, tab-bar entry, mode switch, sectioned list built
from the carried items, cursor that skips headers, `space` toggling
through `CraftingMarkPart.Toggle` (the same marks the station menu uses).
No crafting yet.

### C4 — The RESULT box
Wire C1's previews into the anvil panel. Incomplete selections explain
what is missing rather than showing nothing.

### C5 — Craft from the panel
`enter` executes through the existing commands and `InventorySystem.ExecuteCommand`
— no bypassing the pipeline. `shift+enter` batches when at a station.
Rebuild + re-render after, so the list reflects consumed items.

### C6 — Adversarial sweep + cold-eye + both audit angles
Surfaces this feature touches: state atomicity (partial craft), stacking
(picking one of a stack of 3), cross-system (marks shared with the
station menu), boundary inputs (empty pack, cursor past end), anti-exploit
(craft with items dropped mid-selection). Well over the two-surface gate.

### C7 — Live PlayMode verification
The panel is visual; EditMode cannot prove it renders. Per CLAUDE.md this
is where the honesty bounds get written.

---

## 5. Performance

Two of CLAUDE.md's triggers apply.

- **The panel rebuilds only on change.** Selection toggles and mode
  switches call `Rebuild()`; render is otherwise a pure redraw of cached
  rows. No per-frame inventory scan.
- **No allocation in the render path.** Row list is a member, cleared and
  refilled in `Rebuild`, never `new`-ed in `Render` — the pattern the
  Tinkering panel already follows.
- **Preview is computed in `Rebuild`, not `Render`.** `BrewResolver.Resolve`
  allocates a result; calling it per-frame would be the exact
  cache-miss-is-expensive anti-pattern `Docs/PERF-FOUNDATION.md` warns
  about.

---

## 6. Observability

| Gate | Record |
|---|---|
| Craft succeeds from the pack | `craft` / `Crafted` — `{ kind, atStation:false, inputs, output }` |
| Craft succeeds at a station | same, `atStation:true` |
| Batch refused away from a station | `craft` / `CraftRejected` — `{ reason:"batch_needs_station" }` |
| Selection incomplete on enter | `craft` / `CraftRejected` — `{ reason:"incomplete_selection", missing }` |

`craft` must be added to `Diag.DefaultOnCategories` or every record is
silently dropped — the exact trap the `spell` category hit in SM7.

---

## 7. Implementation log

### C1 — pure preview services ✅

`WeaponForgingService.PreviewForge(blade, haft, binding)` → `ForgePreview`
and `BrewingService.PreviewBrew(reagents)` → `BrewPreview`. Both consume
nothing, create nothing and log nothing.

**The anti-drift design.** The real forge does not compute stats
separately any more: `ApplyComponentStats` now calls `PreviewForge` and
copies the answer onto the weapon. Brew naming routes through a shared
`ComposeBrewName`. So a preview that disagrees with the product is not a
bug to be fixed later — it is unreachable. A panel that promises 1d6+2
and forges a 1d4 would cost more player trust than the whole feature is
worth, and that is the one failure mode a preview feature has.

Pinned by `PreviewForge_MatchesTheWeaponForgingActuallyProduces` (forges
for real, compares seven fields) and the brew equivalent, plus a purity
counter-check that previewing five times touches nothing in the pack.

**RED confirmed as a compile error** before any production code — and it
paid immediately: it surfaced that `TryBrew` takes six parameters, not
the five I had written.

**Two fixture corrections from the first run**, both mine, neither a
product bug:
- `BrewRuleRegistry` must be initialised in `SetUp` or every mix resolves
  to nothing.
- Reagents carry *input* properties in lowercase (`heat:2, combustible:3`)
  which rules then map to *effects*. I had invented `Healing:4`, which is
  an output, not an input. Fixture rewritten against real reagent data.
- `CollectionAssert.AreEquivalent` on `BrewPropertyAmount` compares
  references — the type is a class with no value equality, so that
  assertion could never have passed. Now compared by value.

### C2 — stations stop being required ✅

A single craft works anywhere; a **batch** still needs the forge or the
still. The convenience the request asked for is fully delivered, and
every station already placed in the world keeps a reason to exist.

Brewing already had the shape of this exception —
`BrewReagentsCommand.cs:109` let food-only mixes brew in the field — so
this generalises an existing rule rather than inventing one.

**Four existing tests failed, exactly as they should have**, because
they encoded the old contract. Rewritten to pin the new one, each paired
with a batch counter-check that keeps C2 honest:
`ForgeBatch_AwayFromForge_StillRejected_AndNothingConsumed` and
`NoStill_BatchBrew_StillRejected_NothingConsumed`. Without those, ungating
one craft would have quietly ungated all of them.

`Forge_NullZone_RejectedLegiblyNotCrash` became
`Forge_NullZone_ForgesFromThePackWithoutCrashing` — a pack craft never
consults the zone, so a null one is irrelevant rather than a rejection.
The no-crash guarantee is the part that still matters and is still
asserted.

### C3–C5 — the Crafting panel ✅

Fifth panel, `PANEL_CRAFTING`, in `InventoryUI.Crafting.cs` (partial
class, so the 4000-line `InventoryUI.cs` does not grow). Sectioned
selection list on the left, the anvil and RESULT box on the right,
`F`/`B` to switch mode, `space` to pick, `enter` to craft,
`shift+enter` to batch, `C` to clear.

Selection routes through `CraftingMarkPart.Toggle` — the **same** marks
the forge and still menus use, so a kit set aside at an anvil is still
set aside when you open your pack a zone later. No second selection
model.

Previews are computed in `Rebuild`, never in `Render`: `PreviewBrew`
allocates, and calling it per redraw is exactly the
cache-miss-is-expensive anti-pattern `PERF-FOUNDATION.md` warns about.

### C8 — the whole screen, restyled ✅

*(User request mid-implementation: "i want it to look like this mockup" —
the entire screen, not just the new panel.)*

`InventoryUI.Chrome.cs` holds the shared visual language as panel-agnostic
helpers — `DrawSectionRule` (`══ Title ═══════`), `DrawTitledBox`
(`┌ TITLE ─────┐`), `DrawPickRow` (`> [x] name      x3`), `DrawLabelled`,
`DrawKeyHints`. Every rule about how the screen looks lives there once.

Applied outward from Crafting:
- **Inventory** — category headers became section rules instead of bare
  yellow text.
- **Tinkering** — `│` divider matching Crafting's, the same two-tone mode
  header, a section rule over the recipe list, and the bit locker in a
  titled box.
- **Equipment / Inventory / Abilities** — key-hint legends on the footer
  row, so every panel tells you what it can do.

One layout bug caught while writing it: the bit-locker box was fixed at
height 8 while its contents are 12 bit rows, so the bottom edge drew
through the last four. Sized to content.

**Honesty bound:** EditMode proves this compiles and that nothing
regressed. It cannot prove the screen *looks* right — that needs a Play
session and eyes.

**Later change (S42):** weapons, armor, tools and camp goods from the Tinkering list are made here too, from carried
materials. See SYSTEMIC-DEPTH.md.
