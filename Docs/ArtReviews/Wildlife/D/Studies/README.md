# The eyes, the haunch and the strike

[Three performances in the player](Performances.mp4) · [Frame index](Performances.csv) · [Source studies and original attack traces](Drafts.zip) · [Back to D](../README.md)

At ordinary zoom the player should be able to pick the animal out of grass or spray, identify its leading end, and tell a hit from a near miss. The earliest problem was contact. The eagle started its approach after the traveler had already recoiled. Three smaller animals blended together as dark, compact shapes. When we tried to clarify their anatomy, several new designs introduced misleading silhouettes.

These are working studies. D1 and D2 were private overlays. D3 is `248e59e22`, D4 is `e0dc3f1b9` and D5 is `1c3007a6c`. The source archive records the drawings at each earlier stage, plus the 54 first-pass action logs. Use the archived Python modules as references. They expect the repository directory structure when rebuilding. The [live generator](../../../../../Tools/Live16x24/Wildlife/Profiles/render.py) contains the latest drawings.

## Shapes before detail

The [ImageGen concept sheet](Concept/Proportions.png) explored the broad masses. The [prompt and image hash](Concept/Prompt.json) are recorded. We used the hooked bill and dark folded wing, low taper, seed-like gold throat, pale jaw edges and pink organ inside a pale chest. Fine feather engraving and a long lizard curl disappeared or changed meaning at game size. The production drawings use the original game pixel grid. No generated pixels or enlarged bodies enter the game.

- [Bird and lizard alternatives](Summit.png) · [Tail and head angles](Ridge.png) · [Native comparison](Curl.png)
- [Six amphibian silhouettes](Marsh.png) · [Painted options](Color.png) · [Eyes and throat](Turn.png) · [Bent knees](Knees.png) · [Eye separation](Saddle.png)
- [Brown toad](Mud.png) · [Marsh toad](Scarlet.png) · [Alternate marsh angles](e4.png) · [Common form](f4.png)
- [Chest values](Light.png) · [Window candidates](g4.png) · [Glasspane eye placement](Pane.png) · [Folded leg](Front.png) · [Contact and return](Toes.png)

On the study sheets the dark background, paper, grayscale, mask and estimated terrain rows are design aids. Read the [resident crops](Turning.png), [three-quarter trial](ThreeQuarter.png) and [weather comparison](Cloud.png) separately. Those are actual player samples, with moving clouds, rain and independent lighting phases.

## What independent readers saw

| Evidence at 1× | First read | Consequence |
| --- | --- | --- |
| [D1](First.png) | A green lizard or frog, a scorpion, a toad, an eagle or vulture, an orange insect facing the wrong direction, a fiery shell with teeth. | Keep the hooked eagle. Discard the scorpion curl, which rose above the lizard's back. Lower the tail and spread the feet. |
| [D2](Second.png) | The Singer looked like a golden cub. The lizard now read correctly. Both heavy toads still suggested apes. | Pull the eyes out of the crest, put a dark space under the upper fangs and show the folded leg. |
| [D3](Crests.png) | The lizard, glass frog and raptor survived a fresh read. The bright, separated eye bumps gave the two frontal animals a crab silhouette. | Keep a small difference between the near and far eyes. Set them into a wedge above the cheek. Preserve the throat and bent knees. |
| [D4 source](Trial.png) and [ground](TrialGround.png) | The airborne hunter held. The low lizard read alone and was mistaken for a frog at the door. The Glasspane Frog's extended hind foot read as a tail. The Singer became a rodent. The marsh jaw nearly disappeared on the bank. | Brighten two existing pixels in the tail ridge, pull the frog's heel under its knee, deepen the notch above the Singer's throat and darken the inside of the marsh bite. |

The separate pixel reviewer saw the frog directory name before choosing between mouth and chest values. That review informed the palette and the knee. It does not count as an unprompted species identification. The D3 and D4 clouds also had different densities. The darker gap on a neutral silhouette gave a more reliable diagnosis than comparing the brightness of those two field frames.

## Three attack performances

The film juxtaposes three recorded resolver runs per action. Columns are takes 1, 2 and 3. There are six body rows, each with west, east and a seeded miss. Each 1.4 s segment uses the last submitted sample at each display time, aligned to the actual resolver event at 350 ms. Initial and final frames are held. Both native and enlarged crops use point sampling. The film is silent. The three passive residents were placed into controlled melee to see their attack drawings. This test does not establish hostility.

| Subject | Motion decision |
| --- | --- |
| Sky-Sari | The planted rake in take 1 exposed the claw. The bite looked like nuzzling. The airborne alternative added an ambiguous second flap. Use a separate six-drawing flight sequence for the actual Stoop. |
| Sentinel | The jaw opened under the amber eye in take 1. A strike in take 2 read as a sting and take 3 touched the traveler on a miss at 7.350 s. |
| Singer | Keep the rising throat in take 1. The second palm looked detached, the third leap hid the throat. Let the throat meet either reflection of the hurt hood before turning the eyes back toward the camera. |
| Maw-Toad | Keep the hinge of take 1. The low trap vanished into the floor. In take 3 the second opening after a miss looked like another bite at 15.867 s and 20.067 s. |
| Glasspane Frog | Take 2 extended both hands, showing the heart between the arm and rear thigh. Take 1 showed only one hand clearly. The low rake disappeared near the floor. Retain six planted pixels of the support foot through the chosen take. |

## Changes that required a replay

The [early vertical trial](EarlyMiss.png) used a shortened displacement of a full attack drawing for misses. The tall figure still grazed the wrong side of the hood. Separate [short attacks](Short.png) and a [horizontal miss](Empty.png) moved the visible limb inside the active rim. The [low feet](Feet.png) came within one contour pixel on return. Keep those feet tucked through release. Compare [the planted hits](Reach.png) against the miss, including the status bar and the terrain between them.

The D4 flight trace failed validation despite the correct melee contact. The [visible pose and queued action](Retirement.csv) ended at 416 and 591 ms on a hit, then 400 and 600 ms on a dodge. The previous cleanup timer still added travel time after a completed approach. D5 makes the renderer retire both records in the same submitted sample. The early-dodge case still allows a short arrival when the player leaves before the warning finishes.
