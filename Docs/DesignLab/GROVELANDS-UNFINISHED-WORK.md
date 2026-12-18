# Grovelands • Move the gap

Design study, December 18. The behaviors below are proposals except where the source is cited. This is separate from the rendering changes.

**Can you tell what changed from the map at ordinary zoom?** Make a choice with movement or the C menu and a cell cursor. Show the result as an occupied tile, an opening, an item or a creature taking a different path. Skip mechanics that require judging height, tension, small body motions or the angle of a prop. The player should be able to read the outcome even with the animation paused and the log closed.

## A first encounter

You find a line of living wall between the path and a stream. Its gap is at the far end. A sari-snake is on your side of it.

- Walk around. Keep your distance and spend no resources.
- Cut through. The hole remains usable by you, travelers and anything pursuing you.
- Cast **Make Way** on a living section. Choose one empty neighboring patch of suitable soil. The selected wall moves there, leaving its original square open. The destination shows a full-size preview of the wall before you confirm. The old and new neighbors reconnect.
- If the gap is near you, slide the next section into the gap. Now the opening is a tile closer. Or put the section in a narrow approach behind you. You can do either without inventing another spell.

A single moved tile only delays a pursuer if the new layout actually blocks or lengthens its path. Show legal diagonals. If a snake could slip around the end, let it. The movement costs a real action. A heavy growth may be beyond your strength. Never silently push an actor, bury loot, seal a transition, move a protected object or show a hidden destination.

## Why change the ground here?

In [BloomGoal](../../Assets/Scripts/Gameplay/AI/Goals/BloomGoal.cs) an infected creature attacks adjacent creatures first. If it notices company nearby it tries to get away. When alone it seeks open ground within its search range. An eligible center and its eight neighbors must all be free of movement blockers.

A player can learn to read **a clearing three tiles across**. On a known host, a deliberate inspection could briefly outline candidate clearings within visible terrain. No marker on every floor tile. Leave unknown ground unknown. Show an observed behavior, never a guaranteed prediction of where the creature will go.

Imagine two small open patches by a trail. Move a vine into the nearer one's corner and it stops qualifying. Pull another vine out of the other patch and a clearing opens up. Step away. If the farther patch is reachable and the nearest qualifying choice, the host can drift away from the crossing. Another traveler can upset the plan. This should follow the ordinary rule even if a fallen obstruction, a placed object or someone else's action makes the change.

This is useful where space is tight. One vine in an open field may change nothing because many centers still qualify. Test both places. If most clearings are huge, lean on the shortcut and pursuit uses. Do not force hosts to obey the player to justify the spell.

## Three reasons to come back

**An unfinished workshop lets you carry the technique elsewhere.** The first bench could have an unfinished transplanting spade and a conspicuous missing section in a hedge next to a planted cutting. Try a tool already on hand or finish the spade with permitted parts. Use it to lift one living section into a heavy, portable root ball. The wall disappears when lifted. Set it down on suitable soil to grow the section back. The root ball has one job, moving that same plant. A cord and an intact root ball could also make a portable hedge the player can put back in a cart. Test lifting and placing before adding a recipe. Let any capable bench perform the work.

**A living tendril can help rearrange its own patch.** Ask a willing speaker to show which sections belong to its local visible growth. Pick a section and a valid empty bed along that connected growth. It can move one section farther than a hand spell can reach. The same full tile disappears at one end and rises at the other. Cut a section out of the middle and the speaker loses access to the far side. Replant the missing section and the connection returns. A visible break should explain the loss. No off-map access or supernatural map reveal. This is a possible local response based on the [Choir's relationship to living matter](../../Lore/Factions/01_RotChoir.md).

**The same terrain can serve different trips.** On foot the player can move a gap to escape. On a later supply run they might open a direct approach for a loaded porter, divert creatures around the pickup, or block a narrow side path where they have seen predators. On a different trip the opening is a liability. There is no fixed correct layout, scheduled invasion, road score or reward for a specific action. A route only benefits if the courier can actually use it. Keep ordinary travel possible without gardening.

## More everyday magic that fits this view

- **Mind the Gap.** While targeting an empty tile, briefly show which of your known connected wall sections could move there. A willing tendril offers this as a service. Use the displaced tile preview for the spell and the spade too.
- **Pick Up After Me.** Sweep loose items you can legally take from adjacent visible cells onto a chosen empty floor tile. One pile remains in view. No remote looting or capture of items in danger unless the player could normally retrieve them.
- **Dry Footing.** Dry one shallow muddy tile into firm ground for a short, plainly visible window. A different material shows the walkable patch. Water remains water. A warding cloth or a laid board could solve the same crossing differently.
- **Show the Way Back.** Highlight the last walkable route you actually took on the visible map. A new obstruction visibly interrupts the trail. Useful in rain, after a detour, or after you changed the hedge yourself.

## Existing pieces and boundaries

The [Bloom front builder](../../Assets/Scripts/Gameplay/World/Generation/Builders/BloomFrontBuilder.cs) can place an anvil and nearby warhammer, growth and susceptible hosts in eligible wilderness. These are independent placements. An infected animal need never have belonged to the smith. Avoid inventing a missing named worker. Leave villages, protected shrines and the Woven Doll out of this experiment.

The [Driving Bloom](../../Lore/Factions/08_DrivingBloom.md) compels hosts to abandon their work. It has no mind to bargain with. The Rot Choir is distinct. A friendly tendril helping with ordinary living growth would be new. A hostile growth, a Blooming Fruiting Body, a speaker and a wall are distinct subjects. Start with ordinary movable vines. Only extend to other growth if its roots, hazards and ownership support the same result.

## First playable test

One ordinary gap, two places it could go, one visible pursuit. Use an existing C-menu target picker. The same cell permissions, obstruction, space and movement rules govern all methods. Cancel freely before confirmation. Move the original entity in a single action and keep its damage. Refresh both sets of neighbors, visibility, travel and persistent state. Recheck the destination at execution. Save and Continue must leave exactly one copy of the moved growth and no stale join.

Try it in a naturally generated narrow stretch and a broad grove. Verify by walking through the gap, watching an enemy take the new route and returning later. Then test an infected creature near two candidate clearings with and without nearby bystanders. If the interesting part requires the player to watch tiny sprite movements or read a paragraph, simplify it before introducing the workshop or tendril variants.
