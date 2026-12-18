# Rain on exposed ground · 17 December 2026

On an existing turn in the Sodden, the regional forecast already called for rain. The player can now see drops, splashes, a damp surface and a weather reading. The two frames below hold the rain, camera and player still and toggle just the surface pass.

[Rain alone](sodden-before.png) · [Rain with damp ground](sodden-after.png)

One surface mask covers the visible chunk. Ground catches broken reflections in dips, hard surfaces reflect more sky, sand keeps a warm undertone and existing water stays distinct. Interiors, visible cover and undisclosed terrain are excluded. The sheen ends when rain stops. It adds no liquid, movement cost or lasting tile changes.

The saved clock controls rain. Each weather window spans 5% of a day. Sixteen windows still form one seasonal phase, or 80% of the longer day. Ambient motion uses elapsed frame time at up to 30 updates per second while waiting for input. It cannot advance the forecast or simulation.

## Evidence and limits

- Unity 6000.3.4f1 on Apple silicon, Metal. An isolated standalone GameBootstrap player continued a copy of an existing save in the Sodden at tick 7040. The camera captured ten seconds including a stationary interval, zoom and four steps. Save and Continue at tick 7080 reproduced all 2,099 entries in the visible map survey, compared without relying on order.
- Controlled travel and time selection placed the same player in rainy stretches of the Spread at 7200, Grovelands at 7800 and Beating at 17400. Each pair used a real weather window. These comparisons sample four regions. They do not establish a naturally walked route through all four.
- No terrain passes, tile writes, fog uploads or changes in the surface texture upload count over a stationary 1.35 seconds. Four moves during filming caused four map passes. The animation and GPU work still have a cost. No frame-rate claim for other hardware.
- The targeted calendar run passed 587 checks. The wet-ground run passed 65, including all four supported biomes, rain ending, shelter and idle updates. These runs overlap. The complete project suite was not rerun.
