# The filter-sand job on the salt-carrier’s road

At the time of this survey the seed-65 Working fork led to an existing contract at Wellmeet. A recruited companion could carry the parcel, and only the traveler could claim its payment. The later replacement agreement gave the original carrier a way to take the work herself. [Subsequent paid field journey](replacement-carriage.md)

## What the F5 contains

A private copy of the original game `7e8359bca95f4502a1ea8698e1d2096d` loaded through `GameSessionState.Load` and `SaveReader`. It is exploration version 35, turn 1220. The compressed save SHA-256 is `db8966f3b97fd31dbaf8e17e747257452de6439c74eb4c1042403e377fef2bd5`. Its companion metadata SHA-256 is `625d20027a98951b437836d0c7e27a2768d141c1d86d951f19ca00f620ebcf05`. The cached surface zones are Gleaners’ Glade, the Drowned Ledger, the First Tent and (6,17). The atlas is also cached.

At First Tent (37,12), `concernguest:firsttent.clan:host` is the living Villager named “the salt-carrier”, with 20 HP and 100 drams. Her saved appearance is a green `@` with an empty tile override. Her pack contains two dried meat in stack `12070` and one wild berry `12072`. Her equipment is empty. Her Villagers faction and concern marker survive. The host calls her a salt-carrier. She has no trade part, salt stock, cargo contract or separate work assignment. The inherited `ShopStockTable=VillagerStock` property survives removal of the trade part. [First Tent concern](../../../../Assets/Resources/Content/Data/Concerns/FirstTent.json) · [Original guest placement](../../../../Assets/Scripts/Gameplay/Concerns/ConcernWorld.cs)

## First generation beyond the fork

Two separate managed projections loaded the same F5 and used the shipped generation and loot rules with the Unity-calibrated zone hash table. Each generated (8,17) and Wellmeet without accepting any job. Both produced the six-pound sealed filter-sand consignment at (3,3), with the stable ID `regional:65:wellmeet-filters:source`. Both bound the request `regional:65:wellmeet-filters` to Parrit Westcloth, merchant, at Wellmeet (36,4). He had 500 drams and one measure of SilverSand. Both requests were open and unaccepted. The cargo and merchant first enter the world during generation. The Working save does not contain either owner. [Regional generation, materials and recipient](../../../../Assets/Scripts/Gameplay/World/RegionalSituations.cs)

| Cold generation order | Parrit | Starting SilverSand | Other observed stock |
| --- | --- | --- | --- |
| (7,17), (8,17), Wellmeet | 18780 | 18789 ×1 | Three healing tonics, leather armor, two torches, fire moss, fire clay, ward oil, antidote, burn salve |
| (8,17), Wellmeet | 16552 | 16559 ×1 | Three healing tonics, dried meat, Codex 06, fire clay, ward oil, antidote, burn salve |

These were cache projections without player movement or elapsed turns. The live outing can allocate different numeric IDs and stock. An earlier seed-65 native delivery independently observed Parrit, the parcel at (3,3), two added sand and the promised payment. That run removed four hostiles during setup. [Earlier delivery receipt](../../../Verification/MachineSystems/WellmeetFilterDelivery20261201/README.md)

## What the current interactions allow

- **Carry.** After the player takes the original parcel, the native companion menu can give its whole stack to a visible, adjacent, unthreatened recruit with room, and retrieve it later. This parcel has no protected-item tag, rental or bound owner. It has no equipment part or commerce value. Companion pack transfer is the applicable action. The native barter deal requires a commerce part. These are source-level eligibility checks. [Companion pack](../../../../Assets/Scripts/Gameplay/AI/CompanionManagementActions.cs) · [Barter](../../../../Assets/Scripts/Gameplay/Economy/BarterDeal.cs)
- **Accept and deliver.** While the parcel is in a companion’s pack, an unaccepted request can lose its offer. The merchant recognizes either the parcel at its source or the exact cargo carried by the player. The request’s actions require the local player. The player can retrieve it, accept the request and deliver. Delivery converts the original into two actual SilverSand for Parrit, credits 12 drams to the player and puts one fire clay in their pack, or at their feet on overflow. No existing handover pays the carrier. [Offer and settlement](../../../../Assets/Scripts/Gameplay/World/RegionalRequestPart.cs) · [Cargo availability](../../../../Assets/Scripts/Gameplay/World/RegionalSituations.cs)
