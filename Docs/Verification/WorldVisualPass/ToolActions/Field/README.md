# Field tools in Play Mode

Each full recording shows the menu, the keystrokes, the action at 2× guide speed and its outcome. The loops cut directly to the motions. The original map, turn processing, lighting and sound run in the game. The labels below the game are added during export.

| 60 fps recording | Short loop | What to watch |
| --- | --- | --- |
| [Camp](Camp.mp4) | [Motion](Camp.gif) | Set a hearth, roast a fish, melt ice, raise an awning, lay a woven bedroll, sleep, drop a lamp and crack quartz. |
| [Storage](Storage.mp4) | [Motion](Storage.gif) | Set up a box and guard, link them, put cord in the box and place a spare spike in a wooden chest. |
| [Timber](Timber.mp4) | [Motion](Timber.gif) | Build a wall, brace with wraps, set and turn a hinged door, wedge it with two different tools and haul a beam on runners. |
| [Routes](Routes.mp4) | [Motion](Routes.gif) | Sound sandstone, mark east, plant boots, lay felt, push a cloud with bellows and thin one with the fan. |
| [Devices](Devices.mp4) | [Motion](Devices.gif) | Load and fire a discharge rod, ground a held charge and spring a frost trap on wet ground. The player can trigger their own trap. |

These 33 takes cover the last 24 tools in the 60-entry field guide. Actions that belong together have separate takes where they need separate inputs. The overlays on the map use the same renderer as play. The seed, position, kit and test conditions were set between takes in isolated saves. During each take only keyboard input drives the game. The cuts join different saves and locations.

The two woven bedroll takes use the local housing implementation of `CampBedroll`. Placement requires that blueprint and its packable fixture registration. The sleep animation also runs on the existing `Bedroll` and was separately triggered on one in Play Mode. The housing changes are separate from the animation patch.

## Reproduce

Use the [tool animation handoff](../../../../TOOL-ANIMATION-HANDOFF.md) to start the isolated recorder at seed 64. Zoom in twice with Page Up. Load [field.json](../../../../../Tools/Live16x24/ToolActions/field.json) for both filming and encoding. Use separate fresh sessions for conflicting sites. The coordinates are starting points for this seed. Recheck the visible menu order when content changes.

| Zone and player coordinates | Before filming |
| --- | --- |
| Overworld.10.13.0 at 37,12 | `PrepField:CampHearth:CutlassPerch/10` then Set-Hearth. With the placed hearth east, use `PrepAdd:hearth:HearthNozzle:ice,-1,0/10` for cooking and heating. |
| Same zone at 37,12 in a new save | `PrepField:CampBedroll/10` then Place-Bedroll and Sleep. Use 31,15 for CampAwning. |
| Same zone at 33,12 | Put CampBox east and CampGuard west. Carry KnotflaxCord for storage. In a fresh save put TimberWallPanel east and HingedTimberDoor west. Wear GripfrondWrap, then use IronSpikeComponent on the closed door. |
| Same zone at 37,15 | Place BaseChest east. Carry IronSpikeComponent for Store-Spike. Set a fresh door west, close it, then carry FieldHaftComponent for the second brace. |
| Same zone at 24,15 | `PrepField:CargoSled:+FallenBeam/10`. Select the beam again through Everything here after fitting the runners. |
| Same zone at 26,12 and 37,15 | `PrepField:DischargeRod:SparkRoot:water,2,0/10` or `PrepField:SpringTrap:FrostLichen:water/10` respectively. Film loading before use. |
| Overworld.6.7.2 at 29,10 | SoundingRod and SilverSand use bare ground. In a fresh save lay HushStrip east, step onto it and crack GlowQuartz one more cell east. |
| Same cave at 23,9 and 22,10 | Drop PeatlanternCup at the first site. Use `PrepField:!GroundwireScreen:charged/10` and then `PrepField:!IronshodBoots/10` at the second. |
| Same cave at 32,9 and 25,9 | Use `PrepField:HandBellows:gas/10` and `PrepField:!LampveinFan:gas/10` respectively. |

`PrepField` replaces the capture inventory. `PrepAdd` preserves it. A leading `!` equips an item and `+` places a world prop. A coordinate pair after a comma gives the offset from the player, defaulting to the east. `PrepChoices/5` lists available rows between takes. These directives belong only in the isolated editor recorder.

Use `capture.py film` and `capture.py encode` with the named recipe. The encoder compares the key timings and frame count with the raw take, then checks the committed gesture in `state.tsv`. For storage the commit happens inside the pack and the animation begins on closing it. After all 33 individual MP4s have been encoded to a scratch folder, run `python3 Tools/Live16x24/ToolActions/field_reels.py "$clips" "$out"` to produce the five recordings and loops.
