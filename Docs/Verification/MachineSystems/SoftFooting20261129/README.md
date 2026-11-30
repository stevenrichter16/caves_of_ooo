# A slower walk on soft peat

Fresh Peat Works has six soft-peat squares south of the firm track and
duckboards. The peat is passable and adds half a normal action of effort
to a voluntary step. The step spends that effort through the ordinary
turn scheduler. Failed and forced movement avoid that debit. A layered
square uses its largest valid ground cost. Existing cached sites keep
their saved ground and routes.

The baseline Peat Works save took ten ticks onto its duckboard and ten
more onto the adjacent grass at Speed 100. The new peat uses the same
kind of ground entity and saves its footing capability with the terrain.
Roughness is separate from water, slips, hazards and blocked steps.

## A first visit to Peat Works

The player entered from the world map using the earlier BoughtTrap
save, which had no cached Peat Works. At Speed 100 the actual board step
took ticks 3400–3410. Ordinary movement onto soft peat took 3420–3435.
Examine named the firmer route, and the player stayed at 29 HP in both
checks. F5 and a fresh Continue recovered the same soft ground, player
position and tick. Leaving the patch for firm grass took ten ticks.

[Peat strip and duckboards](01-soft-peat-and-firm-alternative.png) ·
[Examine](03-soft-peat-examine.png)

## Loaded delivery

The Peat Works player comparison uses the generated patch. The controlled
carrier comparison uses the existing paid Gleaners order. In its soft
branch, three visible ground owners received that same footing capability.
The player booked the actual porter at the loading marker in both runs.
The quote kept the 25 steps and seven drams, and estimated 27 walking
turns with the three soft entries.

After the first soft step, the porter held 500 energy at tick 1050.
The firm branch held 1000 on the same square and tick. At tick 1060,
F5 and a fresh Continue kept the soft branch's 500 energy, box, clay,
paid share and position. The same box and original clay reached the same
shelf at tick 1300 on firm ground and 1310 on supplied soft ground. Both
jobs paid seven drams and the porter retained 28 HP. The comparison
demonstrates a walking cost on real carried freight. It uses a private
fixture for the Gleaners surfaces.

[Hire quote](02-porter-estimate-with-soft-ground.png)

The quote accounts for currently disclosed ground. The existing local
search still finds the shortest clear walk. Comparing a longer firm walk
with the shorter rough walk is the next planning slice.

## Checks

The previous version failed the five initial soft-footing cases. The
final run passed 205 focused Unity checks, including seven walking cases
for voluntary, forced and blocked steps, saved energy, and disclosure.
The wider model selector still reports the existing two unmodeled
Peat Works objects. Independent review checked the terrain owner,
movement cost, native screens and the continued cargo. This slice was
verified in Unity Editor on Apple M5.

[Observations](observations.json) · [Final cases](focused.xml.gz) ·
[Prior source cases](red.xml.gz)
