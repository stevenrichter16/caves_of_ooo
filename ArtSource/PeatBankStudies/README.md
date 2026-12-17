# The peat bank

**Art direction for the Sodden** · A raised shore in daylight, with the same landforms under local light at dusk. Use the traditional study as a test of whether the silhouettes still work when detail goes away. The raised version is the daytime standard.

[Walk the study](index.html) in a browser from a local checkout. No server, build, account or save is needed. Use the arrow keys or click to walk, C beside a door or chest, G for the grid and R to reset. Keys 1, 2 and 3 switch the art while keeping position and door and chest states. Use **Concept art** to see the original paintings.

| Direction | Walkable study, 3× capture | Painted reference |
| --- | --- | --- |
| Traditional | [Clear ground and silhouettes](walk-traditional.png) | [Graphic color](01-traditional.png) |
| Raised bank | [Daylight](walk-day.png) | [Mass and relief](02-relief.png) |
| Dusk | [Evening](walk-dusk.png) | [Last light](03-dusk.png) |

## Decisions

- **Give the place a trade.** Sumphold sits on raised ground at the bog edge. Its peat cutters and boat builders are in [Geography](../../Lore/History/02_Geography.md). Here you can follow a dark block with an ochre seam from a notch on the shore to the cutter’s basket and the drying rack. The rack, tools, lighting and layout are art proposals.
- **Keep the working grid.** The scene is 400 × 264 logical pixels, or 25 × 11 cells at 16 × 24. Silhouettes may extend beyond the cells their objects occupy. At the foot of each alder, two cells block travel in this example. Where a visible traveler overlaps the crown, its leaves recede while the roots stay grounded. Try the [canopy test](walk-canopy.png).
- **Let materials explain depth.** Use a light moss lip, exposed roots, a recessed cut face and a thin wet line. Interrupt the edge at steps. Follow that break out to the pier. A footfall over water sends out a small ripple. Preserve the quiet field around the traveler and the banded snake.
- **Give objects different shapes.** A clear horizontal bench with a tool rail, a rounded still with a bent copper neck and flat chests with contrasting clasps. Opening the workshop door continues the path across the threshold. In the evening it also lets light fall outside.
- **Use local light.** Amber belongs to work and habitation here. Blue-green glints gather close to the wet edge. Keep the ochre traveler, cream snake bands and open ground legible at both times of day. Limit motion to short, small cues and support reduced motion.

## Scope and verification

The three paintings are composition references made with the built-in image tool. [Exact prompts and reference order](PROMPTS.md). The separate walkable study draws each scene at game cell scale. It borrows the existing traveler frames and reed frog from [Live16x24](../../Assets/Resources/Sprites/Live16x24/). Its other scenery and figures are drawn in [bank.js](bank.js). Its illustrative terrain, inspection, pathfinding, light, doors and chests run only here. No Unity, save, combat, trade or crafting behavior is changed.

The optional [browser check](verify.cjs) runs with Node, Playwright and an installed Chrome using `node verify.cjs` when Playwright is on the module path. It checks the pier edge, door collision, entering the workshop, both chests, inspecting the rack, moving under a canopy, changing art, plate loading, the grid, motion and narrow-screen width. The captures show the running study. This is a static arrangement with freely moving scenery effects. It has no fog of war or hidden actors.

## First Unity milestone

Take one real bank and workshop through ordinary walking, targeting, Examine and returning after a save. Start with the bank, alder and door. Derive the lip from the actual shore mask and steps from the crossing. Keep cell ownership, actor disclosure, targeting and passability in the game. Establish the current room’s existing silhouettes independently of changes to unrelated gameplay Parts. Only allow the canopy to react to an actor that is already visible. Preserve functional differences such as an open door versus a closed one with or without colored light.

Check the scene again at the ordinary camera distance with the full HUD, on crowded ground with a dropped item, with combat and status effects under the canopy, and against a second differently shaped shore. The still and bench need another read at that distance. Measure scrolling and lighting cost in the player before scaling the treatment to other regions.
