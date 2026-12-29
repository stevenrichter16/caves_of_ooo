# Market Landing

## Campaign

Start the normal game in the 16 × 24 presentation. From the glade, head
two chunks east to the Spread at **(13, 10)**. Look for the stone road
in the northwest of the chunk. From local **(11, 9)** walk north four
steps to the middle of the deck. Press Page Up twice from the default
zoom for the close view. Page Down zooms out.

The dock merchant trades and the stores hold supplies. From **(17, 4)**,
press **C**, then **S** to interact south with the winch. Choose **raise
the sling** or **lower the sling** and press Enter. Each use takes a turn.
After the choice commits, the pulley turns and the load swings for two
seconds. The game saves the resting position and inventories. Generation
leaves previously visited chunks in existing saves alone.

### Campaign captures

- [The walk up the steps in rain](../../../Docs/Verification/WorldVisualPass/MarketLanding/Arriving.mp4)
- [The pier in daylight](../../../Docs/Verification/WorldVisualPass/MarketLanding/Campaign.png)
- [Both winch actions](../../../Docs/Verification/WorldVisualPass/MarketLanding/CargoWinch.mp4)

These were recorded in SampleScene in Unity Play Mode using seed 64 and
an isolated save. The capture tool placed the player at the neighboring
chunk's east edge and advanced the clock between weather conditions.
Movement and interactions use the campaign controls.

### Implementation

MarketLandingSite reserves the inlet during Spread terrain generation.
The same zone still gets its field, population, trade and activity passes.
The player keeps the campaign's movement, appearance, held gear and combat.
FlatPixelMarketLanding resolves the marked floors and disclosed fixtures.
The ground and goods sheets live in Assets/Resources/Sprites/Live16x24.
Run `node Tools/Live16x24/MarketLanding/build.cjs --world` to rebuild them
from the individual drawings and the two swinging-load sequences.

## Original composition study

Choose **Caves Of Ooo → Scenes → Open Market Landing**, then press Play.
Walk with WASD or the arrow keys. Within two steps of the red-capped
dockhand, press E or Space to raise or lower the sling. The landing runs
in its own zone and leaves the campaign and saves alone.

## Art

The saved scene contains ordinary SpriteRenderers grouped by location.
The 32 PPU point-filtered sheet lives in Assets/Art/MarketLanding.
The view is composed on a 640 × 426 grid. Positions in the art source
start at the top left. The character grid advances by 16 × 12 art pixels
and sorts the figures by foot height.

Running `node Tools/Live16x24/MarketLanding/build.cjs` from the project
root with Node 22.2+ regenerates the PNG and import metadata and writes
the placement recipe to Library/MarketLanding.json. Sprite IDs follow
names, so a changed drawing can be reimported without rebuilding the
scene. The source uses only built-in modules and needs no input image.

## Restoring the original layout

The saved .unity file is editable directly. To explicitly regenerate it
after changing the layout code, use a scratch project copy. Copy
BakeLanding.cs.template into Assets/Editor as BakeLanding.cs, run the
Node command above, then launch Unity on that copy with
`-batchmode -executeMethod CavesOfOoo.Editor.BakeLanding.Build -quit`.
This overwrites MarketLanding.unity, including manual edits. When moving
a solid prop or the initial actors, also update the walkable bounds and
starting cells in MarketLanding.cs and run MarketLandingTests.
