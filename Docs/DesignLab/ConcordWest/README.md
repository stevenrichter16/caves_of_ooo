# The western road to Tally

Ten proposals for a new Saccharine Concord trading town in the Spread. **The Two Gates** is the strongest starting point. From the bridge, a shopper can see the next errand across the road. A porter underneath can deliver a load without climbing the shopping stairs. Someone waiting for a shipment can spar on the green, eat in the garden or watch the fountain square.

![Two high streets joined over the freight road](03-The-Two-Gates.png)

## Site and scale

Hedgerow **(9,14)** is one map west of Tally (10,14), the Concord’s Central Exchange. The [world map](../../../Assets/Scripts/Gameplay/World/Map/WorldMapAuthoring.cs) marks this as a road in the Spread. The [seed 65 survey](../../Verification/WorldVisualPass/Wayside/AddressReview.md#spread) records wilderness with no cave stairs or raised sections at that visit. Tally itself stays where it is. It remains the seat of the Counter and the place where debts clear. This western town would do the physical work of receiving, processing and sending goods.

These are alternatives for the same place. The zoomed-out views show how whole districts relate. They are proposals, with enough space for more businesses than the original ten. They have no playable implementation or fixed room count. Preserve independent walls, hinged doors, floor blocks and loose fixtures. Enclose each room on all sides. Omit ceilings and roof panels entirely here. Keep the two walking heights at ground and one block up. A freight dock, terrace, bridge and merchant standing on them must all obey that limit.

## Compare the plans

| Plan | What makes the trip different |
|---|---|
| [01 · Tally West](01-Tally-West.png) | The weigh yard and fountain plaza share a raised credit court. A porter can bypass the cafe tables on the southern road. |
| [02 · Brasswater Quay](02-Brasswater-Quay.png) | Salt comes off barges at the western quay. The eastern lawn has space for a match and a performance. It would need a water connection, a way through for land traffic and working dock equipment. |
| [03 · The Two Gates](03-The-Two-Gates.png) | A high pedestrian crossing keeps two shopping plazas connected during wagon arrivals. Ground destinations include the inn, practice green and both freight yards. |
| [04 · Orchard Commons](04-Orchard-Commons.png) | A grower can walk from the seed shops to the orchard, join an auction, and deliver fruit to the preserves kitchen. The open green is also a picnic and games field. |
| [05 · Copper Crescent](05-Copper-Crescent.png) | From the auction floor, a buyer can see the delivery yard, the outbound yard and the stairs to the factor. Small lots can change hands while the bulk stays outside. |
| [06 · The Four Yards](06-The-Four-Yards.png) | Independent raised districts pair smithing with practice and tonics with specialist supplies. The crossroad separates the green from heavy loads. |
| [07 · The Drovers’ Mile](07-The-Drovers-Mile.png) | A driver can stop for a repair, a meal or a round of target practice. The route over the bank saves a walk around the loaded carts. |
| [08 · The Rill Market](08-The-Rill-Market.png) | A spring feeds the public garden below the high shops. Carriers stay on the dry side near the road. A working source would need finite water and a receiving pool. |
| [09 · Greenwheel](09-Greenwheel.png) | An outer circuit joins arrival, dispatch, stables and repair. Four walking routes converge at the high credit office. The inner streets are for people. |
| [10 · Last Light Exchange](10-Last-Light-Exchange.png) | Freight stays west. Lamps light a walk between two shopping banks, a communal supper and a music square. Travellers can reach the inn after trading stops. |

## A working day at The Two Gates

1. A wagon reaches the northwest gate. A porter leaves Pale Salt at the receiving scales and takes a smaller order to the kitchen. Buyers wait beside the unloading lane.
2. An arriving player collects a parcel at ground level, takes the west steps, repays the factor, then crosses the bridge to compare a rental with a new slingshot. The caravan keeps moving underneath.
3. The player goes down to try equipment at the range. The firing line faces away from the route to the inn. The picnic lawn and dining garden remain usable by people with no trading errand.
4. Workers sort outgoing produce and equipment at the southeast depot. A courier can leave toward Tally while the plaza hosts a performance. The idea for late trading comes from Last Light Exchange.

### Candidate businesses

The names and distribution below are proposed for this town. Goods come from the game’s [item blueprints](../../../Assets/Resources/Content/Blueprints/Objects.json), [merchant stock](../../../Assets/Scripts/Gameplay/Economy/MerchantStockService.cs) and [slingshot equipment](../../SLINGSHOTS.md). A separate desk means a separate action or service. The same merchant can run a shop and its adjoining workshop.

| District | Trade | What someone can do |
|---|---|---|
| Receiving yard | Import house | Bring in Pale Salt, lamp oil or tools and assign a delivery. |
| Receiving yard | Timber merchant | Collect timber wall panels, hinged timber doors and workroom plans. |
| Receiving yard | Porter office | Arrange [recurring pickups](../../../Assets/Scripts/Gameplay/Economy/MerchantPickupSchedule.cs) at a supply point. |
| North plaza | Factor’s desk | Ask for [credit or repayment](../../../Assets/Scripts/Gameplay/Economy/ConcordAccount.cs) under the existing standing rules. |
| North plaza | Provisioner | Buy dried meat, starapples and waterskins for a journey. |
| North plaza | Seed merchant | Compare emberwheat, candy carrot and wickrush seeds. |
| North plaza | Lamp shop | Restock lamp oil, wickrush candles and watch lanterns. |
| North plaza | Weaponsmith | Buy a spear, short sword, dagger or a replacement binding. |
| South plaza | Quartermaster | Compare [rental terms](../../../Assets/Scripts/Gameplay/Economy/QuartermasterRentalDialogue.cs) and return borrowed gear. |
| South plaza | Slingshot specialist | Compare frames, braces, launch attachments and sling balls. |
| South plaza | Apothecary | Buy tonic flasks and healing or water tonics. |
| South plaza | Trail outfitter | Pick up a field satchel, camp box and trail hut plan. |
| Garden | Public kitchen | Supply ingredients to a [merchant cook](../../../Assets/Scripts/Gameplay/Economy/MerchantKitchenPart.cs) and share a meal. |
| Garden | Traveller’s inn | Rest near the arrival lane and meet other travellers. |
| Dispatch yard | Concord carriage | [Send and collect](../../../Assets/Scripts/Gameplay/Economy/ConcordCarriage.cs) eligible stacks at the counter. |
| Dispatch yard | Export packers | Assemble outgoing lots from local produce and finished equipment. |

The placement of those services in a new town, auctions, crowds, games, animal traffic, crane work and performances are design ideas. Existing components establish a starting point for items and transactions. They do not establish that these scenes run on their own. Payment in stock for recurring collections remains [a separate proposal](../../MERCHANT-PICKUP-IN-KIND.md).

## What to prove before building

Fit the chosen plan to the actual 80 by 25 grid at normal zoom. Keep one open east-west freight lane, separate waiting space at both depots and at least two public places without stalls. Start with the short bridge and a walkable plaza at each end. Preserve a dry independent route to each bank, including after one landing is occupied. Test each door, low bypass, blocked flight and return trip after placement, changes and Continue. Keep visited maps intact. The concept images are references only. Build each wall from individual joined cells and validate every tile, threshold and circulation route in game.

[Geography](../../../Lore/History/02_Geography.md) · [Concord trade culture](../../../Lore/History/08_MaterialCulture.md) · [Building handoff](../../BUILDING-SPRITE-HANDOFF.md) · [ImageGen prompts](Prompts.md)
