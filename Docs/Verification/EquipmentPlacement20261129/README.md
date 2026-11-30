# Equipment placement and a taller gear list

Selecting Available Gear opens a centered choice between **Auto-equip**
and **Choose a slot**. The automatic placement calls out the slots and
exact items it would remove. Manual placement uses the existing body-slot
picker and confirmation. If a slot changes after its preview, a fresh
confirmation shows the new item before proceeding. The shorter readout
fits fourteen list rows, including category headings. F1 opens the full
item reader when browsing.

## Native play

The private copy of the Peat Works checkpoint started with the original
dagger, buckler and cloak. The test supplied thirteen spare items for a
long list. The first page showed fourteen of sixteen rows. Enter opened
the greatsword's automatic placement preview, which listed the dagger
and buckler in their exact hands. Escape returned to the list with both
still worn. Choosing the long sword's right-hand slot opened the exact
buckler replacement and confirming equipped only that hand. Auto-equip
then placed the greatsword in both hands and returned the displaced
items to the pack. These actions left the game clock at 5980.

[Taller gear list](01-fourteen-available-rows.png) · [Centered placement](02-centered-placement.png) · [Manual slots](03-manual-slot-picker.png) · [Manual replacement](04-manual-replacement.png) · [Two-handed result](05-greatsword-equipped.png)

## Checks

The previous source failed all three focused placement and density cases.
The candidate passed those cases, including a replacement change while
the manual confirmation was open. In all, 393 checks passed. The eleven
action-feedback failures reproduced on the previous source. The existing
item-icon check still reports the same four entries. The playtest kept
all 884 normal quick saves and 87 unrelated tracked files byte-exact.

[Native observations](observations.json) · [Red cases](red-final.xml.gz) · [Focused checks](final-checks.xml.gz) · [Feedback control](feedback-control.xml.gz)

## Mac delivery

The signed universal app built from `1d7497cb3` opened the private
turn-5980 save on Apple M5. The packaged game displayed both hands,
opened the centered placement choices for leather armor, showed its
automatic body slot, and returned to Equipment on Escape. The app
includes arm64 and x86_64 binaries. The runtime check used arm64.
[Mac verification receipt](mac-receipt.json)
