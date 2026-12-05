# Play the resizable Mac release

The new Classic edition-5 worlds on `a91e2cdc04d42fd0031bc65aa54e223cd87ebb48` have the same preparation. Each new character took the ordinary empty waterskin from the glade and arrived in Gantry on turn 150, 40/40 HP. [84 save pair](seed-84/7774ccc84a9f4f33aef099cea818221a/) · [137 save pair](seed-137/8853caa925c44259a95b67602d1ee7b2/)

### Replay one start on a Mac

The owner’s click-open build is **Caves of Ooo Wilderness Pilot.app** on the Desktop. Double-click it for ordinary play. For a reproducible review, use its signed build from commit `a91e2cdc0` and a separate macOS test account with an unused Wilderness Pilot save profile. Make the bundle and **one** linked start accessible to the test account, for example by copying them through the Shared folder.

1. From the test account, open Finder’s Go to Folder and enter `~/Library/Application Support/`. With the game closed, create the directory `CavesOfOooPlaytests/Caves of Ooo Wilderness Pilot/Saves` if needed.
2. Put the chosen 32-character directory directly inside that empty `Saves` folder. Its two files are `Quick.json` and `Quick.sav.gz`. Continue prefers the last active character on a populated profile, so copying this folder into a regular player's profile can open a different game.
3. Launch **Caves of Ooo Wilderness Pilot.app** from the test account and choose **Continue (C)**. You should be in Gantry, turn 150 at 40/40 HP, carrying an empty waterskin. For the other seed use another empty test profile.
4. From the surface, Shift+comma opens the regional chart. L inspects, Shift+T finds towns, V opens the compact world and Shift+V the full terrain chart. Esc returns to travel. Move the amber traveler onto the desired cell, then Shift+period enters it. F5 saves; after quitting, Continue restores the same character.

The two private native runs used separate copies of these starts and their own isolated product identity. The package, signature and matching gameplay assembly are documented in the [release check](../technical/README.md#resizable-mac-package).

| Seed | The Spread | Full terrain world | Western neighbor | Northern neighbor | Ground |
|---|---|---|---|---|---|
|84|[gantry-region.png](../technical/window-84/gantry-region.png)|[world-terrain.png](../technical/window-84/world-terrain.png)|[west-in-look.png](../technical/window-84/west-in-look.png)|[north-in-look.png](../technical/window-84/north-in-look.png)|[gantry-ground.png](../technical/window-84/gantry-ground.png)|
|137|[gantry-region.png](../technical/window-137/gantry-region.png)|[world-terrain.png](../technical/window-137/world-terrain.png)|[west-in-look.png](../technical/window-137/west-in-look.png)|[north-in-look.png](../technical/window-137/north-in-look.png)|[gantry-ground.png](../technical/window-137/gantry-ground.png)|

All ten playfield images matched their corresponding earlier empty-waterskin starts pixel for pixel to the left of x=1030. The separately generated games produced differences in the sidebar. The private and owner-facing builds contain the same gameplay DLL as the preceding release. The package change enables ordinary window resizing. [Compared pixel bounds](../technical/native-window/new-world-pixel-bounds.json) · [Previous starts](../carrier-replay/README.md)

Marsh’s original 84 traveler reached Cinderhold’s fire on turn 750. Oak’s original 137 traveler filled a skin at the well and stopped on turn 580. Both had crossed a surface boundary on foot. [Traveler decisions and journals](../WINDOW-JOURNEYS.md) · [84 stop](marsh-at-cinderhold/7774ccc84a9f4f33aef099cea818221a/) · [137 stop](oak-at-well/8853caa925c44259a95b67602d1ee7b2/)
