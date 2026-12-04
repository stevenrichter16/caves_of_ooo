# Posy’s resin commission and the worn cloak

The elder’s pose is the quickest way to earn access to the Setters’ bench. Perris Amberturn accepted the pose at zero resin. One ordinary wait and the report gave eight Bower regard, 20 drams and 50 XP. The traveler who wanted the **cast sealed in resin and the original cloak lacquered** needed three measures of resin and another four regard after delivering the first two. Setting one striking yellow emberwheat seed from the starting pack into the Sorters’ frame supplied those four. [Pose dialogue and payment](pose.log.gz) · [Elder’s two-resin handover](wild-handover.log.gz) · [Original concern](../../../../../../Assets/Resources/Content/Data/Concerns/Posy.json)

Every arm loaded the same level-one traveler in Posy at tick 16,590, 40/40 HP, 66 drams and 30 XP. They already carried watering grimoire 2700, two emberwheat seeds, two healing tonics, hand bellows 7204 and dry chaff 9281. They wore cloak 2705 with one armor and one dodge. None of the sixteen sampled Posy trader inventories held pitchpod resin or its seed. [Original save](../../town/Quick.sav.gz) · [Save metadata](../../town/Quick.json) · [Acquisition provenance and both SHA-256 digests](../../town/provenance.json) · [Stock and prepared-ground survey](beds-and-tools.log.gz)

| Recorded approach | Atlas steps | Finish tick | Observed result |
| --- | ---: | ---: | --- |
| [Pose in town](pose.log.gz) | 0 | 16,810 | Eight regard, retained supplies, cast left open. |
| [Uproot one wild crop](wild-handover.log.gz) | 6 | 17,330 | Two resin sealed the cast. Four regard and a seed remained. |
| [Plant seed, do town work while it grows](planted-return.log.gz) | 12 | 17,770 | Sealed cast, paid cloak lacquer, one spare resin and a new seed. |
| [Plant seed and wait at that field](planted-wait.log.gz) | 6 | 18,060 | Sealed cast and paid cloak lacquer on the single return. |
| [Pick, water the standing roots, then uproot](rooted-wait.log.gz) | 6 | 17,900 | Three resin from one original plant. Sealed cast, cloak 2 armor/1 dodge, a seed. |
| [Uproot at two wild sites](two-wild.log.gz) | 12 | 17,750 | Four resin without watering. Sealed cast, paid cloak lacquer, one spare resin and a seed. |

All six runs ended at 40 HP, 86 drams and 80 XP. Each dual-purpose run reached eight regard, used one emberwheat seed on the frame and spent one measure of resin on the worn cloak. These clocks include the particular walks to a moving elder. The two-wild run traveled three, three and six atlas steps. The planted-return run made four three-step crossings to the same ground. The 20-tick difference between them came from different plays through a populated town.

## What to do in the field

The first wild patch at atlas (8,12) had two real pitchpods. The ripe one stood at local (55,19), fourteen steps to gathering reach from field arrival. Gathering it gave two resin and one seed. The dry young pitchpod at (53,17) remained. The uprooted crop left behind a tilled bed. The traveler stood on that exact grass, planted the earned seed, read their existing grimoire and cast rain. One cast gave 40 moist growth units. The new plant needed 48. After eight paid waits and a second cast, it had nine progress and 40 moisture left. While it grew the traveler could give the first harvest to Perris and set the emberwheat seed in the frame. On entering the field again at 17,520, the same planted crop 16691 was ripe. Its second harvest supplied the bench. At Posy’s (39,15), the traveler paid `SetLacquer|2705|1` for the cloak they had worn out of town. [Cultivated return](planted-return.log.gz)

The standing-root option used a different harvest choice. `PickRipeProduce` left one resin on the ground and the exact rooted plant at stage one. The traveler stepped onto the resin and picked it up. A single rain cast covered its remaining 24 moist units. After 23 further paid waits, the original owner was ripe with 16 moisture remaining. `GatherCrop` then yielded two more measures. The carried grimoire in this older save has no ink-charge component. [Rooted harvest and original cloak readback](rooted-wait.log.gz)

At arrival the town had no prepared bed; none of its surveyed vendors stocked a wooden hoe or sound salvaged timber. Ordinary pitchpod seed requires a tilled bed. The other already-cached tilled ground was occupied by crops in the Gleaners’ glade and the Morrowfast allotment. A town bed beside the bench would require separate preparation. [Prepared-ground and tool survey](beds-and-tools.log.gz)

## What can go wrong

Dropping the dry chaff beside Perris freed room for the first two resin and seed. On a two-field outing that left too little carrying capacity to take the second harvest as well. The extra produce stayed physically on the second field's grass; the elder was still paid but the bench had no resin. Leaving the heavier hand bellows beside Perris instead gave room for four resin. The bellows remained behind and the trial stopped before retrieving them. A separate approach ended at the guide’s walking limit amid moving people without speaking to the elder. [Overloaded field pickup and empty bench](too-heavy.log.gz) · [Crowded approach](elder-obstructed.log.gz) · [Successful two-wild outing](two-wild.log.gz)

In the earned town arrival, Perris’s new directions explicitly marked (8,12) as **possible** pitchpod ground, three east and three south on the atlas. Asking showed the direction. Selecting the separate note choice recorded it in the journal. The two-field comparison used the independent survey to find the further patch at (11,12). A player following just the first note would still need to locate the second stand. [Actual elder dialogue](elder-note.log.gz)

## Replay and scope

Run `python3 replay.py /path/to/EditModeRunner/bin/Debug/net8.0` here. A route name such as `rooted-wait` or `two-wild` runs one comparison. The script checks the starting pair against its SHA-256 digests and metadata, builds a temporary executable against the supplied standalone runtime and starts a fresh process for each route. It validates the explicit journal entry, report or paid cloak result and preserves incomplete outcomes in its output. [Replay script](replay.py) · [Movement, crop, conversation and inventory driver](PosyJourney.cs) · [Standalone runner](../../../../../../Tools/EditModeRunner/README.md)

These are managed continuations from a native save. They exercise production movement, map traversal, crop commands, skill dispatch, conversation choices, stock, inventory and equipment. The guide reads coordinates and routes from the loaded graph. The player’s paid turns use the restored turn manager; the driver switches active zones and reconciles crop clocks but omits the full keyboard, presentation and scene population lifecycle. NPC choices and movement can differ across executions; an obstruction or a missed payoff is reported as such. The logs retain observations from successive guide versions. In a fresh eight-route replay, seven reached their declared result and the note route stopped before reaching the elder. An independent replay from the same town pair reached him and recorded the note.
