# Travel time and action ownership

20 December 2026. These are one-worker standalone NUnitLite results in a private EditModeRunner copy. They do not cover native Unity input or runtime presentation.

## 14 · Transfer action ownership

The travel component holds an energy balance only while off the active turn queue. Activation consumes that balance once, including a negative value. The ordinary queue remains authoritative while registered. Player departure and worker self-departure both use the release helper. Self-departure follows the existing EndTurn debit. Continue reconciles actual zone membership and queue entries after restoring entity bodies. The explicit itinerary, position, revision and last completed sequence are the worker's decision state. No new grant, Begin event, random turn or relocation is due merely because the worker is registered. The normal entry checkpoint now includes economy upkeep.

30/30 checks passed with filter `JourneyOwnershipTests|WalkingFootingTests|JourneyBindingTests|TurnManagerAdversarialTests`. Include World/Travel/JourneyBindingTests, World/Travel/JourneyOwnershipTests, Turns/WalkingFootingTests, Turns/TurnManagerAdversarialTests and AI/FirstHourAmbushSaveTests.cs in the private runner's test selection. These fixtures use seed 64 and the normal binary session serializer. The Unity-free HotbarSaveFixture shim omits presentation restoration.

- A real idle worker completed one bound walk. A 1,900-energy start left 900. A 1,001-energy start with layered 300 and 500 footing left −499. The larger surcharge applied once.
- After leaving and returning, the same player awaited input at tick zero. Repeated departure, stray registration while away and repeated arrival did not duplicate the balance. Continue while away and immediately after adoption preserved the queue ownership, cursor, next point, last signed cost and sequence.
- Linked autonomous edge movement is subject to the separate 13 proof. Native transition and synchronous autosave checks remain with the integrating agent. No itinerary enrollment or gameplay activation was introduced by 14.

## 14 and 16 · Linked ownership, status and temporary gas

Seed 64, private runner, one NUnit worker, `COO_DIAGNOSTICS=1` to enable the editor's detailed gas records. 636/636 passed on the combined C11 regression selection and `JourneyOwnershipTests|WalkingFootingTests|JourneyBindingTests|TurnManagerAdversarialTests|JourneyTimeTests|JourneyEnvironmentTests|JourneyCrossingTests|GasPoisonPartTests|GasSystemTests|GasSystemAdversarialTests|GasSpawnMergeTests|GasWindCouplingTests|TickEndActorGateTests`. The first 173-check run under the retail diagnostic default missed three routine diagnostic assertions. Enabling detailed capture reproduced 173/173 before adding the six environment checks. No diagnostic expectation was weakened.

- The linked east and south edge tests each left −119 energy on the traveler from 1,001 energy and one 120-cost footing. The parcel stayed in the same pack. An occupied landing, a duplicate identity and the other rejection fixtures preserved the original membership.
- Gas advances on the existing gas system once per occupied physical zone every ten clock ticks, before scheduled actions. Normal visible rounds stay with the player’s ordinary world event. An elapsed round is saved to prevent a second dose on adoption or immediate Continue. Offscreen work does not broadcast a general world tick.
- Two waiting workers took a single 5 HP dose each from one temporary poison cloud. One also bled for 1–2 HP. A stunned turn still bled, expired its stun and consumed an opportunity. Eight rounds matched between a single elapsed interval, 80 individual ticks and a reversed-order checkpoint at tick 27. The existing gas and poison RNGs retained their next rolls.
- Hidden events and nested announcements stayed out of saved history under stale visibility. The test cell stayed unexplored and the map stayed unvisited. A later visible observation still worked after a throwing hidden callback.
- The supported set is visual gas, poison gas, its lingering effect, bleeding, stun and freezing. A live combat target, a different status or an unsupported gas behavior holds scheduled actions for local handling. A cryogenic cloud held the actors, consumed no energy and stayed intact. This proof does not claim general offscreen combat, weather propagation or progress for every status. No live commercial enrollment was enabled by these steps.
