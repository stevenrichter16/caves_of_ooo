# Field-use native witness

Registered December 2, 2026 UTC before source implementation. This is a scripted
native-input observation, not a human comprehension or enjoyment trial.

## Question and prediction

Can the two new rules be exercised with ordinary prerequisites, meaningful
opportunity costs, readable menus and lasting consequences in the real game?
The Classic starting dagger should cut a naturally generated allotment stand
into one cord; the cord should become one bandage. Spending that bandage to
clean a controlled oil coat must leave an independently applied bleed alone.
The same original dagger should subsequently work as a recoverable clattering
decoy, temporarily giving up the player's equipped weapon. A quiet sound hunter should leave a blocked hush-lined corridor to approach
its landing square, making an actual crossing possible. Audible living prey
retains priority in logic tests; native footstep perception is observed without
overriding the existing one-tick hearing window or speed115 scheduling. Saving/loading must retain depletion, item
identity and the creature's remembered sound without replenishing supplies.

Failure observations: source absent or unobtainable with the real starter kit;
menus do not expose the intended work; successful actions cost no time or
silently spend a different item; cure/cleanup conflation; a hunter cannot hear
the throw, chases the hidden item, or ignores a nearer audible hostile; save
reload replenishes the spent stand/bandage or duplicates the thrown dagger.
Retain failed receipts and revise the fixture or design only after identifying
which premise failed.

## Scope and disclosed setup

`DesignLabFieldBatch` runs only in a project with `.design-lab-verification`,
using the existing save/preference/scene isolation wrapper. `DesignLabFieldPlayer`
starts a normal Classic character at fixed seed 64. It preserves the generated
zone and its stock. A disclosed approach transfer places the character a few
walking steps from the real `LateKnotflaxStand` in `Overworld.2.6.0`; no cord or
bandage is supplied. Native movement and real world/inventory menu confirmations
perform harvest, preparation and cleanup. The exact-owner popup host entry is
scripted, so this does not establish that an uncoached player finds the row.

The oil coat and bleed are controlled test stimuli. A second disclosed local
repositioning selects an unobstructed part of the same generated zone. Controlled
corridor walls, six already laid hush strips and one authored Pale Stalker with
idle wandering disabled are added. Existing ground and actors are retained.
The baseline hunter physically blocks the direct route; after the throw the player
walks across its former square along the quiet lane. Hush-strip acquisition is
not established by this supplied fixture. The original dagger is thrown through the normal targeting
UI. Native waiting and movement advance the ordinary scheduler; no direct AI
turn calls or synthetic energy grants are used. This isolates the new rule but
does not establish natural cave encounter balance or a full starting-world trip.

F5/F6 uses the production save boundary and replaces the graph in the same
Editor Play session. It is not a separate application restart. Screenshots and
per-stage snapshots distinguish the actual menus, world outcomes and final
inventory. Reports require every named checkpoint; an incomplete report cannot pass by
omitting failed stages. The root verifier separately confirms the launcher has
restored scenes, the save-root override and preferences after Play exits; the
driver report alone does not certify that Editor-side cleanup.

## Preregistered revision after independent design critique

Before execution, the open-ground sound fixture was replaced by a controlled
blocked corridor with an alcove. Motion alone could be ceremonial because a
quiet player might already walk past. The revised check requires five actual
steps across the square formerly occupied by the hunter. The critique also
identified the existing one-tick hearing window / speed115 scheduling mismatch;
the witness preserves it and records whether a later bare step is perceived,
rather than tuning the clock or promising guaranteed reacquisition.

## Uncoached human follow-up

After independent verification, give a player the following task without
explaining the new uses: “You have your ordinary kit. Reach the far side of a
sound-hunter's chamber, and deal with a sticky coating before continuing your
trip. You may return for equipment.” Ask what they expect before their first
attempt, what surprised them, and where else they might use what they learned.
Record their actions and words separately from the agent's interpretation.

## Execution

Open the isolated verified project, then use
`Caves Of Ooo/Scenarios/UI/Design Lab Field Witness`.
The runner writes a unique report and captures under
`Docs/Verification/DesignLab/evidence/FieldNative/` in that copy.
No result is claimed by this registration.

## First native observation and correction

The first native run (`3d35203eb7ff42088fa97ac923a38546`) passed 12 of 13 checks.
The predicted immediate movement after the throw was wrong: the hunter remained
at `(69,4)` at tick90, while it had reached the clatter at `(67,7)` by tick140
and the five native hush steps successfully crossed its former blocking square.
Saved memory and exact dagger identity passed. This is a failed reaction-latency
prediction, not evidence that the throw did nothing. The likely cause is an
ordinary pending WaitGoal delaying the next idle decision; source alone does not
prove that attribution for this receipt.

Before the second native execution, the witness was revised to record received
sound memory immediately and allow at most two **paid native waits** for visible
movement. It records the exact additional cost and leaves the hunter's existing
goals, speed, hearing window and energy untouched. If the hunter still does not
move, the check fails. The original receipt remains retained.

Independent screenshot review found a second fixture defect: the first run's
bleed used `"1"`, while the damage parser requires dice notation. The effect
remained but inflicted no damage, so that receipt does not demonstrate a
health-pressure tradeoff. The revised stimulus uses `"1d1"` and the cleanup check
requires an actual HP decrease while bleeding and the original dagger remain.
This corrects the experiment, not production bleeding behavior.

The corrected field run (`66d5c5af33fa452ea91c2b8e11435d33`) passed all
15 checkpoints with zero reported Unity errors. The hunter required one paid
wait after the throw before visibly moving from `(69,4)` to `(68,5)` at tick100.
The real bleed reduced health, the cleanup left it active, both Examine clues
were visited, and the actual quiet crossing and both save boundaries passed.
These are scripted native observations; human understanding remains untested.

A later field repetition (`a28dc2625a1e492faed827489bc37a3c`) failed the throw
and crossing checks. The chosen origin was walkable but shared a compost row's
physical footprint: the ordinary throw hit that row for zero damage and rested
at the player, correctly attracting the hunter toward that actual location.
The earlier `SafeCell` predicate screened walking hazards, not launch/path
collision. The targeting controls also still displayed Body mode. That label
alone does not prove wrong intent: Body mode can resolve to Ground on an empty
destination. No targeting production defect is claimed from this receipt.

The next fixture revision screens candidate origins through the production
ground trajectory, including launch-cell occupancy, and preserves all generated
props. The controlled setup temporarily places and restores the player for
each trace without advancing time or issuing a gameplay movement action; the
report counts these probes. Both native modes now select Ground with the actual
Tab key and inspect the resulting real preview immediately before confirmation.
The preview must show Ground intent, the intended resting cell and no first
contact. If the observed native preview disagrees, the trial stops before a
throw instead of rewriting hidden targeting state. The failed receipt remains.

The subsequent field run (`e17dbccde4a540418e70922268c2cbe4`) passed the first
13 checks, including actual Ground preview, exact dagger landing, one-wait
movement and saved sound memory, then failed a native quiet-corridor step. That
receipt omitted post-step state, so it does not establish whether an input
gate, an interaction or a movement rule caused the mismatch. The next revision
adds per-step before/after position, state, tick, messages, physical occupants
and input cadence, plus an abort screenshot before asserting. It changes no
fixture geometry, actor, input cadence or game rule. Retain the failure until
those observations support a specific explanation.

The instrumented repetition (`56c16d0a9701467da537956ccce70725`) passed all
15 checks with zero reported Unity errors. Every crossing key moved exactly one
cell, paid ten ticks and stayed in Normal state: `(65,4)` to `(70,4)`, ticks100
through150. Several destinations contained an unchanged walkable compost row;
these were crossed normally. The hunter reached `(67,7)` and retained no living
target throughout. This establishes a successful observed crossing and argues
against compost presence alone blocking movement. It does **not** identify the
cause of e17: that run selected a different origin and lacks post-step evidence.
No speculative input, geometry or gameplay fix was made. The final bare step
again missed the existing one-tick hearing phase, as the trial allows.

## Generated cave transfer trial — registered before execution

The second mode (`Design Lab Generated Cave Witness`) inspects at most twelve
nearest ordinary Spread columns at depth6, in distance/y/x order. Depth6 is the
first ordinary tier3 band that includes PaleStalker in its population table.
It selects an actual generated, normally wandering hunter with a visible clear
approach and two-step recovery lane, then transfers only the Classic player.
No hunter, walls, hush strips, light or replacement weapon is supplied; the
actual original dagger is the only decoy. Generated goals, speed, hearing window
and RNG remain unchanged.

Prediction: a real isolated hunter can hear the ordinary throw, with possibly
one or two paid waits before its existing goal permits investigation. The
recoverable item should retain exact identity, but retrieving it may be unwise
once the creature has approached. One no-throw wait provides a descriptive
baseline; it is explicitly **not** a matched RNG counterfactual. The runner
attempts at most two real steps and one pickup, abandoning a currently unsafe
route and retaining the lost access to the weapon as the observed cost.
It saves and reloads whichever custody outcome actually occurred.

Failure/revision conditions: no qualifying source in the twelve addresses;
unavailable visible reader/throw geometry; missing landing memory despite no
audible prey; duplicated/lost dagger; mutated creature configuration; dishonest
recovery success when the weapon remained behind. A failed or unsafe recovery
is a recorded gameplay outcome, not a test failure by itself. This one sample
does not prove cave balance, travel acquisition, a universal improvement over
waiting, or human understanding. Five-minute watchdog remains in force.

Both modes now visit the actual dagger and hunter Examine overview/details
pages with native keys and capture the displayed clues. These free reader
checks establish presentation and cost parity only; there is no human trial.

## Generated-source failure and preregistered harder variation

The depth6 run (`5b3f5d9fed7c4150aef368670172d75c`) found zero Pale Stalkers
in all twelve screened addresses and stopped before any gameplay claim. The
receipt is retained. The premise confused inclusion in a table with reliable
acquisition: depth6's `DepthEncounter` selects one weighted alternative, and a
stalker is only one alternative. The zone-tier floor admits the tier4 stalker;
the Spread population rewrite does not apply underground. The first receipt
did not record population-roll reasons, so it cannot distinguish every missed
selection from a placement rejection. No probability estimate substitutes for
those missing observations. Also, depth6 is not a universal first stalker band:
the ordinary table uses the greater of depth band and authored zone tier.

Before the next implementation/execution, change the question to a harder
natural pack encounter. Inspect at most **three nearest ordinary Spread columns
at depth12**, retaining seed64 and distance/y/x ordering. At effective tier5,
the ordinary table's separate singleton `DepthApex` and `DepthApexPack` groups
emit one Pale Matriarch and two Pale Stalkers, subject to actual placement. This
selects a documented habitat instead of retrying rare solitary rolls. The
runner records the entire generated creature roster and may select either
natural sound-hunter, in fixed y/x/blueprint order. It changes no actor or
terrain and supplies no kit.

Prediction: clatter memory still works amid the natural pack, but an existing
goal, a different audible creature, pack assistance or an unsafe return may
make diversion unhelpful. Retain other creatures within hearing distance;
exclude only an approach with a hostile already within three cells. The player
still starts four cells from the selected hunter with a clear two-step landing
lane. Source selection and the approach transfer remain assisted. Native wait,
throw, bounded attempted recovery and save/reload are unchanged. Record nearby
actors' targets and goals before and after the throw. Stop after three columns
if no legal geometry is available; do not create a hunter or broaden the search.
This is a pack-ecology transfer test, not a claim of a typical early-game trip
or guaranteed escape/retrieval. The first rare-source failure remains a useful
acquisition limitation of the original experiment.

Independent source review accepted this bounded variation and identified one
interpretation guard: a natural pre-existing living target can legitimately
reject clatter. If the landing-memory prediction fails for that reason, retain
the failed prediction as priority behavior; do not clear goals or call a
committed throw broken solely because it did not distract the hunter.

## Natural cave result

The depth12 run (`7e11b7197f734194bd81d233366f2db6`) passed all eight checks
with zero reported Unity errors. The first screened cave, `Overworld.11.9.12`,
contained a Pale Matriarch, two Pale Stalkers, two Bloomed Hounds and a Pale
Curator. The fixed selection chose the northern stalker, at `(58,3)`, with the
player transferred to `(58,7)` and landing `(58,9)`. It wandered to `(59,3)`
during the no-throw wait. After the ordinary Ground throw it remembered the
landing and moved to `(58,4)` without an additional wait. The original equipped
dagger actually landed at `(58,9)`, and the displayed guidance was visited.

Two native steps and one native pickup recovered and automatically equipped
the same dagger, consuming three actions (tick30 to60) with health still40.
The hunter had approached to `(58,7)` without acquiring a living target. F5/F6
retained the same dagger custody, hunter configuration and remembered location.
The other residents remained in the zone with ordinary wandering and goals,
but were too distant to interfere in this attempt. Thus this demonstrates
transfer to an actual generated, normally wandering hunter and real retrieval;
it does not establish a contested pack diversion or an escape benefit. The
baseline was not matched, and acquisition of a safe ordinary route to depth12
was not played. Those remain harder follow-up questions.
