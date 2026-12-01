# A Stump foothill seep supplies torch fuel

Can a traveler tell whether a slick patch is worth returning to with a flask?
In the saved Cascade Gorge, the fishing water was ordinary nonslippery
water. The foothill map `Overworld.4.5.0` offered a separate choice with
four natural oil seeps. The traveler can pass on dry ground, fill from
the edge if equipped, or bring bought lamp oil. The useful consequence
is a replenished light from a discoverable local source.

The live cue follows a disclosed and reachable oil pool that also lays
its own oil film. It uses the existing drawing rule to report available
stock. The same text names torch and hearth fuel. Once empty, a seep can
still coat its tile with oil, and the two facts appear together. This
keeps the empty-source message consistent with visible oily ground.

## Ordinary discovery

From the seed 65 prismreed harvest at tick `7900`, the traveler walked
14 ordinary steps to `(15,11)` at `8040` with 38 HP. The neighboring
natural seep `65081` was at `(16,12)` and held 95 oil. This branch
supplied no items or terrain. The previous Mac already told the
traveler to bring a flask or cup in C. Its Examine described slippery
oil and the local lore. Neither showed how much fuel could be drawn
or how to use it.

## Drawing and using the fuel

The signed Mac `8e49f722e` continued that same unprepared checkpoint.
C and Examine named the 95 drawable measures and the existing fuel use.
C also kept the instruction to bring a flask or cup. A separate replay
supplied a flask and a torch with 42 fuel in that same save. The terrain,
seep and its ordinary stock were retained. From the dry edge, the Fill
quote showed 12 oil drawn and 83 left. At `8050` the exact flask held
12 and the traveler was still at `(15,11)` with 38 HP. The flask was
`69514` and the torch `69515` throughout the replay.

The traveler put the lit torch down, extinguished it, and picked it up.
The original flask then quoted one oil for `42 to 50/50 fuel`. Paying
that action ended at `8070` with 11 oil in the flask and 50 fuel in the
torch. A sari-snake hit for three damage. Fresh Continue kept the
unlit torch, the remaining oil and the 83 measures in the seep.

A separate depletion replay supplied the same kinds of tools and set
that seep to one measure. The traveler drew it from the same edge.
Fresh Continue kept the one measure in the flask. The C menu said
“No oil left to draw. Oil still coats the ground.” The live slip notice
remained, and the source offered no more oil. This demonstrates the
last draw from controlled stock. The separately supplied flask `69516`
held one oil after the reload, with the natural seep still in place.

[Seep at a glance](01-seep-from-dry-edge.png) · [Draw quote](02-draw-oil-quote.png) ·
[Refill in the pack](03-refill-torch.png) · [Drained seep after Continue](04-drained-film-after-continue.png) ·
[Exact save readback](observations.json)

## Checks

The two compiling REDs reproduced the old C menu for a stocked seep
and a depleted seep. All 373 focused tests passed in 26.6 seconds on
Apple M5. Coverage includes the C and Examine readers, 95/1/0 measures,
fog suppression, exact source eligibility, unchanged tick and stock,
and the existing liquid transfer and torch rules. Independent source
review found the vessel guidance, visibility and purity gates intact.
Independent gameplay review checked both replays and their saved state.
The signed universal Mac built in 26.2 seconds with zero errors and
four warnings. Each of the four comparison processes preserved 866
normal save files, both preference files, its input and retained apps.
The full-game regression remains open.
