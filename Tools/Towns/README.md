# Town sprites

Run from the project root with Node. The generators have no package dependencies.

    node Tools/Towns/loose-end.mjs --check
    node Tools/Towns/loose-end.mjs
    node Tools/Towns/broadstep.mjs --check
    node Tools/Towns/broadstep.mjs

Use the first form to compare the checked-in bytes, the second to publish a new page. Set PROOF to a private output directory for working views. Keep work prints outside Resources.

Each new settlement's plan in Assets/Scripts/Gameplay/World/Generation is the authoritative 80 by 25 footprint. Keep the sprite alphabet in the page entry point in sync with Floor, Fixture and Tall. The cast order comes from the constructor. Draw continuous panels with the Earfold pixel tools, then slice them into exact 16 by 24 fronts, ground pieces and overhangs. Each full-size frame uses a transparent border where the outline or breeze needs it. The native loader, placement and state rules live in FlatPixelGroveVillageCatalog. A stretched illustration would lose foot contacts and the ownership of individual pieces when they change.

Use a fresh isolated map and an existing save for verification. Check the page in play at 1280 by 800 and again at 1920 by 1080. Look around either end of each panel and walk behind it. Compare the disclosed view to its memory. Check the matching EditMode coverage before shipping. See the [field notes](../../Docs/ArtReviews/Towns/README.md).

## Posy

Run `node Tools/Towns/posy.mjs --check` to verify the native inlay and its map or omit `--check` to regenerate both. Set PROOF to a private directory for the continuous 80 by 20 lawn before clipping. The layout is sparse. Live grass receives those pieces at the same scale and the rest of the page remains available for occupations and water. Empty portions of the plate are transparent. The source texture is readable, uncompressed, point sampled and stays outside the ordinary sprite atlas. The runtime makes its own 16 by 24 sprites from the light endpoints. Keep the registration order in PosyBedLayout and posy-beds.png together.

## Tally

Use `node Tools/Towns/tally.mjs --check` to check the road scales. Omit the flag to regenerate the 432×360 transparent source. Keep it readable, point sampled and RGBA32. The site painter gives the two live surfaces different wear at the same pixel coordinates and slices both along the existing 16×24 grid. Cloth, poles, rugs, fixtures and bodies each have a separate owner. The gilding contains no gameplay labels.
