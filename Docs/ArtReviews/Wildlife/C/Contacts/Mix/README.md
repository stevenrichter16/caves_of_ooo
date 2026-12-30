# A hit can share an action with a miss

[Before · jaws and sting](Old/paired/RealTime.mp4) · [After · jaws and sting](New/paired/RealTime.mp4) · [Before · bill and lip](Old/others/RealTime.mp4) · [After · bill and lip](New/others/RealTime.mp4)

[Opening frames](Bar.png) · [Ordered rolls](Rolls.csv) · [Sample index](Phases.csv) · [Normalized action records](Actions.zip) · [Independent check](../Checks/Review3/README.md)

![The same timed opening with two placements of the miss mark](Bar.png)

Watch the gray dash across the traveler's middle in the earlier captures. At gameplay size it can look like a limb, cover the reaching weapon or suggest that both attempts missed. The lower mark stays inside the same visible cell, 11 pixels below the center. It keeps the established gray. It occupies eight pixels across and two down at the opening. No additional symbol appears for the other roll.

| Action | Order and result | What should remain visible |
| --- | --- | --- |
| 11LM | Viper misses first and deals 4 HP | Head ahead of the curl, traveler flinching |
| 13LM | Scorpion misses first and deals 4 HP | Needle above the claws |
| 13RM and 13RO | Scorpion lands first for 1 HP and then misses | Left and right reach, one wound each |
| 14LM and 14RM | One Magpie roll misses, the other reaches armor | Full peck, early recoil, no wound |
| 15LM and 15RM | One Reedfrog roll misses, the other reaches armor | Broad chin, early recoil, no wound |

The four controls at CR2 `acac07a28` and four at CR3 `20430c825` capture the failure immediately before each correction. The after films use CR5 `5e65468bc`. All scenes use the ordinary combat resolver from fixed adjacent positions in the Unity player. The test supplies the seed and holds the turn still. The before and after columns have the same starting health and roll order. Each file preserves actual presentation times. The last two columns of the still use the most recent submitted frame at +128 and +354 ms.

## What made the first tests misleading

- The common Sari Snake has one attack slot. The other four animals can roll a second natural weapon. The bird and frog actually log a fist. Their visible bill and chin belong to the animal's performance. Changing their weapon definitions would also change combat.
- An earlier test sequence caused confusion and dropped the traveler's defense from 7 to 4. A later intended Viper miss could hit. The final routes check the actual two hit rolls, damage and action IDs. The unused seed 1011 stopped both hands on armor. It never demonstrated the opposite order. Seed 5888 did.
- The original validator expected only the Viper and Scorpion to have two rolls. It rejected the first Magpie and Reedfrog evidence for this reason. Rechecking those same raw captures confirmed two distinct strikes sharing one ordinary action.
- A single weapon test and a complete miss both miss this overlap. Carry a one-of-each case into the next batch and keep it distinct from attacks by different actors.

The CSV hashes cover raw game samples and ordered, normalized record pairs. Compare the latter with the individual action JSON files serialized as ASCII JSON with sorted keys and compact separators. Runtime identity tokens and clocks are normalized consistently. The damage, callbacks and causal relationships must match.
