# The last movement

[Compare the nine deaths in groups of three](Verification/WorldVisualPass/Melee/Deaths/Lore-Variations.mp4) · [Compare stills](Verification/WorldVisualPass/Melee/Deaths/Lore-Variations.png) · [Watch the full game view](Verification/WorldVisualPass/Melee/Deaths/Lore-Gameplay.mp4)

**Let one part of the creature outlive the rest by half a second.** The weapon makes contact and pulls free. The last movement reveals what held the creature together.

These deaths play in the live 16×24 renderer alongside the [30 bestiary movements](BESTIARY-DEATHS.md) and [33 weapon and elemental deaths](COMBAT-ANIMATION-HANDOFF.md#three-variations-per-death). Column I keeps the approved movement in each family. Columns II and III change the gesture, the order in which the body gives way and the shape left on the floor.

| Reel | I | II | III |
| --- | --- | --- | --- |
| 0:00.0 · The last knot | **The tree.** The feet stick. The ribs narrow to a trunk. Branches of gold thread come loose at the crown. | **Drawn apart.** The head and feet pull in opposite directions. Cords sag and snap until one thread holds the halves together. | **The coil.** The feet wind up into the chest. The tight spiral drops, bounces on its edge and flattens. |
| 0:08.6 · Bloomed warden | **The last step.** One leg keeps walking. Caps open at the neck and wrists as the head goes slack. | **Suspended.** The wrists grow together overhead. The feet dangle until the arch breaks and the warden falls face first. | **The parasol.** The host kneels. One enormous cap shoulders the head aside, unfolds and wilts over the body. |
| 0:17.2 · Bloomed hound | **Split spine.** A paw keeps reaching. Two rows of growths lever the back open. | **Raking wave.** The jaw skids. Five stalks tear from rump to neck in a wave, then fold toward the tail. | **The cradle.** The hound flips onto its back. The paws run in the air as hooked growths curl around the ribs. |

## Lore behind the poses

The [Bible, §IV](../Lore/10_Bible.md#L112) describes the self as a Naming. [Magic, §III](../Lore/History/09_Magic.md#L62) ties together body, memory and continuity. The visible thread is an artistic interpretation. The corpse can still be carried, preserved or read. The Unsaying remains a separate event with its own consequences.

The [Driving Bloom](../Lore/Factions/08_DrivingBloom.md#L43) compels movement toward open ground and uses the host to disperse spores. The [Warden's seams](../Assets/Resources/Content/Blueprints/Objects.json#L41006) and the [Hound's spinal rows](../Assets/Resources/Content/Blueprints/Objects.json#L41143) determine where the growths emerge. The host stops moving before the fungus finishes its work.

## Selection and aftermath

1. [DeathArt.Choose](../Assets/Scripts/Presentation/Rendering/DeathArt.cs) checks lethal acid, heat, cold, electricity and the existing freeze and burning effects first. Those deaths retain their elemental motion.
2. An active `BloomedEffect` at the fatal hit selects the Bloom. A `Quadruped` anatomy selects the hound movements. Other infected hosts use the warden movements. A cured host goes back to ordinary selection.
3. A [creature set](BESTIARY-DEATHS.md#give-a-movement-to-another-creature) takes priority over the weapon selection. For other visible flesh humanoids with a body, the last knot can take the place of a physical death. The renderer chooses the first occurrence from the first five eligible physical kills. Later knots come every four to six eligible kills. If no weapon or elemental motion fits an eligible humanoid, the knot plays directly without advancing the physical counter.
4. [DeathVariants](../Assets/Scripts/Presentation/Rendering/DeathVariants.cs) shuffles each family separately. All three play before a reshuffle and the last variation cannot immediately repeat. A knot leaves the next weapon variation available. The renderer owns both the spacing and the shuffles, independent of combat rolls.
5. Each movement lasts 1.66 seconds after release. The game handles death, XP, drops, turns and terrain on its usual schedule. When a corpse drops, `FallenBody.v1` keeps the final pose across pickup, drop and save/load. The animation creates no extra items.

[The knot](../Assets/Scripts/Presentation/Rendering/DeathArt.Knot.cs), [the shared Bloom movement](../Assets/Scripts/Presentation/Rendering/DeathArt.Bloom.cs), [the warden](../Assets/Scripts/Presentation/Rendering/DeathArt.Warden.cs) and [the hound](../Assets/Scripts/Presentation/Rendering/DeathArt.Hound.cs) sample the current sprite, including lost limbs. Follow the [replacement art guide](COMBAT-ANIMATION-HANDOFF.md#replacing-an-npc-or-enemy-sprite) for new proportions or twice-resolution sprites. No per-creature death sheet or blueprint lookup is needed.

## The spore hazard

The caps throw a short burst of fragments. The slower lilac spores follow the real cloud released by [BloomedEffect](../Assets/Scripts/Gameplay/Effects/Concrete/BloomedEffect.cs#L152), including on elemental kills. [BloomSporeArt](../Assets/Scripts/Presentation/Rendering/BloomSporeArt.cs) draws them only in visible cells containing `bloom-spores` gas. Density controls the number of motes. They move between turns, follow the spread and disappear when the gas clears or leaves sight. The floor stays visible. A corpse alone never produces this warning. Text mode retains its gas glyph and background.

## Reproduce the comparison

Follow the [gameplay recording steps](COMBAT-ANIMATION-HANDOFF.md#reproduce-the-pending-review) in one disposable Unity session at 1920×1080. Use [review_lore_deaths.py](../Tools/Live16x24/Combat/review_lore_deaths.py) for both Python commands and leave `options=()`. The original [three studies](Verification/WorldVisualPass/Melee/Deaths/Lore-Study.mp4) remain as a reference. The prototype patch is obsolete.

The recorder uses one-HP targets and suppresses their XP so the level-up window stays closed. It makes the next eligible guard kill a knot, clears gas from the previous take between rehearsals and lets the live renderer select each variation. For the earlier weapon comparison, `PrepFatal` reserves those guard kills for weapon deaths.

Each take contains 228 frames at 60 Hz. The verifier checks the longsword input on frame 20, lethal damage, the victim, the Bloom release for both hosts and the displayed family and variation on frames 51 through 150. It requires all three variations in each group before sorting them into columns. The left column supplies the game sound. The half-speed replay is silent. The full game view keeps each take's own audio.

## Other possibilities

| Subject | Last movement | What remains |
| --- | --- | --- |
| [Reedback Grazer](../Assets/Resources/Content/Blueprints/Objects.json#L47469) | The hooves finish a running stride in the air. A ripple travels along the stiff ridge from nose to rump. | The reeds lie flat, matching the [corpse description](../Assets/Resources/Content/Blueprints/Objects.json#L47550). |
| [Inkbound elder](../Lore/Factions/10_Inkbound.md#L55) | The hand relaxes. The cut curls open like the edge of a wet page, revealing corrections on the forearm in a second hand. | Keep existing marks legible. Leave the actual Ink-Bath and Body-Reading to their rituals. |
| [Rot Choir encasement](../Lore/Factions/01_RotChoir.md#L94) | An encased hand closes and goes slack. A neighboring growth closes a beat later. The gesture moves away through the wall. | The hand stays open. Something elsewhere has learned its movement. Reserve this for actual contact with the Choir. |

The [design notes on death and writing](../Lore/Design/PALIMPSEST-INTEGRATION.md#L91) give these encounters different outcomes. The Choir can retain a memory by weaving it into other lives. The Bloom spends its host. Showing a gesture pass into a wall in one location and die with the host in another would let players feel that difference.
