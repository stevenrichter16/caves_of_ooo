# Creature death animations

[Compare the 30 movements](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Variations.mp4) · [See the stills](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Variations.png) · [Watch with the HUD](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Gameplay.mp4) · [See one movement on three bodies](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Transfer.mp4)

The live 16×24 renderer uses the victim's current sprite. On a normal strike the weapon pulls free before the creature makes its last movement. Each row below plays in real time with game audio from the left column, then at half speed in silence. The full game view shows each take separately with its own audio.

## The ten sets

The times refer to the comparison. Both main videos have a chapter for each creature. Each creature links to its in-game description. The gestures are interpretations for the animation.

| Start | Creature and set | 1 | 2 | 3 |
| --- | --- | --- | --- | --- |
| 0:00.0 | [Marlback Scrabbler](../Assets/Resources/Content/Blueprints/Objects.json#L3802) · `Shale` | **The last wall.** Both claws rake a low bank around the wound. The second stroke falls short. | **Shale slide.** The back tips and the plates peel away in a tumbling spray. | **Fault line.** The plates heave apart. Mud wells up between the two halves. |
| 0:08.6 | [Sima Pricklebrow](../Assets/Resources/Content/Blueprints/Objects.json#L41199) · `Spines` | **Alarm call.** The amber throat strains twice. The brow spines tremble as the call dies. | **Pinned.** The animal turns over, hanging briefly on its spines before they give way. | **Shed tail.** The elbows scramble clear. The tail keeps lashing after the feet stop. |
| 0:17.2 | [Sima-Steward](../Assets/Resources/Content/Blueprints/Objects.json#L40768) · `SeedFlight` | **The last seed.** The bill clicks twice. One seed rolls clear of the folding wing. | **Scatter.** Both wings lift the bird one last time. A dozen seeds fall as it loses height. | **Fading clicks.** Two broken echoes fade before a loose feather lands. |
| 0:25.8 | [Grove Lantern Moth](../Assets/Resources/Content/Blueprints/Objects.json#L40082) · `LanternDust` | **Candle.** The wings clap upward and shed their three bars of light in a column. | **Pinwheel.** The pair wheels sideways, drawing a spiral of luminous dust. | **Falling leaves.** The middle falls first. The translucent wings drift down separately. |
| 0:34.4 | [Glasspane Frog](../Assets/Resources/Content/Blueprints/Objects.json#L39526) · `GlassHeart` | **Last beat.** The ribs show through. The heart gives one weak contraction after the belly sinks. | **Reflex leap.** The feet extend behind the heart. The body turns over in the air. | **Resin veil.** Skin draws away on two wet threads. The ribs hang a moment longer. |
| 0:43.0 | [Maw-Toad](../Assets/Resources/Content/Blueprints/Objects.json#L38223) · `GreatMaw` | **Swallow.** The jaw opens almost another body height, then snaps flat. | **Stolen lights.** Two coughs release swallowed lantern beetles. | **Tongue lash.** The tongue whips out and doubles back, pulling the jaw after it. |
| 0:51.6 | [Canopy Strangler](../Assets/Resources/Content/Blueprints/Objects.json#L22304) · `Constrict` | **Lost grip.** The coil hangs from a missing branch, then drops in a slack loop. | **Death grip.** Each turn squeezes the body inside the next. | **Unspooled.** Two travelling bends run down a length of muscle and leave it stretched out. |
| 1:00.2 | [Stone Golem](../Assets/Resources/Content/Blueprints/Objects.json#L20660) · `Masonry` | **Remembered wall.** The rubble finds its old courses. A pair of eyes looks out before the wall fails. | **Stone fist.** The fist completes its swing. Its weight drags the shoulder over. | **Quartz seam.** The layers hang apart while a glowing core drops through them. |
| 1:08.8 | [Dune Lurker](../Assets/Resources/Content/Blueprints/Objects.json#L21830) · `Burrow` | **Undertow.** The crust circles inward. The eyes are the last thing to go under. | **Last ambush.** The back breaches through two fans of sand and hits the ground sideways. | **Windward.** Long streaks strip away the crest and build a new dune to one side. |
| 1:17.4 | [Vault Sentinel](../Assets/Resources/Content/Blueprints/Objects.json#L22676) · `WardIron` | **Seal the door.** Two leaves close on the keeper. The seal sparks and the doorway topples. | **Short circuit.** Charge finds the ground on one side, then the other. | **Broken lock.** Two arcs suspend the exposed core between the halves until they break. |

The [Sarisariñama bestiary](../sarisarinama_bestiary_design.md) gives the [Pricklebrow its colony alarm](../sarisarinama_bestiary_design.md#L343), the [Steward its clicks and seeds](../sarisarinama_bestiary_design.md#L464), the [Glasspane its visible heart and resin](../sarisarinama_bestiary_design.md#L274) and the [Maw-Toad its appetite for lantern beetles](../sarisarinama_bestiary_design.md#L127). The [upper-tier bestiary](UPPER-TIER-BESTIARY.md#L77) describes the Strangler's grapple, the Golem's committed swing and the Sentinel's arc bolt.

## Give a movement to another creature

The ten default assignments live in [DeathArt.Bestiary.cs](../Assets/Scripts/Presentation/Rendering/DeathArt.Bestiary.cs). They work for existing saves. Use a set name from the table in any creature blueprint's `Props` list to override the default. Keep its existing properties. Add the optional `IntProps` entry to pin a single take.

```json
{
  "Props": [{ "Key": "DeathAnimation", "Value": "GlassHeart" }],
  "IntProps": [{ "Key": "DeathAnimationTake", "Value": 1 }]
}
```

The [transfer recording](Verification/WorldVisualPass/Melee/Deaths/Bestiary-Transfer.mp4) applies those two settings to a Glasspane Frog, a Sodden Passage Guard and a Maw-Toad. All three use the same code. Only their body samples change. To set or clear an override on an individual already in play, use its ordinary entity properties.

```csharp
actor.Properties["DeathAnimation"] = "SeedFlight";
actor.SetIntProperty("DeathAnimationTake", 2);

// Return to shuffling all three SeedFlight takes.
actor.SetIntProperty("DeathAnimationTake", 0, removeIfZero: true);

// Return to this species' default selection.
actor.Properties.Remove("DeathAnimation");
```

- The set names are case sensitive. An explicit `Default` or an unrecognized name uses ordinary death selection. Omitting the property lets the species choose. Values outside 1–3 shuffle. A pinned take leaves the next shuffled choice intact.
- The renderer shuffles each set independently and plays all three before reshuffling. Two creatures sharing a set share its rotation. A shuffle cannot repeat the last take at the boundary. Combat randomness stays independent.
- [DeathArt.Choose](../Assets/Scripts/Presentation/Rendering/DeathArt.cs) checks lethal elements, freezing and burning, then active Bloom infection, then the creature set. Other deaths keep the existing weapon and [last knot](DEATH-LORE-STUDY.md) rules. None of these settings bypass visibility, ghost handling or the requirement for a readable body.
- [BodySample](../Assets/Scripts/Presentation/Rendering/BodySample.cs) normalizes the live frame to 16 world pixels per unit. Attachments use fractions of the painted body. Keep distinctive features in the creature art. The selected movement supplies details like extra feathers, plates or electrical seams. Follow the [replacement sprite notes](COMBAT-ANIMATION-HANDOFF.md#replacing-an-npc-or-enemy-sprite) when changing size or pivot.
- The sequences last 1.66 seconds after release. Dust, sand, seeds, beetles, walls and arcs are visual only. Death rolls, faction penalties, hazards and loot still come from gameplay. If a corpse drops, the normal `FallenBody.v1` field stores that take's final pose and preserves it across pickup, drop and save/load.

## Reproduce the footage

Follow the [combat capture steps](COMBAT-ANIMATION-HANDOFF.md#reproduce-the-pending-review) at 1920×1080 using [review_lore_deaths.py](../Tools/Live16x24/Combat/review_lore_deaths.py) in both Python commands with `options=(--bestiary)`. Run the whole plan in one disposable Unity session.

The recorder stages one-HP enemies, suppresses XP to avoid level-up windows and equips a longsword. All 30 principal takes use the normal renderer selection. Only the last three transfer shots set the properties above. The verifier checks the keyboard attack, lethal damage, victim, time step, audio and displayed variation. Each main take has 228 frames at 60 Hz, including 100 death frames from 51 through 150. The comparison sorts the observed choices into columns. The [tests](../Assets/Tests/EditMode/Presentation/Rendering/MeleeWeaponSwingAnimationTests.Bestiary.cs) also exercise reassignment, priority, save/load and different sprite shapes.
