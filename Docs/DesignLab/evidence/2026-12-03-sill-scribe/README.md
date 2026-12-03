# The scribe’s last bottle

## Two returns to Sill

Both branches began with the same F5 save at Kesset’s counter. Each traveler took the three actual utility books from the public chest, sold Purify Water and Kindle for 22 drams each, bought Shattered Rime from the junior indexer for 48, learned the spell and used one charge on a hostile away from Sill. Both returned with one dram, a 9/10 book and the same named scribe holding four vials. [Keyboard report](keyboard-comparison.json.gz)

| At Kesset's counter | Kept the medicine | Treated Kesset |
| --- | --- | --- |
| Original treatment decision | Held both tonics | Spent one tonic, restoring Kesset from 13 to 20 HP |
| What Kesset offered on return | Ordinary services | An additional action to take one spare ink vial |
| What funded the refill | Sold Mending for 22, then paid the other scribe 23 for one bottle | Received one of Kesset's four bottles and kept Mending |
| After refilling | No drams, two tonics, book at 10/10 | One dram, one tonic, book at 10/10 and three bottles left with Kesset |

A traveler can read Mending before selling the manual and keep the knowledge. What the healer retained on these trips was the physical manual with its observed 22-dram sale price. [Independent review](https://github.com/stevenrichter16/caves_of_ooo/issues/14#issuecomment-7373158485)

F5/F6 after the gift restored the same vial and spent book. Reopening Kesset’s menu offered no second gift. Re-inking consumed the vial. The next Rime cast reduced a sari-snake from 14 to 8 HP and spent a charge, bringing the book back to 9/10. The initial ordinary comparison used 228 local inputs and nine map steps. The scarce resource it demonstrated was the extra book the healer could keep. A separate controlled comparison carried a book all the way to zero and observed the failed cast before a refill restored access. [Offer after treatment](sill-return-favor-menu.png) · [Same counter after keeping the medicine](sill-kept-medicine-return-menu.png) · [Paid alternative](kept-real-vial-confirmation.png) · [Dry-book comparison](controlled.md)

Combat, cooldowns, inventory, shop cash and NPC movement ran normally. The route used location and stock knowledge. Reloading the same earlier save matched inventory, wounds and cash but allowed differences in later NPC movement and generated item IDs. Neither trip observed human discovery. The hashes in the manifest cover the campaign’s imported assets and starting fixture. [Verified source and fixture hashes](verified-assets.sha256)

A second launch from the archived slot passed all nine checks again. It took 250 local inputs and nine map steps. Both travelers again returned with one dram, Kesset’s four original vials and a 9/10 book. The independent traveler sold Mending and spent the full 23 drams on ink. The healer kept Mending and one dram. Both launches ended with zero unexpected errors. The Editor exited Play on its original clean SampleScene, with the save override cleared and the original last-slot preference restored. [Repeat keyboard report](keyboard-repeat.json.gz)

## First playable checkpoint

At tick 2260 in an earned seed-65 save, Kesset Lowbank stands at (37, 8) in Sill with 13 of 20 HP. The traveler has 40 of 40 HP, two tonics, five drams and an uncharged watering book. Kesset stocks four ink vials. The other scribe in town stocks one. Continuing from the boot menu, treating Kesset with one tonic restored all seven missing HP. His reader remembered the medicine and said to bring a partly spent grimoire on the next visit. The initial scout passed all three checks. [Native input and observations](native-treatment-scout.json.gz) · [Initial interaction](sill-first-treatment-menu.png) · [Kesset after treatment](sill-healed-patient-page-0.png)

The attached Quick slot is a copy from the original disposable civilian-aid run. Its compressed graph and slot description match the November verification archive. The scenario checks both digests before it stages them in a temporary save root. A fresh character from the same seed does not reproduce the earned injury, prior travel, inventory and positions. [Historical archive manifest](../../../Verification/MachineSystems/SillCivilianAid20261128/observations.json) · [Earned graph](earned-start/Quick.sav.gz) · [Slot description](earned-start/Quick.json)

A diagnostic pass inspected the loaded world to locate a possible independent supply. Kesset’s regular whole-stack purchase costs 91 drams. Selecting a single bottle in Deal mode quotes 23. The other scribe’s one-bottle shop quotes 23. In this world, Wet Crossing had a box of coins and a weapon component and a second crate of coins. The junior indexer in Marrowstye actually stocked a Shattered Rime grimoire at 48 drams. Sill’s public chest held three utility books a traveler could keep or sell. Generating a zone for this census measured what was present. The ordinary route separately exercises buying and walking there. [Source census](seed65-source-census.json) · [Registered comparison](../../DL-014.md)

## Regression and replay

Unity 6000.3.4f1 passed 321 of 321 EditMode cases in 14 fixtures, including all five focused return comparisons, paired ground travel and save compatibility, medicine, merchant stock and trade, ink and book consumption, and the working courts. The last-bottle test bought the final vial at the normal price. Opening the map directly over Sill, saving there and coming back to the same spot preserved the promise for an actual later trip. One supplemental managed check left Sill through an ordinary ground edge, requested unloading, saved away, and returned to the original resident. Older saves can acquire the memory from a new treatment. A previously healed resident gains no retroactive history. [Individual Unity cases](unity-editmode.xml.gz) · [Controlled costs, scope and initial failures](controlled.md)

The first keyboard comparison lost the moving Kesset on his return to the river. Plain water was physically walkable, but the recorder rejected it as a route. The second completed the ordinary purchase and refill, then tried to sell goods through an occupied shop entrance on the healer’s trip. The recorder now checks whether it can reach a seller and can walk to another merchant to sell utility books. It still has to meet Kesset in person to receive a vial. [River refusal](first-native-route-refusal.json.gz) · [Occupied entrance and paid control](second-native-route-refusal.json.gz)

On a third attempt Kesset stepped away during the paid treatment turn. Examining the original square failed. The traveler now walks up to him again before reading his response. [Moved patient](native-patient-moved.json.gz)

To replay, open the project in a marked verification clone with its original scenes saved. Invoke `CavesOfOoo.Editor.SpreadDiscoveryNativeBatch.LaunchSillScribeComparison()` from Edit mode. For just the first treatment, invoke `LaunchSillScribeScout()`. The launcher owns a temporary save root and reads the two committed Quick files from this directory. It writes a JSON report and screenshots below `Docs/Verification/SpreadDiscoveryExpeditions/Native/<runId>/` in that clone. The keyboard traveler uses normal interaction, trade, inventory, abilities, movement, save and reload, with advance knowledge of people, prices and routes. [Launcher](../../../../Assets/Editor/Scenarios/SpreadDiscoveryNativeBatch.cs) · [Keyboard itinerary](../../../../Assets/Scripts/Scenarios/Custom/SpreadDiscoveryNativePlayer.SillScribe.cs)
