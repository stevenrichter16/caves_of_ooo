# Passing the storehouse

The traveler can stop beside a breakable storage container, look inside, or deliberately break it to clear a passage. Keyboard movement and a controller step use the same rule. The blocked step is free. The interaction menu still decides which actions the container permits.

### What changed a decision

1. **The first westward step.** In the original free outing Elm meant to reach the west side of Cinderhold and accidentally shattered the crate. A separate operator hit it approaching from another direction. On the intact turn-3790 save, the designer isolated a single step on release `5f76f4ffb`. Structural HP fell from 10 to 1. Two more movements destroyed it and put the traveler on its loose food and coins. [Elm’s original mistake](../DL-028/dl28-elm/PLAYER.txt) · [Single step](dl29-store/view-003.png) · [Spilled goods](dl29-store/view-004.png).
2. **Deciding to leave something behind.** A directed operator replayed the same start on signed `b3f7f7229`. Four westward inputs left the traveler east of the 10/10 crate. They followed the interaction hint, put their leather binding inside, walked north and saved. After a fresh launch they came back from the road, opened the crate again and found the binding with the original goods. Their pack no longer contained it. [Blocked travel](matched/02-first-bump.jpg) · [Crate after Continue](matched/10-revisited.jpg) · [Before breaking](matched/before-break-replay).
3. **Choosing the shortcut.** From that same continued game the tester deliberately selected Break three times. The swings took the crate from 10 HP to 5, then 1, then destroyed it. The binding, dried meat, spark-root and stack of two coins landed on its square. The traveler stepped on it and walked through. [First deliberate strike](matched/14-damaged-crate.jpg) · [Spill](matched/18-spill.jpg) · [Walked through](matched/20-through-saved.jpg) · [End save](matched/after-break-replay).

[Full directed journal, initial frame and source hashes](matched/PLAYER.txt) · [Baseline journal](dl29-store/PLAYER.txt) · [Start both runs from the same intact save](../DL-027/dl27-slate/return-replay).

### Scope

The stop applies to breakable dry storage that the player can normally inspect. It does not auto-open, unlock, take goods or grant permission. A solid iron strongbox already stopped movement silently because it has no structural HP. Paid door interactions, hostile or territorial creatures, nonstorage breakables, corpse and liquid handling continue through their own rules. A controller player can point and press A to interact; the native comparison used a keyboard.


### Verification

On the signed Mac release `b3f7f72292690ad94aa97e2f8e2313da499886f0`, post-play decoding identified the same binding (21571) in the pack, then the crate (9531), then on the ground after deliberate destruction. All three original stacks retained their identities and counts. Decoding took place after the operator finished playing. A second dry-storage control and ordinary nonstorage strikes are covered by the real-input fixtures. The first test compilation at `133cdab86` was missing a menu namespace. The corrected test revision `144552af575e47322f824c7cf2ce11de3cffea00` passed 165 of 165 EditMode checks across 11 fixtures. [Original and revised input journal](matched/PLAYER.txt) · [Compressed native results](technical/storage-144552af5.xml.gz).


Lark took a different route on the same candidate. They walked around the crate, followed Holt's lead, read Maren's dispatch, drank at the well and accepted an offered tonic. They found Corvin and shared the single sale. What they voluntarily wanted to return for was the workshop and fire-moss they had read about. This outing did not exercise the protected bump. [Lark's raw journal and saved stop](dl29-lark/README.md).

A second native fixture run passed **28/28** at test revision `11143ad647e905ea0f9a3f362aac3ae8981aa197`. A simulated controller RT step preserved crate HP, energy, turn and position. A with the same stick direction opened that specific crate's normal action menu. The installed universal Mac release booted at title and all four preexisting quicksave files retained their digests. [Controller XML](technical/storage-pad-11143ad64.xml.gz) · [Signed build identity](technical/release/installed-build.json) · [Title](technical/release/installed-title.png).

**Keep** the free blocked step and the ordinary paid Break action. **Problem observed**: deliberate demolition took three separately confirmed blows; for a traveler who wants a quick shortcut that is more work than holding a direction. **Next check**: offer a narrow blocked route alongside a short detour to a player unfamiliar with the change. If they understand Break yet avoid a route they wanted solely because repeated menu navigation is onerous, revisit deliberate repeat input.
