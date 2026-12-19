# Cell movement in Caves of Ooo

[Play the synchronized comparison](Comparison.mp4) · [Inspect the same frames at half speed](HalfSpeed.mp4)

The NPC at the top walks west while the traveler in the middle and the dog at the bottom walk east. Each does two single steps, a seven-cell held walk, a turn, seven steps back, and two single steps home. The repeat interval matches the 120 ms default in `InputHandler`. All six examples use the same route and camera, including the 100 ms reference.

| Clip | Single step | What to watch |
| --- | ---: | --- |
| [Current](Current.mp4) | 100 ms | The ordinary flat walking curve eases into and out of every cell and rounds to whole art pixels. |
| [01 · Even glide](Linear.mp4) | 150 ms | Travels at constant speed between updates. Stops directly on the tile. |
| [02 · Soft stop](Brake.mp4) | 220 ms | Starts promptly, then decelerates over the last few pixels. |
| [03 · Planted step](Plant.mp4) | 200 ms | Slows the weight transfer near each contact and changes the walk pose with distance. |
| [04 · Light bound](Bound.mp4) | 240 ms | The body rises above its shadow. Successive bounds stay lower. |
| [05 · Continuous stride](Flow.mp4) | 180 ms | Overlapping 60 ms acceleration and braking ramps maintain even speed across held steps. Each contribution starts only once the command arrives. |

All clips are silent Unity previews. The study samples the normal ground movement formula from `AnimatedEntityRenderer.FlatPixel.cs` for the reference. It uses the game's Peat Works terrain, traveler and resident poses, opening pet dog sprites, and HUD font. The five alternatives place point-filtered sprites at quarter-pixel intervals on a 4× render target. The preview uses scripted horizontal movement and a fixed camera. No changes to the gameplay renderer, save data, input timings, stairs, or forced moves are involved.

## Recreate the recordings

1. In the Unity editor, outside Play mode, select **Caves Of Ooo → Studies → Capture cell movement**.
2. Copy the take directory printed in the Unity console. From the repository root, run `python3 Tools/Live16x24/encode_cell_steps.py Library/CellStepStudy/<take>` with that directory. This uses FFmpeg and ffprobe and checks each movie's frame count and duration.

The [study code](../../../../Assets/Scripts/Presentation/Rendering/CellStepStudy.cs) only compiles in the editor. Each original has 300 frames at 60 fps. The half-speed version plays the same 300 frames at 30 fps.
