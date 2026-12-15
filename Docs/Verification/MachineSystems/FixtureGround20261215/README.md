# Set the tray beside the fire

The workshop traveler carried tray 2135 past two steam vents. C and the pack offered the cold campfire to the east as a spot near heat. C placed the tray right on top of fire 2738. The tray became the first thing in C, displacing the fire's fuel and ignition controls.

## What matters on the ground

A hearth occupies its square even while it is cold. Placing a tray there buys no extra heat. A tray here collects from a nearby steam vent, including while a fire is out. Keeping the square clear lets a player tend the fire and collect the scale separately. Natural terrain can still carry compatible layers. A vent keeps working.

The same restriction now covers placing, moving or making camp with all twelve carried fittings. The shared rule recognizes a hearth, a laid device or a cord snare by its Parts. A footprint counts even if its anchor is elsewhere. Taking an existing item up does not have to pass a new placement check. The ordinary occupied-ground message suggests choosing clear ground nearby.

## Coverage

The registry test checks the base chest, camp box, hearth, bench, trough, fish trap, woven fish trap, settling tray, awning, guard, pump intake and still. Each used suitable ground, including the shore or intake bank when required. Each rejected a field campfire, ordinary fire, hush strip, cord snare and spring trap. Commands captured before the change could not spend the kit. With a fire arriving during the action, the exact original kit stayed carried and the fire stayed on the ground. The move case kept the tray by the vent.

The baseline had 25 failures and 13 passing controls. The final run passed 970 tests across 36 fixtures on Apple M5 in isolated Unity 6000.3.4f1. The tests include 97 settling tray cases and 124 camp kit verb cases. Independent source review found no blocking issue. The full suite, Intel execution and public packaging were outside this check.

## Private Mac play

Visits used GameBootstrap and ordinary inputs on the existing diagnostic workshop traveler in Overworld.10.11.0 at (15,15). The inventory, health and capacity were supplied earlier. The visit did not earn the kit.

* The [old placement](01-overlap.png) put the cold fire and the tray together at (16,15). On a fresh Continue of that save at 4290, Manage fitting → Take up returned tray 2135 to the pack. At 4300, [Fuel fire and Ignite](02-recovered.png) were again directly available. Fire 2738 held ten fuel. The old overlap was resolved by the player's action.
* Back at 4280, the [pack](03-pack.png) kept northeast and northwest. The cold eastern campfire was absent. C on that campfire also dropped the option. Backing out left tray 2135 carried at 4280. The grass northeast offered placement in reach of a natural heat source. C put the tray there at 4290, on (16,14).
* The other branch used the pack and reached the same square at the same tick. In the C branch the traveler waited 60 ordinary turns. On Continue at 4890, [one vent scale](04-return.png) was ready. Gathering took one action. At 4900 the pack held scale 2739, tray 2135 was empty with ten ticks of progress, and the shared steam supply on vent 2105 held three of four. A second Continue kept those results without another catch. The cold fireplace still had ten fuel and its ignition controls. A separate southern fire had been lit at the start. The natural vent is the source, as confirmed by the stock debit. No claim about collecting from a standalone fireplace.

A separate private copy of the traveler's save continued and saved at 24337. The same 32 inventory entries by identity, type and count, three recorded temper effects, 705 drams, 11/43 HP and position (73,8) in Overworld.16.2.0 survived. Four original save files matched their prior hashes.

Evidence is in `~/coo-verification/runs/FixtureGround20261215`. See red.xml, final.xml, final-build.log, base.log, operation.log, post.log, traveler-save-compatibility.json and the matched pre-change `../DeviceGround20261215/traytest.log`. The workshop visit began in `../PackFuel20261215/b-other-spent`. The older overlap is `../DeviceGround20261215/tray-check-built`.

Independent review verified the recorded tray comparisons and both loads. Other kits and interruptions were native tests only. This confirms that a nearby natural source can continue to supply a tray while the fire stays accessible.

## Roadside contrast

In Overworld.12.9.0 at 4490, the hitching post beside the trough offered Break and Examine. It described wood, a worn iron ring and 8/8 structure. Looking left the clock unchanged. Two westward steps passed the solid post at 4510. Both it and the trough remained in place. No hitching action or timber was promised, and the traveler had no hatchet. This comparison in roadside.log gave no reason to convert a standing roadside fixture into a harvest source.
