# Wildlife D · The summit and the drowned wood

[Before](Before/Field.mp4) · [After](After/Field.mp4) · [Matched paid turns](Comparison/Field/Aligned.mp4) · [All eight directions](Comparison/Angles.mp4) · [Frame guide](After/README.md)

[Original side strikes](Before/Melee.mp4) · [D5 side strikes](After/Melee.mp4) · [D5 misses](After/Miss.mp4) · [Compare attacks](Comparison/Compare.mp4)

[Field comparison](Comparison/Residents.png) · [At the mark](Comparison/Field/Foot.png) · [Hits](Comparison/Hit.png) · [Misses](Comparison/Miss.png) · [Second animals](Comparison/Neighbors.png) · [Unlabeled lineup](Comparison/Field.png) · [Animation review](Studies/Readback/README.md) · [Design studies](Studies/README.md) · [Verification](Checks/README.md)

At ordinary zoom, identify the animal by its silhouette, follow the attacking limb and see which cell is threatened. Choose the view that makes each creature clear. The Gin Frog in A looks at the camera. The lizard keeps its original angle. [Ten control attacks](Checks/OriginalA/README.md) checked the restoration in this player.

**Still in progress.** This window started at 02:33:53 UTC on December 30. The original is `59c83db89`. The measured candidate is `1c3007a6c`. No user approval. Further non-attack animation work is parked.

## What reads at gameplay size

Read the [unmarked crops](Studies/Readback/field.png) before [the isolated forms](Studies/Readback/a.png). The first row in [the matched field views](Studies/Readback/match-3x.png) is D0, the second D3 and the last D5. Left to right they show W20, W19, W17, W18 and W16. The [unlit study](Studies/Readback/ab.png) shows the peat toad, eagle, glass frog, lizard, singer and common toad in color, solid silhouette and grayscale. These are different tests. A clear source drawing may be unreadable under a canopy.

| Animal | Independent first look | Current judgment and next check |
| --- | --- | --- |
| W16 · Sky-Sari | The pale head and hooked bill made it a bird of prey on the ground and in isolation. | Keep the folded feather wedge. The strike lands earlier than in the original. The rear wing overlaps the traveler after a successful dodge. Test a bank over the vacated ground. |
| W17 · Brocchinia Sentinel | A low insect on brick, a lizard or grasshopper in isolation. | The gold eye leads and the tail counters the bite. Separate belly and elbows on the brick edge. Repeat on the hazier [second resident](Comparison/Neighbors.png). |
| W18 · Summit Singer | A rabbit under cloud, then a gold frog with tall eyes in isolation. | Keep the throat and fold the eyes toward it. The dark W is lost in haze. The north strike reaches with the eyes before the throat. Check the lip against the boot. |
| W19 · Maw-Toad | The orange bank form looked like a squirrel. On neutral ground the big mouth read as a toad or a small dinosaur. | The second toad by open water reads more clearly. Compare [a wider dark opening and a continuous lower lip](Studies/Bank/README.md) at both sites. The sideways shear works. The vertical hit lifts the animal and hides the bite. |
| W20 · Glasspane Frog | The new folded knee and front view read as a green frog. The pink heart could be its mouth. | Keep the posture and the clear space between wrists. Raise the chest division above the heart. The eastern grip loses both hands behind the pack. Check the near and far pads separately. |

## What actually happened in combat

The [baseline](Before/README.md) separates ordinary paid turns from staged attacks. At gameplay speed, compare the west and east contacts first. [The comparison](Comparison/Compare.mp4) aligns the event at game speed on a 60 Hz timeline and holds the first and last frames. Each left and right pair has the same target cell and HP result. [Sample indices](Comparison/Compare.csv) preserve the time of each source frame. The films cover five owners and the distinct common and Peat Works Maw-Toads.

- [A roll that missed](After/Occupied/RealTime.mp4) shows the traveler holding the mark. The bird attacked, the player stayed at 40 HP and the talons closed high. [Turns](After/Occupied/Turns.csv) · [Contact](After/Occupied/Keyframes.png)
- [A lethal dive](After/Fatal/RealTime.mp4) also began on the mark. The 40 HP loss changed the camera. Use this to inspect the death transition only. [Turns](After/Fatal/Turns.csv) · [Contact](After/Fatal/Keyframes.png)
- [A successful sidestep](Studies/Readback/Dodge-5x.png) left bare ground beneath the feet. The wing still obscures the traveler. [The geometric check](Studies/Readback/Dodge.csv) keeps the actual and proposed paths separate.

All three passive controls, the Sentinel, Singer and Glasspane Frog, remained passive for two waits. The direct strike films use a staged resolver to show the available attack. This does not change the animals’ behavior.

## Verification at a glance

- [The event and foot positions](Comparison/Field/Foot.png) separate a hit, an occupied miss and a vacated target. The [paired field log](Comparison/Field/Matched.csv) records the different rolls beside the matching positions, input counts and turns. All [ten held-mark attempts](Checks/Rolls.csv) are retained.
- [Direct combat](After/README.md) covered 80 hit and miss cases plus three common-form bites. All 48 setups shared with the original reproduced the actor, positions, tick, seed, attack count and HP loss. [One repeated capture](Checks/SampleGap-4x.png) filled the missing sample in a south miss. The first result stays visible.
- [Ten saves](Checks/Saves/Saves.md) each passed a local load and a cross-version transfer, including a save at each warning stage. All ten imported slots saved and loaded again.
- [The five resident windows](Checks/Timing/Timing.md) averaged 119.9 FPS with two late intervals on D5. The first eagle strike took 41.42 ms. The project still misses a consistent 60 FPS.
- [Lizard and throat studies](Studies/Stone/README.md) compare three new drawings per owner. The [swamp jaw study](Studies/Bank/README.md) tests a brighter lower edge without expanding the overall rectangle.

## Last correction before rotation

[Two-location comparison](Studies/Replay/Field.png) · [Paid dodges](Studies/Replay/RealTime.mp4) · [Three trajectories](Studies/Replay/Return-3x.png) · [Independent reading and remaining problems](Studies/Replay/README.md)

The private jaw trial improved the mouth in both habitats. The revised grip exposed more of the hand but brought the opposite grip down to two pixels of contact. The earlier bank cleared the traveler and ran into the snake. The tighter return separated the traveler masks on both sides but left no guaranteed background gap in the west. These are studies for another pass. The shipping candidate on this branch remains D5.

[1080p route](Checks/Standard/Standard.md) · [Scope and interpretation](Checks/README.md). All 68 paint comparisons matched. The 40 movement steps still included 34 late intervals, with six more across ten weapon inputs. The first direct hit was slower in the wildlife fixture and faster on the standard route. Repeat measurements before assigning a cause.
