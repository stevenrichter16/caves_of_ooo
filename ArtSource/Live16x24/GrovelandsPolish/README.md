# Grovelands · woodland art sources

[Play Mode comparisons](../../../Docs/Verification/WorldVisualPass/Grovelands/Polish/Compare.html) · [Packed atlas](../../../Assets/Resources/Sprites/Live16x24/grovelands-polish.png) · [Packing script](../../../Tools/Live16x24/GrovelandsPolish/pack.cjs)

## Visual direction

Give the Choir a forest whose shapes rhyme. The broad leaf fans reappear on fruiting shelves. The central fork of a tree reappears in the ivory pipes of a living column. A burgundy sundew shows amber drops at the tip of each spoon. The scarlet growth sits in a tighter knot of roots. The two red plants should remain distinguishable from a distance.

The moss, soil and water have a narrower value range than the interactable plants. Their ground textures stay low enough in contrast for the player's yellow hood and dark feet to read in the clearings. Native occupants and the visible edge masks decide which features are present. The design adds no new harvest locations or changes in height.

## Rebuild

From the project root with Node and ImageMagick 7 on PATH, run `node Tools/Live16x24/GrovelandsPolish/pack.cjs`. The five PNGs here are the original ImageGen outputs. The packer slices them into individual forms, registers stems and feet, builds terrain transitions and animation poses, then writes a point-sampled RGBA32 atlas. Keep the adjacent Unity .meta. Art can be revised by changing the inputs or the packing script. The script prints the frame ranges in order. Keep those ranges in sync with PeatWorksPalette.Grovelands.cs.

| Frames | Content |
| --- | --- |
| 0–191 | Compact trees, broad canopies, wind poses and trimmed crowns |
| 192–308 | Moss, woodland litter and worn track transitions, with 12 variations per flat surface |
| 309–356 | Ferns and dry or folded mendleaf, including breeze poses |
| 357–466 | Interwoven walls, damaged ends and isolated shelf fungi |
| 467–575 | Column light, split bark, spring, sign, grove-red, sundew, compost, caches and crop stages |
| 576–738 | Fen water edges, tendrils, vents, iron and joined or damaged shelves |
| 739–756 | Blooming cups, dry brush and hollow wood |
| 757–777 | Seven starapple states with three wind poses each |
| 778–921 | Three continuous 8 × 6 patches for unbroken expanses of moss and path |

## Generation record

### [Forest canopy](crowns.png)

Transparent. Original prompt.

```text
Original production pixel sprites for the Grovelands, a dense cathedral forest grown by a fungal choir, in a strange GROTESQUE PASTORAL overhead 16-bit RPG. Like an archaic woodcut from a beautiful and slightly unsettling village herbal, translated into crisp chunky hand-placed hard pixels. Rich darkest plum outlines around individual masses; broad simple bold asymmetric silhouettes with tightly designed detail, few-tone clusters. Strong warm light from upper left, rich pine darks, petrol-green depths and young moss gold highlights, occasional muted violet or earthen rust. Clear high contrast at a distance, no painterly texture, no gradients or glows, no isometric diamonds. Same orthographic overhead 3/4 game view facing south throughout. Each sprite is a separate entirely visible, clearly separated cutout on TRUE TRANSPARENCY. Leave generous transparent gutters around and BETWEEN every sprite. NEVER crop or touch any sprites together. No extraneous elements, ground pads, cast shadows, words, numbers, labels, frames, swatches or grid lines. 
Wide 2:1 canvas. Precise invisible 4 COLUMN × 2 ROW grid, each square cell one mature old tree, exactly EIGHT trees, each same apparent size, one rooted central trunk each, entire tree visible including the tips and roots. Aspect each overall 1:1 or a little taller. Very important for sprite slicing: FULL WIDE LEAFY CROWN ONLY IN THE UPPER HALF of each tree, lower HALF is a much NARROWER visible sinuous, knotted trunk with close-set roots fitting in the middle third. Dark cinnamon bark with golden worn ridges and teal shade, leaf clumps like overlapping scalloped fans, dark undercut, bright leaf edges, bark grows like fluted muscle. Convey animals hiding in the shapes of trees: the suggestion of an eye in a burl or a rib in a branch, no literal faces. No fruits.
Top row from left:
1. Pollarded forest oak, lopsided dome of three great mossy leaf pads held up on a Y shaped twisted living fork with a hollow knot.
2. Elegant low flat-top pagoda tree with broad horizontal scalloped teal fans like folded shelf fungi atop one leaning burnt orange trunk.
3. Twisted strangler tree, two narrow trunks braided around an almond gap, bright olive leaves in a round high crown, two little dangling tendrils.
4. Stoic narrow cypress shaped like a single folded green wing, high deep blue green plumes with golden tips, a dark foot and a pale seam on a sinewy long slender trunk.
Bottom row:
5. Windswept deciduous old tree, broad wind-swept top to right, tiny bronze new growth near left edge, trunk has a big arched hollow with amber lip.
6. Dripping umbrella of deep malachite willow boughs with four short waterfalls of moss at the rim, thin graceful gold bark, crown sits high on trunk.
7. Flint-dark tree with bright yellow-green fan-shaped leaves like ginkgo, pale antler branches.
8. Ancient ribbed flared oak, dark moss clumps like a broccoli head high only, subtle soft purple bracket fungi down left trunk. 
Eight equally weighted finished playable pixel art assets. Only 8 on transparent.
```

### [Living columns and understory](choir.png)

Transparent. Used crowns.png for style.

```text
Original production pixel sprites for the Grovelands, a dense cathedral forest grown by a fungal choir, in a strange GROTESQUE PASTORAL overhead 16-bit RPG. Like an archaic woodcut from a beautiful and slightly unsettling village herbal, translated into crisp chunky hand-placed hard pixels. Rich darkest plum outlines around individual masses; broad simple bold asymmetric silhouettes with tightly designed detail, few-tone clusters. Strong warm light from upper left, rich pine darks, petrol-green depths and young moss gold highlights, occasional muted violet or earthen rust. Clear high contrast at a distance, no painterly texture, no gradients or glows, no isometric diamonds. Same orthographic overhead 3/4 game view facing south throughout. Each sprite is a separate entirely visible, clearly separated cutout on TRUE TRANSPARENCY. Leave generous transparent gutters around and BETWEEN every sprite. NEVER crop or touch any sprites together. No extraneous elements, ground pads, cast shadows, words, numbers, labels, frames, swatches or grid lines. 
Create the companion sheet to the visual reference, use the same artistic style and light, replace ALL trees with small living plants and interactable fungal details. SQUARE 4 by 4 grid of SIXTEEN (16) INDIVIDUAL OBJECTS. Each must be centered with generous room inside its own cell. Be precise with the count. Objects are not scenes. Each fills roughly 78% of its square. Each species has its own incredibly recognizable shape, as iconic and readable as a bold old woodcut. No feet or legs, no people. No tree canopies.
Row ONE, 4 separate tall narrow MYCELIAL COLUMNS like ivory skin draped over violet apertures. Each is a surreal living candle with curving pale ivory bone-like folds stretched over dark grape colored membrane, slender turquoise vein, small roots. High contrast. 1 forked into two choral pipes, 2 twisted around a single vertical pointed slit, 3 curls right like a conch with pleated gills, 4 tapers left like a hooked finger.
Row TWO, 4 separate undergrowth. 1 woodland fern bush of curled ocher fiddleheads & deep fern green lace fans, 2 handsome forearm sized fern bush of blue-green leaves with serrated edges and pale ribs, 3 healing plant of four large silvery mint leaves, contrasting central ivory veins on blue dark stems, 4 same silver plant folded up like praying hands with two subtle dew drops.
Row THREE, 4 highly distinctive specimens. 1 dangerous-looking little red growth with three plump scarlet juicy lobes fused on twisted living roots, 2 spiny wine-red sundew with tall curling spoons and sticky honey drops on the tips, 3 three tiers of overlapping lavender & violet scalloped shelf mushrooms with warm ochre gills and ridged crescents, 4 coral pink fleshy cup fungus, split mouth with several golden pores.
Row FOUR, 4 separate small interactable objects. 1 low oval bright turquoise spring welling from inside a braided round rim of knobby ivory roots, water visible, no building, 2 small wooden trail sign grown from a gnarled living stalk, blank rectangular honey bark sign face bordered by branches and a leaf, no text or arrows, 3 strange sea anemone of three tall twisting and curling turquoise tendrils tipped in pale yellow, 4 angular purple-black ore outcrop with three thin vivid orange iron vein fractures.
Assets must stay independent, BOLD pixel clusters sized for a 32 px game sprite, no ground or pedestals.
```

### [Thickets, fields and ground details](banks.png)

Transparent. Used choir.png for style.

```text
Original production pixel sprites for the Grovelands, a dense cathedral forest grown by a fungal choir, in a strange GROTESQUE PASTORAL overhead 16-bit RPG. Like an archaic woodcut from a beautiful and slightly unsettling village herbal, translated into crisp chunky hand-placed hard pixels. Rich darkest plum outlines around individual masses; broad simple bold asymmetric silhouettes with tightly designed detail, few-tone clusters. Strong warm light from upper left, rich pine darks, petrol-green depths and young moss gold highlights, occasional muted violet or earthen rust. Clear high contrast at a distance, no painterly texture, no gradients or glows, no isometric diamonds. Same orthographic overhead 3/4 game view facing south throughout. Each sprite is a separate entirely visible, clearly separated cutout on TRUE TRANSPARENCY. Leave generous transparent gutters around and BETWEEN every sprite. NEVER crop or touch any sprites together. No extraneous elements, ground pads, cast shadows, words, numbers, labels, frames, swatches or grid lines. 
A new sheet to accompany the supplied art reference. Replace every asset with a different species of low scenery for the forest floor, keeping the same art direction. Exact SQUARE 4 × 4 invisible grid of SIXTEEN individual separate assets, one sprite neatly centered in each grid cell with transparent space all round. NO captions. Avoid little loose pieces. Frame each object completely. Each sprite uses about 75 percent of its square. Selective restrained palette, high legibility with rather chunky pixel clusters at small game scale.
ROW 1, four compact sprites in separate cells: (1) an upright rounded WALL of thorny twisted grapevine branches tightly plaited like blackthorn wicker, clad with dense little dark teal ivy leaves and a few bright moss edges; (2) second variant of that barricade wall with brighter moss-covered woody roots and a looping vine twisting around it; (3) clump of dry sharp curled golden tawny thorn brush, silhouette like a claw; (4) fallen low dark hollow log lying on its side, hollow at left, a few mossy leaves on its top.
ROW 2, four low forest objects: (1) a low moist mound of umber compost earth bound up in ochre roots like a braid, horizontal; (2) similar mound of black earth with a discarded ribbed carapace of a golden insect half decomposed, no creature; (3) fat little weathered buckskin satchel half buried in moss and brown compost, with dark flap and ochre button; (4) an oval ring of ocher and teal mineral stones around a deep charcoal steam vent with two tiny silver wisps curling up.
ROW 3, four forest farm plants with no containers: (1) young choirwick sprout with green blades and single closed bud; (2) mature choirwick plant like three slender dark stems topped with tall ivory and gold fluffy luminous cattails held in a blue-green rosette; (3) sourmantle crop sprout, two tiny lime mushroom buttons just pushing through soil; (4) mature sourmantle crop, a distinctive cluster of yellow-green capped mushrooms with deep olive gills and thick white stems.
ROW 4 loose decorative forest floor sprites seen from HIGH ABOVE, SPARSE AND FLAT for use on a forest floor, no mounds or rocks or shadows: (1) small scatter of four tiny fallen ochre and russet ginkgo leaves; (2) a tiny curled pale forest root with a single gold leaf; (3) small low cluster of a few forest green moss tufts with tiny clover leaves at the rim; (4) tiny three-leaf dark pondweed lily pad cluster with a single pale green unfurling leaf. Bottom row has small details, never overpower the main sprites.
```

### [Floor and water materials](floor.png)

Opaque. Original prompt.

```text
A production MATERIAL SHEET for low contrast flat walkable ground in a beautiful 16-bit top-down pixel RPG, a strange old fungal forest called the Grovelands. Exactly four square TEXTURE SWATCHES in a borderless two by two grid, sharp cutoff exactly halfway along both axes. Every quadrant is truly continuous from edge to edge. Flat orthographic camera directly overhead. FULL BLEED opaque texture asset. No labels, margins, badges, characters, trees, UI, scenery, borders, light sources, shadows of objects, or vignettes. NOT four landscapes or scenes. Pixel art textures, sharp-edged and deliberately clustered square pixels. Design as if a whole tiny player is only one eighth of the width of a quadrant. Only small, sparse tone-on-tone detail, spread evenly. Broad calm unmarked areas. No focal subjects. Every swatch dark and muted enough to present a foreground of detailed sprites.
UPPER LEFT quarter: deep evergreen teal damp forest floor, velvety thick moss in subtle clumps, irregular, rare tiny specks of lighter clover.
UPPER RIGHT quarter: lighter woodland green and olive soft mossy meadow ground, scattered short strokes of golden new growth, a few tiny fallen leaves.
LOWER LEFT quarter: earthy muted ochre and burnt umber bare forest footpath material covering the whole quadrant, occasional embedded tiny flat stone and wood fragment, tamped moist earth. This is pure earth, no trail or grass edges.
LOWER RIGHT quarter: very dark clear blue-green turquoise woodland pool water, quiet and still, with a sparse few broken horizontal threads of reflected brighter jade, no banks or land, no vegetation.
Crisp pixel art cluster shapes like a handmade game from an illustrated old herbal. Deep aubergine shadows, no gradients.
```

### [Seasonal orchard and shelf walls](orchard.png)

Transparent. Used crowns.png for style.

```text
Original production pixel sprites for the Grovelands, a dense cathedral forest grown by a fungal choir, in a strange GROTESQUE PASTORAL overhead 16-bit RPG. Like an archaic woodcut from a beautiful and slightly unsettling village herbal, translated into crisp chunky hand-placed hard pixels. Rich darkest plum outlines around individual masses; broad simple bold asymmetric silhouettes with tightly designed detail, few-tone clusters. Strong warm light from upper left, rich pine darks, petrol-green depths and young moss gold highlights, occasional muted violet or earthen rust. Clear high contrast at a distance, no painterly texture, no gradients or glows, no isometric diamonds. Same orthographic overhead 3/4 game view facing south throughout. Each sprite is a separate entirely visible, clearly separated cutout on TRUE TRANSPARENCY. Leave generous transparent gutters around and BETWEEN every sprite. NEVER crop or touch any sprites together. No extraneous elements, ground pads, cast shadows, words, numbers, labels, frames, swatches or grid lines. 
New sheet especially for SEASONAL STARAPPLE trees, bracket mushroom walls, and organic borders. Replace everything in the reference with NEW GROVELANDS SPRITES drawn to match. 4 COLUMNS by 3 ROWS, precise 4:3 landscape, exactly twelve CUTOUTS. Center each icon in the cell, fit fully, separate transparent gutters.
TOP ROW shows seasonal stages of the SAME SMALL fruit tree on a single twisted elegant dark root with short forked boughs, the long curled roots clearly visible. Compact lopsided crown made of four tufts of jagged leaves. 1. teal-green leaf crown covered in a handful of conspicuous ivory and pink-white apple flowers each with gold center. 2. identical tree but with a pair of very visible acid GREEN unripe apples. 3. same tree but a large saturated ruby-red apple on a tiny green stem hanging on right. 4. same healthy leafy green tree after harvesting, NO FRUIT OR FLOWERS.
MIDDLE ROW: 1. That same small tree in winter, bare of leaves, fine twisted rich brown bark, asymmetrical forked branches. 2. identical winter tree with a golden woven abandoned nest in the fork, and a conspicuous long cream-colored string hanging down from nest on the right. 3. Same winter tree and abandoned nest but NO string. 4. a dark fallen hollow branch with very small shelf mushrooms on it.
BOTTOM ROW each a complete and distinct tight cluster of lavender shelf mushrooms growing into each other on a dark plum-colored knotted column, like a living barrier. Big purple and mauve scalloped caps with pale rims, golden gills visible in places, deep violet seams. 1. Very tall narrow vertical stack of five tiers, shelves growing out towards left & right of a central core. 2. Another such vertical growth with mostly rounded fans, skewing to the right; 3. low and WIDE row of nearly touching mushroom growths like three interconnected overlapping shelved fungi. 4. wide fat cluster with thick curling violet halves flowing together, each cap bears concentric rings. Calming but alien violet and pale champagne tones. Different shapes but ONE species.
Keep all twelve pixel art game sprites cleanly separated. In particular, no soil, no surrounding decorations.
```
