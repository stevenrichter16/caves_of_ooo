# Non-Destructive Pixel-Art Sprite Iterations

Hand-pixelled iteration candidates for 10 recently added/improved sprites on `main`.
**None of the originals under `Assets/Resources/Sprites/` were overwritten.**

Every drop-in PNG under `drop-in/` matches its original sprite's exact pixel dimensions,
frame count, and live `FlatBlinkAtlas` eye coordinates — copy any PNG over its target path
to use it in-game, or open it directly in Aseprite / LibreSprite / Pyxel Edit to tweak further.

## Visual Comparisons (Before = Top, Iteration = Bottom)

- `before-after-comparison-6x.png` — 6× side-by-side board for the 8 compact sheets
- `grove-steps-compare-5x.png` — 5× comparison for the 10-frame Grovelands lair steps & living floor
- `scorpion_sand-compare-5x.png` — 5× comparison for the 5-frame animated sand scorpion

## Drop-In Candidates (`drop-in/`)

| Candidate File | Target Asset Path (Not Overwritten) | Size / Frames | Key Improvements |
|---|---|---|---|
| `drop-in/grove-steps.png` | `Assets/Resources/Sprites/Live16x24/grove-steps.png` | `160×24` (10) | Mossy golden-limestone stairs down/up with sunlit daylight crown + 8 seamless low-contrast cavern loam/root/spore floor tiles |
| `drop-in/scorpion_sand.png` | `Assets/Resources/Sprites/Environment/scorpion_sand.png` | `80×24` (5) | Fluid 5-frame animation (curving pincers, alternating leg scuttle, arching venom stinger), warm mahogany sel-out, exact blink eyes at `(6,15)` & `(9,15)` |
| `drop-in/cathedral-frost-vent.png` | `Assets/Resources/Sprites/Live16x24/cathedral-frost-vent.png` | `48×24` (3) | Carved frosted basalt cathedral floor vents with curling layered frost vapor + crystalline 4-point rime-frost floor overlay |
| `drop-in/mirror-mucilage.png` | `Assets/Resources/Sprites/Live16x24/mirror-mucilage.png` | `64×24` (4) | Glossy mirror-sheen teal pools with sky-reflection glints + translucent evaporating low-volume glaze |
| `drop-in/conjured-flowers.png` | `Assets/Resources/Sprites/Live16x24/conjured-flowers.png` | `32×24` (2) | Distinct 2-frame breeze sway, backlit plum-to-rose petals, golden pollen centers, curved foliage & root stone |
| `drop-in/reedback-grazer.png` | `Assets/Resources/Sprites/Live16x24/reedback-grazer.png` | `16×24` (1) | Lean 4-legged quadruped silhouette, cream ruff, sprouting green-and-gold reed mane on spine, exact blink eye at `(2,14)` |
| `drop-in/reedfrog.png` | `Assets/Resources/Sprites/Live16x24/reedfrog.png` | `16×24` (1) | Vibrant leaf-green marsh frog with golden iris highlights, cream throat sac, webbed feet, exact 2×2 blink eyes at `(4..5,12..13)` & `(10..11,12..13)` |
| `drop-in/bandfrog.png` | `Assets/Resources/Sprites/Live16x24/bandfrog.png` | `16×24` (1) | Sleek obsidian-slate & coral-vermilion banded frog with coral-tipped toes, exact diagonal 2×2 blink eyes at `(9..10,12..13)` & `(12..13,13..14)` |
| `drop-in/greatdew.png` | `Assets/Resources/Sprites/Live16x24/greatdew.png` | `16×24` (1) | Gracefully arching mossy fern stalk with 3 luminous glass-shaded seafoam dew-globules & crisp specular sparkles |
| `drop-in/sinkhole-lip.png` | `Assets/Resources/Sprites/Live16x24/sinkhole-lip.png` | `32×24` (2) | Lush overhanging moss cap, cracked layered pale limestone strata, shaded undercut & abyssal drop-off |

## Rebuilding

Run `python3 Tools/Live16x24/build_sprite_iterations.py` to regenerate all drop-in PNGs and comparison sheets.
