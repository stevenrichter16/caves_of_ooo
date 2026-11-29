# Equipment quick read

Available Gear shows damage and penetration for weapons and armor and
dodge values for armor. Items that do both show both sets of values.
The seven visible rows leave room for the selected item's weight, core
stats, relevant effects, and practical use. Full details retains the
complete effect rules and alternate equipment placements.

## Native verification

In a private copy of the earned Peat Works save at turn 5980, the player
browsed three supplied items using the keyboard. The flaming sword
showed heat damage and the separate 30% ignition attempt on damaging
hits. The coldward cloak showed +50 cold resistance while worn, with
its base armor and dodge values. The torch showed its flame and fuel
plus how to light the way or ignite objects from the pack. The worn
dagger, buckler, and cloak stayed equipped throughout.

[Flaming sword](gear-details-01-flaming-sword.png) · [Coldward cloak](gear-details-02-coldward-cloak.png) · [Torch](gear-details-03-torch.png)

The targeted Unity suite passed 535 checks. The same missing-icon
test that failed before this change was the sole failure. The
previous control lists its four entries.
[Native observations](observations.json) · [Edit Mode results](native-tests.xml.gz) · [Icon control](../AnatomicalEquipment20261129/icon-control.xml.gz)

## Standalone Mac

The signed universal build at `a24082817` opened the isolated Peat
Works save on Apple M5. Both hands showed the previously equipped
greatsword. Switching to Available Gear and applying the slot filter
worked from the keyboard. The old selected-slot summary was absent.
The package check preserved ordinary saves, preferences, and the
retained apps. Intel binaries passed signature verification. Actual
play was on Apple silicon.
[Mac receipt](mac-receipt.json)
