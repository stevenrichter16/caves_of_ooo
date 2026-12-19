# The Felling

[Watch the Unity capture](TheFelling.mp4) · 30 seconds · 1080p60 · stereo

In Unity, choose **Caves Of Ooo → Scenes → Open The Felling**, then press **Play**. Press **R** in the Game view to replay. Stop Play and choose **Open Normal Game** to return. The study has its own camera and cast. It leaves the normal boot scene, current-era Felling-Site and saves alone.

The [overview](../../../CODEBASE-OVERVIEW-AND-DIALOGUE-AUDIT.md) and [history](../../../../Lore/History/01_Spine.md) give the six a single axe. Naro holds it when he says “No.” as in [the Declined’s telling](../../../../Lore/Codex/02_Felling_TellingOfTheDeclined.md). His refusal precedes the first blow, following [the bible](../../../../Lore/10_Bible.md).

The two hands meet on the same haft at each pass. The light in the branches fades as each First receives an inheritance. After the sixth blow, Dohren holds the axe out toward Naro’s empty place. That last gesture is a staging choice to show the missing seventh strike. The tree hits at 28.5 seconds and the dust settles over the final 1.5 seconds.

| Pass | From | To | Strike | Inheritance |
| --- | --- | --- | --- | --- |
| 2.80 s | Naro | Maeleth | 5.10 s | Memory |
| 6.45 s | Maeleth | Selen | 8.35 s | Substrate |
| 9.60 s | Selen | Othren | 11.35 s | Preservation |
| 13.10 s | Othren | Ylaes | 15.15 s | Beauty |
| 16.40 s | Ylaes | Tovreth | 18.20 s | Exchange |
| 19.55 s | Tovreth | Dohren | 21.40 s | Roots |

## Capture another take

With the study open and Play stopped, choose **Caves Of Ooo → Scenes → Record The Felling**. Keep the Game tab visible. Unity routes its output to the recording during this pass. The recorder checks the performance clock on each frame, saves PNGs and the audio mix under `Library/Felling/<take>`, then exits Play. Run the following from the project root with FFmpeg installed, substituting the take folder and a new output name.

```sh
bash Tools/Live16x24/encode_felling.sh Library/Felling/TAKE MyFelling.mp4
```

The [performance](../../../../Assets/Scripts/Presentation/Rendering/FellingCutscene.cs) drives the game's Peat Works tilemaps, resident animation frames, eyelid atlas and field readout on a scripted clock. The historical tree, shared axe, hand poses, inheritance marks and particles are new logical-pixel artwork generated at scene load. The soundtrack uses world ambience, foley and spell layers from the project. The capture samples the same camera at 60 frames per second. FFmpeg enlarges the three shot sizes by integer factors with nearest-neighbor sampling and applies 5 dB of gain to the mix. There are no interpolated frames or external visual layers.
