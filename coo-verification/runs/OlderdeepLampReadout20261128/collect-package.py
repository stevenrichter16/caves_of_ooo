from pathlib import Path
import json, shutil

run=Path(__file__).resolve().parent
repo=Path('/Users/steven/caves-of-ooo')
out=Path((run/'package-output.txt').read_text().strip())
proof=repo/'Docs/Verification/MachineSystems/OlderdeepLampReadout20261128'
verify=json.loads((out/'package-pins.json').read_text())
build=verify['build']
guard=json.loads((out/'preservation.json').read_text())
assert build['result']=='Succeeded' and build['errors']==0 and len(verify['universalBinaries'])==6
assert guard['publishedAppAndRetainedAppsExact'] and guard['playerStopped']
assert all(guard['pinnedNormalPreferenceFilesMatchBytes'].values())
assert (out/'02-mac-lamp-reader.png').stat().st_size>0
shutil.copy2(out/'02-mac-lamp-reader.png',proof/'mac-mounted-reader.png')
evidence={'build':build,'pinnedInputs':verify['committedInputs'],'retainedApps':verify['retainedAppFiles'],
          'binaryArchitectures':verify['universalBinaries'],'verifiedHardware':'Apple M5','savesAndPreferences':guard}
(proof/'mac-package.json').write_text(json.dumps(evidence,ensure_ascii=False,indent=2)+'\n')
with (proof/'README.md').open('a') as f:
    f.write(f"""
## Mac standalone

The package includes both the Tally quote and Olderdeep lamp updates.
It compiled {verify['committedInputs']:,} pinned inputs with {build['errors']} errors
and {build['warnings']} warnings. All six native binaries include
arm64 and x86_64. On an Apple M5, ordinary Continue and world Examine
showed the updated mounted jar directions.

[Mounted reader in the Mac game](mac-mounted-reader.png) ·
[Build and preservation receipt](mac-package.json)
""")
print(build['commit'],build['result'],build['errors'],build['warnings'],verify['committedInputs'])
