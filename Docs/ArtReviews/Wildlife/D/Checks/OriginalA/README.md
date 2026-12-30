# A in the D5 player

[Ten pairs at gameplay size](Retained.png) · [Fourfold detail](Retained-4x.png) · [Capture table](Retained.csv) · [Restored artwork](../../../A/Profiles/Authored-4x.png)

The player should see the same pose when the traveler steps to either side. The Gin Frog looks toward the camera. The Pricklebrow Gecko keeps its earlier angle. The user restored the freedom to choose the best pose for each animal on December 30.

Rows 1 and 2 show the traveler to the west. Rows 3 and 4 show the traveler to the east. Within each pair the first row is the original PA0 reference, the next D5. The columns are Reedback Grazer, Furrowstalker, Gin Frog, Riverwarden and Pricklebrow Gecko. Each sample immediately precedes the strike.

- At the restoration checkpoint `0a14613cd` the entire Assets tree matched the pre-direction version `e9de244d3` at tree `b40297503427515af741e9a07b8b004818ce0fbd`. The new D runtime was tested separately on `1c3007a6c`.
- Ten staged attacks matched the original actor, map, tick, roll seed, both positions, scale, starting HP, sprite, texture rectangle and damage. All 780 reference and 920 candidate samples retained the same horizontal sign and zero position offset. The actor returned to the starting tile art in every take. A's stationary attack is the control here.
- The last column measures all different pixels inside the lit 16 × 24 cell. Cloud, weather, tint and surroundings can change a lit cell even when the source art and transform agree. See [the rebuilt file checks](../Preserved.csv) for the comparison of the actual textures.
