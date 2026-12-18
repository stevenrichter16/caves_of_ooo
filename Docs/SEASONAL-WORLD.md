# A year of reasons to come back

Approved direction · December 18, 2026 · This is the scope for the active seasons task. The tables describe planned work. Only the evidence section records working features.

A player who knows a bend in the river can pack for a good trip there. They can also walk past, see something changed and find a use for it with what they have. A good season starts with half a dozen places the player wants to revisit. Skipping the whole season usually costs only a missed bonus.

## The same places through a year

| Place | Flourishing | High Sun | Gathering | Stillness |
|---|---|---|---|---|
| Spread river bend | Wildflowers, flexible stems, upstream spawning runs | Retreating water reveals clay, stones and sediment | Fruit, grain and migrating animals | Frost lichen and ice in shallow water |
| Sodden pool | Water fills adjacent depressions. Frogs spawn and new channels connect | Exposed peat shelves, lost equipment and entrances to submerged ruins | Mushrooms and medicinal spores cluster along damp banks | Dormant animals and patches of firm mire that can carry a traveler or light load |
| Beating salt basin | A rare shower brings short-lived pools and dormant desert flowers | Receding pools concentrate salts. Exceptional drying and local glassmaking sand | Wind brings seeds and uncovers buried gear, relics and old structures | Cool sand brings elusive nocturnal animals into view |
| Grovelands clearing | Sap runs, flowering branches and nesting animals | A dense canopy shelters ambushes and hanging vines allow climbing | Nuts, fruit, resin, fallen timber, feeding animals and hunting predators | Bare branches, abandoned nests, exposed objects and newly visible paths |

Start with contrasting examples in all four biomes. Return to each location to develop its other three seasons. Work through water, plants, wildlife and local production together. Give Gathering a real early example. Honor local species and lore. Never populate a protected site to fill a quota.

### What a return visit should be like

Find the high-water line on a familiar Sodden bank. A spring channel joins two depressions. Later, the same slope is a peat shelf. A shovel recovers peat or the traveler can take the opening to explore. In Gathering a damp band supports fungi. In Stillness the traveler can check the crust against their load before crossing. A loaded porter might instead keep to the old causeway. Keep routes home available when conditions change. Check both directions, cargo, ordinary wading, occupancy, weather ending mid-crossing and Continue. Boat routes depend on the separate craftable vehicle work. Do not fake boat movement with teleportation.

At a grove the first clue may be a few fallen fruits and footprints. Watch a herbivore come to feed, follow its tracks, harvest part of the crop or wait to see what follows. Harvesting early can reduce what attracts wildlife. A bare tree can reveal a nest. The same tree stays identifiable through every phase.

## Rules for implementation

1. **Read the world first.** Use the existing WorldClock, RegionalWeather, observed terrain, actual water and material Parts, ownership, harvesting, animal AI, delivery lots and buyers. Write a focused failing check for the missing action or state before implementing. Use the same eligibility for Look, menus, AI, drawing and execution. Avoid a parallel calendar or separate reward scripts per location.
2. **Keep places recognizable.** Derive local variations from the saved world seed, year, region and stable feature identity. Vary onset, duration, yield and composition within local bounds. One year may favor Spread rainfall and another Sodden spawning, Beating flowers or Grovelands resin. Walking away, waiting or reopening a save cannot reroll a deposit. Replenish only sources with a real renewal rule and a finite budget. Do not turn one-use sources into yearly dispensers.
3. **Respect time and old saves.** Weather uses 5% of a day per window. Today 16 windows make 0.8 days per season. Trial six and eight days privately against that baseline. Sample ordinary trips, a home visit and a shipment. Keep weather frequent. Measure durations as fractions of a day. Preserve current season progress, time of day, receipts, pending work, forecasts and cargo on migration. Test all boundaries before adopting a longer clock. Limit unseen work to bounded reconciliation. No wall-clock earnings.
4. **Change only eligible surfaces.** Respect real elevation, water type, rights, roads, exits, structures, planted crops and stored items. Reconcile with edits to the underlying tile. Never displace a character, fitting or cargo to put a seasonal feature there. Show depth, load limits and risks before committing. Leave an ordinary alternative. No cleanup chores or mandatory maintenance.
5. **Keep the benefit.** Seasonal gates apply at the physical source. Carried produce, wood and minerals keep their useful properties after the window closes. Keep everyday recipes, exploration and dependable shop stock available. Limit optional exceptional goods through actual inputs, labor, buyer demand and finite stock. Check sale, retrieval, interruption and reload for duplication.
6. **Give every opportunity a recognizable shape.** Make original pixel sprites for growing, ready, harvested and dormant states where relevant. Animate physical changes, including opening flowers, drifting leaves caught by walls, wind in stems, shedding spores, moving waterlines, feeding and footprints. Show exposed white minerals, real fruit on branches, canopy density, shallow ice, frost and lingering damp. Keep distinct shapes in low light. Animate only exposed elements, reuse frames and avoid full terrain passes between turns. Never reveal live changes through fog. Check removal, occlusion and transitions. Game time determines outcomes even when ambient movement continues between turns.
7. **Teach through observation.** Show the season name, truthful progress and local weather in a compact sidebar. Add a few plain observed conditions and Look details about what changed, practical choices and likely yield. Never reveal a hidden discovery or protected mystery. Do not print a fictional eight-day calendar while the live one is shorter.
8. **Show the player.** Use private foreground play. Provide a few matched screenshots and a short looping GIF or playable video in chat showing real motion, the action and the result. Include stills. Label staged dates, weather and inputs. Record normal zoom, lighting, visibility, save/Continue, local changes, travel, idle and active rendering costs. No acceptance from a mock-up alone.

## Tool opportunities

| Tool | Uses to deliver through shared capabilities |
|---|---|
| Sieve | Separate river sediment, exposed mineral beds, dry seeds and wind-deposited sand |
| Hatchet | Cut fallen timber, resin-rich wood, frozen branches and building stock |
| Scraper | Lift salt, resin, frost growth and mineral crusts |
| Shovel | Dig soft clay, buried objects, exposed peat and loose sediment |
| Fishing rod | Fish a spawning run, deep water and seasonal migrations |
| Mire boat | Navigate expanded waterways, flooded shortcuts and remote gathering sites once the shared vehicle foundation is ready |
| Settling tray | Settle rain sediment, separate concentrates and evaporate solutions |
| Awning | Collect rain, cast shade and shelter processing |
| Pump | Draw from temporary pools, seasonal springs and concentrated brine |
| Still | Process seasonal plants into extracts, oils and concentrated solutions |

## Wildlife, jobs and home sites

Animals respond to real food, cover and routes. Include frogs gathering in fresh floods, sari-snakes basking on exposed stones in cool periods, upstream fish, insects after sustained rain, herbivores drawn to fruit, predators following prey, seasonal coats or coloration and abandoned nests that can be salvaged. Keep populations bounded. Allow quiet observation and noncombat uses.

Prove that a player can gather conductive minerals, stockpile them, or arrange repeat pickup of actual output at a fitting. The smith should consume the delivered grade and make a recognizable shock-treated special more likely. Check a missed delivery and a different material at the same shop. Preserve ordinary stock and existing offers. Extend the same rules to apothecaries buying flowers and medicinal fungi, armorers using hides, insulation and resin, fishers with unusual catches, farmers with seeds, crops and preserves, and carpenters with storm timber and unusual woods.

Let a nearby clay bank, fishing water, resin tree, mineral slope, farm or road justify one long-lived home or several small camps. Players can move tools and storage between sites or rely on trade. Full housing construction stays on its own queue.

## Rare years and local events

Keep each event tied to a suitable place and plausible conditions. Show a leading sign and a physical aftermath. Avoid a fixed annual shopping list.

| Event | What a traveler can discover |
|---|---|
| Desert bloom | A widespread flowering after exceptional rain |
| Great spawning | Concentrated catches and aquatic predators |
| Falling grove | Winds leave unusually valuable fallen timber |
| Low mire | A submerged structure becomes accessible |
| Glasswind | Wind exposes glass-bearing deposits |
| Heavy fruiting | A feeding ground and the animals drawn to it |
| Frost bloom | Cold-reactive plants develop harvestable growth |
| Sporefall | Rare fungi colonize damp surfaces |
| River reversal | A temporary current exposes fresh gathering spots |
| Mineral spring | Groundwater leaves unusual mineral deposits |

## Coverage and evidence

**Starting point, December 18.** The existing [weather code](../Assets/Scripts/Gameplay/World/RegionalWeather.cs) has four numbered phases, differentiated rain and [wet ground](Verification/RegionalRain). [Seasonal gathering](../Assets/Scripts/Gameplay/World/SeasonalSeedSite.cs) already supports early pitchpod resin, a choice between early knotflax stems and later heads, and late frost lichen. The third phase needs a distinct gathering opportunity. Earlier [tool proposals](WEATHER-AND-SEASONAL-TOOL-USES.md) include obsolete clock values. All sixteen full regional combinations and all ten rare events remain open at this starting point.

Add a row for each landed change with its place and season, observed action and consequence, visual evidence, limits, commit or source path and next missing link. Keep the scope tables until the full loop can be demonstrated across years.

| Landed | What the player sees and does | Evidence and next step |
|---|---|---|
| December 18 · Morrowfast knotflax | Green flexible stems, heavy gold heads and bent dormant stalks sway differently. Taking the ripe bundle leaves bare grass. | [Playtest, animation and Continue](Verification/SeasonalWorld/Knotflax/README.md). Existing seasonal choice, new art. Add a distinct Gathering opportunity with its own useful result. |
| December 18 · Grovelands starapples | Blossoms, green fruit, a red apple in Gathering, an empty crown after shaking and bare branches in Stillness. Shake once per year, pick up the physical fruit and eat it. A blocked landing changes the preview. The sidebar names each season. | [Playtest, aging an existing grove, Continue, combat and timing](Verification/SeasonalWorld/Windfall/README.md). [Source](../Assets/Scripts/Gameplay/World/FruitingBoughPart.cs). Next contrast the Spread river bend and its exposed materials. Feeding visits, annual variation and sale testing remain open. |
| December 18 · Spread river clay | In dry High Sun a low clay shelf shows through the water at Sill. Pick out one clay for a tonic flask or haul the mixture, sieve it later and make a larger flask with grit left over. A scoop remains when the edge is bare. | [The two walks, animation and Continue](Verification/SeasonalWorld/Riverbank/README.md). Existing private save, same forge and back to fill the new flask. A one-time margin deposit, no channel drainage or yearly refill. Next contrast the Sodden at a real high-water line. |
| December 18 · Sodden peat mushrooms | Gathering rain brings edible gold caps to selected peat faces at the Peat Works. Pick one from the boards, eat it, roast it or leave a serving for the clay buyer. Some faces produce a second mushroom after more rain. Year and location matter. | [Same bank, two picks, cooking, buyer test, Continue and timing](Verification/SeasonalWorld/PeatCaps/README.md). Includes new art for finite cooking fires. The mushroom is ordinary food. Medicinal spores, new channels, pond wildlife and altered water levels remain open. |
| December 18 · Beating brine | A dry High Sun lifts a glinting layer at the Brine Lens. Peel it by hand, then scrape the hard layer. Scraping earlier yields one crust. The spent plate stays bare. Press a crust into a returned tonic flask and coat a worn buckler. | [The two walks, animation, combat, proofing, Continue and ground reuse](Verification/SeasonalWorld/BrineLens/README.md). Only the existing northern lip of the middle pool. Changing pool levels, exceptional drying and glassmaking sand remain open. Next follow fallen fruit into wildlife behavior. |
| December 18 · Grovelands feeding | During Gathering a lantern-moth can approach a fresh wild starapple, sip once and leave luminous dust. Take the apple before the visit or watch, then eat it. Putting it back never renews the juice. | [Visit, two Continue branches and night rain](Verification/SeasonalWorld/LanternMoth/README.md). [Source](../Assets/Scripts/Gameplay/World/WindfallJuicePart.cs). Controlled native visitor in an existing save. Spontaneous encounters, tracks, larger grazers and predation remain open. |
| December 18 · Private timing check | [Six and eight days](Verification/SeasonalWorld/Calendar/README.md) kept the existing weather frequency in a copied weather calculation. Both would put the Gathering apple save in Flourishing without migration. | Calendar arithmetic only. Release timing is unchanged. Next test how a saved transition affects nearby food, weather history and real trips. |
| December 18 · Spread Stillness and frost bloom | Return to the same low clay bank for silver frost lichen. In a rare budding year, take one now or leave the buds through the second shower for two. Freeze wet ground with a frond. The river thaws independently of a creature caught on it. | [The two seasons, frost bloom, ice, combat and Continue](Verification/SeasonalWorld/Rime/README.md). [Plant](../Assets/Scripts/Gameplay/World/RiverFrostLichenPart.cs). First local example of the rare event. Natural seasonal ice, larger waterlines, buyers and other cold plants remain open. |
| December 18 · Beating Flourishing and Desert Bloom | Green tips after rain give an edible sprig without sacrificing the saltbriar. In a rare year the buds open across a basin during the second rain. Leave the flowers until the rain ends to pick ember-fruit. Press into a returned flask for heat-proofing or help a frozen creature thaw. | [The two choices, rain, animation, gear and Continue](Verification/SeasonalWorld/DesertBloom/README.md). [Plant](../Assets/Scripts/Gameplay/World/RainShootPart.cs). First Desert Bloom on existing wild shrubs. Weather frequency is unchanged. Temporary pools, waterline changes and wildlife response are still open. |
| December 18 · Sodden Flourishing | At the Peat Works, look for eggs, wriggling tails and a pair of yellow eyes among old reed stems. Leave grass open for new reedfrogs or cut a stand for 5 campfire fuel and forgo its brood until next year. | [The hatch, kindling fire, night combat and Continue](Verification/SeasonalWorld/Reedfrogs/README.md). [Nursery](../Assets/Scripts/Gameplay/World/ReedNurseryPart.cs). Two living frogs at most. Passive wanderers avoid harmful terrain when they have a safe step. This is the first local spawn. Rising water, new channels and other wildlife remain open. |
| December 18 · Sodden High Sun | Two dry spells expose firm peat, then an old rack beside the reedfrog nursery. Take its last brick to fuel a campfire or save it for a brew. Step off onto grass to let the mire return. | [Dry footing, night combat, a 6 HP rest and Continue](Verification/SeasonalWorld/PeatShelf/README.md). [Shelf](../Assets/Scripts/Gameplay/World/PeatShelfPart.cs). The same water and stored harvest state survive the change. One small shelf, no buried ruin yet. |
| December 18 · Grovelands Stillness | An abandoned nest in some bare starapple trees exposes one loose knotflax cord. Untie it once. Use it as a snare, make a bandage or braid a binding. A standing tree can still fruit next Gathering. Ordinary groves have broader crowns and mist at the edge of sight. | [One find, two snake encounters, next crop, timber, Continue and rendering](Verification/SeasonalWorld/EmptyNest/README.md). [Source](../Assets/Scripts/Gameplay/World/FruitingBoughPart.cs). The seasonal clock and the two snakes were staged in a private save. No present-day nesting species or live brood is implied. Sap, canopy cover, migration and other wildlife work remain open. |
| December 18 · Spread Flourishing | At the Sill clay bend perch swim upstream. Cast once for a meal, set a trap for later or use both against the same supply. The fish dive after a cast. A tail at the rim means a catch is ready. Leave it through summer clay and winter frost. | [Net, trap, cooking, combat and five Continue checks](Verification/SeasonalWorld/Spawning/README.md) · [reach](../Assets/Scripts/Gameplay/Items/SillPerchRun.cs). Ordinary run. A fishing rod, annual variation, Great spawning and predators still need separate trials. |
| December 18 · Beating Gathering | At old camps the wind reveals a clay stopper among blue jar fragments. Scrape out the tonic flask early or wait until it comes free by hand. Press a saved ember-fruit into the flask and coat a buckler. An empty hollow remains next year. | [Matched art, two routes, combat and Continue](Verification/SeasonalWorld/ScouredCamp/README.md) · [source](../Assets/Scripts/Gameplay/World/ScouredCampPart.cs). Dry wind at the sherds only. No new wind field, drifting stock or Glasswind event. |

### Along the waterline

The same northern cut at the Peat Works now supports frog broods in Flourishing, temporary footing in High Sun and edible caps in Gathering. Come back in Stillness to test a short crossing with visible footing and a safe exit for an unexpected load. Keep the rectangular banks, usable routes and placed objects intact. The pool remains bog-mire. Leave the maw-toad and Gin Frogs alone. The common dry shelf and the rare Low mire event have different purposes. The latter still needs access to a submerged structure.

At Sill, [the same water](../Assets/Scripts/Gameplay/Items/FishPond.cs) now supports the Flourishing perch run, High Sun clay and Stillness frost lichen. Its [stock](../Assets/Scripts/Gameplay/Items/FishStockPart.cs) stays with the shelf. The player can recognize its changing use without a map marker. The land around it remains passable and the camp is optional.

In the Beating, the [open Brine Lens](../Assets/Scripts/Gameplay/World/Generation/Builders/BeatingPassageBuilder.cs) now supports spring saltbriar, summer mineral crust and a one-time flask in Gathering. The private save has pegs, a fire ring and a jar. It has no torn windbreak or sorting bed here. The useful find is at the pitched camp, separate from the water supply. For another site, try a real lee and a wind-deposited mixture whose [size grades](../Assets/Scripts/Gameplay/Preparation/SiftableStockPart.cs) reward using the sieve. Check a consumer for each fraction first.

**Next study, proposed for Stillness.** Use real movement in cool sand to leave short scorpion tracks near dry brush. Let a traveler crossing at dusk spot a recent turn, take the other side of the brush, or risk a closer look. Try a [cord snare](../Assets/Scripts/Gameplay/Entities/CordSnarePart.cs) on the trail and check the existing venom gland drop and its use. A trace may be stale. It should never mark the current position of an unseen animal. Do not add a creature to draw a track.

First check natural activity and noncombat choices. Use the common committed step and actual ground contact. [Zone movement](../Assets/Scripts/Gameplay/World/Map/Zone.cs) also handles placement, transfers, swaps, forced movement, saved entities and removal. Its noise cleanup alone cannot prove a walked step. Bound the tracks by distance and a fraction of a day. Test rain, crossing onto stone, interrupted movement and continued saves. Keep the ground visible beneath combat and compare idle and walking performance.
