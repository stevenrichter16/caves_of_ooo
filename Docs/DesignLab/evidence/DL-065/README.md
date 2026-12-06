# DL-065 — Name the place you leave

## The friction

Zones in this world are edgeless by design (no border walls, Qud-style): a single
step off the edge silently transitions to the next zone, autosaves, and fades. A
fresh newcomer on an extended outing kept walking a few tiles too far and dropped
into a different zone with no warning — the place they were in scrolled off-screen
and they could not tell what had happened ("coordinates jumped, Autosaved, the
village was off-screen, nothing told me I was about to leave"). This is the same
edgeless-boundary problem that bit the DL-064 shoppers: Ashby "accidentally walked
onto pink stone outside town," and Wade took the same unmarked boundary detour into
a snake-and-bird fight. Pure purposeless friction — a traveler pursuing an in-town
errand keeps leaving the settlement by accident.

The owner's call on the fix: *"there shouldn't be a prompt, just an entry in the
world log."* So: no confirm, no blocked step — just a legible line.

## The change

Stepping out of a **named village** now writes `You leave <name>.` to the world log,
through the ordinary edge-step transition. The name comes from the authored world
map (a `Village` point of interest), so it is available the moment a traveler stands
in a settlement — no runtime settlement state is required and nothing is created as a
side effect. Wild-to-wild overland travel stays silent, so ordinary exploration is
untouched; the step itself is never blocked. New helper `ZoneDeparture.LeaveMessage`;
the InputHandler adds the line on a successful crossing.

## Verification

- **Unit (`ZoneDepartureTests`, 7 cases):** names a `Village` POI you step out of;
  silent in open country, for a non-village POI (a lair), below the surface (z≠0),
  with no map, for a non-overworld zone, and for an unnamed village. Non-creating.
- **Integration (`ZoneDepartureIntegrationTests`, 2 cases):** a real player step off
  a village edge, driven through the actual `InputHandler` + zone transition, puts
  `You leave Morrowfast.` in the world log; the same step off wild ground is silent.
- **Combined gate: 91/91 native EditMode cases pass** (the above plus the zone-
  transition `MachineRigRelocationTests` and movement `MorrowfastGroundNamesTests`),
  0 failures, 0 compile errors. [results](technical/combined-gate.xml.gz) ·
  [integration+unit](technical/integration-and-unit.xml.gz) · [build](technical/build.json)

The signed development build contains the cue string and not the diagnostic used
while tracing the lookup.

## The starting glade (follow-up)

A brand-new game spawns at `ReferenceGladePlan.ZoneID` (`Overworld.11.10.0`), which
the start logic requires to have **no** world-map site — so the first version left the
newcomer's very first exit silent. The glade now carries a canonical name of its own,
**Gleaners' Well** (from what its residents already keep: the "Gleaners' well steward"
and the lined well), and `ZoneDeparture.PlaceName` resolves it through the glade's own
authority check, so a lair, a village, or an unbuilt cell at that address is never
called the glade.

- 12 unit + 3 integration cases (a real step off the glade's edge logs the cue),
  inside a **96/96** native gate. [results](technical/glade-gate.xml.gz)
- **Seen in play:** an ordinary new game, walked south through the glade; at the edge
  ([frame](starting-glade/at-the-southern-edge.jpg)) one more step logs
  `You leave Gleaners' Well.` ([frame](starting-glade/you-leave-gleaners-well.jpg) ·
  [directed notes](starting-glade/DIRECTED-NOTES.txt)). Directed developer check.

## Scope and honest limits

- **Covered:** the starting glade, all 14 authored towns (Morrowfast, Sill, Gantry,
  Cinderhold, Quillhold, and the rest) and generated villages.
- The cue fires on the ordinary edge step only; world-map travel and stairs are
  deliberate and unchanged.
- The glade's name currently surfaces only in this line. Whether the opening gives a
  newcomer a sense of place and a way back is the open question the next
  unfamiliar-player sessions examine.
- The earlier town check relied on the integration test (the start-village maze boxed
  the directed player); the glade check above is a real in-play capture. Simulated and
  directed evidence only.
