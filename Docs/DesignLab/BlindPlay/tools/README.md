# Blind Level 20 coordinator

Install the adapter only into the marked verification clone. The installer copies one local Editor tool and leaves Play stopped. Keep the durable copy of the controller and its source in `/Users/steven/coo-verification/blind-level20-tools`. The separate video component supplied by the video coordinator must also be installed before entering Play if recording is required.

```sh
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py install
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py configure 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py launch 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py record 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py frame 0001
```

Keep the numbered attempt alive across coordinator wakes. Each attempt has its own standard Unity company and product identity. On this Mac, attempt 0001 normally saves to `/Users/steven/Library/Application Support/CavesOfOooDesignLab/BlindLevel20-0001/Saves`. Its private settings namespace also includes 0001. The adapter verifies the actual persistent path before Play and checks that newly registered attempts have an empty Saves folder. Unity selects the ordinary seed, presents the normal starting-build picker and writes its regular autosaves. The game profile persists when Play stops or Unity restarts. An Editor that caches the previous profile path must be restarted on this same clone before launch. [Unity persistent data path](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Application-persistentDataPath.html) · [Unity player preferences](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/PlayerPrefs.html)

Give the blind player the rendered PNG and receive their choice. Execute a single declared ordinary keyboard chord, for example an Enter that the player has chosen. A chord targets the Game view and returns a fresh PNG. The adapter sends key-down and key-up on separate Play frames via the Input System. It temporarily enables the same background keyboard routing used by the existing native verifier and restores the previous input settings at Play exit. Use `frame` on its own to observe a late announcement, animation or screen transition. The screenshot path is the only gameplay observation returned. An action must come from the current player's visual decision.

```sh
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py press 0001 Enter
```

Store study records in `/Users/steven/coo-verification/blind-level20/attempts/0001/`. The `frames` directory contains player-view PNGs, while `video` holds separately finalized recording segments. The command journal is in `/Users/steven/coo-verification/blind-level20/commands/`. Treat each save as an opaque attempt reference. A claimed command interrupted by an Editor reload stays claimed; take a fresh frame before deciding whether to replay an input.

When closing a live run for a planned interruption, use the game's ordinary F5 only if allowed by the study protocol, observe its visible confirmation, stop the recording, then stop Play. On an ordinary wake with Play still running, request a frame and continue the existing turn. When the Editor has restarted, run `configure` and `launch` with the same ID and use the visible Continue screen. Use a fresh number and a fresh player after a terminal run according to the study protocol.

```sh
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py recording-status 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py end-recording 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py stop 0001
python3 /Users/steven/coo-verification/blind-level20-tools/drive.py restore 0001
```

Only restore the marked clone's original company/product identity when returning it to other verification work. The previous baseline is `DefaultCompany / caves-of-ooo`. CLI installation is idempotent. Reinstall file changes only in Edit mode to avoid an in-flight assembly reload.

If an older installed adapter times out on a keyboard key while video continues, take a fresh frame first. The initial adapter polled a separate Editor keyboard buffer, so its timeout leaves the result of that key uncertain. When preserving a live attempt is necessary, the coordinator can attach the tested replacement through the guarded clone's existing C# execution bridge. Verify the private clone context and the DLL digest before this one-time operation.

```csharp
return System.Reflection.Assembly.Load(System.IO.File.ReadAllBytes(
    "/Users/steven/coo-verification/blind-level20-tools/BlindLevel20LiveTransport.dll"))
    .GetType("BlindLevel20Bridge").GetMethod("AttachLive").Invoke(null, null);
```

The expected SHA-256 is `b4b088ab60a1efc7df2e56a67e96b3a7bb80cb851ecbaad8119514eee1f91585`. The attach call sends zero game keys. The live assembly lasts for that Editor domain only. After the run stops, run `install` again in Edit mode to make the matching source durable across future wakes.
