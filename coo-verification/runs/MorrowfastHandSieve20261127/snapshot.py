import hashlib
import json
import subprocess
import sys
from pathlib import Path

repo = Path('/Users/steven/caves-of-ooo')
owned = {'Docs/MACHINE-SYSTEMS-EXECUTION-PLAN.md', 'Docs/WORLD-OPPORTUNITY-IMPLEMENTATION-ROADMAP.md', 'Docs/MACHINE-SYSTEMS-DESIGN.md', 'Assets/Scripts/Gameplay/Preparation/SiftableStockPart.cs', 'Assets/Tests/EditMode/Gameplay/World/MorrowfastMerchantRestockTests.cs', 'Assets/Scripts/Gameplay/World/MorrowfastContent.cs', 'Assets/Scripts/Gameplay/World/MorrowfastSceneRuntime.cs'}
owned.add('Assets/Scripts/Gameplay/Preparation/ScreeningToolPart.cs')
dirty = subprocess.check_output(['git', '--no-optional-locks', 'diff', '--name-only', '-z'], cwd=repo).decode().split('\0')
foreign = [repo / name for name in dirty if name and name not in owned]
support = Path('/Users/steven/Library/Application Support')
saves = [p for name in ['DefaultCompany/caves-of-ooo', 'DefaultCompany/com.DefaultCompany.2D-URP', 'com.DefaultCompany.2D-URP'] for p in (support / name).rglob('Quick.*') if p.is_file()]
def pins(paths):
    return {str(path): hashlib.file_digest(path.open('rb'), 'sha256').hexdigest() for path in sorted(paths)}
state = {'foreign': pins(foreign), 'saves': pins(saves)}
print({label: len(files) for label, files in state.items()})
dest = Path(__file__).with_name('protected-before.json')
if sys.argv[1] == 'before':
    dest.write_text(json.dumps(state, indent=2))
else:
    before = json.loads(dest.read_text())
    for label, files in state.items():
        changed = [p for p in sorted(set(files) | set(before[label])) if files.get(p) != before[label].get(p)]
        if changed:
            raise SystemExit(f'{label} changed: {changed}')
    print('All protected files matched')
