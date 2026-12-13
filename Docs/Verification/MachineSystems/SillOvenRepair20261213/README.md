# Rebuilding Sill’s firebox at the oven

At Sill, a traveler with an oven builder’s guide and one fire clay can rebuild a cracked village oven by standing beside it and choosing **Rebuild the firebox**. It costs one action. The traveler keeps the guide, and the public oven can cook food brought from elsewhere. The farmer can still help with the same repair.

## What happened in play

The original save had a real reason to try this. Sill’s farmer Dovrin had died on the traveler’s longer trip through the village. The traveler already carried the elder’s guide, one recovered fire clay and two hearthbulbs from the western allotment. After 44 ordinary moves they reached cracked oven 10003 at (25,11). On the previous build its menu offered only Examine and the other objects on the tile. [Original menu](before.png) · [Earlier journey and casualty evidence](../VillageOvenHarvest20261213/README.md)

| At the same oven | What the traveler saw and did | What the save kept |
| --- | --- | --- |
| With the materials | Selected the repair. The offer named the clay cost, the retained guide and lasting cooking access. | From tick 2300 to 2310, fire clay 10027 was spent once. Guide 10263, both raw bulbs and all 50 drams stayed in the pack or purse. The site recorded a stable rebuild. |
| With the guide on the ground | Dropped the same guide on the traveler’s square, opened the same menu and tried the unavailable repair. It named the missing guide. | Still tick 2300, still cracked. The guide stayed on the floor and the clay stayed in the pack. |
| Back after a fresh Continue | Opened the repaired oven’s menu and cooked the two carried bulbs in one action. | Another fresh Continue kept roasted hearthbulb stack 10264 ×2, the guide and all 50 drams at tick 2320. The repair was absent from the working oven’s menu. |

In a separate Wellmeet control, living farmer Orrava Waterkept helped rebuild that village’s oven through the original conversation. The farmer held the stones while the traveler packed the clay. The same guide remained and the same clay was spent. This control used the earlier Wellmeet save. Both villages ran in a private Apple M5 Mac player with ordinary GameBootstrap controls. The Concord cash repair and caretaker quest were outside this playtest.

[Repair offer](repair.png) · [Missing guide](missing-guide.png) · [Cooking after Continue](cooking.png) · [Save observations and native results](observations.json)

## Design and verification

The comparison asked what someone who knows the repair and has already recovered the exact clay ought to try on reaching the firebox. The existing reader listed the whole bill. Requiring a trip to a particular resident made that bill misleading after their death. Making the direct action available at any eligible village oven also gives the living farmer a practical alternative for a traveler already at the counter. The farmer’s dialogue and teaching rewards remain separate. The traveler arriving light can read exactly which supply to bring.

The object and the farmer settle one repair through the same saved site and material payment. A temporary patch can be made lasting at the same cost. The world interaction checks the chosen oven, visibility, reach, ability to act, loose supplies and settlement condition again before collecting payment. Booked freight cannot pay. A stable or improved site takes no further clay. Existing saves use their original entities and site records.

Six native cases failed on the original implementation and four controls passed. All 15 new cases passed in the final 149-case cooking, equipment, settlement, and conversation selection. Checks include losing the guide, moving, becoming stunned, an observer failure, booked goods and replay after farmer repair. Independent review verified both source and rendered gameplay and independently checked the saved site and inventory identities. All 16 pinned checkpoint files matched after play. This was a private Mac validation build. A public Mac release and the full-project regression were outside this slice.

The useful distinction was where the traveler could act. A physical installation ought to offer the repair described on it when the traveler can already pay the stated bill. A dead resident may change who is available to talk without erasing that capability.
