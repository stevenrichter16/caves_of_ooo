# Town sprites

Run from the project root with Node. The generators have no package dependencies.

    node Tools/Towns/loose-end.mjs --check
    node Tools/Towns/loose-end.mjs
    node Tools/Towns/broadstep.mjs --check
    node Tools/Towns/broadstep.mjs

Use the first form to compare the checked-in bytes, the second to publish a new page. Set PROOF to a private output directory for working views. Keep work prints outside Resources.

Each new settlement's plan in Assets/Scripts/Gameplay/World/Generation is the authoritative 80 by 25 footprint. Keep the sprite alphabet in the page entry point in sync with Floor, Fixture and Tall. The cast order comes from the constructor. Draw continuous panels with the Earfold pixel tools, then slice them into exact 16 by 24 fronts, ground pieces and overhangs. Each full-size frame uses a transparent border where the outline or breeze needs it. The native loader, placement and state rules live in FlatPixelGroveVillageCatalog. A stretched illustration would lose foot contacts and the ownership of individual pieces when they change.

Use a fresh isolated map and an existing save for verification. Check the page in play at 1280 by 800 and again at 1920 by 1080. Look around either end of each panel and walk behind it. Compare the disclosed view to its memory. Check the matching EditMode coverage before shipping. See the [field notes](../../Docs/ArtReviews/Towns/README.md).
