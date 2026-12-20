# Honey Bank

[In-game view](../../../Docs/Verification/WorldVisualPass/HoneyBank/Campaign.png) · [Walk and harvest](../../../Docs/Verification/WorldVisualPass/HoneyBank/HoneyBank.mp4) · [ImageGen design](../../../Docs/Verification/WorldVisualPass/HoneyBank/Design.png)

## Visiting the bank

Use the regular 16 × 24 presentation. The Hedgerow in **(11, 2)** on seed
**65** has the layout from the supplied screenshot. Walk north from local
**(23, 12)** onto the front stairs. At **(24, 7)** the beehive immediately
north offers a harvest. Walk east along row 7 for the crossing and the two
remaining hives. Take the steps down to **(35, 7)**. You can go south one
step, then west to **(27, 8)** and north under the bridge.

The existing generator selects this site only if the original hive, hedge
and track fit. The visual changes follow the saved Honey Bank marker. They
don't add a new site, reseed an old visit or reset harvested stock.

## Art and import

The two source sheets and the [ImageGen prompts](../../../ArtSource/Live16x24/HoneyBank/Prompts.md)
are in ArtSource/Live16x24/HoneyBank. To repack, run
`node Tools/Live16x24/HoneyBank/pack.cjs` at the project root with Node
and ImageMagick 7 installed. The two generated sheets live under
`Assets/Resources/Sprites/Live16x24/honey-bank-*.png`.

Each upper cell owns a 32 × 48 patch and its projecting woodwork. A
64 × 128 slot leaves space for the upper rim and supporting posts. The
three side flights have their own slots. The front flight belongs to its
bank face and keeps the existing threshold below. The upper renderer
continues to handle visibility, time of day, stairs and bridge cutaways.

The reference player is absent from both sheets. The campaign draws the
current actor. Hives, bushes, the candle and baskets come from the current
occupants. A basket filled with something other than honeycomb uses the
game's generic stocked basket.

## Verification

The Play Mode capture uses SampleScene in an isolated copy. The capture
tool staged the seed and approach on the lower path and advanced the clock
to daylight. Keyboard input handled the stairs, harvest and crossing.
HoneyBankArtTests checks the art after removing the ground hive and after
changing the basket contents. SheafgateTests covers traversal and saves.
