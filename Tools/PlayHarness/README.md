# Play harness — real play evidence while the owner's Editor is open

This is how the 2026-12-11 and 2026-12-12 economy nights were played and screenshotted:
an isolated Mac player, built from the verification clone, with its own save folder, driven
from the shell. It exists because the ordinary ways to get play evidence were not available.

**Be honest about what it is.** The keys it sends are queued into the build's own Input
System. They are *not* OS-level key presses, and a report that uses this harness should say
so. Everything else — the world, the saves, the rules, the screens — is the real game.

## Why it exists

The owner's open Unity Editor holds a synthetic gamepad. While it does, every *other* Unity
process on the Mac — player builds and batchmode Editors alike — blocks during HID
enumeration at startup and becomes unkillable (state `U`, clears only on reboot).

`nohid.c` is a one-function interposer that narrows the player's HID device request to a
vendor/product that does not exist, so enumeration finds nothing and returns. Build it once:

```
cc -dynamiclib -o Tools/PlayHarness/nohid.dylib Tools/PlayHarness/nohid.c \
   -framework IOKit -framework CoreFoundation
```

(The `.dylib` is not committed; build it where you need it.)

## Using it

```
export COO_BUILD_OUT=~/coo-builds/my-session/CavesOfOoo.app
export COO_BUILD_PRODUCT="Caves of Ooo My Session"      # decides the save folder
Tools/PlayHarness/build.sh                              # ~20 s on a warm clone

export COO_APP=$COO_BUILD_OUT
Tools/PlayHarness/launch.sh
Tools/PlayHarness/keys.sh "wait 3.0; tap C; wait 8.0"   # C on the title screen = Continue
Tools/PlayHarness/keys.sh "rep 9 D; shot east"          # nine steps east, then a screenshot
Tools/PlayHarness/keys.sh "tap F5; quit"
```

`build.sh` copies `BuildOnly/PlayHarnessBuild.cs` and `BuildOnly/PlayHarnessKeyDriver.cs`
into the clone for the build and deletes them afterwards. **Neither file may be committed
under `Assets/`**: the driver reads a command file every frame and has no business in a
real build.

### What comes back

`keys.sh` prints `state.txt`, which the driver rewrites after every command:

```
input=Normal                       the current input mode; PAUSE-MENU-OPEN when it is
zone=Overworld.13.7.0 at=43,14 tick=17989 hp=14 drams=67
log: ...                           the last few message-log lines
see: fishing weir (gapped) 43,15   named entities in view, with cells
map: .........#......              25x11 around the player, who is always col 12 row 5
pack: hatchet; camp box; ...
```

Screenshots land in the same folder as 1280x800 PNGs.

## Traps found the hard way

- **A stray `Enter` in a creature's menu chooses Attack.** That killed a character twice on
  2026-12-12, once setting a quartermaster on fire. Screenshot a menu before selecting in it.
- **`A` is "all" in a dialog and "west" in Normal mode.** Read `input=` before moving.
- **An extra Escape opens the Pause menu** (`PAUSE-MENU-OPEN`), and then movement silently
  does nothing. Check `input=` when a move does not change `at=`.
- **Menus are free; moves cost a turn.** You can read a pile, a keeper or an installation
  beside a hostile without being hit. Stepping, waiting or saving gives it its turn.
- **Two live instances fight over the command file.** Kill the old one first.
- **Allied NPCs block cells** without a swap; step around residents rather than into them.
- **Walking into a wall with a held direction attacks it**, and enough steps knock it down.

## Isolation and cleanup

The build writes to `~/Library/Application Support/<company>/<product>/` and to the
standalone preferences domain of its application identifier. Back that domain up before the
first launch and restore it at the end:

```
defaults export com.DefaultCompany.2D-URP /tmp/prefs-backup.plist
# ... play ...
defaults import com.DefaultCompany.2D-URP /tmp/prefs-backup.plist
```

The owner's own save, preferences and open Editor are never touched by any of this.

Written up from the night it was built: [the livelihood report](../../Docs/OVERNIGHT-LIVELIHOOD-REPORT-2026-12-12.md).
