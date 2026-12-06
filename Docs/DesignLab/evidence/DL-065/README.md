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

## Scope and honest limits

- **Covered:** all 14 authored towns — Morrowfast (the DL-064 boundary case), Sill,
  Gantry, Cinderhold, Quillhold, and the rest — plus generated villages, which are
  all `Village` POIs.
- **Not covered: the bespoke starting glade.** A brand-new game spawns at
  `ReferenceGladePlan.ZoneID` (`Overworld.11.10.0`), which the start logic requires to
  have **no** world-map POI, and it has no clean canonical place name in content. So
  leaving the very first clearing is still silent. That is exactly where the scout
  felt the friction, so this fix addresses the pattern (and DL-064's Morrowfast) but
  not the newcomer's first step. Naming the start glade is the clear follow-up and
  needs a canonical name decision, not more of this mechanism.
- A clean in-play screenshot of the cue was **not** captured: the starting village is
  a tight maze (the DL-064 shop-approach problem) that repeatedly boxed the directed
  player short of a zone edge, and capture lag made single-crossing timing unreliable.
  The deterministic integration test is the end-to-end proof instead. These are
  simulated/directed checks; the integration test exercises one authored town.
