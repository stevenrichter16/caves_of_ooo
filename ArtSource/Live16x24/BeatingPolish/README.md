# The Beating · land and guest cloth

[Play Mode comparisons](../../../Docs/Verification/WorldVisualPass/Beating/Polish/Compare.html) · [Game atlas](../../../Assets/Resources/Sprites/Live16x24/beating-polish.png) · [Packer](../../../Tools/Live16x24/BeatingPolish/pack.cjs)

## Direction

In [the oath of the cloth](../../../Lore/Codex/04_TentRightOath.md) a guest receives water, shade and three days of protection. Three diamonds on the cloth are an artist’s interpretation of those days. The salutation at First Tent is a drop of water below a blazing sun. The rug gives the host a place to stand, while the diamond band at [Wellmeet](../../../Lore/Factions/07_TentRight.md) turns around the shared well. The two centers are drawn as whole designs before being cut into cells.

The wilderness uses pale salt, dark teal brine and a long run of wind-polished sand. Fossils curl out of the rock. Warm light picks out the upper faces of the ridges. Thorny forks carry the buds, flowers and fruit of the same plant. Scale the props from their ground contact so the roots hold still in the wind.

## Build

With Node and ImageMagick 7 on the path, run `node Tools/Live16x24/BeatingPolish/pack.cjs` from the project root. The source images stay outside Unity. Only the output PNG and its import settings belong in Resources.

| Atlas slots | Material |
| --- | --- |
| 0–263 | Sand run with the three-row shift at each 24-cell wrap |
| 264–519 | Crust, brine edges, depleted film and sandstone walls |
| 520–650 | Outcrops, brush, saltbriar, crystals, travel props, connected water and stone walls |
| 651–842 | Oil, slick and trace |
| 843–1674 | Tracks, clay, shingle, chalk, roads and court paving |
| 1675–1866 | Twelve dune phases and all sixteen neighbor masks |
| 1867–1926 | Cairns, fire rings, stakes, sorting beds, shards, footings, wayposts, columns and screens |
| 1927–2182 | Indigo and madder shelters, guest paths and mats |
| 2183–2217 | Guest pole, stalls, locker, five well states and shelf |
| 2218–2395 | Wellmeet’s 11 × 7 court, First Tent’s 11 × 9 carpet and reserved scale slots |
| 2396–2435 | Ten rows of saltbriar art, two orientations per growth stage |

Each 32 × 48 frame covers one original 16 × 24 cell at 32 pixels per unit. The atlas has 64 columns and 39 rows. Of 2,436 addressed slots, 2,403 contain art. This count includes neighbor variants, repeated animation poses and the pieces of larger designs. The 33 intentionally empty slots retain their native art or are unused. No frame numbers from the frontier pages are used to look up the extra plant art.

## ImageGen sources

### [outcrops.png](outcrops.png)

Transparent rock, salt and plant grid.

```text
Production PNG sprite sheet for an original top-down pixel art fantasy game called Caves of Ooo, set on the salt wastes of the Beating where a world tree once cast almost no shade. Art direction: a beautiful, strange hand-cut woodblock almanac translated to precise, chunky 16-bit pixel clusters. Hard stepped edges, rich dark aubergine contours, intentional angular silhouettes, bold internal shadow shapes, few-tone ramps. Bleached bone and honey edges on weathered rust, deep indigo shadow, chalk white and small intense turquoise accents. Strong light from upper left. Use a consistent steep overhead RPG game camera from the south, no side views or isometric platforms. Shapes large enough to read at a final width of 32 pixels. No tiny noisy details, soft illustration, gradients, sparkles, magical halos or glow. No people, shadows outside the silhouette, scenery, floating pieces, UI, letters, numerals, borders or labels. Each object is centered in its own equal-size cell, generously spaced, a fully visible separate silhouette with TRUE TRANSPARENT BACKGROUND and gaps between objects. Do not crop anything.
SQUARE invisible grid with precisely 4 columns and 4 rows, SIXTEEN separate environment cutouts, each fits within 82% of its own cell. Distinctive desert botany, scarified sandstone and fossil shapes that suggest long-dead buried beasts, never literal faces. Read from left to right:
ROW 1 — Four distinct sandstone boulders with strata and ocher honey edges. 1 big asymmetrical lump with a single fossil spiral visible on its broad face. 2 tapered hoodoo with a visibly wind-carved hole off center. 3 three short sharp layered split fragments with a thin diagonal chalk seam, grouped into one boulder. 4 low sculptural cluster with rib-like flutes curving into its side.
ROW 2 — 1 starburst of salt crystal shards in a dark red rock seam, pale blue WHITE prismatic mineral facets, 2 a smaller bedding of angular white salt cubes encrusting the top of charcoal russet rock. 3 an ancient narrow but tall octagonal honey sandstone pillar with one carved ring of three diamonds and broken fluting. 4 ruin of the same pillar now broken off halfway up, jagged stump and one slab at its foot.
ROW 3 — Four variations of dead dry brush for the desert. 1 twisted low amber tumbleweed, 2 a reaching silhouette with hooked finger-like twig tips, 3 a compact rosette of curled ochre dead blades, 4 a pale fan of wiry gold seed heads dried to straw. All four are dry plants, different silhouettes, no pots.
ROW 4 — Four saltbriar growth stages, ALL showing a twin fork of dark woody hooked branches with sharp thorns. 1 gnarled saltbriar with just a few blue-grey leathery leaves and a thorn at each pale tip. 2 fresh spring growth with two tufts of striped, spear-shaped, teal-green leaves and yellow tips. 3 same with two full scarlet-pink flowers at the tips with gold hearts. 4 same with two tight dark-pink unopened rosebuds.
Make all sixteen sprites visually balanced and discrete.
```

### [guest.png](guest.png)

Transparent camp and well grid. Uses outcrops.png as its visual reference.

```text
Production PNG sprite sheet for an original top-down pixel art fantasy game called Caves of Ooo, set on the salt wastes of the Beating where a world tree once cast almost no shade. Art direction: a beautiful, strange hand-cut woodblock almanac translated to precise, chunky 16-bit pixel clusters. Hard stepped edges, rich dark aubergine contours, intentional angular silhouettes, bold internal shadow shapes, few-tone ramps. Bleached bone and honey edges on weathered rust, deep indigo shadow, chalk white and small intense turquoise accents. Strong light from upper left. Use a consistent steep overhead RPG game camera from the south, no side views or isometric platforms. Shapes large enough to read at a final width of 32 pixels. No tiny noisy details, soft illustration, gradients, sparkles, magical halos or glow. No people, shadows outside the silhouette, scenery, floating pieces, UI, letters, numerals, borders or labels. Each object is centered in its own equal-size cell, generously spaced, a fully visible separate silhouette with TRUE TRANSPARENT BACKGROUND and gaps between objects. Do not crop anything.
Use this sprite sheet ONLY as reference for style and scale. REPLACE all its subjects with sixteen NEW individual game props for a wasteland civilization that swears to give every guest water, shelter and protection for three days. Human mending and care visible in every object. Three diamond-shaped stitches recur in the cloth. Strong clear silhouette at thumbnail size.
SQUARE invisible grid 4 columns by 4 rows. All sixteen are complete individual objects including the bottom row, no overlap.
ROW 1  1 A functioning water cistern, beautiful round weathered sandstone rim with clearly visible bright clear turquoise WATER, a little indigo cloth folded over one edge and a brass cup on cord. 2 A second broken well, very similar but cracked rim with dark foul olive water. 3 A tall graceful burnt orange terracotta URN with two side handles, a narrow mouth and a cream stripe with azure diamonds. 4 A ceremonial portable CLOTH POLE, a tall narrow gold-capped wood upright bearing one large billowing deep indigo ragged split-end flag embroidered with three cream diamonds and a red tassel, golden weighted base.
ROW 2  1 a stout regional trail signpost with wooden board and a short faded red ribbon, no lettering; 2 a little cairn of five flat orange rocks balanced precariously; 3 the abandoned remains of a low fire pit, grey coals in circle of stones, no fire; 4 a short battered upright timber tent peg wrapped with coils of ochre rope.
ROW 3  1 An abandoned low sorting tray of flat rocks and a few salt chips; 2 broken shards of a smashed terracotta pot lying together in the sand, no sand visible, matching blue stripe; 3 A low upright windscreen of looped wicker lashed with brown leather to two short sticks, herringbone weave, broad rectangle; 4 A descending stairwell, sandstone arch rim on the ground with 4 steps leading DOWN into a black hole, seen steeply from overhead.
ROW 4  1 a portable dark indigo and brass storage chest tied with a pale cord. 2 a low market table with a striped awning cloth draped down one side, three small pottery jars and a folded tent roll; 3 tall wooden alchemy shelf with three vivid glazed glass bottles; 4 the SALTBRIAR from reference, dark thorny fork with fresh teal leaves and one unmistakable fat ripe round vermilion red fruit with a gold tip in the middle, visibly different from a flower.
Preserve all transparent margins, distinct iconic fantasy game sprites.
```

### [flats.png](flats.png)

Four square field samples.

```text
A full bleed SQUARE texture source for an original overhead 16-bit pixel-art game's walkable wasteland, the Beating. Four seamless top-down game ground textures in an exact 2x2 arrangement. Edge-to-edge full color with sharp straight division at the precise center lines. NO margins, borders, dividers, captions, transparency, props, UI or horizon. No perspective. No terrain scenery. Each square is a single pure material swatch from directly above. The art is meticulously hand-drawn chunky pixel clusters with stepped pixel edges, limited 6-tone color ramps for each material, bold enough to survive downsampling. All light comes from upper left. Quiet surfaces to put foreground sprites on, substantial calm areas, no large focal features. The scale is an area about twelve player sprites wide per swatch.
TOP LEFT exact quarter is windblown golden peach sand with long sweeping low crescent ripples and just a few tiny scattered glints of mica. Wind pushes the sand in long, uneven, delicately shaded sinuous ribbons that curve diagonally across the frame. Mid-toned burnished honey and warm clay. No rocks or plants.
TOP RIGHT exact quarter is dry red-brown cracked clay with natural irregular cellular plates, hairline dark auburn fissures, light peach chipped edges and a few small gritty shale chips. Very flat, irregular polygon sizes, no blocks or masonry.
BOTTOM LEFT quarter is chalky sun dried SALT PAN, interlocking islands of angular pale ivory salt scales in a continuous crust, slight lilac and faded blue shadows along the faint hairline cracks, a handful of tiny ice-blue crystalline flecks. Dry, sun-bleached and walkable.
BOTTOM RIGHT quarter is a sheet of quiet deep peacock turquoise salt brine water. A very few short horizontal broken glints of blue-green and pale sky reflection. Deep blue green base with slightly brighter jade shallows. No banks or other materials inside the quadrant.
Four separate crisp 16-bit game materials. No repeated objects or decorations.
```

### [weavers.png](weavers.png)

Four settlement materials. Uses guest.png as its visual reference.

```text
Create a companion TEXTURE atlas, taking only the craft, warm colors, triple diamonds and pixel art style from the attached reference. REMOVE ALL reference objects. A precisely divided SQUARE 2 by 2 grid. Exactly four edge-to-edge square surfaces, absolutely overhead flat game textures. No black lines or borders between quadrants. The viewpoint is straight down. No illustration or surrounding landscape. A striking old village woodcut rendered in tidy pixel clusters and dark plum linework, with warm ochre, claret, russet, deep twilight blue and a little turquoise. At the end of the world the traveler is entitled to three nights of comfort. No text, no signage, no furniture, no bottles, no people, no objects. These four materials are for an RPG game:
TOP LEFT. A single COMPLETELY SQUARE RED CARPET viewed directly above. An ancient worn burnt-sienna and madder red flat-woven wool rug. Fit this one rug tightly to a square filling its entire upper left quadrant. Very finely stepped embroidered border of cream diamonds in pairs and threes, small blue triangles and braided ochre thread on two continuous rectangular hem bands. Graphic ancient geometric motif in the center of a very subdued sun with three slender rays and a dark water drop. Beautiful nearly plain, sun faded red and sandy russet background in the spacious field around it. It is a walkable floor and should be 75 percent quiet, intricate only at the outer edge. Thin short fringe. 
TOP RIGHT. One circular weathered sandstone paved well plaza centered on a warm ochre sand floor, seen from directly above and completely flat, fits without clipping. Concentric stone rings of pale, warm golden paving with a striking thin border inlaid with alternating little turquoise and ochre lozenges. Center is FLAT plain stone like the rest, for placing a separate well later. No hole or fountain! No standing objects. It is a walkable low-contrast floor. Main circle fills 90 percent of square. 
BOTTOM LEFT. Full bleed texture of worn terracotta sandstone MASONRY, broad rectangular blocks tightly laid in four horizontal rows. Include slim chiselled ledges, eroded corners, pale scrape marks, a little hairline cracking, deep shadowed violet-brown joints. Clearly defined chunky stones. No single emblem.
BOTTOM RIGHT. A repeating textile, INDIGO dyed dark blue tightly stretched tent cloth with vertical ribs in the weave, top rope trim and golden triple diamond embroidered band across the lower third, short mustard tassel fringe at bottom. Full bleed fabric all the way to corners, simple elegant shapes. No drapery outside the texture. 
FOUR same-sized square surfaces only, all corners covered. No margins. Every surface distinct.
```

