# Native 16×48 trial

Use **Pause → Graphics → Platforms → Native 16x48** in the 16×24 world view. From Original, press Right twice. Changing the art refreshes the current zone. The setting resets to Original on restart.

[Compare the three settings](Comparison.png) from left to right. The center column is the native trial. The left column shows the earlier Original setting and the right column shows Polished at 32×96. The four rows show seed 65 chunks (8, 7), (8, 1), (7, 4) and (10, 2). Each row uses the same player cell, zoom and game clock across all three captures.

[Honey Bank](HoneyBank.png) has its own composition. Original and Polished keep its earlier artwork. Native uses a dedicated sheet with 16×48 slots. Hives, harvest states, baskets and the hero still draw from the campaign.

[View twelve native platforms](Platforms.png) · [See the full campaign screen](Campaign.png) · [Find the setting in Graphics](Graphics.png)

## Verification

All 100 focused Unity Edit Mode tests passed. The Play Mode check captured all three settings in 20 locations. At Honey Bank in seed 65, chunk (11, 2), the player climbed the stairs and walked to (24, 7) on the upper level. Switching from Native to Original and back kept the player on that level.

## Rebuild

Run the commands below from the project root with Node and ImageMagick 7. The first two commands are necessary only when the ImageGen sources or their registration points change.

```sh
node Tools/Live16x24/HoneyBank/pack.cjs
node Tools/Live16x24/RaisedPlatforms/pack.cjs
node Tools/Live16x24/RaisedPlatforms/pack-native.cjs
```

The native packer uses the same registered artwork as the high-resolution pass. It groups low-contrast texture, retains small bright and dark accents, and lays out the mortar, plank joints and four stair sets on the smaller pixel grid. The runtime loads the 512×336 material atlas and paints directly into the original zone frames. The 288×432 Honey Bank sheet uses its own 16×48 slots.

Regular native frames use 16 pixels per unit and a pivot at (8, 12). The tall portico pieces keep their existing 16×76 canvas so the vaults fit. Those extra rows are headroom above the walking surface. Lower-road openings, stair thresholds and hidden stair cheeks keep their existing visibility rules.
