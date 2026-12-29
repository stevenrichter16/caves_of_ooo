from pathlib import Path
import json,hashlib,difflib,subprocess,shutil,re,collections
import xml.etree.ElementTree as E
r=Path('/Users/steven/caves-of-ooo');c=Path('/Users/steven/.cache/caves-of-ooo-validation/debug-invincibility');out=r/'Docs/Verification/DebugInvincibility/DI09-closeout';out.mkdir(exist_ok=True)
base=E.parse(r/'Docs/Verification/VoxelWorld/CQ18-full-verified/results.xml').getroot();final=E.parse(r/'Docs/Verification/DebugInvincibility/DI08-full/results.xml').getroot()
receipt=json.loads((r/'Docs/Verification/DebugInvincibility/DI08-full/receipt.json').read_text());assert receipt['compileErrors']==[]
cases=lambda x:{t.get('fullname'):t for t in x.iter('test-case')}
b,f=cases(base),cases(final);fail=lambda x:{n:t.findtext('failure/message') for n,t in x.items() if t.get('result')=='Failed'}
assert fail(b)==fail(f);assert not (set(b)-set(f));added=sorted(set(f)-set(b));assert len(added)==40 and all(f[n].get('result')=='Passed' for n in added)
sha=lambda x:hashlib.sha256(x).hexdigest()
def save(name,data):(out/name).write_text(json.dumps(data,indent=2)+'\n')
save('regression.json',{'baselineTotal':int(base.get('total')),'finalTotal':int(final.get('total')),'passed':int(final.get('passed')),'unchangedFailures':fail(b),'newFailures':[],'addedPassingCases':added,'compileErrors':0})
source=json.loads((c/'full-source-freeze.json').read_text());clone=Path('/Users/steven/.cache/caves-of-ooo-validation/sanctums/project')
assert all(sha((r/p).read_bytes())==h and sha((clone/p).read_bytes())==h for p,h in source['paths'].items())
shutil.copy2(c/'full-source-freeze.json',out/'full-source-freeze.json')
manifest=json.loads((c/'before/manifest.json').read_text());owned=json.loads((c/'latest-sync.json').read_text());new=set(owned)-set(manifest);direct=[];patch=[];rows=[];head=(c/'starting-head.txt').read_text().strip()
for p,h in manifest.items():
 before=(c/'before'/p).read_bytes();after=(r/p).read_bytes();assert sha(before)==h
 prior=subprocess.run(['git','show',head+':'+p],cwd=r,capture_output=True);clean=prior.returncode==0 and prior.stdout==before
 rows.append({'path':p,'beforeSHA256':h,'afterSHA256':sha(after),'commitDirectly':clean})
 if clean:direct.append(p)
 else:patch.extend(difflib.unified_diff(before.decode().splitlines(True),after.decode().splitlines(True),fromfile='a/'+p,tofile='b/'+p))
(out/'implementation.patch').write_text(''.join(patch));subprocess.run(['git','apply','--reverse','--check',str(out/'implementation.patch')],cwd=r,check=True)
save('integration.json',{'baseHead':head,'files':rows,'installedPatchReverseCheck':True})
guids=collections.defaultdict(list)
for p in (r/'Assets').rglob('*.meta'):
 m=re.search(r'^guid: ([0-9a-f]{32})$',p.read_text(errors='replace'),re.M)
 if m:guids[m.group(1)].append(str(p.relative_to(r)))
collision={g:ps for g,ps in guids.items() if len(ps)>1 and any(p in new for p in ps)};assert not collision
save('guid-audit.json',{'metadataScanned':sum(map(len,guids.values())),'ownedMetadata':sum(p.endswith('.meta') for p in new),'collisions':collision})
status=f"Status: implemented and verified. DI07 passes230/230 focused checks; DI08 full suite has{final.get('passed')} passes and32 identical baseline failures, zero new failures or C# errors. All40 added tests pass."
p=r/'Docs/DEBUG-INVINCIBILITY.md';s=p.read_text().replace('Status: verified plan; tests first.',status).replace('Pending tests/review.', 'Independent production review complete; no material production issue found. The save test now restores TurnManager.Active in finally after the reviewer identified a harness cleanup gap.')
s+='''

## Implementation log and review

- DI01/DI02: tests written before production. DI01 also exposed a fixture API typo (`Entity.Statistics`, not `Stats`); DI02 confirms missing DebugInvincibility API RED. DI03 caught the native parameterless `MessageLog.GetLast()` signature; fixed the test call, not production.
- Implemented weak, reference-identity runtime state, F12 input/help and early damage, death and dismemberment guards. No tags, permanent Parts or stat inflation. Both normal and environmental damage are covered. Save round-trip confirms a loaded player starts unprotected.
- DI04:39/40, with a useful negative-control failure: bare numeric dice strings cause no poison/bleed damage. Changed fixture dice to valid `1d1+2` and `1d1+1`; the off-state now proves actual damage before comparing immunity.
- DI05:230/230. Independent exact-delta/player-flow review found no production defect and one test-global cleanup issue. DI06 was deliberately stopped in the isolated project before completion; no incomplete XML was interpreted. Restored the prior TurnManager.Active in the save test finally block.
- DI07:230/230, including40 new cases,22 in the dedicated adversarial fixture. DI08 repeats the complete suite with identical baseline failure names/messages. DI09 freezes2,107 original/isolated inputs, verifies GUID uniqueness and records the scoped integration delta.
- 🟡 Resolved review finding: save-test global TurnManager cleanup.
- ⚪ Deliberate: F12 works without enabling the wider DevMode sandbox. Intentional nonlethal HP spell costs and debuffs remain; this debug option grants damage/death immunity rather than all-resource cheats.
- 🧪 Native keyboard injection in EditMode verifies real InputHandler dispatch, held/repressed keys, rate limits, turn cost and boot/look-modal suppression. Physical OS key interception and uninterrupted live-session hot reload were not exercised. Some Mac keyboards require Fn+F12.

### Implementation snippets and files

`DebugInvincibility.TryToggle(player, out bool enabled)` validates a living Player and adds/removes weak runtime state. `Blocks(target, operation, source)` gates `ApplyDamage`, `HandleDeath` and `Body.Dismember` before their side effects. `InputHandler.Update` consumes F12 in normal gameplay after save/pause gates and before held-wait/move cooldown; `ControlsReference` advertises it.

New: DebugInvincibility.cs, core/adversarial/real-keyboard tests and matching metadata. Modified: CombatSystem.cs, Body.cs, InputHandler.cs, ControlsReference.cs. Already-mixed shared files remain installed and unstaged; the exact delta is preserved in [implementation.patch](Verification/DebugInvincibility/DI09-closeout/implementation.patch). Initially clean files are committed normally. This scoped checkpoint preserves unrelated workspace changes and does not claim a standalone clean checkout.
'''
p.write_text(s)
(out/'README.md').write_text(f'''# Invincibility verification

F12 toggles damage/death/dismemberment immunity for the living player, without spending a turn or changing HP. OFF by default, resets on load/recreated player. Intentional nonlethal spell costs remain.

DI07:230/230 targeted checks. DI08:{final.get('passed')} passed,32 unchanged baseline failures,zero C# errors. All40 new cases pass, including22 dedicated adversarial cases. Existing failure names/messages are identical to CQ18. DI06 was intentionally interrupted for test cleanup; its receipt is not a completed regression result.

Native keyboard injection verified input wiring and ON/OFF text; no physical keyboard or running-session reload claim.2,107 frozen source/content/assembly/meta inputs are identical between the working project and isolated test project. GUID audit has no task collisions. Raw XML/logs remain local; compact receipts are committed.

Mixed CombatSystem/InputHandler changes are installed in the working tree, with exact phase-only delta preserved in implementation.patch and hashes in integration.json. Clean shared/new files are committed directly. Unrelated work remains untouched.
''')
paths=new|set(direct)|{'Docs/DEBUG-INVINCIBILITY.md'}
for d in (r/'Docs/Verification/DebugInvincibility').iterdir():
 if d.is_dir():
  for p in d.iterdir():
   if p.suffix=='.json' or (d.name=='DI09-closeout' and p.suffix in ('.md','.patch')):paths.add(str(p.relative_to(r)))
assert not subprocess.check_output(['git','diff','--cached','--name-only'],cwd=r).strip()
subprocess.run(['git','add','--',*sorted(paths)],cwd=r,check=True)
subprocess.run(['git','diff','--cached','--check','--',*[p for p in paths if Path(p).suffix in ('.cs','.md','.json')]],cwd=r,check=True)
staged=set(subprocess.check_output(['git','diff','--cached','--name-only','-z'],cwd=r).decode().strip('\0').split('\0'));assert staged==paths
(c/'staged.json').write_text(json.dumps({p:sha((r/p).read_bytes()) for p in sorted(paths)},indent=2)+'\n')
message=f'''feat(debug): toggle player invincibility with F12

The player can explicitly toggle damage, death and dismemberment immunity
without spending a turn. Show ON/OFF in the message log and F12 in controls.

IMPLEMENTATION NOTES
  1. ApplyDamage alone misses direct death and anatomy mutation; all three
     seams reject protected-player operations before any side effects.
  2. Weak object identity keeps debug state out of saves and replacement players.
     No HP inflation/healing; NPC damage and nonlethal spell costs remain native.
  3. Normal-mode F12 runs after save/pause and before held-wait/move-rate gates.
     Other sandbox keys remain behind DevMode.

SCOPE DIVERGENCE FROM THE PLAN
  No production scope change. Existing mixed CombatSystem/InputHandler files
  remain installed and unstaged; exact phase delta and source hashes are in
  Docs/Verification/DebugInvincibility/DI09-closeout/implementation.patch and
  integration.json. This scoped checkpoint preserves unrelated workspace work.

INVINCIBILITY SELF-REVIEW
  🟡 Fixed test-global cleanup after independent review: restore Active turns.
  ⚪ Corrected fixture API/dice assumptions; retained counterchecks exposed
     malformed dice causing no damage. Not presented as production bug fixes.
  🧪 Independent production/player-flow pass complete. Native keyboard tests
     verify edge dispatch and outcomes; no physical keyboard/live-reload claim.

Files:
- NEW DebugInvincibility.cs: transient player-only protection and diagnostics.
- MOD CombatSystem/Body: early damage/death/anatomy guards.
- MOD InputHandler/ControlsReference: F12 toggle and discoverable help.
- NEW three test fixtures/metas, living doc and verification receipts.

Tests:14508 -> {final.get('total')} (+40). All40 added cases pass.
DI07:230/230. DI08:{final.get('passed')} passes,32 identical baseline failures,
zero C# errors and no new failures. Source/GUID/scoped-delta audits pass.

Co-Authored-By: Codex <codex@openai.com>
'''
(c/'commit-message.txt').write_text(message)
print('Scoped',len(paths),'files;',final.get('passed'),'passes;32 identical baseline failures;40 added cases green')
