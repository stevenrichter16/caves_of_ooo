# Native asset check

[Contact atlas](Atlas.png) · [Native RGBA source](Native.png) · [200 drawing records](Native.csv) · [Earlier sheet and body comparison](Preservation.csv)

The attacker has a 16 × 24 standing cell. Each 32 × 32 attack cell adds transparent reach around that body and keeps a centered pivot. The texture is 640 × 320 at 16 pixels per unit. All 200 cells have distinct RGBA hashes, binary alpha and a transparent outer border. This is a catalog of poses. The runtime chooses among them by angle and outcome.

| Pose | Drawing columns |
| --- | --- |
| Horizontal reach, compression and withdrawal | 0, 1 and 2 |
| Recovery and return | 3 and 4, with 12 for the return turn where the standing profile needs it |
| Horizontal short attempt | 5 and 6, then 13 |
| Upward reach, diagonal reach and release | 7, 10 and 9 |
| Downward reach, diagonal reach and releases | 8, 11, 18 and 19 |
| Short attempts high and low | 14 and 15 up, 16 and 17 down |

## What was kept

A clean export at `5e65468bc` matched the live art. Compared with `98f77bee1`, all 48 earlier PNGs kept their opacity at each pixel. The 16 × 24 Viper on the North Works sheet changes 60 occupied pixels. The other eight cells keep every pixel. The generated Viper gestures change color at 22,356 pixel locations across the sheet. They keep their shapes, durations and order. The 24 other gesture sheets and the behavior manifest are identical. This includes all A bodies at the restored camera angles. The 200 attack cells are a separate resource. The build never switches to the larger experimental models.

## Reproduce from the pilot worktree

Use Python 3 and Pillow. Keep the clean export outside the project. The first command checks the profile and attack drawings. The second generator writes the field sheets to the isolated directory.

```sh
python3 -B Tools/Live16x24/Wildlife/Profiles/render.py --check
scratch=$(mktemp -d)
python3 -B Tools/Live16x24/Wildlife/build.py "$scratch"
```

The authoring files are in `Tools/Live16x24/Wildlife/Profiles`. The snake paths are in `coils.py`, the claws and sting in `pincers.py`, and the bill and jaw in `waders.py`. The Viper's pigment originates in the North Works Blender source and `Tools/Live16x24/build_north_works.py`. The common snake's existing gesture inks follow that source through `serpents.py`. Only the reader can judge the finished cue in the [player recordings](../../README.md).
