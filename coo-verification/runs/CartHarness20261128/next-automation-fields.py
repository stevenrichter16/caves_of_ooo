import json,tomllib
from pathlib import Path
root=Path('/Users/steven')
data=tomllib.loads((root/'.codex/automations/caves-of-ooo-machine-foundations/automation.toml').read_text())
v=root/'coo-verification'
mac=(v/'builds/mac-a6534b3a2-20261128/published-revision.txt').read_text().strip()
cart=(v/'runs/CartHarness20261128/published-revision.txt').read_text().strip()
assert len(mac)==40 and len(cart)==40 and data['status']=='ACTIVE'
head=f"""LATEST CART SALVAGE — November 28, 2026, America/Chicago
Runtime {cart} is on remote main. One fresh Fallen Cart south of Sill offers one cured leather offcut with any eligible flexible cutting blade. Its existing cart art shows warm color when the strap is available. Exact live tile same tint (1,1,.33,1) before and (1,1,1,1) after. Existing fire explicitly chars the stock, dousing does not restore it. Ordinary seed65 Bought2200 walked to uncached cart12336, reached8HP from wildlife, used two earned tonics to reach27 and checkpoint2470. Original worn dagger2703 cut offcut12403 at2480 and original cart stayed12HP; Sill Recipes made one binding12430 at2530. Continue kept the binding, injury and trimmed original cargo. Same cold save in a separate branch lit at2480, offered cooking, used one water from 9873 at2490 and fresh kept 10HP cold cart, charred strap and11 water. No supplied items. Native10 expected missing-install failures and1 cue RED, final252 passed and1 explicit generator skipped. Independent gameplay/source/raw-paint review, five screens, 880 Quick and87 foreign files matched. Docs/Verification/MachineSystems/CartHarness20261128. Editor verified; bundle in a future coherent package.

CURRENT MAC PACKAGE — November 28, 2026, America/Chicago
Runtime a6534b3a2fed460da8616c9517a4f248286d477e and documentation {mac} are verified on remote main. /Users/steven/coo-verification/builds/mac-a6534b3a2-20261128/CavesOfOoo.app. Dedicated workspace pinned32,300 inputs,21.39s,0 errors/4 warnings, 186 files and6 arm64+x86_64 binaries. Apple M5 standalone consumed exact crust after ordinary Continue from scraped2420, atlas to Sill, Recipes paid at2590 and original buckler received +35 shock resistance at2600. F5 and a separate process preserved100 worn turns, exact flask and gear, spent rim and 90 brine. Independent raw and screenshot review. Eight preserved apps, two normal prefs and862 ordinary Saves files matched. Docs/Verification/MachineSystems/BrineRimDryCrust20261128. Physical Intel, full current regression and Deck remain open.

NEXT USEFUL NPC INTERACTION
Independent read-only baseline identified named Sill scribe Kesset as suitable for existing finite civilian treatment. Ready2220 at /Users/steven/coo-verification/checkpoints/BrineBatchReadiness20261127/Ready2220/c6079358f8fc4e4d83fd8416612932e3 has him13/20 at36,9 with no personal combat target, but incoming live snake36,8 actually targets him. This is the real danger condition to recognize; do not count it as calm. The pinned paired Quick backup at2180 gives an earlier ordinary approach. Establish a genuinely safe wounded positive first, preserving exact native combat and timing; the carried tonic is a stack and generic aid asks for a singleton. Use an ordinary counted sale or an earned self-treatment, or include a separately tested narrow one-unit payment if needed. Only consider existing authored Sill/Scribe locality and provenance, no name/ID pin or broad civilian changes. If a calm positive cannot be earned efficiently, move to Tally's exact three-loan cost and refund preview from the native 4680 save in Docs/Verification/GraphicsExecution/TallyMaterials/AfterCheckpoint. Both remain proposals. Keep work observable and use the same practical existing paths.

"""
s=data['prompt']
assert s.startswith('LATEST DRY BRINE RIM')
s=s.replace('LATEST DRY BRINE RIM','PRIOR DRY BRINE RIM',1).replace('Editor-verified. The last Mac milestone below remains current. Next pick a distinct useful local opportunity with an existing consumer or a bounded authored NPC service, and bundle the next coherent playable Mac package. Avoid repeating accepted tests and the rim route.','The current Mac game above includes this runtime. Reuse the accepted rim and Mac evidence.')
s=s.replace('Current Mac /Users/steven/coo-verification/builds/mac-af2414486-20261128/','Previous Mac /Users/steven/coo-verification/builds/mac-af2414486-20261128/')
start=s.index('LATEST — November 27, 2026')
end=s.index('APPROVED MAC CLEANUP',start)
s=s[:start]+"""EARLIER CAMP AND TOOL PROOFS
Campfire drying preview ffb48bb48, seasonal chaff hearth cd2bf308c, bought field hearth 2e98519f4, and burning scenery cooking 6049809cb are verified at their documented scopes. Exact sources, outcomes and saved archives remain in Docs/MACHINE-SYSTEMS-EXECUTION-PLAN.md and Docs/Verification/MachineSystems. Preserve the already verified package receipts and do not replay those accepted branches.

"""+s[end:]
print(json.dumps(dict(mode='update',id=data['id'],kind=data['kind'],name=data['name'],prompt=head+s,rrule=data['rrule'],status=data['status'],targetThreadId=data['target_thread_id'])))
