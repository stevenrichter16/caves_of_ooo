# Play the Mac release with the smith’s delivery receipt

The new Classic edition-5 worlds on `c72f4a2a6c3d8b5c4237022400d8af43fe4e1cd1` have the same preparation. Each new character took the ordinary empty waterskin from the glade and arrived in Gantry on turn 150, 40/40 HP. [84 save pair](seed-84/d7e8b7339fb14b59aafd69dc518aa57e/) · [137 save pair](seed-137/10762edaed744ee2be8a532daffccad7/)

### Replay one start on a Mac

The owner’s click-open build is **Caves of Ooo Wilderness Pilot.app** on the Desktop. Double-click it for ordinary play. For a reproducible review, use its signed build from commit `c72f4a2a6` and a separate macOS test account with an unused Wilderness Pilot save profile. Make the bundle and **one** linked start accessible to the test account, for example by copying them through the Shared folder.

1. From the test account, open Finder’s Go to Folder and enter `~/Library/Application Support/`. With the game closed, create the directory `CavesOfOooPlaytests/Caves of Ooo Wilderness Pilot/Saves` if needed.
2. Put the chosen 32-character directory directly inside that empty `Saves` folder. Its two files are `Quick.json` and `Quick.sav.gz`. Continue prefers the last active character on a populated profile, so copying this folder into a regular player's profile can open a different game.
3. Launch **Caves of Ooo Wilderness Pilot.app** from the test account and choose **Continue (C)**. You should be in Gantry, turn 150 at 40/40 HP, carrying an empty waterskin. For the other seed use another empty test profile.
4. From the surface, Shift+comma opens the regional chart. L inspects, Shift+T finds towns, V opens the compact world and Shift+V the full terrain chart. Esc returns to travel. Move the amber traveler onto the desired cell, then Shift+period enters it. F5 saves; after quitting, Continue restores the same character.

The private play stations use separate product identities. [Release identity and native results](../technical/README.md#the-smiths-capacity-receipt) · [Resize and controls check on the preceding package](../WINDOW.md)

| Seed | The Spread | Full terrain world | Western neighbor | Northern neighbor | Ground |
|---|---|---|---|---|---|
|84|[gantry-region.png](../technical/delivery-84/gantry-region.png)|[world-terrain.png](../technical/delivery-84/world-terrain.png)|[west-in-look.png](../technical/delivery-84/west-in-look.png)|[north-in-look.png](../technical/delivery-84/north-in-look.png)|[gantry-ground.png](../technical/delivery-84/gantry-ground.png)|
|137|[gantry-region.png](../technical/delivery-137/gantry-region.png)|[world-terrain.png](../technical/delivery-137/world-terrain.png)|[west-in-look.png](../technical/delivery-137/west-in-look.png)|[north-in-look.png](../technical/delivery-137/north-in-look.png)|[gantry-ground.png](../technical/delivery-137/gantry-ground.png)|

All ten playfield images matched their corresponding earlier empty-waterskin starts pixel for pixel to the left of x=1030. The separately generated games produced differences in the sidebar. The gameplay change concerns the result of delivering goods to a merchant whose stock is full. [Compared pixel bounds](../technical/delivery-frame-comparison.json) · [Previous starts](../window-replay/README.md)

For the smith comparison, use [Ashbell’s actual full-stock stop](../carrier-replay/ashbell-ore/1ed8c1d7000a4a14bad759948c5dd678/) in the empty test profile. The character is directly south of Nerrel in Cinderhold on turn 1140 with six drams and one choir-iron ore. On the revised release use C, up, and G to offer delivery. A separate [turn-1390 save](ashbell-pump/1ed8c1d7000a4a14bad759948c5dd678/) contains the player’s later permanent pump repair. [What happened between the two saves](../THE-SMITHS-DELIVERY.md)

Hazelhen’s seed-137 road through the southern fields reached Cinderhold, where they used the well and stopped at turn 650. Their original save retains 22/40 HP after the encounter, three drinks and the visited route. [Exact saved stop](hazelhen-at-well/10762edaed744ee2be8a532daffccad7/) · [First-person journal](../hazelhen-road/PLAYER.txt)

Birder's seed-84 traveler reached the town pump on turn 460 at full health. [Exact saved stop](birder-at-pump/d7e8b7339fb14b59aafd69dc518aa57e/) · [Both journeys](../DELIVERY-JOURNEYS.md)

Hazelhen resumed the same turn-650 character, crossed south on foot and watered a dry gladroot at the field sign. The [turn-1230 return save](hazelhen-return/10762edaed744ee2be8a532daffccad7/) retains the watered crop. In a separate [turn-2220 save](ashbell-fire-moss/1ed8c1d7000a4a14bad759948c5dd678/) Ashbell’s permanently repaired pump still works after Continue.

Birder’s [turn-1260 return](birder-return/d7e8b7339fb14b59aafd69dc518aa57e/) contains a different permanent pump repair, bought from Nerrel’s stock. The [reed-marsh stop](reed-marsh/d7e8b7339fb14b59aafd69dc518aa57e/) is an independent copy of the same starting game played by a fresh participant. Load one copy at a time.

Birder’s [turn-1600 counter save](birder-at-counter/d7e8b7339fb14b59aafd69dc518aa57e/) retains their directed first visit back to Nerrel after the repair. [Shop state and journal](../birder-consignment/PLAYER.txt)
