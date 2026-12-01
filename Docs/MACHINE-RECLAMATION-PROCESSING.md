**Current status —2026-11-17 06:38UTC:** M3a bounded reclamation/cold-dressing loop accepted through native checks, ordinary gameplay and independent source/gameplay/visual reviews (0remainingP1/P2). Published1237eae9f with current Mac actual processing/assembly/travel/freshreload delivered; none of the twelve complete machines or regional raw-material chain is accepted. Historical draft continuations below are superseded by the final acceptance section.

# Reclamation and regional component processing

Status: M3a is accepted and published at `1237eae9f`; current Mac delivery is recorded in `9dd99383a`. The finite process registry, retained quotes, Part policies/events, transactional actions and optional fresh find passed native checks, ordinary play and independent review. Reclamation and regional processing remain the active priority. Capstan and culture implementation are parked. The regional raw-material chain and all twelve complete-machine gates remain open.

Standing user constraint: this slice must add reusable recovery/processing choices to an interactive world. Its demonstration find must not become a required one-tool puzzle or a progression key. Preserve carrying, keeping, selling, ordinary crafting and existing acquisition alternatives where supported. Explicit finite source manifests authorize outputs; they do not justify arbitrary refusal of otherwise supported world interactions. Demonstrate genuinely useful competing outcomes, including ordinary alternatives, before acceptance. Apply the open-interaction acceptance criteria in MACHINE-SYSTEMS-DESIGN.md.

## Player problem and smallest useful loop

A discarded extraction tool offers a choice between keeping its specialized workmanship and recovering flexible iron stock. The existing Cinderhook head is a hard-hitting, inaccurate cutting axe component (1d8, -2 hit). The existing iron spike is a lower-damage piercing point (1d4, +1 penetration). These are different equipment choices, not a new linear quality ladder. The current smith and ordinary pack crafting remain alternatives. Reclamation is a substantial value sacrifice: canonical head+fieldhaft basevalue45 versus spike+timber11. Actual play demonstrated piercing combat, a preserved cutting-axe alternative, and trade quotes of 16 drams intact, 15 for head plus haft, and 3 for point plus haft at the same tinker. This establishes a bounded choice, not general economic balance. One spike cannot complete existing two-spike repairs; do not claim machine repair from one find.

Accepted finite conversions:

| Operation | Consumed source | Physical outputs | Work |
| --- | --- | --- | --- |
| Dismantle | One explicitly released damaged extraction tool | One Cinderhook head and one field haft | One supervised forge action |
| Reclaim | The same source, irreversibly excluding dismantling | One recovered iron blank and one salvaged timber | One supervised forge action |
| Dress point | One recovered iron blank | One existing IronSpikeComponent | One supervised forge action |

The damage is the failed binding or mounting of this authored find; its head and short haft are sound. Dismantling does not silently repair either component; reclamation sacrifices the haft’s shaped form for timber. No additional repair-back-to-original-weapon branch is promised in this pilot. Existing timber-to-field-haft and cord-to-binding recipes complete either choice through ordinary assembly. Reclaimed stock has potential uses through the registered conversions only, not arbitrary material substitution.

The iron blank weighs 3, matching IronSpikeComponent. The released source weighs 5; both recovery modes return 4 in carried weight and disclose the spent fastening. Equal inventory weights are not proof of exact physical mass conservation. Material identity and declared recipe units are separate from weight. Actual vendor quotes preserve selling the intact find as an alternative; no buy/process/resell profit loop was demonstrated. The discarded tool and blank are new authored content admitted in this slice, with no claim to broader metallurgical canon.

### Cold dressing at a separate anvil

The existing point process can also use an intact adjoining anvil and one
sound hammer carried loose or already wielded. It preserves the same blank, one-action
cost, iron spike and pack destination. The forge method remains the first
choice within reach. A warhammer and an assembled peat-packing mallet qualify.
Neither a loose head nor a generic cudgel qualifies. The anvil offers only cold
dressing of this blank. It supplies no heat, dismantling or general forge work.

The exact anvil, actor, hammer, assembled components and blank are captured in
the existing process quote. Visibility, access, custody and readiness must
survive execution and its callbacks. Finish once or leave the source and output
unchanged. Wielded tools use the actor's valid hand slots. Losing or changing
the quoted grip stops the action. Existing anvils gain only the stateless capability on load, without
creation replay. Mundane metalwork follows the material culture documented in
`Lore/History/08_MaterialCulture.md` and leaves lore and faction ownership intact.

The guided seed 64 player carried the earned peat mallet from Peat Works to
Cinderhold, took the released tool and reclaimed it at the ordinary forge.
The earlier inventory row refused work beside anvil `11661` at tick 1180.
Fresh Continue exposed the new anvil action on that same body. One action
made the spike and retained the mallet. The player used the spike, reclaimed
wood and a binding cut from a bought offcut to make hand bellows. Two fresh
Continues kept the spike and the later bellows, respectively.
[Evidence](Verification/MachineSystems/AnvilColdDressing20261126/README.md)

The December 1 Cinderhold baseline reclaimed the original released tool,
shaped its recovered timber, and braided a carried cord. These parts and
the head from Peat Works made a sound field-hafted mallet. The old anvil
offered the same blank while the mallet was loose. Equipping the mallet
removed that offer from the anvil menu. The new receipt keeps track of
the exact tool and grip without changing the ordinary forge option.
[Wielded mallet playtest](Verification/MachineSystems/AnvilWieldedHammer20261201/README.md)

## Source corrections and boundaries

- CinderhookAxeHeadComponent explicitly declares Iron. It cannot become SteelBladeComponent through this process. Existing metal-equipment repair consumes a steel blade; an iron blank is not an equivalent repair input.
- IronSpikeComponent is an existing Blade-slot item with Piercing; do not claim a particular skill-family benefit beyond its current declared attributes without inspecting actual skill admission.
- SerratedEdgeComponent occupies the Binding slot but is a finishing kit, so slot names cannot establish a physical substance or recovery quantity.
- MaterialPart is reactive identity and CompositionPart is repair categorization. Neither supplies a salvage manifest, alloy recipe or recoverable mass.
- These are cold dismantling, cutting and dressing operations under the existing supervised forge-work contract. No melting, alloying, ore refining, heat source, finite fuel or elapsed processing is implemented or implied. Those need a later useful process and accounting contract.
- Existing WeaponSalvagePart already reconstructs the recorded head and haft blueprint types, losing bindings and improvements. Preserve that behavior; it is not evidence of instance-preserving component custody. The new find must state its authored recoverable products honestly rather than pretend to contain concealed physical child entities.

## Shared architecture at the pilot's scale

Use a validated JSON ProcessDefinition registry, an opt-in input Part containing stable definition IDs, a pure planner/preview, and one transactional executor. Two fixed content contracts suffice: one find-recovery contract with two mutually exclusive modes, and one blank-to-point process. These operations accept a single exact source blueprint/count and up to two explicit output blueprints/counts. Syntax loading validates IDs, duplicate definitions, positive bounded quantities and supported work capability atomically. A separate mandatory factory-admission pass validates every source/output blueprint as portable content before the planner returns a quote. A syntax-only definition is never execution authority. Unknown definitions refuse without spending anything. Do not build an arbitrary recipe scripting language, mixture engine or generic background simulation.

The source definition authorizes its recovery choices; common Item/Metal tags do not authorize reclamation. A machine supplies a verified work capability, and a registered process consumes specific physical inputs. The pilot can use existing ready-forge admission through ForgeWorkReceipt; a second distinct process/station is required before introducing a broad capability hierarchy. Preserve NPC service permission and all existing ordinary crafting behavior.

The preview and executor resolve the same immutable process plan. Include source ID/count, station, output types/counts, spent fastening, action cost and destination. Execution must pin recipe identity, actor/source/station identity and Parts, custody, quantities and merge recipients through callbacks. Build outputs and verify capacity before payment; rollback must remove moved/merged/split outputs before restoring quantities. Reuse InventoryTransaction/InventoryTransferSnapshot and correct discovered gaps rather than duplicate a second inventory engine. Never move M2a-only safeguards blindly into unrelated paths without countercases.

Each operation succeeds once, pays one ordinary scheduler action, and consumes its source once. Cancellation/refusal is free. No timed job, unloaded tick or wall-clock production. Save/load cannot regenerate the find or pending outputs. Product quantities use existing Stacker semantics; differing instance state must not be erased by merging. Generic processing inputs are not universally craftable merely because they share a name or MaterialID.

## Fresh content and visual scope

Proposed single optional released discard at Cinderhold workshop relative work.X+12, work.Y+6. Seed704860946 gives62,8. It must be included before generation receipts and furnishing reservations, remain off the entrance/service routes, and omit only its optional packet if dependencies fail. Never retrofit cached towns. Normal smith stock, prices, tray, anvil, forge, quests and ownership remain unchanged.

The actual baseline at62,8 is sole StoneFloor12078, visible/explored, player62,7, tick2720HP40. BeforeEntryCheckpoint2390 from ContainedOilBaseline remains the future fresh generation source. ReclamationBaseline/SiteCheckpoint is a cached no-retrofit control. Inspect all plan variants/reservations before placement; one viewport does not establish generation admission. Reuse approved part/material artwork only after an independent visual fit review and strict world/reader admission; no new asset or parked forge art is approved by this proposal.

Lore authority remains Lore/README, Bible/SecondSpine and Mystery Ledger. Regional workmanship/extraction and exchange can support a released tool discard, but its precise name, release text and process voice need a scoped source/lore review. No communal service becomes abandoned salvage.

## Gates before implementation acceptance

1. Independent bounded design/source/economy critique; verify actual material identities, output use, station contract and fresh position. Resolve route/ownership/visual decisions.
2. Native RED for registry/planner definitions, both mutually exclusive find branches, point conversion, paid/free actions, capacity, stacked units, station/actor/source mutation, merge/split/foreign custody, reentry and save/load.
3. Smallest implementation and fresh optional packet; relevant ordinary salvage, preparation, forge, repair, trade and persistence regressions. No repeated accepted oil acquisition/delivery.
4. Actual GameBootstrap acquisition/readers/cancel, both recovery branches, component assembly/equip/use outside the process, trade countercase, travel/fresh reload and cached no-retrofit. Tests and offline previews are not actual play.
5. Independent source/gameplay/visual review, exact records/commit/push verification, current Mac at a coherent milestone. No full reclamation forge or raw-ore processing acceptance merely from this pilot.

Independent bounded design/source critique2026-11-17:0 concreteP1/P2 after fixed-manifest/no-original-ID claim, soundhead/haft with failedbinding, value-sacrifice disclosure and coldworking/weight-accounting corrections. PreparationActions.Transform does not already provide complete final callback participant validation; executor must add it and nativeRED controls before admission. Actual usefulness/production acceptance remains pending.

## Draft progress —2026-11-17 04:04UTC

The uncommitted runtime scaffold contains MaterialProcessRegistry, MaterialProcessInputPart and MaterialProcessPlan. It has no default catalogue, process menus, action dispatch, executor, new item blueprints or furnishing changes. The input Part is authored permission only. Native plan fixtures explicitly add it to a test Dagger; normal Daggers are unchanged. Read-only plans pin the exact registry definition, actor/source/forge, source quantity/weight/Parts and station blueprint/cell/Parts. They cannot replace executor permission, claims, canonical output validation, transfer/capacity receipts, callback cleanup or action scheduling.

Native sequence: initial16 RED then16 GREEN; factory/two-output review controls gave7 failures among24 then24 GREEN; planner16 RED then40 combined GREEN. Independent final source review found three P2s: null blueprint dictionaries, effective Solid-tag physics, and unpinned forge blueprint. Saved Unity review-red.xml records43pass/7fail; final-green.xml and job2dbc9d35e09f422399eece6b9d748824 record50/50 GREEN. These receipts overlap and must not be added. The final bounded read-only source review has0 remaining concreteP1/P2; no gameplay acceptance is inferred.

MCP test startup had two timeouts and one stale-assembly combined run, all excluded from success evidence. The review timeout's actual Unity XML was separately preserved before changes and establishes the seven intended failures. Before later writes/runs, check the package's existing TestRunnerApi.IsRunActive through read-only reflection as well as compilation and loaded types; the MCP completion callback can precede test cleanup. No new operator tool was introduced.

Independent placement/lore review supports work+12,+6 across all authored room sizes, with an independently optional profile/reservation entry and unchanged accepted tray/services/routes. Concord release wording can identify a failed mount, sound head and haft, and an explicitly written-off find. Existing Cinderhook frame30 is a plausible tool reuse; no approved unfinished blank image was found, so blank presentation remains open. Actual usefulness and vendor comparisons remain acceptance gates:45-value preserved workmanship versus11-value spike+timber is a substantial sacrifice, not economic parity.

NEXT write native RED for the smallest transactional executor and both exclusive branches before adding dispatch/content. Cover exact output templates, quantity/capacity, committed-only scheduler payment, before/after veto, forge/source/actor mutation, merge/split/foreign custody, reentry, rollback and replacement-save controls. Then implement independent optional fresh content, resolve truthful presentation, and perform actual acquisition/both branches/ordinary assembly/equipment use/trade/travel/reload/no-retrofit and independent reviews. A later regional raw-material chain is still unqualified; the proposed reclaimed blank is not raw ore. Do not repackage existing timber-to-haft as a new processing milestone.

## Implemented draft continuation —2026-11-17 05:19UTC

The user made composable Parts/capabilities/common events and common-sense interaction a whole-game design principle, covering NPCs and objects as well as machines. It is saved in CLAUDE.md and SYSTEMS-DESIGN-PRINCIPLES.md. Reclamation/processing retains the immediate focus; capstan/cultures remain parked.

The executor and default data now exist. Three finite definitions consume released tool -> canonical head+haft OR ironblank+timber, then blank -> existingIronSpike. FindValue46, preserved components45; blank8 -> spike8. Source and blank blueprints have readable action/loss labels and full descriptions. Existing normal pack recipes and weapon salvage remain. Fresh Cinderhold independently opts into one source at work+12,+6 before reservations; accepted tray/services/routes remain separate. No cached retrofit. The core process service has no zone or authored-site gate; native arbitrary locations and a non-player actor use the same contract.

Modularity implemented: registered Part-owned payload policies; separate creation-safe policy admission; explicit live-instance behavior policies; BeforeMaterialProcess veto and committed-only MaterialProcessCompleted events on actor/station/source. A transient retained quote pins original recipe, source quantity, station and immutable output templates/metadata/policies through callbacks. Payment/custody/rollback remain in one shared transaction. Yield/cost modifier contributions and propagation of arbitrary component effects are NOT implemented; they need a validated quoted plan, not a post-payment mutation shortcut. Instance behavior is preserved by refusing implicit stacking/cloning until a safe equivalence/clone contract exists; canonical plain input stacks retain normal stacking/separation. NPC autonomous decision-making is not added merely because a non-player actor can use the service.

Native evidence: actions22 genuineRED, first20/22 (two new fixture foreign-zone errors corrected after Zone.AddEntity source check), quote5/29RED, then31/31; optional content4/27RED; source/creation/dependency review8/45RED. Final combined294/294 includes100 current feature checks and194 adjacent regressions. Earlier86/194/289 and other receipts overlap; do not sum them. Finaljob b6c1c245446a438098a3a29e65314ea8, duration25.263s is native-suite time, not gameplay performance. Direct clone/separate and malformed portable-output controls were added as regression controls; do not claim separate RED receipts for those five cases. Independent final bounded source rereview has0remaining concreteP1/P2. No native/offline result establishes actual play.

NEXT ordinary GameBootstrap from ContainedOilBaseline/BeforeEntryCheckpoint2390HP40 WorldMap36,9 (no cached6.6), Enter -> Cinderhold, inspect/acquire fresh releasedtool around62,8, then walk to ready forge55,5. Capture reader/action choices, cancellation/refusal and exact tick cost. Separate earned-checkpoint branches must demonstrate dismantling versus reclamation, actual existing component assembly/equip/use, vendor value comparison, interruption, travel/F5/fresh Continue and the retained ReclamationBaseline cached no-retrofit control. Resolve actual source/blank world+reader presentation; source slash/blank bar currently use legacy glyph fallback, no new icon art is accepted. Existing Cinderhook frame30 remains a possible reviewed reuse. No ore/heat/smelting/background-job/full-machine acceptance. After actual source/gameplay/visual review and relevant checks, exact owned commit/push and current Mac milestone delivery remain required.

## Bounded M3a acceptance —2026-11-17 06:38UTC

Actual evidence is [ReclamationActual/README.md](Verification/MachineSystems/ReclamationActual/README.md). Earnedseed704860946 fresh ordinary Cinderhold produced releasedtool13538 at62,8. Acquisition/readers/cancel and three transformations paid exactly one ordinary action each: dismantle2770→2780 creates head+haft; exclusive reclaim2770→2780 creates ironblank+timber; point2780→2790 consumes blank into existingIronSpike. Cancellation/inspection at2770 is free; away56,9 action menu has onlyExamine/Drop. No asynchronous job exists: callback interruption/rollback is native evidence, while cancellation/leaving unstarted work is actual evidence.

Both branches connected to existing systems outside this service. Preserved head+haft plus normally purchased binding produced/equipped a Cinderhookaxe1d8; actual axe4 plus separatefist2 attacked a scrabbler, incoming16then9 left15HP, ordinary travel6.6↔7.6 and F5/freshContinue3440 retained axe13679. Reclaimed timber shaped into a fieldhaft away from the forge; point+haft+normally purchased binding produced/equipped a shortblade1d4/+1PV/+1Hit/Piercing. Actual point8 plus separatefist2, incoming15 left25HP; travel and F5/freshContinue3890 retained equipped point weapon. Neither branch claims a kill or guaranteed upgrade. Existing assembly/equip showed no additional TickCount and is not reported as new paid work. Starterdagger, tonics, ordinary packcrafting and other services remain.

Actual same tinker offered intactfind16, preservedhead14+haft1, reclaimedpoint2+haft1. No intactsale was performed; this is a price comparison. Normal binding23 was acquired in each branch by book10+13drams, leaving2. Keeping/selling the intactfind is a practical option; reclamation trades shaped workmanship for another use, rather than printing profit. General economic balance is not established by this one transaction.

Fresh process cached SiteCheckpoint2720 still had zero ReleasedExtractionTool and soleStoneFloor12078 at62,8. No cached towns were deleted/retrofitted. Fresh-process no-input-return probes supplement both equipped-reader images. Isolated roots archived before cleanup; normal saves/preferences and84 foreign tracked paths hash-exact after restoration.

Actual play found a P2: long selected action labels clipped the stated losses/payment. Added bounded selected-action preview in the shared inventory ledger: long prefixed rows reserve6 choices and73columns×4lines; short menus retain9, command/index/hit mapping unchanged. Native2RED then27/27GREEN plus2strengthenedcontrols (28distinct UIcases across overlapping receipts), actual full quote screenshots, independent source0remainingP1/P2. Direct shortcut/mouse execution is unchanged; preview is not a mandatory confirmation. Four-line overflow uses visible ellipsis. Legacy source slash/blankbar are legible with full readers; blank glyph is cosmetic debt, no new art or parked forge presentation admitted.

Retain final mechanics294/294 (100feature+194adjacent) and UI evidence separately; do not sum overlapping runs. Independent final source and both actual branch/control reviews found0remainingP1/P2. No per-frame processing simulation or elapsed jobs added; native25.263s is suite time, not gameplay FPS. Actual Editor1280×800 was usable, but no hardware performance qualification is claimed. New-process moved/repaired-rig actual play is not claimed; existing rig regressions and generic station contract are retained.

NEXT publish exact owned implementation/records and verify upstream, then current Mac actual recovery/process/equip/movement/travel/F5/freshContinue at the coherent milestone. After delivery, qualify one regional raw-material chain into an existing useful component. Verify authored finite source, acquisition, ownership, composition and current consumers; compare ordinary alternatives before choosing the process. Do not call manufactured recovered blank raw ore, infer stock from Material/Composition, turn iron into steel, or add heat/jobs before an evidenced need. Capstan/cultures stay parked; general quoted yield/cost modifiers, arbitrary effect propagation, complete machines and NPC autonomous planning remain open.

## Publication and current Mac —2026-11-17 06:55UTC

Accepted implementation1237eae9f pushed and verified against remote main. Current Mac same source completed actual recovery→point/awayhaft→ordinarybindingbarter→existingassembly/equip→worldmap/reentry→F5/freshContinue3230HP40 at56,12 with equippedresult/2drams/28weight. Independent delivery0remainingP1/P2,186packagefiles/665effectivepins and60500snapshotobjects/84prior dirtyfiles/normalstates restored. See [Batch1237EAE](Verification/MachineSystems/Batch1237EAE/README.md); excluded olderAXrelaunch and shutdown diagnostics disclosed. NoLinux/Deck/FPSclaim.

Next regionalchain qualification is pending source/design review, not implemented. Source correction: Tepuibone already has shape_head into existingTepuiboneHeadComponent, alongside ordinary timber/cord recipes; do not add a duplicate or claim it as new processing. Potential hide/stave provenance loops require genuine rawmaterial/source/consumer/cost/alternatives qualification first. Do not implement from candidate prose.

## Field recovery from the rebuilt Peat Works mallet

The ordinary field cut now admits the existing plain knotflax binding as
well as leather. Unequip the weapon and select it with a separate sound
cutter. One action releases one ordinary recorded head. It spends the
assembly, haft, binding and enhancements. A working forge can also save
the haft. Advanced lashings keep their existing forge route. The actual
Peat Works trial cut the exact earned cord-bound mallet and kept the cutter
and both measures of repair clay through a fresh Continue.
[Peat Works playtest](Verification/MachineSystems/VentAndCord20261126/README.md)

### Forge recovery readiness

The pack uses the shared recovery-station check before it offers to
return a head and haft. If a visible adjacent rig is faulty, the pack
points to repair. Field cutting stays available on its own terms.
Reading or choosing the unavailable row spends nothing. At Peat Works
the player patched the exact rig, then found both methods on their
original mallet. Continue kept that choice.
[Peat Works readiness playtest](Verification/MachineSystems/ForgeRecoveryReadiness20261126/README.md)
