# The air between turns

[Watch the 55-second field notes](Field-Notes.mp4) · [Watch with the game HUD](Gameplay.mp4)

Both reels show the live flat 16×24 world in Unity Play Mode. Every shot lasts five seconds. The traveller stands still while the air keeps moving. The field notes show the world tick recorded for each shot. The HUD version preserves the entire game view. The change from dawn to rain is a cut between two weather windows. Both recordings are silent.

## Wildlife at 3× detail

[In-game comparison](Wildlife-3x.mp4) · [All twenty gestures](Wildlife-3x-Grid.mp4) · [Try the experiment in Unity](Wildlife-3x.md)

Watch the Reedback Grazer and Gin Frog perform beside their original counterparts. The traveler stands between them for scale.

## Wildlife in motion

[Field guide and timestamps](Wildlife.md) · [Compare the hundred gestures](Wildlife-Grid.mp4) · [See each beside the traveler](Wildlife-In-Game.mp4)

Ten creatures perform ten actions each in Unity Play Mode. Watch the Gin Frog collect its brood, a bird settle on a Reedback Grazer and a spider test its web.

## The Open Garland

[Meet the dancers](Open-Garland.md) · [Watch all ten rites](Open-Garland.mp4) · [See them beside the traveler](Open-Garland-With-Traveller.mp4) · [Compare the loops](Open-Garland-Grid.mp4)

Two adults in a poppy crown and a split husk exchange a fruit, a loose red ribbon and a promise to share the cradle. Both take turns leading. The rites play while the world clock stands still.

## Ten melee criticals

[Compare all ten](Melee-Criticals-Grid.mp4) · [Watch in sequence](Melee-Criticals.mp4) · [Watch at half speed](Melee-Criticals-Half-Speed.mp4) · [See ordinary and critical hits side by side](Melee-Criticals-In-Combat.mp4) · [Watch with the HUD](Melee-Criticals-Gameplay.mp4)

Look for the brief ivory glint and two gold sparks at the weapon’s point of contact. The defender’s shoulders react to the blow while the original swing continues. Each weapon can draw all ten variations. The examples pair different weapons with each motion to show the range.

| Start | Take | Motion | What to watch |
| --- | --- | --- | --- |
| 0:00 | 1 | **Through Cut** | A hairline of light passes through the warden. Blood runs along the line and breaks into drops beyond the spearpoint. |
| 0:02 | 2 | **Bell Stroke** | The innkeeper’s chin lifts. A second broken ring follows the first pressure wave off the mace. |
| 0:04 | 3 | **Splinter Fan** | Five splinters fan out from the hatchet wound, opening from top to bottom. |
| 0:06 | 4 | **Crosscut** | The longsword opens one diagonal tear. A shorter one crosses it a fraction later. |
| 0:08 | 5 | **Ground Break** | The warhammer drives the shoulders down. A forked crack flashes underfoot and kicks chips into the air. |
| 0:10 | 6 | **Heartwood** | Three branching splits race through the scribe like cracks following the grain of a log. |
| 0:12 | 7 | **Reaping Hook** | A curved trail catches low, sweeps up the far side of the body and sheds drops over the shoulder. |
| 0:14 | 8 | **High Spray** | The dagger opens a high arc of blood. A shorter second pulse follows as the point comes free. |
| 0:16 | 9 | **Shatter** | Angular fragments spin end over end, briefly catching the light on their edges. |
| 0:18 | 10 | **Snapped Sinew** | Three strands pull tight across the wound. Each snaps separately and the ends whip back. |

These are silent Unity Play Mode recordings in `Overworld.11.3.0`. The side-by-side comparison shows two 14-damage longsword hits on a warden. Only the critical adds Crosscut. The other examples show a reverse thrust into a cave bear, a diagonal mace strike against a stone golem, Sporeblade growth, an acidic dagger kill, the second thrust of Flurry and a warden striking the player with a starting longsword. The grid aligns the first frame of each critical. The real-time reel and HUD recording retain the different windup lengths.

The capture uses seed 10 for the criticals and seed 6 for the ordinary hit. The Flurry example directs the second d20 to roll 20. Each illustration selects its variation with `CriticalAnimationTake` on the recipient. For normal play, leave it unset. Each visible critical draws from a shuffled set independent of death selection and combat rolls. The cracks, fragments and spray are visual effects and never apply additional damage, status effects or terrain changes.

## Ten acid deaths

[Compare all ten](Acid-Deaths-Grid.mp4) · [Watch in sequence](Acid-Deaths.mp4) · [Watch at half speed](Acid-Deaths-Half-Speed.mp4) · [Watch with the HUD](Acid-Deaths-Gameplay.mp4) · [See a cave bear and an arcanist](Acid-Deaths-Other-Bodies.mp4)

The acid edge moves through the victim’s own sprite. The pale yellow lip marks active corrosion. Clothing on the intact side stays recognizable, and the ground shows through an open wound. The death runs in real time from visible contact, even if no more turns pass.

| Start | Take | Death | What to watch |
| --- | --- | --- | --- |
| 0:00.0 | 1 | **Face Slough** | The innkeeper catches the loosening face in both hands. It slides down the apron, trailing strands of tissue. |
| 0:03.4 | 2 | **Hollow Chest** | An opening spreads under the sternum. The ribs break one by one and the head drops through the gap. |
| 0:06.8 | 3 | **Soft Knees** | The shins strip down to bone. Both legs buckle as the scribe throws a hand forward to break the fall. |
| 0:10.2 | 4 | **Loose Jaw** | Two strands of tissue hold the jaw. The first parts, the jaw swings, and the second snaps before the body falls backward. |
| 0:13.6 | 5 | **Open Seam** | A split travels down from the crown. One side falls first and pulls the other over. |
| 0:17.0 | 6 | **Stripped Arm** | Flesh slides from the outstretched arm. The exposed forearm holds for a beat before the elbow separates. |
| 0:20.4 | 7 | **Gut Spill** | The abdomen swells and opens. Three loops tumble out before the victim folds over them. |
| 0:23.8 | 8 | **Bare Bones** | Acid strips the body from the edges inward. The skeleton stands momentarily, then collapses under the skull. |
| 0:27.2 | 9 | **Waist Shear** | The torso slides sideways off the pelvis. The last strand breaks and the legs fold a moment later. |
| 0:30.6 | 10 | **Last Hand** | The body sinks under the surface. A hand reaches up and the fingertips disappear last. |

A killing hit with the Acid attribute selects this set. A weapon, a spell or a lethal turn of corrosion can all draw the same take. A surviving acid coating alone does not change the cause of a later death. Each draw uses one of ten unused takes, with no immediate repeat across sets. To direct a review, set the victim’s `DeathAnimationTake` to 1–10 in the order above. Leave it unset for play.

Hands and the human skeleton require intact humanoid anatomy. On other bodies the same motions use surviving parts of the sprite, with a low rib cage on animals and fragments of the original material on bloodless bodies. The corpse, when created, retains the last pose and the pool. These details do not create new liquid hazards or extra severed items.

The silent clips use Unity Play Mode in Overworld.11.3.0 at 1920×1080. The capture stages 1 HP targets with XP disabled, selects each take and uses the live Acid Spray, Caustic Draw, Acidic Dagger or Acidic turn-start effect. The grid aligns contact and holds the final frames before loot appears. The gameplay reel shows the full view including drops.

## Ten poison deaths

[Compare all ten](Poison-Deaths-Grid.mp4) · [Watch the full reel](Poison-Deaths.mp4) · [Watch at half speed](Poison-Deaths-Half-Speed.mp4) · [Watch with the game HUD](Poison-Deaths-Gameplay.mp4) · [See Nightshade on a cave bear](Poison-Deaths-Cave-Bear.mp4)

Venom in a blade, the first dose of a poison cloud, the lingering dose after leaving it, a Poison Rune and an ordinary poison tick all draw from one shuffled set. Each motion appears once per set. The last motion cannot immediately repeat across sets. The killing hit decides which set plays. A plain sword can still cut down a poisoned creature. Acid corrosion keeps its own dissolution.

| Reel | Take | Death | What to watch |
| --- | --- | --- | --- |
| 0:00 | 1 | **Bitter Draught** | A dry heave folds the innkeeper forward. A second contraction brings up bile that spatters ahead of the knees. |
| 0:03 | 2 | **Lockjaw** | The jaw catches twice. The body tips backward in one rigid piece and the head rebounds once. |
| 0:06 | 3 | **Black Vein** | Forks of dark blood climb from a dagger puncture into the face, then run down the legs. The knees give way. |
| 0:09 | 4 | **Milk Lung** | The throat swells. Foam runs down the chest and the last bubbles break as the cheek settles. |
| 0:12 | 5 | **Red Weeping** | Twin red tracks slip through the fingers. The hands come away bloody and drop before the head. |
| 0:15 | 6 | **Adder’s Knot** | Pale bands inspired by the latchcoil tighten up the body. Two cramps draw the victim into a hook. |
| 0:18 | 7 | **Gall Blisters** | The skin swells in several places. The blisters rupture in sequence, the last against the ground. |
| 0:21 | 8 | **Dead Weight** | The legs fail first. A hand takes the fall, claws forward and manages a single pull. |
| 0:24 | 9 | **Marsh Breath** | The ribs expand once. The chest caves in as a thin stream of poison vapour leaves the mouth. |
| 0:27 | 10 | **Nightshade** | After impact, a stem opens along the back. It bends under the weight of two clusters of dark berries. |

The last breath and the berries are visual details. They spawn no gas, loot, plants or hazards. The game records the final pixels on the corpse, if one drops. Poison stains remain on the ground like other combat stains.

These are staged Unity Play Mode encounters in Overworld.11.3.0. The recorder sets 1 HP, disables XP and selects the take in table order. The Warden receives a real Venom Dagger strike, a Poison Rune trigger and a cloud dose in separate shots. The other takes use the game’s turn-start effects. The comparison lines up the lethal frames and holds the final poses before loot appears. The gameplay reel retains the actual post-death display.

For a replacement sprite, keep its pivot and pixels per unit accurate. The renderer samples the occupied silhouette on the 16-pixel world grid. It uses the existing `BodySample` hip and shoulder landmarks, adapts broad bodies to settle on the belly and only draws articulated hands on intact humanoids. To review one motion, set the creature’s `DeathAnimationTake` to 1–10. Leave it unset for normal play.

## Five humanoid fire deaths

[Watch Ash Sweep](Ash-Sweep-Impact.mp4) · [Watch with the game HUD](Ash-Sweep-Impact-Gameplay.mp4) · [Watch at half speed](Ash-Sweep-Impact-Half-Speed.mp4) · [Compare the timing](Ash-Sweep-Impact-Comparison.mp4) · [Loop the comparison](Ash-Sweep-Impact.gif)

Ash Sweep replaces Black Cough in slot 5. The first strip of fire and the shoulder jolt appear on the frame the lethal blow connects. A spear can still be embedded when the burn starts. Ember Vein ignites the target as the beam arrives, before the burst. The fire crosses the sprite from screen left to right in about 0.47 seconds, even when the attacker stands on the right. The head and shoulders twitch down once while the feet stay planted. Each flake falls from the point where it breaks loose. The resulting pile is the corpse’s saved appearance.

The comparison aligns four hits at the first visible contact. The [previous timing](Ash-Sweep-Twitch.mp4) plays on the left and the new timing on the right. Both are real-time captures and hold on the ash before loot appears. The [earlier movement](Ash-Sweep-Writhe.mp4) and [first version](Ash-Sweep.mp4) are also available.

| Take | Death | Recording | What to watch |
| --- | --- | --- | --- |
| 1 | **Blind Reach** | [Kindle at 0:00 and Flaming Sword at 0:09](Hands-and-Cough.mp4) | One palm reaches the eyes a fraction before the other. Both stay pressed to the face as the elbows take the fall. |
| 2 | **Hold Fast** | [Flaming Sword at 0:04.5](Smoulder.mp4#t=4.5) | The villager clamps both hands to the wound. Blood escapes between the fingers. One hand slides away as they curl up. |
| 3 | **Smother** | [Ember Spit at 0:09](Smoulder.mp4#t=9) | The scribe beats at a burning shoulder. The second stroke falls short. The knees buckle and the head hangs over the chest. |
| 4 | **Ash Crawl** | [Burning at 0:13.5](Smoulder.mp4#t=13.5) | The legs burn away. Two pulls drag the exposed spine across the grass. A third reach fails and the fingers twitch. |
| 5 | **Ash Sweep** | [Kindle at 0:00, Conflagration at 0:03, Ember Spear at 0:06, Ember Vein at 0:09, Flaming Sword at 0:12 and Ember Vein from the other side at 0:15](Ash-Sweep-Impact.mp4) | The first jolt coincides with contact. Loose ash keeps falling after the last shoulder breaks apart. |

The [two-handed Blind Reach](Hands-and-Cough.mp4) is unchanged. The [gesture comparison](Hands-and-Cough-Comparison.mp4) shows the [original reach](Reach-and-Cough.mp4) above the two-handed version and includes the retired Black Cough. The [first recording](Humanoid-Fire.mp4) and [second pass](Smoulder.mp4) preserve the earlier takes, including Air Hunger.

Ash Sweep lasts 0.925 seconds including the falling ash. The other four motions last 2.5 seconds each. All five sample the victim’s current sprite. Intact, flesh-and-blood humanoids share a shuffle across lethal fire spells, flaming weapons, Burning ticks, traps, flame runes and environmental heat. [Watch the Flame Rune, Fire Trap and Burning examples](Fire-Deaths-In-Game.mp4). The sixth draw uses the killing source’s own finish when available or one of the three ordinary burns. No take repeats across the shuffle boundary. Missing limbs and nonhumanoid bodies keep their existing fire finishes.

The recordings use staged encounters in Unity Play Mode with the real player and flat 16×24 sprites in Overworld.11.3.0. The recorder sets the target to 1 HP, disables XP, fixes the combat roll and selects the animation with `DeathAnimationTake` (1–5 in table order, 6 for the source-specific finish). The player casts the spell or strikes with the equipped weapon. Ash Crawl starts on the turn when Burning deals lethal damage. The final pose travels with the corpse when one drops. Loot can cover part of it.

## Eleven fire deaths

[Watch the 48-second reel](Fire-Finishes.mp4) · [Watch with the game HUD](Fire-Finishes-Gameplay.mp4) · [Compare the motions](Fire-Finishes.gif)

The killing blow determines where the fire takes hold. The last shot shows one spell catching three creatures together. Each victim keeps its own outline and leaves its own remains.

| Start | Attack | Death | What to watch |
| --- | --- | --- | --- |
| 0:00 | Kindle | **Coal Heart** | Two beats light up the veins. The heart springs from the chest, still tethered by one artery. |
| 0:04 | Ember Spit | **Last Breath** | The jaw gives way. A cough turns into a stream of burning spit that pools on the ground. |
| 0:08 | Flaming Hands | **Handprints** | The hands hold the skull aloft. Cords stretch from the neck and snap one by one. |
| 0:12 | Flame Jet | **The Furnace** | The face runs down in sheets, leaving the mouth open as the skull sinks. |
| 0:16 | Ember Vein | **Fault Line** | Heat splits the body lengthwise. The exposed spine stays upright for a beat. |
| 0:20 | Backdraft | **Backwash** | The gust strips four ribbons from the body while the feet stay planted. |
| 0:24 | Conflagration | **Flashover** | The blast forces the ribs open, then the skull rolls out as the cage buckles. |
| 0:28 | Pyroclasm | **The Boiler** | Sparks draw inward. The abdomen swells and bursts, throwing four pieces in different arcs. |
| 0:32 | Flaming Sword | **The Parting** | The top half slides off. Strands hold the two hot edges together until they tear. |
| 0:36 | Ember Spear | **Through and Through** | The wound seals briefly, then vents through the back and leaves a hole rimmed with broken ribs. |
| 0:40 | Burning | **Slow Wick** | The shoulders melt down around the ribs. The head keeps moving until the spine folds. |
| 0:44 | Conflagration | **Three on the Pyre** | A single blast catches a cave bear, a bloomed warden and a spore shambler. |

These are real-time flat 16×24 animations. They sample the current creature sprite, including missing limbs, and store the final pose on the corpse if the creature leaves one. Existing gas, heat, blood, drops and decay still come from the game. The small bright specks drifting up from hot ground mark a live hazard. A charred body on its own can be cold.

A fire spell follows its own impact timing. Cutting and piercing fire damage use the weapon finishes, including thrown weapons. A lethal tick of Burning has its own motion. Other heat sources still use the three ordinary burn variations. Reduced spell effects omit secondary sparks and smoke. Switching spell effects off restores the ordinary burn animations.

The silent recordings use staged encounters in Unity Play Mode in Overworld.11.3.0, with the real player, 1 HP victims, fixed rolls and XP disabled. The recorder grants the relevant skill or equips the weapon, then invokes its gameplay command. For Pyroclasm and Slow Wick it applies Burning first. Slow Wick uses the effect’s turn-start damage. The recorder resets the ground between encounters.

## Ten fungal finishes

[Watch the 45-second reel](Fungal-Finishes.mp4) · [Watch with the game HUD](Fungal-Finishes-Gameplay.mp4) · [Loop all ten together](Fungal-Finishes.gif)

The sword graft or spell determines how the fungus takes hold. The renderer samples the host's current sprite and saves the final pose on its corpse. The bright growth dies away in real time. Any spores that remain in the air come from the game's gas system.

| Start | Animation | What happens |
| --- | --- | --- |
| 0:00 | **Fern Lung** | A Sporefan Lunge pierces a spore shambler. Two fronds unfold from its chest and fold over it as it falls. |
| 0:04 | **Running Stitch** | Sporefan travels down a hound's back. The last stitch kicks the hound off its feet. |
| 0:08 | **Taproot** | Bloodroot pulls a warden up by its legs, then slams it into the soil. |
| 0:12 | **Briar Snare** | Two thorny roots close over a hound's shoulders and drag it down. |
| 0:16 | **Reliquary** | The seed from Choir Crown drops into a warden's chest. Golden branches lift the body, then break. |
| 0:20 | **Bellwether** | A hound bows under the weight of its antlers and tosses a shower of gold from the tines. |
| 0:24 | **Widow's Veil** | A Fairy Ring feeds a single broad cap. Its glowing gills hang over the warden as it buckles. |
| 0:28 | **Puffball Litter** | The hound's back splits. Four puffballs bounce, roll and sprout around the remains. |
| 0:32 | **Burial Shroud** | A greatsword breaks through Saint's Lace. Surviving threads bind the warden from the feet up. |
| 0:38 | **Heartstrings** | Bloodroot strikes one warden. The Shared Wound carries a lethal pulse to the rotling, then the hound and second warden. Each body pulls apart as its own pulse arrives. |

These finishes apply to creatures with the active Bloomed effect or fungal material. A quadruped uses the second motion in each sword pair. A lethal echo takes precedence over a torn ward, then the killing blade. Elemental deaths retain priority. Other attacks still use the ordinary death variations. Turning spell effects off restores the ordinary animations.

The silent Unity Play Mode recordings use the flat 16×24 view in Overworld.11.3.0. The recorder stages the encounters with 1 HP victims, fixed combat rolls and XP disabled. It applies Saint's Lace to the warden for the ninth shot. For the last shot the traveller casts The Shared Wound on the rotling and hits a 90 HP warden with a short sword. The hit takes 5 HP from that warden and the three other hosts die from the echo. Each encounter starts on fresh ground.

## Mycelium on steel

[Watch the 32-second close-up](Mycelium-Swords.mp4) · [See the full game and combat log](Mycelium-Swords-Gameplay.mp4) · [Compare all four in a loop](Mycelium-Swords.gif)

Equip a short sword, long sword, tempered long sword, greatsword or sporeblade. Ask a choir tendril **“Tell me about the Rot Choir.”** then **“Could your threads grow on my sword?”** The tendril can graft a pattern, change it or remove it for free. Examine the individual sword to see what grows there. A sporeblade grows Sporefan by default. Removing a graft restores the blade's original appearance. Borrowed swords and choir-iron resist the graft.

| Start | Sword | What to watch |
| --- | --- | --- |
| 0:00 | Sporeblade | **Sporefan** opens in the direction of the cut. Each jade frond grows smaller forks and sheds yellow spores. |
| 0:03 | Short sword | **Bloodroot** runs down to the ground. A pale pulse travels from the finest red roots back to the wound. |
| 0:06 | Greatsword | **Choir Crown** grows two branching antlers. The inner threads meet and lower a glowing seed over the warden. |
| 0:09 | Tempered long sword | **Fairy Ring** sends two threads around the warden's feet. Violet caps rise in sequence and release blue spores. |
| 0:12 | Long sword | Four half-speed attacks show the same grafts facing northeast, north, west and southeast. |
| 0:29 | Long sword | Bloodroot spreads under a dying warden. The warden's own spores linger after the roots withdraw. |

The threads on the guard fold away as the swing accelerates. Only a hit that costs the defender HP starts the second growth. These effects animate between turns in the flat 16×24 renderer. The grafts are cosmetic and preserve damage, timing and existing on-hit effects. Their spores are harmless. The warden's death can still release hazardous spores.

We staged these Unity Play Mode encounters in Overworld.11.3.0 with the traveller at (8, 12). The recorder equips real weapons, applies the tendril's conversation action for custom patterns and attacks bloomed wardens with a fixed combat roll. The HUD recording opens with a separate right-arrow attack. It ends with a forced miss against high dodge and a killing blow against a 1 HP warden. Other wardens start at 90 HP. The footage is silent.

## Saint's Lace

[Watch the 33-second close-up](Saints-Lace.mp4) · [See the hotbar, protection count and damage log](Saints-Lace-Gameplay.mp4) · [Loop the first hit](Saints-Lace.gif)

Ask a choir tendril about the Rot Choir and select **[Learn Saint's Lace]**, or buy it for 1 SP in Spellcraft. Cast it on yourself. Four fronds protect you for eight turns with a 24-turn cooldown. Each damaging hit breaks the frond facing the attacker, or the next intact one clockwise, and absorbs up to 4 damage after resistance. A full quiet turn restores one frond from a surviving edge. Losing the last frond ends the spell.

| Start | What to watch |
| --- | --- |
| 0:00 | A marlback scrabbler strikes from the right. The side fan catches 4 damage and the traveller loses 9 HP. Mint green tips trace the repair. |
| 0:08 | At half speed, the crown catches the entire hit and grows back from the left fan. |
| 0:15 | The traveller strikes a protected bloomed warden with a long sword. The first hit breaks the left fan without drawing blood. The next strike tears away the crown. |
| 0:25 | Four consecutive blows strip the traveller's ward. The last strand snaps and the loose spores fade. |

These staged Unity Play Mode encounters use the flat 16×24 renderer in Overworld.11.3.0. The first clip uses hotbar slot 1 and two waits. The recorder fixes combat rolls, advances the remaining turns to show expiry, and supplies a 4-point hit for the isolated crown shot. For the sword demonstration the recorder applies the ward directly to the warden and advances two of its turn endings between the second and third strikes. The final shot uses four melee attacks without an intervening recovery turn.

## The Shared Wound

[Watch the 18-second close-up](The-Shared-Wound.mp4) · [See the hotbar and combat log](The-Shared-Wound-Gameplay.mp4) · [Loop the first strike](The-Shared-Wound.gif)

The first cast binds four creatures to a rotling. Watch the sword meet the bloomed warden at the left. A red pulse follows the pale threads back to the rotling, then splits toward the two hounds and the shambler. The warden loses 6 HP and each of the others loses 2. At 0:07 the same strike plays at half speed. At 0:11 the warden becomes the center, so the pulse travels out along all four branches at once.

Ask a choir tendril about the Rot Choir and choose **[Learn The Shared Wound]**, or spend 1 SP in Spellcraft. Choose a visible creature within six cells. The cursor previews up to four more within four cells of it, including allies. Confirm with Enter or click.

The link lasts for four turns of the creature at the center. Whenever any member loses HP, the others each take 30% of that loss, rounded to the nearest point with a minimum of one. A shared hit never triggers another. Moving beyond four cells of the center severs that thread.

We staged these encounters in Unity Play Mode in Overworld.11.3.0 with the traveller at (8, 12), a long sword and five creatures set to 90 HP. The close-ups use the skill and melee combat commands with a fixed attack roll. The full-screen recording uses hotbar slot 1, three right arrows, Enter, then one more right arrow to attack. That separate roll deals 3 damage and shares 1 with each of the others. The recorder advances the center's four turn endings together to show the threads withering. Growth, floating spores and the pulse animate between turns.

## Footing, wildlife and harvests

[Watch the 47-second reel](Wildlife-and-Footing.mp4) · [Compare nine airborne hazards](Airborne-Hazards.mp4)

These silent clips use the live 16×24 renderer and the existing player sprite. They play at real speed except for the three labelled half-speed replays. The two views of the nest show the same moment.

| Start | What to watch |
| --- | --- |
| 0:00 | The traveller skids over two coated cells, catches a blocked slip beside the dog and watches the dog slide on gel. One recovery ends the whole slide. |
| 0:07 | The Reedback lowers its muzzle into the grain. The Furrowstalker snaps its head back. The Pale Stalker lifts its head to listen. |
| 0:15 | Pricklebrows raise their spines and sima-stewards spread their wings in sequence. At 0:19 the nest scatters litter at the feet of sixteen defenders. |
| 0:24 | A Canopy Strangler tightens its hold. A Riverwarden hauls the traveller into water and stirs up spray. |
| 0:32 | The Sky-Sari's shadow circles closer to the traveller's boots. Watch the same marked spot after the traveller dodges. |
| 0:42 | On Honey Bank a thread of honey breaks under the comb and four bees scatter. A berry sprig bends and springs back. |

**Capture setup.** These are staged encounters in an isolated Unity Play Mode session. The field was in Overworld.11.3.0 at tick 3610. The recorder placed creatures and coatings, fixed the slip roll and gave the traveller extra health. It invoked the feeding signal, hearing, alarm, hold and dive actions directly for repeatable timing. Stepping on the nest spawned the defenders. Both harvests ran through the inventory transaction on the upper bank in Overworld.11.2.0 at tick 3010. The animation clock runs while the world tick is still.

The [gas reel](Airborne-Hazards.mp4) shows three groups at equal density, then all nine beside the traveller. Poison curls close to the ground, marsh bubbles split, stun vapor sparks, confusion spirals, sleep vapor drifts sideways and cryo crystals fall. Plasma, fungal spores and Bloom spores finish the comparison. Only the visible gas animates. The terrain and any creature underneath stay readable.

## Wind in the foliage

[Watch the 33-second wind comparison](Wind-in-the-Grass.mp4) · [First pass](Foliage-Wind.mp4)

Each pair shows the same plants in two weather windows on seed 65. The first five shots take place at Height. The last returns to the first clearing at dusk. The tick at the top of each view stays fixed throughout the shot. Watch the tips of the reeds bow and spring back, then follow the ripple along the hedge. The close-ups use a 2× crop of the live game.

| Place | Zone | Cell | Dry tick | Rain tick |
| --- | --- | --- | --- | --- |
| Young trees and bushes | 11.3.0 | 11, 17 | 3010 | 4210 |
| Sodden reeds | 16.8.0 | 36, 6 | 4210 | 3010 |
| Hedge and flowers | 11.2.0 | 41, 17 | 3010 | 4210 |
| Honey Bank berry bushes | 11.2.0 | 27, 7 upper | 3010 | 4210 |
| Grovelands canopy | 0.8.0 | 32, 17 | 3010 | 5410 |
| Dusk in the Spread | 11.3.0 | 11, 17 | 6010 | 7210 |

[Plant profiles](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wind.cs) describe the art painted in each visible cell. Grass, foreground plants, branches and raised plants have separate channels, so a creature can stand beneath a moving crown. The front and rear of the same branch share one bend. The [wind shader](../../../../Assets/Resources/FoliageWind.shader) carries a gust across these layers, with a short delay for woody stems. The wind builds or eases over 1.2 seconds when the weather changes. Rain roughly doubles its strength. Local wind speed and direction also affect the gusts. The added sway is capped at 0.96 game pixels for grass and 1.65 for foliage.

The [terrain painter](../../../../Assets/Scripts/Presentation/Rendering/PeatWorksPalette.cs) records the height of each grass stroke once for all lighting conditions. To animate a new tuft, set `bladeRoot` to its baseline while drawing its blades, then reset it to `-1`. Overpainting a blade with a path clears its movement. This keeps soil flecks still even when they share a colour with the grass.

For a new plant, choose its response in `PlantProfile`. Growing crops and uncut field rows already use their gameplay parts. For a new tree with several rows of branches, set `BranchRow` where the terrain renderer chooses the crown sprite. Count upward from zero at the root. [Wind tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Wind.cs) exercise the submitted tilemaps.

## Wind on water

[Watch five dry and rainy views side by side](Wind-on-Water.mp4)

Follow the short, curved reflections as they drift past the posts at Market Landing. The same gust bows the reeds and lifts the highlights on the water. Rain brings out smaller, faster ripples between the longer ones. The expanding rings come from individual drops.

Each pair shows 5½ seconds of Unity Play Mode at Height on seed 65, with the traveller stationary and the tick held throughout each take. The second and fourth pairs are enlarged 2×.

| Place | Zone | Cell | Dry tick | Rain tick |
| --- | --- | --- | --- | --- |
| Market Landing | 13.10.0 | 11, 5 | 3010 | 4210 |
| Sodden reeds | 16.8.0 | 34, 6 | 4210 | 3010 |
| Grovelands flood | 0.8.0 | 32, 17 | 3010 | 5410 |
| Sodden crossing | 16.7.0 | 20, 8 | 4210 | 3010 |
| Open mire | 12.2.0 | 49, 11 | 4210 | 3010 |

The [renderer](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Wind.cs) marks visible outdoor pools and permanent floodwater on the layer that draws them. When a visitor covers a mire, the ripples follow the water onto the ground layer. Frozen surfaces, empty pools and temporary wet ground stay still.

The [shader](../../../../Assets/Resources/FoliageWind.shader) places the crests in map coordinates so a ripple can cross a tile boundary. Refraction stays below one game pixel and samples only between water colours. Check `WaterInk` against the dry bank and the water together when adding a new palette. [Ripple tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Ripples.cs) cover layer changes, visibility, freezing, drainage and weather changes between turns.

## Wading

[Watch the player, a Shambler and a Reedfrog cross the water](Wading.mp4)

The five shots show live Unity Play Mode at 2× magnification on seed 65. Keyboard input moves the traveller. The Shambler follows under its own AI. For the fourth shot the recorder placed a Reedfrog and moved it through the game's movement system while the traveller waited. Its rings spread and fade at tick 3010.

| Time | Zone | Player start | Watch for |
| --- | --- | --- | --- |
| 0:00 | 0.8.0 | 27, 12 | A ring opens around the boots. A smaller one stays behind on the way out. |
| 0:05 | 16.7.0 | 20, 8 | The edge of the duckboards cuts off the travelling wave. |
| 0:10 | 0.8.0 | 15, 17 | The Shambler and the traveller leave separate wakes. |
| 0:15 | 0.8.0 | 27, 12 | The frog makes smaller rings as each hop lands. |
| 0:20 | 0.8.0 | 31, 18 | A line of footsteps spreads out among the rain rings. |

[Water steps](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.WaterSteps.cs) follow the visible stride of both animated actors and creatures drawn on the tilemap. They use the same outdoor water mask as the wind. The shader draws up to 16 recent contacts. A full ring lasts 0.82 seconds and travels up to 15 game pixels from its origin. [Movement tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.WaterSteps.cs) cover foot placement, overlapping contacts, visibility, draining a pool and fading between turns.

## Through the grass

[Watch in real time](Parting-Leaves.mp4) · [Compare the two passes at half speed](Leaf-Comparison.mp4) · [First pass](Through-the-Grass.mp4)

Watch just behind the boots. Grass tips flatten, catch the light and spring back in about 0.7 seconds. The first leaves the walker touches give way before the far side of the bush. A few low leaves brush across the ankles. The branches sway back together over about 0.9 seconds while the roots stay put. The wind keeps moving the leaves even while the player waits for the next turn.

| Time | Zone | Player start | Watch for |
| --- | --- | --- | --- |
| 0:00 | 11.3.0 | 6, 16 | The traveller crosses a row of bushes and doubles back. |
| 0:05 | 11.3.0 | 8, 13 | Short grass lifts behind the traveller on the way west. |
| 0:10 | 11.3.0 | 11, 17 | A dog nudges the same bushes with a lighter stride. |
| 0:15 | 11.3.0 | 8, 14 | Leaves part around the boots on a north–south crossing. |
| 0:20 | 16.8.0 | 36, 7 | Reeds spring back in the rain. |
| 0:25 | 11.2.0 | 23, 9 upper | The berry bushes on Honey Bank move independently of the ground below. |

Times refer to the real-time reel. Both reels show 2× crops of Unity Play Mode on seed 65, with each take starting at tick 3010. The comparison pairs matching steps from the two recordings and omits the north–south crossing. The recorder moved a nearby viper away from the path in the new takes. Keyboard input moves the traveller. For the third shot the recorder placed a dog at 4, 16 and moved it with the game's movement system while the traveller waited.

[Foot contact](../../../../Assets/Scripts/Presentation/Rendering/EnvironmentSpriteRenderer.Brush.cs) records the current and previous step separately on the ground and terrace. A quick stride through one cell gives a single bend. A reversal picks up the last sway. The [shader](../../../../Assets/Resources/FoliageWind.shader) uses the same pose for the near leaves and the plant behind the walker. Only painted grass tips can move on the ground. [Tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Brush.cs) cover reversals, plants occupied on arrival, both walk levels, creature sizes, harvesting and recovery between turns.

## Dust underfoot

[Compare desert footsteps in real time and at half speed](Sand-Push-Off.mp4)

Watch the rear boot on the right. When both feet are on loose sand, a grain flicks out at push-off and stays low beside the old footprint. The wider scatter clears the leading boot as it lands. Stepping onto sand from firm ground only disturbs the landing spot. The reel repeats the eastward walk from 52, 8 in zone 16.13.0, first in calm air and then in a strong west wind.

[Compare footfall timing at half speed](Dust-Timing.mp4) · [Compare puff width](Dust-Width.mp4) · [Previous pass in real time](Dust-on-the-Wind.mp4) · [First and second passes](Dust-Before-and-After.mp4)

On dirt paths the first grains appear with the scrape under the toe, skip to either side and settle within three game pixels of the ground. A dog's paws land farther apart and disturb less dirt. The final push off a path leaves a lighter scrape.

The timing comparison shows the same three steps on each side with the revised timing on the right. Dust starts on the atmosphere frame nearest the footfall. The earlier width comparison shows the two-pixel base of the first hop and about 18% more sideways travel before wind is applied.

| Time | Zone | Walker start | Tick | Watch for |
| --- | --- | --- | --- | --- |
| 0:00 | 11.3.0 | 8, 12 | 3610 | The traveller walks west along the worn track. |
| 0:05 | 11.3.0 | 4, 12 | 3610 | A dog crosses the same track while the world clock stands still. |
| 0:10 | 16.13.0 | 52, 8 | 3010 | Sand skips out from under the leading boot. |
| 0:15 | 16.13.0 | 52, 8 | 3010 | A strong wind carries the loose grit farther west. |
| 0:20 | 16.13.0 | 54, 7 | 3010 | The traveller heads southeast across the sand. |
| 0:25 | 16.13.0 | 58, 12 | 3010 | Watch both sides of the boots while walking north. |
| 0:30 | 11.3.0 | 8, 12 | 3010 | Damp soil releases very little dust after a shower. |
| 0:35 | 11.3.0 | 8, 12 | 4210 | The same six steps raise no dust in the rain. |

The times above refer to the previous real-time reel, filmed at 3× in Unity Play Mode on seed 65. The timing and width comparisons use its first four routes, with each route starting four seconds apart. The [original recording](Foot-Dust.mp4) and [original weather comparison](Dust-Comparison.mp4) show the earlier dust clouds. The recorder set the starting cell and tick, moved a nearby viper off the track and used keyboard input for the traveller. It placed the dog and moved it through the game's movement system. The recorder set the local wind to W at 95 for the strong wind take and left the default breeze in the other shots. The rain follows the regional calendar.

[Foot dust](../../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.FootDust.cs) uses the visible ground beneath each walker, including tracks painted into grass. The First Tent carpet and Wellmeet apron stay clean. Each step samples the gust moving the nearby vegetation at contact. The atmosphere mesh draws up to 24 recent contacts and clears them on rain or a change of scene. Dust returns gradually over the first dry weather window. This changes no soil moisture or gameplay state. [Tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Dust.cs) cover all eight directions, sole height, rapid crossings, spills, crops, wind, rain, visibility and settling between turns.

## Places to look

The locations below are from a disposable save with seed 65. Coordinates are local to the listed Overworld zone. The recorder set the day and the player's position between shots, then sampled the game without input. It added no creatures, plants, props, rain or particles.

| Time | Place | Zone | Cell | Tick | Watch for |
| --- | --- | --- | --- | --- | --- |
| 0:00 | Honey Bank | 11.2.0 | 27, 7 upper | 3010 | Bees dip back to the door of each hive. |
| 0:05 | The Sodden | 16.8.0 | 36, 6 | 1210 | Bubbles break in pairs. Embers rise to the right of the traveller. |
| 0:10 | Reed maze | 16.8.0 | 34, 6 | 3010 | Rain strikes the same water as fog drifts over it. |
| 0:15 | The Grovelands | 6.5.0 | 37, 9 | 6010 | Light runs up the columns. Moths turn around them at dusk. |
| 0:20 | Fruiting wall | 5.7.0 | 49, 12 | 3010 | Pale spores lift from the caps through moving shafts of light. |
| 0:25 | The Beating | 15.13.0 | 20, 14 | 3010 | The air shimmers over bright crust during Height. |
| 0:30 | Wind barrens | 16.13.0 | 40, 12 | 3010 | Grains skip along the leading edges of dust trails. |
| 0:35 | Cascade gorge | 2.5.0 | 16, 9 upper | 3010 | White spray kicks up off the pools beside the crossing. |
| 0:40 | Rim forest | 2.3.0 | 40, 12 | 3010 | Shelves of summit cloud move at different speeds. |
| 0:45 | The Spread | 11.2.0 | 41, 17 | 3010 | The wind turns petals edge-on as it carries them away from the hedge. |
| 0:50 | Below the surface | 10.10.1 | 49, 7 | 3010 | Drops collect and fall onto the stone. This cave uses the existing glyph art. |

## Lore and gameplay

The [Felling world design](../../../FELLING-WORLD-DESIGN.md) describes bees and flower charms in §3.1, breath under black water in §3.2, salt glare and caravan dust in §3.3, living veins in §3.4, the stillness of the Overwrit in §3.5 and passing cloud and waterfall spray in §3.6. The [Grove Lantern Moth](../../../../Assets/Resources/Content/Blueprints/Objects.json#L40082) and [Mycelial Column](../../../../Assets/Resources/Content/Blueprints/Objects.json#L38800) descriptions informed the flight and light patterns. Inside caves the glow comes from a living hearth-patch where one is present.

- [RegionalWeather](../../../../Assets/Scripts/Gameplay/World/RegionalWeather.cs) and the saved calendar decide the rain window and time of day. Heat shimmer requires dry Height. Bees shelter in rain and stop flying at dusk. The Overwrit gets no ambient animation from this layer.
- [ZoneRenderer](../../../../Assets/Scripts/Presentation/Rendering/ZoneRenderer.cs) supplies unscaled presentation time. [RegionalAtmosphere](../../../../Assets/Scripts/Presentation/Rendering/RegionalAtmosphere.cs) samples it at 24 poses per second. The existing rain runs at 30. Waiting in real time consumes no turns, draws no gameplay random numbers and changes no hazards or resources. Fullscreen menus hide the layers.
- Each brush stroke is clipped to visible, explored cells. Roofs, disclosed awnings and leaf cover block surface weather. Only visible sources contribute local effects. Drained or frozen pools stop splashing, spent hives stop producing bees, and the pale grove motes stay visually separate from hazardous Bloom gas.
- [The sky shader](../../../../Assets/Resources/RegionalSky.shader) reads a small exposure mask and a noise texture. The mesh and material are reused. Idle animation never needs to repaint terrain. [Regression tests](../../../../Assets/Tests/EditMode/Presentation/Rendering/FlatPixelSoddenTravelTests.Atmosphere.cs) cover fixed-tick motion, replay, disclosure, source changes and zone transitions.
