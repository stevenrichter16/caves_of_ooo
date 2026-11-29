# Survey the Causeway pickup

The intake's interaction menu shows the box's own guard coverage and the
open one-step approaches to the recorded loading point. Examine **Details**
shows each cardinal direction. The survey uses the current visible state
of the exact plan. Local footing uses the porter's rules for grit, pools,
and slippery ground.

This is a local layout check. A visitor's capacity, full route,
appointment, and a site-wide protection guarantee are separate dependencies.

## Play setup

The private seed 65 run started from the fitted guard's saved Causeway
outcome. That archive retained the earlier sight screen and the original
supplied camp box. The player used the existing frame, silver sand,
full brine flask, and stored pickup draft. The recorded loading
point is west of the box at (15,19). The native east pump outlet from
the earlier draw is north of that loading point.

The traveler walked north two steps to the recorded loading spot.
The intake at (14,18) had four covered dry contacts. The box at (16,19)
showed zero of eight covered approaches. The survey showed open south
and west entries into the loading spot.

The traveler released the fitted frame from the intake and assigned the
same frame to the box. Both actions took one turn. The box then showed
four covered approaches, and the intake showed the released assignment.
The box kept the exact same silver sand. The placement and loading role
stayed in the draft.

An ordinary one-unit brine pour west created a pool on the west
loading step. The survey retained the open south entry and marked west
blocked. The same wet tile also removed one dry contact and the south
outlet choice from the intake. The box still showed four of eight covered
approaches. The original flask held 11 units and the new pool held one.

Fresh Continue restored the same surveyed condition at tick 5750. Drawing
the one unit into the same flask at tick 5760 removed the puddle and
reopened the west approach. The box still held the same silver sand and
the survey still showed four of eight covered box approaches.

## Tests

The original code passed 29 focused controls and missed all four new
survey cases. The final run passed 428 checks. Cases cover a guard assigned
to the intake, a legally assigned box guard, a stale distant guard, hidden
and foreign obstacles, changed placement and loose oil with and without
grit. Independent review checked the source and native outcomes.

- [Intake and box read separately](01-box-has-no-assigned-guard.png)
- [Box guard assigned](02-box-guard-assigned.png)
- [Wet west entry](03-wet-west-entry.png)
- [Cardinal entries in Details](04-wet-pickup-details.png)
- [West reopened after filling the flask](05-west-entry-restored.png)
- [Exact observations and archive checksums](observations.json)

## Mac package

The standalone app built from `acb0c547c` with zero errors and four
existing warnings. Its six native binaries include Apple silicon and Intel
slices. On Apple M5, Continue restored the wet loading step and ordinary
interaction showed four of eight covered box approaches with south as the
only open entry. The archived save, normal saves and preferences, and
twenty retained apps matched their checksums after the run.
[Package and startup evidence](mac-package.json)
