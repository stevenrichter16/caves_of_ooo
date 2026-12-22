# Wells and ordinary liquid flasks — next bounded increment

### Current settlement check

The main well in Sill and Wellmeet also checks its repair record through
`WellDrinkingService.SourceAvailable` at selection and commit. A fouled
well cannot supply drinking, a skin or a flask. The same rim explains
why. Recheck the bound site in the current world without creating it.
An ordinary well in a settlement can carry the settlement ID alone, so
the restriction follows the site binding. This preserves independent
wells, physical reserves and the existing oath rule.

Pour requests P at the rim for single measures, single vessels and groups.
Authored action shortcuts keep precedence. Carried tools skip C during
automatic assignment so trying to chat with a departed resident doesn't
pour the flask or scatter a repair ingredient.

### Prior qualification

Qualified after RegionalClay20261122; publication and current Mac are recorded
in the continuation. See [evidence](Verification/MachineSystems/WellFlasks20261122/README.md).
The original qualification below is historical; completed results follow it. Restored
Gleaners well9998 works for direct drinking and source-supported Waterskins,
but generic LiquidFlasks need a pool. The reader broadly promises vessel filling.
Use the existing water rules wherever practical vessels make the same request.

Independent source critique also found a related admission gap: generic flask
ValidSource currently accepts a positive pool-backed Well without checking its
structural repair or TentRightOath refusal. A correction must cover every Well-
backed flask source, not just pool-less wells. This is source review, not yet a
native RED reproduction in the original proposal. Corrected native REDb now
reproduces both broken-pool and oath bypasses (Act returned true),35cases with
23failures/12controls/0compiler errors. Keep unrelated non-Well pool/tray callbacks separate.

Bounded contract:

- Reuse WellDrinkingService.SourceAvailable and actor oath rules for every Well.
  Preserve literal no-Physics wells; reject ambiguous contained-source/Well owners.
- An attached water pool supplies finite quantity first. Empty pool never falls
  back to Stock. With no pool, positive Stock is finite,0dry,-1legacy endless;
  values below-1invalid. Do not invent a pool or change the source's existing tariff.
- One source unit becomes one flask-volume unit, matching waterskin charge units.
  Fill min(free capacity, available quantity); endless-1unchanged. Drinking relief
  remains separate. Empty or same-water flask only; never purify mixed water.
- Bind source/recipient identities, current Parts, custody, anchors, exact quoted
  capacity/amounts and repair/access/phase/safety. Revalidate after callbacks and
  before commit, including intentional exhaustion. No grants/static cached yield.
- Bounded debit/credit undo preserves independent injury, stock additions, drops
  and replacement Parts; diagnose unrepresentable raw mutations. Narrow native
  receipt bypasses blanket actor snapshot. Completion/audio/visuals follow commit.
- Preserve exhausted Well owners. No poured-pool retirement, new saved field,
  per-town dispatcher, forced upkeep, water scarcity retcon or hydration benefit.
- Existing WorldInteractionSystem.CollectToolRows projects AtEntity/InGroup Fill
  rows with exact Via owner into C menus. Declare OneAction explicitly for both
  pack and world menus. Identical counted flasks choose the intended member.

RED/countercases: finite3->flask3, endless-1->capacity, finite pool precedence,
dry pool/stock, repaired/broken well, oath refusal, frozen/ice/mixed water, literal
no-Physics source, same-water top-up, unlike/full/stacked recipients, ambiguous
owners, stale quoted amounts/Parts/anchors, outer veto, re-entry, independent
additions/injury/drop and source/output Part replacement. Existing ordinary
pool/tray transfer, Waterskin and direct-drink regression must remain covered.

Actual gate: reuse final earned3640 restored well but first capture the missing
generic-flask menu. After correction exercise real Inventory and C-menu member
selection/free cancellation; carry water to a useful existing cooling/crop use.
Finite stock requires a real finite source and normal F5/fresh Continue accounting;
the legacy endless Gleaners well cannot establish that gate. No fabricated thirst
or renewed repair bill. Independent source/gameplay review and current Mac follow
accepted implementation. This plan does not promote any full-machine gate.

Current implementation uses the bounded WellFlaskFilling helper and a dedicated
six-field quote (source ID, pool/stock kind, available units, vessel volume and
capacity). Legacy three-field Well fills refuse; ordinary non-Well pool/tray
commands stay intact. Native GREENe191/191 includes42new149adjacent. Independent
source review0P1/P2 requested nonthrowing late access/repair/phase guards; seven
such cases were added and pass. Additional GREENf222/223 has one legacy Waterskin
spill expectation that fails identically alone on committed ef5aecffe; it is
not a new regression and was not changed. Three mutants and actual after-play
remain pending. Initial REDa had a null Stacker fixture (fixed by attaching an
explicit two-unit Part). GREENc/d frozen fixtures used Masonry that refuses the
effect through ObjectStatusMatrix; final fixture is explicitly water-tagged and
asserts successful freezing. These fixture failures are excluded from defect
claims. A first navigation before trial remained outside Inventory/no item popup; its
capture/possible gear state is excluded and no save was made. Actual C-menu3640
at the restored well showed only Draw/Examine/PickCell and no flask-fill group.
Before after-play, resume the original earned3640 checkpoint afresh.

Finite source route qualification: FormationSelector's stable hash selects
TendrilFen at3.9, so do not walk there expecting a seep. Grovelands4.7 selects
Grove (index2); that recipe places a GroveSeep (Well+finite pool40) at its actual
planned focal cell. Approach through ordinary world-map travel, then verify the
actual generated owner/quantity/clear route before filling. This is source-guided
selection only; no route or source availability is claimed until actual play.

Completed actual play reached the real4.7 GroveSeep17170 with40finite water.
Native C-fill into exact2242 spent12, leaving28; fresh3930 persisted it. The
restored endless Gleaners well also filled selected2241from a counted two-flask
Inventory group, preserving2242andStock-1. Cancellation was free at both sources.
Carried finite-source water cooled the camp hearth with10units, retained/recovered
2surplus, and left seep28/otherflask12 unchanged. NormalF5/fresh4200 preserved
all measured source/receiver/fire/repair stock. Full three-page flask reader
accurately showed2/12 and supported uses without a new drinking action.
Native191/191, additional222passes plus the unchanged baseline failure, and
mutants6/13/3 qualify the bounded path; no new full-machine/economic/exposure
acceptance. Pool-less finiteStock3 remains native-only. No new saved fields or
source identity. Unloaded-fire chronology and full corrected regression stay open.
