# What changes from one chunk to the next

December 18 • [Six illustrated starting points](README.md) · [Regional intent and lore](../BIOME-LAYOUTS.md) · [Playtest log](../../WORLD-VISUAL-PASS.md)

Two questions for every new area. **How would you describe the way back? What would you do differently if you entered from the other side?** Keep the answer visible at walking scale, including after the player has emptied a container or harvested a plant.

The game already distinguishes [27 surface formations](../../../Assets/Scripts/Gameplay/World/Generation/Formation.cs) across five biomes and [four Overwrit layouts](../../../Assets/Scripts/Gameplay/World/Generation/OverwritCompositionPlan.cs). They are the design queue. Count unique types once, regardless of weighting. The Stump uses elevation and the Overwrit uses its neighbors. Named places, caves and local events need their own checks.

**Status of this redesign** • [Tendril Fen](../../Verification/WorldVisualPass/FenBasins/README.md), [Fruiting Wall](../../Verification/WorldVisualPass/FruitingBends/README.md), [Spring Grove](../../Verification/WorldVisualPass/SpringGroves/README.md), [Composting Field](../../Verification/WorldVisualPass/CompostingFields/README.md), [Field Strips](../../Verification/WorldVisualPass/FieldStrips/README.md), [Hedgerow](../../Verification/WorldVisualPass/Hedgerow/README.md), [Old Road](../../Verification/WorldVisualPass/OldRoad/README.md), [Flower Meadow](../../Verification/WorldVisualPass/FlowerMeadow/README.md), [Fallow](../../Verification/WorldVisualPass/Fallow/README.md), [River Meadow](../../Verification/WorldVisualPass/RiverMeadow/README.md), [Open Mire](../../Verification/WorldVisualPass/OpenMire/README.md), [Reed Maze](../../Verification/WorldVisualPass/ReedMaze/README.md) and [Peat Cuts](../../Verification/WorldVisualPass/PeatCuts/README.md) have playable first passes. That brings the total to **13 of 31**. All other rows are design directions. Each pair suggests two ways the same kind of place could work. Only report a variant as built after checking its real layout. A different choice of route, sightline or working position is worth more than moving the same arrangement two tiles left.

## Grovelands

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| TendrilFen | Smaller pools give two speakers separate dry banks. Red growth marks the first approach. | A fork in the old channel puts the working bank between the arms, with a steam vent on the far branch if one forms. | Reach a speaker from dry land, then leave by a different bank while being chased. |
| FruitingWall | The mushrooms curl around a log. Cut through or keep the bend for cover. | Staggered steps give glimpses of the next stretch. Turn around the short end to get behind a pursuer. | Break one corner, then check what the enemy can still see around another. |
| Grove | Two broken arcs frame a clean seep. A sign faces the outside approach. The camp has its own clearing. | Two uneven groups of columns leave a long aisle to the water and a short side path to the speaker. | Read the sign, talk, fill a vessel and circle outside without entering the middle. |
| CompostingField | One cross aisle cuts low ordered rows. A basket at the working end faces a bed interrupted by fallen wood. | Two rows end early around a bare work square. Scrub has swallowed the far end of the oldest row. | Cross the beds, bypass a shambler and keep buried finds concealed. |

## Spread

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| [Hedgerow](../../Verification/WorldVisualPass/Hedgerow/README.md) | A gate joins two enclosures. A southern path lets you circle behind the far hedge. | A long hedge wraps around a working yard. You can see farther from the open northern trail. | Lose a pursuer at the turn, then walk the exposed outside route with a load. |
| [FieldStrips](../../Verification/WorldVisualPass/FieldStrips/README.md) | Ruts run straight past long drills or bend between two work yards. | One upper haul serves a crate by the grain and turns down toward a sack. Grass through the middle stays open. | Walked the lane to harvest under attack. Reached a crate by a ripe row, then circled behind the north hedge. See [revised farm tracks](../../Verification/WorldVisualPass/FarmTracks/README.md). |
| [OldRoad](../../Verification/WorldVisualPass/OldRoad/README.md) | Wheel marks lead to a broken field gate. A narrow footpath loops east to the stones. | A long wagon stop runs behind a hedge with two openings and room to turn. | Cross the open road under pursuit or slip behind the screen to reach the sack. |
| [FlowerMeadow](../../Verification/WorldVisualPass/Footpaths/README.md) | Take offerings from the cart past the dish and the flowering tree to a river shrine. | From the hollow stump, circle the grove past the sack or take the upper way to the steps. | Find both ends through the flowers. Cut across the open grass or clear the tree. |
| [Fallow](../../Verification/WorldVisualPass/Footpaths/README.md) | A path from the west passes the sack and turns through a real hedge gap toward the stairs. | Crates and steps anchor two ways around an old stand of trees. | Break cover, try both flanks and return to a supply stop. |
| [RiverMeadow](../../Verification/WorldVisualPass/RiverMeadow/README.md) | Walk from a stone-lined draw point toward the strongbox above a reed bend. | A dry path skirts two shallow inlets to a river shrine. Step into the grass between them to fight or turn back. | Draw the last drink and revisit. These reaches have no fish stock. Check casting separately at Sill. |

Keep the [Spread's existing combinations](../../../Assets/Scripts/Gameplay/World/Generation/SpreadExplorationPlan.cs) in the test rotation. Check ordinary ground, offset lanes, broken enclosures and bank crossings where valid. A road spill, occupied bank or working kitchen needs its own accessible space. Preserve the actual supplies, customers, ownership and return paths.

## Sodden

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| [OpenMire](../../Verification/WorldVisualPass/OpenMire/README.md) | Dry necks join three rises. Stand on the grass behind the cut peat. | Follow the outer bank or break away early to cross by the exposed inner arm. | Can you find the stairs and back away from a pursuer without wading? |
| [PeatCuts](../../Verification/WorldVisualPass/PeatCuts/README.md) | The boards cross a long northern cut. A basket of timber waits beside the near end. | Turn between five shorter cuts. The southern crossing offers a shortcut back with your load. | Can you reach the landing without the planks and see how close the peat is to breaking? |
| [ReedMaze](../../Verification/WorldVisualPass/ReedMaze/README.md) | Turn around alternating inlets. Work the snag from the dry side of a woven blind. | Follow one diagonal between channels. Sightlines close beside two staggered screens, with a way out by each bank. | Can you see where to cut through and reach the stairs dry while a snake closes in? |
| DrownedCopse | A line of dead trunks continues through shallow water to a hump of dry ground. | Two clumps of standing dead wood frame a broad flooded space. The outer edge remains open. | Use the trunks to judge distance and check which ones block pursuit. |
| Causeway | One long boardwalk crosses uninterrupted water. A widened landing gives room to pass. | A bend follows the end of a peat bank. Step onto the bank to let trouble pass, then rejoin the same boards. | Travel both directions under load. Keep the character of a single crossing. |
| BogFace | A long cut shows the layers of peat. One dry footpath runs under it and turns out at the end. | Two faces meet at an angle. A break between them leads up to an open working shelf. | Reach an exposed find without revealing buried ones. Check the escape around the face. |

## Beating

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| SaltPan | A broad exposed floor ends in a pale line of salt. | Two outcrops sit far apart on the rim, leaving a long empty crossing between them. | Spot danger across the pan, then decide whether to reach the second vein. |
| RuinField | A sunken street opens into a broken court. One standing corner conceals the second entrance. | Two short streets meet across a roofless block. Gaps in the walls let you cross the block. | Sight down a street, duck into a doorway, then check actual shade. |
| DuneBelt | Nearly straight crests overlap, leaving a single notch framing a rock. | Shorter terraces end in sequence. Going around the first reveals a longer sheltered hollow. | Find a way out without mistaking the flat sand for a ledge. |
| CaravanRoad | Two columns mark an old stop. A gap in the court gives a view of the cistern if present. | A stopping place lies beside the lane behind a low wall. Both ends open back onto the road. | Approach from the exposed side and the shaded side. Check the water before relying on it. |
| WindBarrens | Rocks shelter a crescent of dry brush. A clear strip cuts the fuel short. | Two broken rock lines point downwind. The windward face is bare and the lee side thick with brush. | Check sight, fire spread and the bare retreat when the brush burns. |
| BrineLens | A shallow arc of crust marks the old waterline. The remaining pool sits off center. | A tongue of firm sand reaches between two lobes of brine. The long outside path stays dry. | Examine the liquid, approach a deposit and turn back with the load. |

## Stump

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| CascadeGorge | A shelf overlooks the first spray pool. Smaller pools spread toward the drop. | A narrow wet throat opens onto a wide lower shelf with a dry path behind the shoulder. | Reach the descent and the water separately. Check that local creatures can leave their pools. |
| Grainfield | Long parallel ridges have one staggered break. A vein lies across the grain. | One continuous channel runs beside two short ribs. The second opening gives a way back across. | Travel with the grain, then cross it. Keep the mountain's grain direction consistent. |
| ButtressRidge | Two massive roots part to show a mineral seam and join the slope below it. | A large root splits into shorter spurs. A walk along the outside passes each pocket in turn. | Mine, then leave by a different route when something blocks the gap. |
| SummitScrub | One bare dome anchors the skyline. Water-holding plants cluster on its sheltered side. | Two smaller domes leave an exposed saddle. A low pocket at either end holds scrub. | Approach a tank plant without disturbing the other pocket and test the view after taking water. |
| RimForest | A narrow strip of trees follows a crack and opens at the rim. | A break in the canopy frames the exposed crossing. A second strip follows the sheltered side. | Walk out of the trees into clear ground and compare visibility in cloud. |

## Overwrit

| Chunk type | One way it could look | Another way it could play | What to try |
|---|---|---|---|
| PilgrimageRim | The road bends along the inhabited side. A bench and marker sit where pilgrims would turn. | The last resting place lies before the turn. Beyond it the walk opens into quiet ground. | Approach from either side and leave the special gathering at (4,12) intact. |
| GreenRim | Growth follows the neighboring grove up to an abrupt end. | Two uneven clumps on the living side open a broad sightline into the quiet. | Check the transition from the green side and on returning through fog. |
| DryRim | Thin growth follows the line of the last dry shoulder on the neighboring side. | One small fan of regrowth stops short of a broad bare approach. | Read where the dry country ends without adding a sign, ruin or reward. |
| Blank | Enter from a rim and let the last ordinary landmark disappear behind you. | Enter from another quiet chunk and keep the uninterrupted surface. Vary the approach only. | Preserve the silence, rare existing traces, legible actors and exits. Keep explanations out of the landscape. |

## How to decide a pass is ready

Start with the current game, local lore and a second address or seed. Sketch two arrangements around real approaches, then compare at ordinary zoom. Use the actual objects that rolled. Leave an optional feature out if it would close a path or require new stock. Check what is still recognizable after harvest, a fight, a destroyed wall or a return in different light. Keep old visited layouts. Record the variant, what happened on foot, the most visible remaining weakness and the cost of drawing the change. Count unique formations, individual map addresses and special sites separately.
