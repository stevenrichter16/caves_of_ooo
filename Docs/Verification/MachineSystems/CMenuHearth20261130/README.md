# Hearth and fitting actions in the C menu

Opening the same camp hearth in the Mac app showed 16 rows before
and 9 after. Fuel, drying and cooking each use a group when there
are several choices. Manage fitting holds pickup, movement, camp
naming and handing it over. Rest and Examine are directly visible.
The list still shows fuel and flame time at the top.

The controlled fork used the earned, installed Sill hearth and its
remaining fuel at tick 4280. The trial supplied three timber, an oil
flask, raw meat and two wet items. It kept the original hearth,
emberwheat, terrain, player position and wildlife. Both versions
started from the same fork.

| Native action | Outcome |
| --- | --- |
| Opened Manage fitting and Fuel fire, read the oil quote with F1, and backed out | The quote regained its highlight. The clock stayed at 4280. |
| Fed oil from Fuel fire | The selected flask went from four measures to one. It spent one action, and the timber stayed in the pack. |
| Opened Dry gear and chose the dagger | The dagger went from 75% to 50% wet. The cloak stayed at 75%. |
| Chose the emberwheat in Cook food here | One sheaf became one toast. The raw meat stayed in the pack. |
| Saved, relaunched and pressed Continue | The same fuel, dried dagger and food persisted at tick 4310. Raw meat was the sole cooking choice and appeared directly. |

After fueling, a sari-snake shared the hearth tile. An initial
shortcut sequence opened Pour on that tile. The trial resumed from
the private fuel checkpoint and used Everything here to select the
hearth before drying. The discarded branch is excluded. Ordinary
combat left the traveler at 10 of 44 HP on the final checkpoint.

The final C-menu input run passed all 18 tests. Across the wider run
and the targeted rerun, 462 of 465 distinct checks passed. The same
three failures appear in the preceding C-menu baseline. They concern
the capitalization of “green,” an outdated fire warning for moving
a box and a settling-hint test fixture.

The signed universal Mac app was built from `77ee7875c` with zero
errors and four warnings. Play used Apple Silicon and guarded copies
of the Quick save. The 866 normal save files, preference files and
retained apps matched their pre-play hashes after restoration.

[Native save and screenshot receipt](observations.json)
